using DataModelsLibrary.Models;

namespace DataModelsLibrary.Queries
{
    public interface IScheduleInterviewQueries
    {
        Task<ScheduleInterviewModel?> GetScheduleInterview(int companyId, int? positionId, int? candidateId);
        Task<int> AddScheduleInterview(ScheduleInterviewModel scheduleInterview, string icsUid);
        Task<(string icsUid, int sequence, bool isHideRecipients, List<EmailAddress> candidates)> GetIcsInfo(int scheduleInterviewId);
        Task UpdateScheduleInterview(ScheduleInterviewModel scheduleInterview, int sequence);
        Task CancelScheduleInterview(int scheduleInterviewId);
        Task<(string? eventId, int? userId)> GetGoogleEvent(int companyId, int scheduleInterviewId);
        Task SetGoogleEvent(int companyId, int scheduleInterviewId, string? eventId, int? userId);
    }
}
