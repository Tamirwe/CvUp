using DataModelsLibrary.Models;
using DataModelsLibrary.Queries;
using System.Reflection;

namespace CvUpAPI.DbAdmin
{
    public interface IDbStatusService
    {
        Task<DbStatusModel> GetStatus();
        List<DbBackupFileModel> GetBackupFiles();
    }

    // Only reads, so unlike the rest of this folder it also works on production
    public class DbStatusService : IDbStatusService
    {
        private const string MigrationResourcePrefix = "migrations/";

        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;
        private readonly IDbAdminQueries _queries;

        public DbStatusService(IConfiguration configuration, IWebHostEnvironment environment, IDbAdminQueries queries)
        {
            _configuration = configuration;
            _environment = environment;
            _queries = queries;
        }

        public async Task<DbStatusModel> GetStatus()
        {
            var status = await _queries.GetStatus();
            var applied = status.migrations.Select(x => x.filename).ToHashSet();

            status.isDev = _environment.IsDevelopment();
            status.migrations.AddRange(GetMigrationFiles()
                .Where(x => !applied.Contains(x))
                .Select(x => new DbMigrationModel { filename = x }));
            status.backups = GetBackupFiles();

            return status;
        }

        public List<DbBackupFileModel> GetBackupFiles()
        {
            var folders = new List<string>();

            if (_environment.IsDevelopment())
            {
                folders.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
            }

            var cvsRoot = _configuration["CVS_ROOT_FOLDER"];

            if (!string.IsNullOrWhiteSpace(cvsRoot))
            {
                folders.Add(Path.Combine(cvsRoot, "dataBaseBackupFiles"));
            }

            return folders.Where(Directory.Exists)
                .SelectMany(folder => new DirectoryInfo(folder).GetFiles("cvupdb_*.sql.gz"))
                .OrderByDescending(x => x.LastWriteTime)
                .Select(x => new DbBackupFileModel
                {
                    fileName = x.Name,
                    folder = x.DirectoryName!,
                    sizeBytes = x.Length,
                    modified = x.LastWriteTime,
                }).ToList();
        }

        private List<string> GetMigrationFiles()
        {
            var folder = Path.Combine(_environment.ContentRootPath, "..", "DataModelsLibrary", "Sql", "migrations");

            // Dev: the folder itself, so a new file is seen without a build
            if (_environment.IsDevelopment() && Directory.Exists(folder))
            {
                return Directory.GetFiles(folder, "*.sql").Select(x => Path.GetFileName(x)).Order().ToList();
            }

            // A published API has no source folder. The files are embedded in it (CvUpAPI.csproj),
            // so the list is what this version of the API needs.
            return Assembly.GetExecutingAssembly().GetManifestResourceNames()
                .Where(x => x.StartsWith(MigrationResourcePrefix))
                .Select(x => x[MigrationResourcePrefix.Length..]).Order().ToList();
        }
    }
}
