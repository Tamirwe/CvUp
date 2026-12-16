using DataModelsLibrary.Models;

namespace DataModelsLibrary.Queries
{
    public interface IDbAdminQueries
    {
        Task<DbStatusModel> GetStatus();
        Task<string?> GetImportState();
        // Returns an error message, or null when the copy was deleted
        Task<string?> DeleteOldCopy(string name);
    }
}
