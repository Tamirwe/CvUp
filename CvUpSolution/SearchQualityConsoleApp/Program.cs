// Measures the candidate search on past positions: are the candidates that the customer interviewed
// near the top of the results? See .claude/skills/search-quality.
//
// It prints only counts, scores and position ids. The connection is read only, and only to a local database.

using System.Globalization;
using System.Text.Json;
using Database.models;
using DataModelsLibrary.Models;
using DataModelsLibrary.Queries;
using DotNetEnv.Configuration;
using Lucene.Net.Index;
using Lucene.Net.Store;
using LuceneLibrary;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using OpenAiLibrary.Embedding;
using OpenAiLibrary.PositionPropsWriter;
using SearchQualityConsoleApp;

const int CompanyId = 154;
const int MinGood = 2;
const int IndexLimit = 300; // the limits of CandController.SearchCandsByUiSearchForm
const int AiLimit = 100;
const int MainTop = 50;
var since = new DateTime(2024, 1, 1);
int[] tops = [10, 50, 100];

string? weightsArg = null, readModel = null;
decimal? maxCost = null;
bool saveBaseline = false, newDataset = false, wide = false;

for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--save-baseline": saveBaseline = true; break;
        case "--wide": wide = true; break;
        case "--new-dataset": newDataset = true; break;
        case "--weights" when i + 1 < args.Length: weightsArg = args[++i]; break;
        case "--read-cvs" when i + 1 < args.Length && CvReader.IsKnown(args[i + 1]): readModel = args[++i]; break;
        case "--max-cost" when i + 1 < args.Length: maxCost = decimal.Parse(args[++i], CultureInfo.InvariantCulture); break;
        default:
            Console.WriteLine("Options: --wide | --save-baseline | --new-dataset | --weights titles,skills,summary,companies");
            Console.WriteLine($"Experiment: --read-cvs MODEL (prints the cost only) | --max-cost DOLLARS (really sends the CVs). Models: {CvReader.KnownModels}");
            return 1;
    }
}

var weights = new AiSearchWeights();
if (weightsArg != null)
{
    var w = weightsArg.Split(',').Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray();
    if (w.Length != 4) { Console.WriteLine("--weights needs 4 numbers"); return 1; }
    weights = new AiSearchWeights(w[0], w[1], w[2], w[3]);
}

var config = new ConfigurationBuilder().AddDotNetEnv(Path.Combine(AppContext.BaseDirectory, ".env")).Build();
var connection = new NpgsqlConnectionStringBuilder(config[cvupdbContext.ConnectionStringKey]);

if (connection.Host is not ("localhost" or "127.0.0.1" or "::1"))
{
    Console.WriteLine("This tool runs only on a local database.");
    return 1;
}

connection.Options = "-c default_transaction_read_only=on";
cvupdbContext.ConnectionString = connection.ConnectionString;

// Outside the repository: the saved searches are written from real positions.
var folder = System.IO.Directory.CreateDirectory(Path.Combine(config["APP_LOCAL_ROOT_FOLDER"]!, "searchQuality")).FullName;
var datasetPath = Path.Combine(folder, wide ? "dataset-wide.json" : "dataset.json");
var baselinePath = Path.Combine(folder, wide ? "baseline-wide.json" : "baseline.json");

var dataset = newDataset ? null : Dataset.Load(datasetPath);
if (dataset == null)
{
    var embedding = new OpenAiEmbeddingService(config);
    dataset = wide
        ? await Dataset.BuildWide(CompanyId, since, MinGood, new OpenAiGetPositionSearchTermsService(config), embedding)
        : await Dataset.BuildFromRealSearches(CompanyId, embedding);
    dataset.Save(datasetPath);
}

HashSet<int> pool;
using (var db = new cvupdbContext())
    pool = (await db.analyzed_cvs.Where(a => a.is_embedded).Select(a => a.candidate_id).ToListAsync()).ToHashSet();

