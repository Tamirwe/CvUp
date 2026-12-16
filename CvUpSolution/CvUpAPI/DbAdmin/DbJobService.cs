using DataModelsLibrary.Models;
using DataModelsLibrary.Queries;
using Npgsql;
using System.Diagnostics;

namespace CvUpAPI.DbAdmin
{
    // Runs the scripts of DataModelsLibrary/Sql/tools in the background, the same ones that are run by hand.
    public class DbJobService : IDbJobService
    {
        private const int MaxLines = 300;

        private readonly IConfiguration _configuration;
        private readonly IDbAdminQueries _queries;
        private readonly DbSwapGate _gate;
        private readonly ILogger<DbJobService> _logger;
        private readonly string _sqlFolder;
        private readonly object _lock = new();
        private DbJobStatusModel _status = new();

        public DbJobService(IConfiguration configuration, IDbAdminQueries queries, DbSwapGate gate,
            IWebHostEnvironment environment, ILogger<DbJobService> logger)
        {
            _configuration = configuration;
            _queries = queries;
            _gate = gate;
            _logger = logger;
            _sqlFolder = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "..", "DataModelsLibrary", "Sql"));
        }

        public List<DbBackupFileModel> GetBackupFiles()
        {
            var folders = new List<string>
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")
            };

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

        public List<string> GetMigrationFiles()
        {
            var folder = Path.Combine(_sqlFolder, "migrations");

            return Directory.Exists(folder)
                ? Directory.GetFiles(folder, "*.sql").Select(x => Path.GetFileName(x)).Order().ToList()
                : new List<string>();
        }

        public DbJobStatusModel GetStatus()
        {
            lock (_lock)
            {
                return new DbJobStatusModel
                {
                    kind = _status.kind,
                    state = _status.state,
                    fileName = _status.fileName,
                    startedAt = _status.startedAt,
                    finishedAt = _status.finishedAt,
                    lines = _status.lines.ToList(),
                };
            }
        }

        public async Task<string?> StartImport(DbImportRequestModel request)
        {
            // Only a file from the list, so the request cannot name any other path
            var file = GetBackupFiles().FirstOrDefault(x => x.fileName == request.fileName && x.folder == request.folder);

            if (file == null)
            {
                return "The backup file was not found";
            }

            var importState = await _queries.GetImportState();
            var isContinue = importState == $"loaded:{file.fileName}" || importState == $"checked:{file.fileName}";

            return StartJob("import", file.fileName, () => Import(Path.Combine(file.folder, file.fileName), isContinue));
        }

        // The second script gives the agent logins access to what the migrations added
        public string? StartMigrations() => StartJob("migrations", "", async () =>
            await RunScript("migrate.ps1", "-Env", "dev", "-Apply")
            && await RunScript("setup-roles.ps1", "-Env", "dev"));

        private async Task<bool> Import(string path, bool isContinue)
        {
            var args = new List<string> { "-File", path, "-LoadOnly" };

            if (isContinue)
            {
                args.Add("-Continue");
            }

            if (!await RunScript("import-backup.ps1", args.ToArray()))
            {
                return false;
            }

            AddLine("Replacing the dev database");
            _gate.Close();

            try
            {
                var swap = RunScript("import-backup.ps1", "-SwapOnly");

                // The connections this API keeps open would block the rename. Once is not
                // enough: a request that was already running can still open new ones.
                while (!swap.IsCompleted)
                {
                    NpgsqlConnection.ClearAllPools();
                    await Task.WhenAny(swap, Task.Delay(200));
                }

                var isDone = await swap;
                NpgsqlConnection.ClearAllPools();
                return isDone;
            }
            finally
            {
                _gate.Open();
            }
        }

        private string? StartJob(string kind, string fileName, Func<Task<bool>> job)
        {
            lock (_lock)
            {
                if (_status.state == "running")
                {
                    return "Another database job is running";
                }

                _status = new DbJobStatusModel
                {
                    kind = kind,
                    state = "running",
                    fileName = fileName,
                    startedAt = DateTime.Now,
                };
            }

            _ = Task.Run(() => RunJob(kind, job));

            return null;
        }

        private async Task RunJob(string kind, Func<Task<bool>> job)
        {
            var isDone = false;

            try
            {
                isDone = await job();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Database job failed: {kind}", kind);
                AddLine(ex.Message);
            }

            lock (_lock)
            {
                _status.state = isDone ? "done" : "failed";
                _status.finishedAt = DateTime.Now;
            }
        }

        private async Task<bool> RunScript(string script, params string[] scriptArgs)
        {
            var info = new ProcessStartInfo("powershell.exe")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };

            foreach (var arg in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File",
                         Path.Combine(_sqlFolder, "tools", script) }.Concat(scriptArgs))
            {
                info.ArgumentList.Add(arg);
            }

            using var process = new Process { StartInfo = info };
            process.OutputDataReceived += (_, e) => AddLine(e.Data);
            process.ErrorDataReceived += (_, e) => AddLine(e.Data);
            process.Start();
            process.StandardInput.Close();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            await process.WaitForExitAsync();

            return process.ExitCode == 0;
        }

        private void AddLine(string? line)
        {
            // NOTICE: a migration found that its column or table is already there
            // "+ ": the script position that PowerShell adds under an error
            if (string.IsNullOrWhiteSpace(line) || line.Contains("NOTICE:") || line.TrimStart().StartsWith("+ "))
            {
                return;
            }

            lock (_lock)
            {
                if (_status.lines.Count < MaxLines)
                {
                    _status.lines.Add(line.TrimEnd());
                }
            }
        }
    }
}
