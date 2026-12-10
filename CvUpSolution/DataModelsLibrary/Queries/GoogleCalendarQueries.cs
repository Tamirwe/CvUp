using Database.models;
using Microsoft.EntityFrameworkCore;

namespace DataModelsLibrary.Queries
{
    public class GoogleCalendarQueries : IGoogleCalendarQueries
    {
        /// <summary>
        /// The refresh token comes back as stored, encrypted.
        /// </summary>
        public async Task<(string? email, string? refreshToken)> GetGoogleCalendar(int companyId, int userId)
        {
            using var dbContext = new cvupdbContext();

            var row = await dbContext.users
                .AsNoTracking()
                .Where(x => x.id == userId && x.company_id == companyId)
                .Select(x => new { x.google_email, x.google_refresh_token })
                .FirstOrDefaultAsync();

            return (row?.google_email, row?.google_refresh_token);
        }

        /// <summary>
        /// Null clears the connection.
        /// </summary>
        public async Task SaveGoogleCalendar(int companyId, int userId, string? email, string? refreshToken)
        {
            using var dbContext = new cvupdbContext();

            var user = await dbContext.users.FirstOrDefaultAsync(x => x.id == userId && x.company_id == companyId);

            if (user == null)
            {
                return;
            }

            user.google_email = email;
            user.google_refresh_token = refreshToken;

            await dbContext.SaveChangesAsync();
        }
    }
}
