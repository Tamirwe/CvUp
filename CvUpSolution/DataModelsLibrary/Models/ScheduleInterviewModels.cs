namespace DataModelsLibrary.Models
{
    public class ScheduleInterviewModel
    {
        public int id { get; set; }
        public int companyId { get; set; }
        public int userId { get; set; }
        public int? positionId { get; set; }
        public int? candidateId { get; set; }
        public string subject { get; set; } = string.Empty;
        public DateTimeOffset start { get; set; }
        public int durationMinutes { get; set; } = 60;
        public string? location { get; set; }
        public string? notes { get; set; }
        public List<EmailAddress> candidates { get; set; } = new List<EmailAddress>();
        public List<EmailAddress> contacts { get; set; } = new List<EmailAddress>();
        public List<EmailAddress> optionalParticipants { get; set; } = new List<EmailAddress>();
        public bool isAddMeAsOptionalGuest { get; set; }

        // The candidate and the contacts get separate meetings,
        // the candidate meeting holds only the candidate and the user
        public bool isHideRecipients { get; set; }

        // Sent to the contacts and optional participants only, never to the candidate
        public List<EmailCvAttachmentModel>? attachCvs { get; set; }
    }
}
