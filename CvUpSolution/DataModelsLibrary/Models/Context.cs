using DataModelsLibrary.Models;
using Microsoft.EntityFrameworkCore;

namespace Database.models
{
    public partial class cvupdbContext : DbContext
    {
        public const string ConnectionStringKey = "DB_CONNECTION_STRING";

        // Every query news up its own context, so the connection string cannot come
        // through DI. Each host sets it once at startup from its .env file; the
        // environment variable fallback covers tools like Scaffold-DbContext.
        public static string? ConnectionString { get; set; }

        // Every query calls new cvupdbContext(). Scaffold-DbContext with -NoOnConfiguring
        // does not generate this constructor, so it lives here and survives a re-scaffold.
        public cvupdbContext()
        {
        }

        public static string ResolveConnectionString() =>
            !string.IsNullOrWhiteSpace(ConnectionString)
                ? ConnectionString
                : Environment.GetEnvironmentVariable(ConnectionStringKey)
                  ?? throw new InvalidOperationException(
                      $"Database connection string is not set. Add {ConnectionStringKey} to the host's .env file.");

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseNpgsql(ResolveConnectionString());
            }
        }

        public virtual DbSet<IdNameModel> idNameModelDB { get; set; } = null!;
        public virtual DbSet<CandCvTxtModel> candCvTxtModel { get; set; } = null!;
        public virtual DbSet<AiCandidateSearchModel> candidateSearchResults { get; set; } = null!;
        public virtual DbSet<CvsToIndexModel> cvsToIndex { get; set; } = null!;
        public virtual DbSet<CandLastCvModel> candLastCv { get; set; } = null!;

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AiCandidateSearchModel>().HasNoKey();

        }
    }
}
