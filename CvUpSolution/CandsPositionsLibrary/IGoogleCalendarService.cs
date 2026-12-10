using DataModelsLibrary.Models;

namespace CandsPositionsLibrary
{
    public interface IGoogleCalendarService
    {
        bool IsConfigured { get; }
        Task<GoogleCalendarStatusModel> GetStatus(int companyId, int userId);
        string GetAuthUrl(int companyId, int userId);
        Task<(bool isConnected, string message)> Connect(string? code, string? state);
        Task Disconnect(int companyId, int userId);
        Task<string?> SaveEvent(int companyId, int userId, string? eventId, ScheduleInterviewModel scheduleInterview,
            string icsUid, int sequence, List<EmailAddress> requiredGuests, List<EmailAddress> optionalGuests);
        Task DeleteEvent(int companyId, int userId, string eventId);
    }
}