var indexed = new HashSet<int>();
using (var directory = FSDirectory.Open(Path.Combine(config["APP_LOCAL_ROOT_FOLDER"]!, $"_{CompanyId}", "luceneIndex")))
using (var reader = DirectoryReader.Open(directory))
{
    var live = MultiFields.GetLiveDocs(reader);
    var idField = new HashSet<string> { "Id" };
    for (int i = 0; i < reader.MaxDoc; i++)
        if (live == null || live.Get(i))
            indexed.Add(int.Parse(reader.Document(i, idField).Get("Id")));
}

// After a database import some candidates may be gone, for example merged duplicates.
foreach (var p in dataset.Positions)
{
    p.Good.RemoveAll(id => !pool.Contains(id));
    p.SentOnly.RemoveAll(id => !pool.Contains(id));
}
var positions = dataset.Positions.Where(p => p.Good.Count > 0).ToList();
var allGood = positions.SelectMany(p => p.Good).ToList();

var run = new Run { DatasetId = dataset.Id, Weights = weights, PoolSize = pool.Count };
var aiQueries = new AiQueries();
// Some recruiter notes were written after the interview, so searching them would reveal the answer.
using var lucene = new LuceneSearchService(config, CompanyId, includeReviews: false);

if (readModel != null)
    return await new CvReader(readModel, config["API_KEY"]!, folder, CompanyId).Run(positions, lucene, maxCost);

var watch = System.Diagnostics.Stopwatch.StartNew();
long textMs = 0, aiMs = 0, bothMs = 0;
int done = 0;
int noText = 0, textResults = 0, goodIndexed = 0, goodInText = 0, goodInTextLimit = 0;

await Parallel.ForEachAsync(positions, new ParallelOptions { MaxDegreeOfParallelism = 4 }, async (p, _) =>
{
    var step = System.Diagnostics.Stopwatch.StartNew();
    var text = (await lucene.ComplexSearch(p.Terms)).Select(e => e.Id).ToList();
    Interlocked.Add(ref textMs, step.ElapsedMilliseconds);

    step.Restart();
    var ai = await Rank(p, null, AiLimit);
    Interlocked.Add(ref aiMs, step.ElapsedMilliseconds);

    step.Restart();
    var both = await Rank(p, text.Take(IndexLimit).ToList(), AiLimit);

    Interlocked.Add(ref bothMs, step.ElapsedMilliseconds);

    var sent = p.Good.Concat(p.SentOnly).ToList();
    var separation = p.SentOnly.Count > 0 ? Metrics.Separation(await Rank(p, sent, sent.Count), p.Good.ToHashSet()) : null;

    lock (run)
    {
        if (text.Count == 0) noText++;
        textResults += text.Count;
        goodIndexed += p.Good.Count(indexed.Contains);
        goodInText += p.Good.Intersect(text).Count();
        goodInTextLimit += p.Good.Intersect(text.Take(IndexLimit)).Count();

        Add("text", p, text);
        Add("ai", p, ai);
        Add("text + ai", p, both);
        if (separation != null) run.Separation[p.PositionId] = separation.Value;

        done++;
        if (done % 5 == 0 || done == positions.Count)
            Console.WriteLine($"  {done}/{positions.Count} positions, {watch.Elapsed.TotalSeconds:F0}s, about {watch.Elapsed.TotalSeconds / done * (positions.Count - done):F0}s left");
    }
});

Console.WriteLine($"Average time of one search: text {textMs / positions.Count} ms, ai {aiMs / positions.Count} ms, text + ai (only the ai part) {bothMs / positions.Count} ms");

Console.WriteLine();
Console.WriteLine($"Positions: {positions.Count}, interviewed or accepted candidates: {allGood.Count}, analyzed candidates: {pool.Count}");
Console.WriteLine($"Weights: titles {weights.Titles}, skills {weights.Skills}, summary {weights.Summary}, companies {weights.Companies}");

var notIndexed = allGood.Count(id => !indexed.Contains(id));
if (notIndexed > 0)
    Console.WriteLine($"WARNING: {notIndexed} of {allGood.Count} good candidates are not in the local text index, so 'text' and 'text + ai' are too low. Rebuild it with LuceneConsoleApp.");

