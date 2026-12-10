namespace DataModelsLibrary.Queries
{
    public interface IGoogleCalendarQueries
    {
        Task<(string? email, string? refreshToken)> GetGoogleCalendar(int companyId, int userId);
        Task SaveGoogleCalendar(int companyId, int userId, string? email, string? refreshToken);
    }
}
