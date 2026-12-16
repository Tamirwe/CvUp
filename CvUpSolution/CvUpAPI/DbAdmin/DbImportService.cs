using DataModelsLibrary.Models;
using DataModelsLibrary.Queries;
using Npgsql;
using System.Diagnostics;

namespace CvUpAPI.DbAdmin
{
    // Runs DataModelsLibrary/Sql/tools/import-backup.ps1, the same script that is run by hand.
    public class DbImportService : IDbImportService
    {
        private const int MaxLines = 300;

        private readonly IConfiguration _configuration;
        private readonly IDbAdminQueries _queries;
        private readonly DbSwapGate _gate;
        private readonly ILogger<DbImportService> _logger;
        private readonly string _sqlFolder;
        private readonly object _lock = new();
        private DbImportStatusModel _status = new();

        public DbImportService(IConfiguration configuration, IDbAdminQueries queries, DbSwapGate gate,
            IWebHostEnvironment environment, ILogger<DbImportService> logger)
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

        public DbImportStatusModel GetStatus()
        {
            lock (_lock)
            {
                return new DbImportStatusModel
                {
                    state = _status.state,
                    fileName = _status.fileName,
                    startedAt = _status.startedAt,
                    finishedAt = _status.finishedAt,
                    lines = _status.lines.ToList(),
                };
            }
        }

        public async Task<string?> Start(DbImportRequestModel request)
        {
            // Only a file from the list, so the request cannot name any other path
            var file = GetBackupFiles().FirstOrDefault(x => x.fileName == request.fileName && x.folder == request.folder);

            if (file == null)
            {
                return "The backup file was not found";
            }

            var importState = await _queries.GetImportState();
            var isContinue = importState == $"loaded:{file.fileName}" || importState == $"checked:{file.fileName}";

            lock (_lock)
            {
                if (_status.state == "running")
                {
                    return "An import is already running";
                }

                _status = new DbImportStatusModel
                {
                    state = "running",
                    fileName = file.fileName,
                    startedAt = DateTime.Now,
                };
            }

            _ = Task.Run(() => Import(Path.Combine(file.folder, file.fileName), isContinue));

            return null;
        }

        private async Task Import(string path, bool isContinue)
        {
            var isDone = false;

            try
            {
                var args = new List<string> { "-File", path, "-LoadOnly" };

                if (isContinue)
                {
                    args.Add("-Continue");
                }

                if (await RunScript(args))
                {
                    AddLine("Replacing the dev database");
                    _gate.Close();

                    try
                    {
                        var swap = RunScript(new List<string> { "-SwapOnly" });

                        // The connections this API keeps open would block the rename. Once is not
                        // enough: a request that was already running can still open new ones.
                        while (!swap.IsCompleted)
                        {
                            NpgsqlConnection.ClearAllPools();
                            await Task.WhenAny(swap, Task.Delay(200));
                        }

                        isDone = await swap;
                        NpgsqlConnection.ClearAllPools();
                    }
                    finally
                    {
                        _gate.Open();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Database import failed");
                AddLine(ex.Message);
            }

            lock (_lock)
            {
                _status.state = isDone ? "done" : "failed";
                _status.finishedAt = DateTime.Now;
            }
        }

        private async Task<bool> RunScript(List<string> scriptArgs)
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
                         Path.Combine(_sqlFolder, "tools", "import-backup.ps1") }.Concat(scriptArgs))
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
