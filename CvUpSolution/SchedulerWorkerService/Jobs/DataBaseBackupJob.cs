using GeneralLibrary;
using ImportCvsLibrary;
using Quartz;

namespace SchedulerWorkerService.Jobs
{

    [DisallowConcurrentExecution] // Prevents overlapping runs
    public class DataBaseBackupJob(IDataBaseBackup dataBaseBackup, IDataBaseBackupReport backupReport,
        ILogger<DataBaseBackupJob> logger) : IJob
    {
        public async Task Execute(IJobExecutionContext context)
        {
            EventViewerWriter.InfoMessage($"DataBaseBackupJob executing at: {DateTimeOffset.Now}");
            logger.LogInformation("DataBaseBackupJob executing at: {time}", DateTimeOffset.Now);

            var result = dataBaseBackup.BackupDataBase();

            // The job runs every hour in the night. Once there is a backup, the other runs have nothing to do.
            if (result.Status == DataBaseBackupStatus.AlreadyDone)
            {
                logger.LogInformation("DataBaseBackupJob: today's backup already exists, {file}", result.FileName);
                return;
            }

            try
            {
                if (!await backupReport.Send(result))
                {
                    logger.LogWarning("No active admin has a mail account in the users table, the backup report was not sent.");
                }
            }
            catch (Exception ex)
            {
                // The backup itself is not affected
                logger.LogError(ex, "The backup report email was not sent.");
                EventViewerWriter.ErrorMessage("The backup report email was not sent. " + ex);
            }

            if (result.Status == DataBaseBackupStatus.Failed)
            {
                logger.LogError("DataBaseBackupJob failed. {error}", result.Error);
                EventViewerWriter.ErrorMessage("DataBaseBackupJob failed. " + result.Error);
                throw new JobExecutionException("DataBaseBackupJob failed. " + result.Error);
            }

            logger.LogInformation("DataBaseBackupJob {status}: {file}", result.Status, result.FileName);
            EventViewerWriter.InfoMessage($"DataBaseBackupJob {result.Status}: {result.FileName}, {result.SizeBytes} bytes");
        }
    }
}
