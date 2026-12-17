using System.Text.Json;
using Database.models;
using DataModelsLibrary.Models;
using Microsoft.EntityFrameworkCore;
using OpenAiLibrary.Embedding;
using OpenAiLibrary.PositionPropsWriter;

namespace SearchQualityConsoleApp
{
    public class TestPosition
    {
        public int PositionId { get; set; }
        /// <summary>Candidates that the customer interviewed or accepted.</summary>
        public List<int> Good { get; set; } = [];
        /// <summary>Candidates that were sent to the customer and were not interviewed.</summary>
        public List<int> SentOnly { get; set; } = [];
        public SearchTermsModel Terms { get; set; } = new();
        public float[] Vector { get; set; } = [];
    }

    public class Dataset
    {
        public string Id { get; set; } = "";
        public List<TestPosition> Positions { get; set; } = [];

        public static Dataset? Load(string path) =>
            File.Exists(path) ? JsonSerializer.Deserialize<Dataset>(File.ReadAllText(path)) : null;

        public void Save(string path) => File.WriteAllText(path, JsonSerializer.Serialize(this));

        /// <summary>The searches that recruiters ran in the search form for a position (table search_terms).</summary>
        public static async Task<Dataset> BuildFromRealSearches(int companyId, IOpenAiEmbeddingService embedding)
        {
            using var db = new cvupdbContext();

            var searches = await db.search_terms.Where(t => t.position_id > 0).ToListAsync();
            var ids = searches.Select(s => s.position_id).Distinct().ToList();
            var positions = await WithOutcomes(db.position_candidates.Where(pc => pc.company_id == companyId && ids.Contains(pc.position_id)), minGood: 1);

            foreach (var position in positions)
            {
                var search = searches.Where(s => s.position_id == position.PositionId).MaxBy(s => s.updated_at)!;
                position.Terms = new SearchTermsModel
                {
                    MustHave = search.must_have,
                    ShouldHave = search.should_have,
                    MustHaveInResult = search.must_have_in_result,
                    ShouldHaveInResult = search.should_have_in_result,
                    AiSearchPhrase = search.ai_search_phrase
                };
            }

            await Parallel.ForEachAsync(positions, new ParallelOptions { MaxDegreeOfParallelism = 5 }, async (position, _) =>
                position.Vector = await embedding.EmbedText(position.Terms.AiSearchPhrase) ?? []);

            return Ready(positions);
        }

        /// <summary>
        /// More positions, for a check that needs many. The AI writes the searches from the position text, like the
        /// app does. They are saved, because it writes them a little differently each time.
        /// </summary>
        public static async Task<Dataset> BuildWide(int companyId, DateTime since, int minGood,
            IOpenAiGetPositionSearchTermsService termsWriter, IOpenAiEmbeddingService embedding)
        {
            using var db = new cvupdbContext();

            var positions = await WithOutcomes(db.position_candidates.Where(pc => pc.company_id == companyId && pc.position.date_created >= since), minGood);
            var ids = positions.Select(p => p.PositionId).ToList();
            var texts = await db.positions.Where(p => ids.Contains(p.id))
                .ToDictionaryAsync(p => p.id, p => new { p.name, p.descr, p.requirements });

            Console.WriteLine($"Writing searches for {positions.Count} positions (one time, uses OpenAI)...");

            await Parallel.ForEachAsync(positions, new ParallelOptions { MaxDegreeOfParallelism = 5 }, async (position, _) =>
            {
                var text = texts[position.PositionId];
                var terms = await termsWriter.GetAnalyzedPositionSearchTerms(text.name, text.descr ?? "", text.requirements ?? "");
                if (terms == null) return;

                position.Terms = new SearchTermsModel
                {
                    MustHave = terms.MustHaveInIndexSearch,
                    ShouldHave = terms.ShouldHaveInIndexSearch,
                    AiSearchPhrase = terms.AiSearchPrompt
                };
                position.Vector = await embedding.EmbedText(terms.AiSearchPrompt) ?? [];
            });

            return Ready(positions);
        }

        private static Dataset Ready(List<TestPosition> positions)
        {
            var ready = positions.Where(p => p.Vector.Length > 0).ToList();
            if (ready.Count < positions.Count)
                Console.WriteLine($"Skipped {positions.Count - ready.Count} positions that have no AI search phrase.");

            return new Dataset { Id = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), Positions = ready };
        }

        private static async Task<List<TestPosition>> WithOutcomes(IQueryable<position_candidate> source, int minGood)
        {
            using var db = new cvupdbContext();
            var embedded = (await db.analyzed_cvs.Where(a => a.is_embedded).Select(a => a.candidate_id).ToListAsync()).ToHashSet();

            var rows = (await (from pc in source
                              select new
                              {
                                  pc.position_id,
                                  pc.candidate_id,
                                  isGood = pc.customer_interview != null || pc.accepted != null,
                                  isSent = pc.email_to_contact != null
                              }).ToListAsync()).Where(r => embedded.Contains(r.candidate_id));

            return rows.GroupBy(r => r.position_id)
                .Select(g =>
                {
                    var good = g.Where(r => r.isGood).Select(r => r.candidate_id).Distinct().ToList();
                    return new TestPosition
                    {
                        PositionId = g.Key,
                        Good = good,
                        SentOnly = g.Where(r => r.isSent).Select(r => r.candidate_id).Distinct().Except(good).ToList()
                    };
                })
                .Where(p => p.Good.Count >= minGood)
                .OrderBy(p => p.PositionId)
                .ToList();
        }
    }
}
