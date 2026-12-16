using Database.models;
using Microsoft.Extensions.Configuration;
using Npgsql;
using System.Diagnostics;
using System.IO.Compression;
using System.Text;

namespace ImportCvsLibrary
{
    // Dumps the database to <CVS_ROOT_FOLDER>\dataBaseBackupFiles, which is synced to Google Drive.
    // A file gets its final name (*.sql.gz) only after it was checked, so every *.sql.gz there is a
    // complete backup. After a failure nothing is left behind, and the next run of the job tries again.
    public class DataBaseBackup : IDataBaseBackup
    {
        private const string PgDumpPath = @"C:\Program Files\PostgreSQL\18\bin\pg_dump.exe";
        private const string DumpClosingLine = "-- PostgreSQL database dump complete";
        private const int FilesToKeep = 20;
        private const double SuspiciousSizeRatio = 0.8;
        private static readonly TimeSpan PgDumpTimeout = TimeSpan.FromMinutes(50);

        private readonly string? _filesRootFolder;
        private readonly string? _localRootFolder;

        public DataBaseBackup(IConfiguration configuration)
        {
            _filesRootFolder = configuration["CVS_ROOT_FOLDER"];
            _localRootFolder = configuration["APP_LOCAL_ROOT_FOLDER"];
        }

        public DataBaseBackupResult BackupDataBase()
        {
            string? dumpFile = null;
            string? uncheckedFile = null;

            try
            {
                if (string.IsNullOrWhiteSpace(_filesRootFolder) || string.IsNullOrWhiteSpace(_localRootFolder))
                {
                    throw new InvalidOperationException("CVS_ROOT_FOLDER or APP_LOCAL_ROOT_FOLDER is not set");
                }

                var db = new NpgsqlConnectionStringBuilder(cvupdbContext.ResolveConnectionString());
                var now = DateTime.Now;
                var backupDir = Directory.CreateDirectory(Path.Combine(_filesRootFolder, "dataBaseBackupFiles"));
                var tempDir = Directory.CreateDirectory(Path.Combine(_localRootFolder, "temp"));
                var backups = GetBackups(backupDir, db.Database!);
                var today = backups.FirstOrDefault(x => x.Name.StartsWith($"{db.Database}_{now:yyyy-MM-dd}-"));

                if (today != null)
                {
                    return new DataBaseBackupResult
                    {
                        Status = DataBaseBackupStatus.AlreadyDone,
                        FileName = today.Name,
                        SizeBytes = today.Length,
                    };
                }

                var name = $"{db.Database}_{now:yyyy-MM-dd-HH-mm}.sql";
                dumpFile = Path.Combine(tempDir.FullName, name);
                uncheckedFile = Path.Combine(backupDir.FullName, $"{name}.gz.unchecked");

                RunPgDump(db, dumpFile);
                Compress(dumpFile, uncheckedFile);
                CheckCompressedDump(uncheckedFile, new FileInfo(dumpFile).Length);

                var finalFile = Path.Combine(backupDir.FullName, $"{name}.gz");
                File.Move(uncheckedFile, finalFile);

                var size = new FileInfo(finalFile).Length;
                var previousSize = backups.FirstOrDefault()?.Length;
                var isSuspicious = previousSize != null && size < previousSize * SuspiciousSizeRatio;

                // If data may have been lost, the older backups are exactly what will be needed
                if (!isSuspicious)
                {
                    DeleteOldBackups(backupDir, db.Database!);
                }

                return new DataBaseBackupResult
                {
                    Status = isSuspicious ? DataBaseBackupStatus.Suspicious : DataBaseBackupStatus.Ok,
                    FileName = $"{name}.gz",
                    SizeBytes = size,
                    PreviousSizeBytes = previousSize,
                };
            }
            catch (Exception ex)
            {
                return new DataBaseBackupResult { Status = DataBaseBackupStatus.Failed, Error = ex.Message };
            }
            finally
            {
                TryDelete(dumpFile);
                TryDelete(uncheckedFile);
            }
        }

        // Reads the whole file back, so a damaged or cut file is found now and not on the day it is needed
        public static void CheckCompressedDump(string file, long expectedLength)
        {
            using var gzip = new GZipStream(File.OpenRead(file), CompressionMode.Decompress);
            var buffer = new byte[1 << 20];
            var tail = Array.Empty<byte>();
            long length = 0;
            int read;

            while ((read = gzip.Read(buffer, 0, buffer.Length)) > 0)
            {
                length += read;
                tail = tail.Concat(buffer.Take(read)).TakeLast(500).ToArray();
            }

            if (length != expectedLength)
            {
                throw new InvalidDataException($"The compressed backup holds {length} bytes instead of {expectedLength}");
            }

            if (!Encoding.UTF8.GetString(tail).Contains(DumpClosingLine))
            {
                throw new InvalidDataException("The backup is cut off: its closing line is missing");
            }
        }

        private static void RunPgDump(NpgsqlConnectionStringBuilder db, string file)
        {
            var info = new ProcessStartInfo(PgDumpPath)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
            };

            // -w: fail instead of waiting for a password that nobody will type
            foreach (var arg in new[] { "-c", "-w", "-h", db.Host!, "-p", db.Port.ToString(), "-U", db.Username!,
                         "-d", db.Database!, "-f", file })
            {
                info.ArgumentList.Add(arg);
            }

            // Through the environment, so the password is not written to a file or a command line
            info.Environment["PGPASSWORD"] = db.Password;

            using var process = Process.Start(info)!;
            var error = process.StandardError.ReadToEndAsync();

            if (!process.WaitForExit(PgDumpTimeout))
            {
                process.Kill(true);
                process.WaitForExit();
                throw new TimeoutException($"pg_dump did not finish in {PgDumpTimeout.TotalMinutes} minutes");
            }

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException($"pg_dump failed (exit code {process.ExitCode}): {error.Result.Trim()}");
            }
        }

        private static void Compress(string source, string target)
        {
            using var input = File.OpenRead(source);
            using var output = new GZipStream(File.Create(target), CompressionLevel.Optimal);
            input.CopyTo(output);
        }

        // Newest first. The date is part of the name, which unlike the file times survives a copy or a sync.
        private static List<FileInfo> GetBackups(DirectoryInfo folder, string databaseName) =>
            folder.GetFiles($"{databaseName}_*.sql.gz").OrderByDescending(x => x.Name, StringComparer.Ordinal).ToList();

        private static void DeleteOldBackups(DirectoryInfo folder, string databaseName)
        {
            foreach (var file in GetBackups(folder, databaseName).Skip(FilesToKeep))
            {
                TryDelete(file.FullName);
            }
        }

        private static void TryDelete(string? file)
        {
            try
            {
                if (file != null)
                {
                    File.Delete(file);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Locked, for example by the Google Drive sync. It does not change the result of the backup.
            }
        }
    }
}
