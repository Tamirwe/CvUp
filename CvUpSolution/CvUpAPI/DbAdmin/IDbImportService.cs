using DataModelsLibrary.Models;

namespace CvUpAPI.DbAdmin
{
    public interface IDbImportService
    {
        List<DbBackupFileModel> GetBackupFiles();
        List<string> GetMigrationFiles();
        DbImportStatusModel GetStatus();
        // Returns an error message, or null when the import started
        Task<string?> Start(DbImportRequestModel request);
    }
}
