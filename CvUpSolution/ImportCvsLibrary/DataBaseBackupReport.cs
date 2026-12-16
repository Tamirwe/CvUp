using DataModelsLibrary.Models;
using DataModelsLibrary.Queries;
using EmailsLibrary;
using Microsoft.Extensions.Configuration;
using System.Net;

namespace ImportCvsLibrary
{
    public interface IDataBaseBackupReport
    {
        // False when no active admin has a mail account in the users table
        Task<bool> Send(DataBaseBackupResult result);
    }

    // An email after every backup, also when it succeeded: if the service or the computer is
    // down nobody can report a failure, so a morning without an email is the warning. The same
    // goes for a database that cannot be reached, because the mail account is read from it.
    // It is sent from the mail account of the first active admin to BACKUP_REPORT_EMAIL (.env),
    // or to the admin when that is not set.
    public class DataBaseBackupReport : IDataBaseBackupReport
    {
        private readonly IConfiguration _configuration;
        private readonly IAuthQueries _authQueries;
        private readonly IEmailService _emailService;

        public DataBaseBackupReport(IConfiguration configuration, IAuthQueries authQueries, IEmailService emailService)
        {
            _configuration = configuration;
            _authQueries = authQueries;
            _emailService = emailService;
        }

        public async Task<bool> Send(DataBaseBackupResult result)
        {
            var admin = (await _authQueries.GetAdminsWithMailAccount()).FirstOrDefault();

            if (admin == null)
            {
                return false;
            }

            var to = _configuration["BACKUP_REPORT_EMAIL"];

            if (string.IsNullOrWhiteSpace(to))
            {
                to = admin.email;
            }

            var date = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            var size = FormatSize(result.SizeBytes);

            var (subject, text) = result.Status switch
            {
                DataBaseBackupStatus.Ok => ($"CvUp backup OK, {date}, {size}",
                    "The backup is complete and was checked."),
                DataBaseBackupStatus.Suspicious => ($"CvUp backup CHECK, {date}, {size}",
                    "The backup is complete, but it is much smaller than the previous one. "
                    + "Check that no data was lost. Older backups were not deleted."),
                _ => ($"CvUp backup FAILED, {date}",
                    "There is no new backup. The job tries again every hour until 04:00."),
            };

            var lines = new List<string> { text, "" };

            if (result.Status == DataBaseBackupStatus.Failed)
            {
                lines.Add($"Reason: {result.Error}");
            }
            else
            {
                lines.Add($"File: {result.FileName}");
                lines.Add($"Size: {size}");

                if (result.PreviousSizeBytes != null)
                {
                    lines.Add($"Previous backup: {FormatSize(result.PreviousSizeBytes.Value)}");
                }
            }

            lines.Add($"Computer: {Environment.MachineName}");

            await _emailService.Send(new EmailModel
            {
                To = new List<EmailAddress> { new EmailAddress { Name = to, Address = to } },
                From = new EmailAddress { Name = "CvUp", Address = admin.email },
                Subject = subject,
                Body = string.Join("<br>", lines.Select(WebUtility.HtmlEncode)),
                MailSenderUserName = admin.mailUsername,
                MailSenderPassword = admin.mailPassword,
            });

            return true;
        }

        private static string FormatSize(long bytes) => $"{bytes / 1024.0 / 1024.0:0.#} MB";
    }
}