Console.WriteLine($"Text search: {noText} positions got no results, {textResults / positions.Count} results on average (at most 1000).");
Console.WriteLine($"  Good candidates: {allGood.Count} in all, {goodIndexed} in the index, {goodInText} in the results, {goodInTextLimit} in the first {IndexLimit} that the AI gets.");

Console.WriteLine();
Console.WriteLine("Share of the good candidates found in the first results:");
Console.WriteLine($"  {"search",-12}{string.Join("", tops.Select(t => $"{"top " + t,10}"))}");
foreach (var (search, byTop) in run.Found)
    Console.WriteLine($"  {search,-12}{string.Join("", tops.Select(t => $"{byTop[t].Values.Average(),10:P1}"))}");
Console.WriteLine($"  {"random",-12}{string.Join("", tops.Select(t => $"{(double)t / pool.Count,10:P1}"))}");

if (run.Separation.Count > 0)
{
    var range = Metrics.MeanRange(run.Separation.Values.ToList());
    Console.WriteLine();
    Console.WriteLine($"Among candidates sent to the customer, AI ranks an interviewed one above another: {run.Separation.Values.Average():P1} (range {range.Low:P1} to {range.High:P1}, coin toss 50%, {run.Separation.Count} positions)");
}

var exitCode = 0;
var baseline = File.Exists(baselinePath) ? JsonSerializer.Deserialize<Run>(File.ReadAllText(baselinePath)) : null;

if (baseline != null)
{
    Console.WriteLine();
    if (baseline.DatasetId != run.DatasetId)
    {
        Console.WriteLine("The baseline was made with another dataset, so it cannot be compared. Save a new one with --save-baseline.");
    }
    else
    {
        Console.WriteLine($"Change from the baseline of {baseline.Created:yyyy-MM-dd HH:mm}, top {MainTop}:");
        if (baseline.PoolSize != run.PoolSize)
            Console.WriteLine($"  Note: the baseline had {baseline.PoolSize} analyzed candidates, so part of the change can come from the data.");

        foreach (var (search, byTop) in run.Found)
        {
            var before = baseline.Found[search][MainTop];
            var changes = byTop[MainTop].Where(x => before.ContainsKey(x.Key)).Select(x => x.Value - before[x.Key]).ToList();
            var range = Metrics.MeanRange(changes);
            var verdict = range.High < 0 ? "WORSE" : range.Low > 0 ? "BETTER" : "no clear change";
            if (range.High < 0) exitCode = 2;
            Console.WriteLine($"  {search,-12}{100 * changes.Average(),7:+0.0;-0.0;0.0} points (range {100 * range.Low:+0.0;-0.0;0.0} to {100 * range.High:+0.0;-0.0;0.0}), {changes.Count(c => c > 0)} positions up, {changes.Count(c => c < 0)} down: {verdict}");
        }
    }
}

if (saveBaseline)
{
    File.WriteAllText(baselinePath, JsonSerializer.Serialize(run));
    Console.WriteLine();
    Console.WriteLine("Saved as the new baseline.");
}

return exitCode;

async Task<List<int>> Rank(TestPosition p, List<int>? candidateIds, int limit) =>
    (await aiQueries.SearchCvsByEmbedding(p.Vector, candidateIds, limit, weights)).Select(r => r.candidateId).ToList();

void Add(string search, TestPosition p, List<int> results)
{
    if (!run.Found.TryGetValue(search, out var byTop))
        run.Found[search] = byTop = tops.ToDictionary(t => t, _ => new Dictionary<int, double>());
    foreach (var top in tops)
        byTop[top][p.PositionId] = Metrics.FoundInTop(results, p.Good, top);
}

public class Run
{
    public DateTime Created { get; set; } = DateTime.Now;
    public string DatasetId { get; set; } = "";
    public AiSearchWeights Weights { get; set; } = new();
    public int PoolSize { get; set; }
    /// <summary>Search name, then top size, then position id.</summary>
    public Dictionary<string, Dictionary<int, Dictionary<int, double>>> Found { get; set; } = [];
    public Dictionary<int, double> Separation { get; set; } = [];
}
