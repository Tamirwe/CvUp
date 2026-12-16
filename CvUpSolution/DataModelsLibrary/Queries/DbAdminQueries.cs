using Database.models;
using DataModelsLibrary.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Text.RegularExpressions;

namespace DataModelsLibrary.Queries
{
    // The whole database, not one company: used only by the database page.
    public class DbAdminQueries : IDbAdminQueries
    {
        public async Task<DbStatusModel> GetStatus()
        {
            using var db = new cvupdbContext();
            var status = new DbStatusModel { database = db.Database.GetDbConnection().Database };

            status.summary = (await db.Database.SqlQuery<DbSummaryModel>($"""
                SELECT pg_database_size(current_database()) AS "sizeBytes",
                       (SELECT count(*) FROM candidates) AS candidates,
                       (SELECT count(*) FROM cvs) AS cvs,
                       (SELECT max(date_created) FROM cvs) AS "newestCv"
                """).ToListAsync()).First();

            status.tables = await db.Database.SqlQuery<DbSizeModel>($"""
                SELECT relname::text AS name, greatest(reltuples, 0)::bigint AS "rowsEstimate",
                       pg_total_relation_size(oid) AS "sizeBytes"
                FROM pg_class
                WHERE relnamespace = 'public'::regnamespace AND relkind = 'r'
                ORDER BY pg_total_relation_size(oid) DESC
                """).ToListAsync();

            // Left from earlier imports
            status.otherDatabases = await db.Database.SqlQuery<DbSizeModel>($"""
                SELECT datname::text AS name, 0::bigint AS "rowsEstimate", pg_database_size(oid) AS "sizeBytes"
                FROM pg_database
                WHERE starts_with(datname, current_database() || '_')
                ORDER BY datname
                """).ToListAsync();

            status.queue = await db.Database.SqlQuery<DbQueueStateModel>($"""
                SELECT queue_name AS "queueName", status, count(*) AS jobs
                FROM job_queue GROUP BY queue_name, status ORDER BY queue_name, status
                """).ToListAsync();

            status.hasMigrationLog = (await db.Database.SqlQuery<bool>(
                $"SELECT to_regclass('public.schema_migrations') IS NOT NULL AS \"Value\"").ToListAsync()).First();

            if (status.hasMigrationLog)
            {
                status.migrations = await db.Database.SqlQuery<DbMigrationModel>($"""
                    SELECT filename, applied_at AS "appliedAt" FROM schema_migrations ORDER BY filename
                    """).ToListAsync();
            }

            return status;
        }

        // The comment that import-backup.ps1 keeps on the half-done import database
        public async Task<string?> GetImportState()
        {
            using var db = new cvupdbContext();

            return (await db.Database.SqlQuery<string>($"""
                SELECT coalesce(shobj_description(oid, 'pg_database'), '') AS "Value"
                FROM pg_database WHERE datname = current_database() || '_import'
                """).ToListAsync()).FirstOrDefault();
        }

        public async Task<string?> DeleteOldCopy(string name)
        {
            using var db = new cvupdbContext();
            var current = db.Database.GetDbConnection().Database;

            // Only the copies that import-backup.ps1 leaves. A database name cannot be a
            // parameter, so this check is also what makes it safe to put in the command.
            if (!Regex.IsMatch(name, $@"\A{Regex.Escape(current)}_before_[0-9]{{8}}_[0-9]{{4}}\z"))
            {
                return "Only old copies from imports can be deleted";
            }

            try
            {
#pragma warning disable EF1002 // the name was checked above
                await db.Database.ExecuteSqlRawAsync($"DROP DATABASE \"{name}\"");
#pragma warning restore EF1002
                return null;
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ObjectInUse)
            {
                return $"{name} is open in another program, such as pgAdmin. Close it and try again.";
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.InvalidCatalogName)
            {
                return $"{name} does not exist";
            }
        }
    }
}
