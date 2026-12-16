using DataModelsLibrary.Models;
using DataModelsLibrary.Queries;
using EmailsLibrary;
using ImportCvsLibrary;
using Microsoft.Extensions.Configuration;
using Moq;
using System.IO.Compression;
using System.Text;

namespace CvUp.Tests
{
    public class DataBaseBackupTests : IDisposable
    {
        private const string GoodDump = "CREATE TABLE a (id int);\n--\n-- PostgreSQL database dump complete\n--\n\n";
        private readonly string _file = Path.GetTempFileName();

        public void Dispose() => File.Delete(_file);

        private void WriteGzip(string text)
        {
            using var gzip = new GZipStream(File.Create(_file), CompressionLevel.Optimal);
            gzip.Write(Encoding.UTF8.GetBytes(text));
        }

        [Fact]
        public void CheckCompressedDump_AcceptsACompleteDump()
        {
            WriteGzip(GoodDump);
            DataBaseBackup.CheckCompressedDump(_file, Encoding.UTF8.GetByteCount(GoodDump));
        }

        [Fact]
        public void CheckCompressedDump_RefusesADumpWithoutItsClosingLine()
        {
            const string cut = "CREATE TABLE a (id int);\nCOPY a FROM stdin;\n1\n";
            WriteGzip(cut);
            Assert.Throws<InvalidDataException>(() => DataBaseBackup.CheckCompressedDump(_file, cut.Length));
        }

        [Fact]
        public void CheckCompressedDump_RefusesACutFile()
        {
            WriteGzip(GoodDump);
            var bytes = File.ReadAllBytes(_file);
            File.WriteAllBytes(_file, bytes[..(bytes.Length / 2)]);
            Assert.ThrowsAny<Exception>(() => DataBaseBackup.CheckCompressedDump(_file, GoodDump.Length));
        }

        private static (Mock<IEmailService> email, DataBaseBackupReport report, List<EmailModel> sent) CreateReport(string? reportTo, params string[] admins)
        {
            var sent = new List<EmailModel>();
            var email = new Mock<IEmailService>();
            email.Setup(x => x.Send(It.IsAny<EmailModel>())).Callback<EmailModel>(sent.Add).Returns(Task.CompletedTask);
            var configuration = new Mock<IConfiguration>();
            configuration.Setup(x => x["BACKUP_REPORT_EMAIL"]).Returns(reportTo);
            var queries = new Mock<IAuthQueries>();
            queries.Setup(x => x.GetAdminsWithMailAccount()).ReturnsAsync(admins.Select(x =>
                new UserModel { email = x, mailUsername = $"user-{x}", mailPassword = $"password-{x}" }).ToList());
            return (email, new DataBaseBackupReport(configuration.Object, queries.Object, email.Object), sent);
        }

        [Theory]
        [InlineData(DataBaseBackupStatus.Ok, "CvUp backup OK")]
        [InlineData(DataBaseBackupStatus.Suspicious, "CvUp backup CHECK")]
        [InlineData(DataBaseBackupStatus.Failed, "CvUp backup FAILED")]
        public async Task Report_SaysTheResultInTheSubject(DataBaseBackupStatus status, string subject)
        {
            var (_, report, sent) = CreateReport("me@example.com", "admin@example.com", "other@example.com");

            Assert.True(await report.Send(new DataBaseBackupResult { Status = status, Error = "disk <full>" }));

            var email = Assert.Single(sent);
            Assert.StartsWith(subject, email.Subject);
            Assert.Equal("me@example.com", Assert.Single(email.To!).Address);
            Assert.Equal("user-admin@example.com", email.MailSenderUserName);
            Assert.Equal("password-admin@example.com", email.MailSenderPassword);
            Assert.Equal(status == DataBaseBackupStatus.Failed, email.Body!.Contains("disk &lt;full&gt;"));
        }

        [Fact]
        public async Task Report_GoesToTheAdminWhenNoAddressIsSet()
        {
            var (_, report, sent) = CreateReport(null, "admin@example.com");

            Assert.True(await report.Send(new DataBaseBackupResult { Status = DataBaseBackupStatus.Ok }));
            Assert.Equal("admin@example.com", Assert.Single(Assert.Single(sent).To!).Address);
        }

        [Fact]
        public async Task Report_IsNotSentWithoutAnAdmin()
        {
            var (email, report, _) = CreateReport("me@example.com");

            Assert.False(await report.Send(new DataBaseBackupResult { Status = DataBaseBackupStatus.Ok }));
            email.Verify(x => x.Send(It.IsAny<EmailModel>()), Times.Never);
        }
    }
}
