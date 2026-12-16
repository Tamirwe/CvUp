using DataModelsLibrary.Models;

namespace CvUpAPI.DbAdmin
{
    public interface IDbJobService
    {
        List<DbBackupFileModel> GetBackupFiles();
        List<string> GetMigrationFiles();
        DbJobStatusModel GetStatus();
        // Both return an error message, or null when the job started. Only one job runs at a time.
        Task<string?> StartImport(DbImportRequestModel request);
        string? StartMigrations();
    }
}
