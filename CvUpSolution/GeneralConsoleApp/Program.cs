// See https://aka.ms/new-console-template for more information
using CandsPositionsLibrary;
using CvFilesLibrary;
using Database.models;
using DataModelsLibrary.Queries;
using DotNetEnv.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

Console.WriteLine("Hello, World!");
using IHost host = Host.CreateDefaultBuilder(args)
    .ConfigureAppConfiguration((context, config) =>
    {
        // Appends the .env file keys to the IConfiguration pipeline
        config.AddDotNetEnv(".env");
    })
    .ConfigureServices((_, services) =>
    {
        services.AddTransient<IPositionsQueries, PositionsQueries>();
        services.AddTransient<ICvsFilesService, CvsFilesService>();
        services.AddTransient<ICandsCvsQueries, CandsCvsQueries>();
        services.AddTransient<IFoldersQueries, FoldersQueries>();
        services.AddTransient<IMergeDuplicatesCandsService, MergeDuplicatesCandsService>();
        services.AddTransient<ICandsCvsService, CandsCvsService>();
    })
    .Build();

cvupdbContext.ConnectionString = host.Services.GetRequiredService<IConfiguration>()[cvupdbContext.ConnectionStringKey];


//var cvsFilesServise = host.Services.GetRequiredService<ICvsFilesService>();
//await cvsFilesServise.ImportNewCvsExternalDisk(154,@"E:\\CvsFolders");
//cvsFilesServise.RemoveUnRelatedCvsFiles();

//var mergeDuplicatesCandsService = host.Services.GetRequiredService<IMergeDuplicatesCandsService>();
//await mergeDuplicatesCandsService.MergeDuplicateCandsByEmail("");

var candsCvsService = host.Services.GetRequiredService<ICandsCvsService>();
var distinctWords = await candsCvsService.GetCandsCvsDistinctWords(154);

Console.WriteLine($"job titles (title_he): {distinctWords.jobTitlesHe.Count}");
foreach (var jobTitle in distinctWords.jobTitlesHe)
{
    Console.WriteLine(jobTitle);
}

Console.WriteLine($"profession words (hebrew): {distinctWords.professionWordsHe.Count}");
foreach (var professionWord in distinctWords.professionWordsHe)
{
    Console.WriteLine(professionWord);
}
