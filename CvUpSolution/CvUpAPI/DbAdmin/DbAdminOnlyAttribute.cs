using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Net;

namespace CvUpAPI.DbAdmin
{
    // Lets in one user, DB_ADMIN_USER_ID in .env. Nobody gets in when it is not set.
    // The id is read from the token of this request and not from Globals.UserId, which is
    // shared by all the requests and may already hold another user.
    public class DbAdminOnlyAttribute : Attribute, IAuthorizationFilter
    {
        // Only from the computer that the API runs on
        public bool LocalOnly { get; set; }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var http = context.HttpContext;
            var allowedUserId = http.RequestServices.GetRequiredService<IConfiguration>()["DB_ADMIN_USER_ID"];
            var userId = http.User.FindFirst("UserId")?.Value;
            var ip = http.Connection.RemoteIpAddress;

            if (string.IsNullOrWhiteSpace(allowedUserId) || userId != allowedUserId.Trim()
                || (LocalOnly && (ip == null || !IPAddress.IsLoopback(ip))))
            {
                context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
            }
        }
    }
}
