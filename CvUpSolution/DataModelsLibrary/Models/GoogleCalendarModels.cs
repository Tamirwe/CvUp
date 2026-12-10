namespace DataModelsLibrary.Models
{
    public class GoogleCalendarStatusModel
    {
        // The Google client is set in the API .env
        public bool isConfigured { get; set; }
        public bool isConnected { get; set; }
        public string? email { get; set; }
    }
}
