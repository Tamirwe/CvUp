namespace DataModelsLibrary.Models
{
    public class DbStatusModel
    {
        public string database { get; set; } = "";
        public bool isDev { get; set; }
        // False until migrate.ps1 -Init ran: then it is not known which migrations ran
        public bool hasMigrationLog { get; set; }
        public DbSummaryModel? summary { get; set; }
        public List<DbSizeModel> tables { get; set; } = new();
        public List<DbSizeModel> otherDatabases { get; set; } = new();
        public List<DbQueueStateModel> queue { get; set; } = new();
        public List<DbMigrationModel> migrations { get; set; } = new();
        public List<DbBackupFileModel> backups { get; set; } = new();
    }

    public class DbSummaryModel
    {
        public long sizeBytes { get; set; }
        public long candidates { get; set; }
        public long cvs { get; set; }
        public DateTime? newestCv { get; set; }
    }

    public class DbSizeModel
    {
        public string name { get; set; } = "";
        public long rowsEstimate { get; set; }
        public long sizeBytes { get; set; }
    }

    public class DbQueueStateModel
    {
        public string queueName { get; set; } = "";
        public string status { get; set; } = "";
        public long jobs { get; set; }
    }

    public class DbMigrationModel
    {
        public string filename { get; set; } = "";
        // null: the file did not run on this database yet
        public DateTime? appliedAt { get; set; }
    }

    public class DbBackupFileModel
    {
        public string fileName { get; set; } = "";
        public string folder { get; set; } = "";
        public long sizeBytes { get; set; }
        public DateTime modified { get; set; }
    }

    public class DbImportRequestModel
    {
        public string fileName { get; set; } = "";
        public string folder { get; set; } = "";
    }

    public class DbJobStatusModel
    {
        // import | migrations
        public string kind { get; set; } = "";
        // idle | running | done | failed
        public string state { get; set; } = "idle";
        public string fileName { get; set; } = "";
        public DateTime? startedAt { get; set; }
        public DateTime? finishedAt { get; set; }
        public List<string> lines { get; set; } = new();
    }
}
