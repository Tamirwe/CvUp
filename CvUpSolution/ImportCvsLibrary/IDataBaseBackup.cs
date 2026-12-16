namespace ImportCvsLibrary
{
    public interface IDataBaseBackup
    {
        // Never throws: a failure is returned in the result, with its reason
        DataBaseBackupResult BackupDataBase();
    }

    public enum DataBaseBackupStatus
    {
        // There is already a good backup from today, nothing was done
        AlreadyDone,
        Ok,
        // The backup is complete, but it is much smaller than the previous one
        Suspicious,
        Failed,
    }

    public class DataBaseBackupResult
    {
        public DataBaseBackupStatus Status { get; set; }
        public string FileName { get; set; } = "";
        public long SizeBytes { get; set; }
        public long? PreviousSizeBytes { get; set; }
        public string Error { get; set; } = "";
    }
}
