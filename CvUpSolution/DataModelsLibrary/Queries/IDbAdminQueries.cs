using DataModelsLibrary.Models;

namespace DataModelsLibrary.Queries
{
    public interface IDbAdminQueries
    {
        Task<DbStatusModel> GetStatus();
        Task<string?> GetImportState();
    }
}
