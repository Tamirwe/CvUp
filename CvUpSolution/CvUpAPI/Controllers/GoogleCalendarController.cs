using CandsPositionsLibrary;
using DataModelsLibrary.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace CvUpAPI.Controllers
{
    [Authorize]
    [Route("[controller]")]
    [ApiController]
    public class GoogleCalendarController : ControllerBase
    {
        private IGoogleCalendarService _googleCalendarService;

        public GoogleCalendarController(IGoogleCalendarService googleCalendarService)
        {
            _googleCalendarService = googleCalendarService;
        }

        [HttpGet]
        [Route("GetStatus")]
        public async Task<IActionResult> GetStatus()
        {
            GoogleCalendarStatusModel status = await _googleCalendarService.GetStatus(Globals.CompanyId, Globals.UserId);
            return Ok(status);
        }

        [HttpGet]
        [Route("GetAuthUrl")]
        public IActionResult GetAuthUrl()
        {
            if (!_googleCalendarService.IsConfigured)
            {
                return BadRequest("Google Calendar is not configured");
            }

            return Ok(_googleCalendarService.GetAuthUrl(Globals.CompanyId, Globals.UserId));
        }

        [HttpPost]
        [Route("Disconnect")]
        public async Task<IActionResult> Disconnect()
        {
            await _googleCalendarService.Disconnect(Globals.CompanyId, Globals.UserId);
            return Ok();
        }

        /// <summary>
        /// Google redirects the connect popup here (GOOGLE_REDIRECT_URI). No JWT comes with it,
        /// the user is taken out of the encrypted state. The page closes itself, the app
        /// sees the new status by polling GetStatus.
        /// The path is the one registered in the Google Cloud console, outside this controller's
        /// route: <ui host>/api/auth/google/callback (the /api prefix is the dev path base,
        /// or the API application under the UI site in IIS).
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        [Route("/auth/google/callback")]
        public async Task<IActionResult> OAuthCallback(string? code, string? state, string? error)
        {
            var (isConnected, message) = string.IsNullOrEmpty(error)
                ? await _googleCalendarService.Connect(code, state)
                : (false, "החיבור ליומן Google בוטל.");

            var color = isConnected ? "#2e7d32" : "#c62828";
            var closeScript = isConnected ? "<script>setTimeout(function () { window.close(); }, 1500);</script>" : string.Empty;

            var html = $@"<!DOCTYPE html>
<html lang=""he"" dir=""rtl"">
<head><meta charset=""utf-8""><title>CvUp - יומן Google</title></head>
<body style=""font-family: Arial, sans-serif; text-align: center; padding-top: 60px;"">
<h3 style=""color: {color};"">{WebUtility.HtmlEncode(message)}</h3>
<p>אפשר לסגור את החלון ולחזור ל-CvUp.</p>
{closeScript}
</body>
</html>";

            return Content(html, "text/html; charset=utf-8");
        }
    }
}
