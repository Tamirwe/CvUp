using DataModelsLibrary.Models;
using DataModelsLibrary.Queries;
using Google;
using Google.Apis.Auth;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Requests;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using Google.Apis.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CandsPositionsLibrary
{
    /// <summary>
    /// Writes interviews straight into the user's own Google Calendar.
    /// The user is the organizer of the iCal invite, and calendars never add an invite
    /// to the organizer's own calendar, so the email alone cannot do it.
    /// </summary>
    public class GoogleCalendarService : IGoogleCalendarService
    {
        private const string CalendarId = "primary";

        // calendar.events for the events, openid + email to show which account is connected
        private static readonly string[] Scopes = { CalendarService.Scope.CalendarEvents, "openid", "email" };

        private static readonly TimeSpan StateLifetime = TimeSpan.FromMinutes(15);

        private readonly IGoogleCalendarQueries _googleCalendarQueries;
        private readonly ILogger<GoogleCalendarService> _logger;
        private readonly string? _clientId;
        private readonly string? _clientSecret;
        private readonly string? _redirectUri;
        private readonly byte[]? _encryptionKey;

        public GoogleCalendarService(IConfiguration configuration, IGoogleCalendarQueries googleCalendarQueries,
            ILogger<GoogleCalendarService> logger)
        {
            _googleCalendarQueries = googleCalendarQueries;
            _logger = logger;
            _clientId = configuration["GOOGLE_CLIENT_ID"];
            _clientSecret = configuration["GOOGLE_CLIENT_SECRET"];
            _redirectUri = configuration["GOOGLE_REDIRECT_URI"];
            _encryptionKey = EncryptionKey(configuration["GOOGLE_TOKEN_ENCRYPTION_KEY"]);
        }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(_clientId) &&
            !string.IsNullOrWhiteSpace(_clientSecret) &&
            !string.IsNullOrWhiteSpace(_redirectUri) &&
            _encryptionKey != null;

        // A bad key turns the feature off instead of failing every interview request
        private byte[]? EncryptionKey(string? base64Key)
        {
            if (string.IsNullOrWhiteSpace(base64Key))
            {
                return null;
            }

            try
            {
                var key = Convert.FromBase64String(base64Key);

                if (key.Length == 32)
                {
                    return key;
                }
            }
            catch (FormatException)
            {
            }

            _logger.LogError("GOOGLE_TOKEN_ENCRYPTION_KEY must be 32 bytes in base64, Google Calendar is off");

            return null;
        }

        public async Task<GoogleCalendarStatusModel> GetStatus(int companyId, int userId)
        {
            if (!IsConfigured)
            {
                return new GoogleCalendarStatusModel();
            }

            var (email, refreshToken) = await _googleCalendarQueries.GetGoogleCalendar(companyId, userId);

            return new GoogleCalendarStatusModel
            {
                isConfigured = true,
                isConnected = !string.IsNullOrEmpty(refreshToken),
                email = email,
            };
        }

        public string GetAuthUrl(int companyId, int userId)
        {
            var request = new GoogleAuthorizationCodeRequestUrl(new Uri(GoogleAuthConsts.OidcAuthorizationUrl))
            {
                ClientId = _clientId,
                RedirectUri = _redirectUri,
                Scope = string.Join(" ", Scopes),
                // offline + consent: Google hands out a refresh token every time, not only on the first consent
                AccessType = "offline",
                Prompt = "consent",
                State = ProtectState(new OAuthState(companyId, userId, DateTimeOffset.UtcNow.Add(StateLifetime).ToUnixTimeSeconds())),
            };

            return request.Build().AbsoluteUri;
        }

        /// <summary>
        /// The OAuth callback. Google calls it in the browser without the app JWT,
        /// so the user comes out of the encrypted state.
        /// </summary>
        public async Task<(bool isConnected, string message)> Connect(string? code, string? state)
        {
            if (!IsConfigured)
            {
                return (false, "יומן Google לא מוגדר בשרת.");
            }

            var oauthState = UnprotectState(state);

            if (oauthState == null || DateTimeOffset.UtcNow.ToUnixTimeSeconds() > oauthState.expires)
            {
                return (false, "פג תוקף הבקשה. נסה להתחבר שוב.");
            }

            if (string.IsNullOrWhiteSpace(code))
            {
                return (false, "החיבור ליומן Google בוטל.");
            }

            TokenResponse token;

            try
            {
                token = await Flow().ExchangeCodeForTokenAsync(oauthState.userId.ToString(), code, _redirectUri, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Google Calendar code exchange failed, user {UserId}", oauthState.userId);
                return (false, "החיבור ליומן Google נכשל. נסה שוב.");
            }

            // Google lets the user untick the calendar permission on the consent screen
            var grantedScopes = (token.Scope ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (!grantedScopes.Contains(CalendarService.Scope.CalendarEvents))
            {
                return (false, "לא ניתנה הרשאה ליומן. התחבר שוב וסמן את ההרשאה ליומן Google.");
            }

            if (string.IsNullOrEmpty(token.RefreshToken))
            {
                return (false, "Google לא החזיר הרשאה קבועה. נסה להתחבר שוב.");
            }

            var email = await GoogleEmail(token.IdToken);

            await _googleCalendarQueries.SaveGoogleCalendar(oauthState.companyId, oauthState.userId, email, Encrypt(token.RefreshToken));

            return (true, string.IsNullOrEmpty(email) ? "יומן Google חובר." : $"יומן Google חובר ({email}).");
        }

        private async Task<string?> GoogleEmail(string? idToken)
        {
            if (string.IsNullOrEmpty(idToken))
            {
                return null;
            }

            try
            {
                var payload = await GoogleJsonWebSignature.ValidateAsync(idToken,
                    new GoogleJsonWebSignature.ValidationSettings { Audience = new[] { _clientId } });

                return payload.Email;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Google id token validation failed");
                return null;
            }
        }

        public async Task Disconnect(int companyId, int userId)
        {
            var (_, encryptedToken) = await _googleCalendarQueries.GetGoogleCalendar(companyId, userId);

            var refreshToken = Decrypt(encryptedToken);

            if (IsConfigured && refreshToken != null)
            {
                try
                {
                    await Flow().RevokeTokenAsync(userId.ToString(), refreshToken, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    // Already revoked on the Google side - the connection is cleared anyway
                    _logger.LogWarning(ex, "Google token revoke failed, user {UserId}", userId);
                }
            }

            await _googleCalendarQueries.SaveGoogleCalendar(companyId, userId, null, null);
        }

        /// <summary>
        /// Adds or updates the interview in the user's calendar. Returns the event id,
        /// or null when the user is not connected or Google failed - the interview itself
        /// is saved and emailed either way.
        /// </summary>
        public async Task<string?> SaveEvent(int companyId, int userId, string? eventId, ScheduleInterviewModel scheduleInterview,
            string icsUid, int sequence, List<EmailAddress> requiredGuests, List<EmailAddress> optionalGuests)
        {
            var (calendarService, googleEmail) = await CalendarFor(companyId, userId);

            if (calendarService == null)
            {
                return null;
            }

            using (calendarService)
            {
                var calendarEvent = CalendarEvent(scheduleInterview, requiredGuests, optionalGuests, googleEmail);

                try
                {
                    if (!string.IsNullOrEmpty(eventId))
                    {
                        try
                        {
                            var patch = calendarService.Events.Patch(calendarEvent, CalendarId, eventId);
                            patch.SendUpdates = EventsResource.PatchRequest.SendUpdatesEnum.None;

                            return (await patch.ExecuteAsync()).Id;
                        }
                        catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound || ex.HttpStatusCode == HttpStatusCode.Gone)
                        {
                            // Deleted in Google - added again below
                        }
                    }

                    // The same UID as the invite the guests got, so their accept / decline
                    // replies land on this event. The sequence is set only here: Google
                    // keeps its own afterwards and refuses a patch with a lower one.
                    calendarEvent.ICalUID = icsUid;
                    calendarEvent.Sequence = sequence;

                    try
                    {
                        return (await Insert(calendarService, calendarEvent)).Id;
                    }
                    catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.Conflict)
                    {
                        // The UID is still taken by an event that was deleted in Google
                        calendarEvent.ICalUID = null;
                        calendarEvent.Sequence = null;

                        return (await Insert(calendarService, calendarEvent)).Id;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Google Calendar save failed, user {UserId}, interview {InterviewId}", userId, scheduleInterview.id);
                    return null;
                }
            }
        }

        private static async Task<Event> Insert(CalendarService calendarService, Event calendarEvent)
        {
            var insert = calendarService.Events.Insert(calendarEvent, CalendarId);
            insert.SendUpdates = EventsResource.InsertRequest.SendUpdatesEnum.None;

            return await insert.ExecuteAsync();
        }

        public async Task DeleteEvent(int companyId, int userId, string eventId)
        {
            var (calendarService, _) = await CalendarFor(companyId, userId);

            if (calendarService == null)
            {
                return;
            }

            using (calendarService)
            {
                try
                {
                    var delete = calendarService.Events.Delete(CalendarId, eventId);
                    delete.SendUpdates = EventsResource.DeleteRequest.SendUpdatesEnum.None;

                    await delete.ExecuteAsync();
                }
                catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound || ex.HttpStatusCode == HttpStatusCode.Gone)
                {
                    // Already deleted in Google
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Google Calendar delete failed, user {UserId}, event {EventId}", userId, eventId);
                }
            }
        }

        // The guests are listed for the user to see, Google sends them nothing (SendUpdates none),
        // they already got the iCal invite by email
        private static Event CalendarEvent(ScheduleInterviewModel scheduleInterview,
            List<EmailAddress> requiredGuests, List<EmailAddress> optionalGuests, string? googleEmail)
        {
            bool IsCalendarOwner(EmailAddress guest) =>
                !string.IsNullOrEmpty(googleEmail) && guest.Address.Trim().Equals(googleEmail, StringComparison.OrdinalIgnoreCase);

            EventAttendee Attendee(EmailAddress guest, bool isOptional) => new EventAttendee
            {
                Email = guest.Address.Trim(),
                DisplayName = string.IsNullOrWhiteSpace(guest.Name) ? null : guest.Name,
                Optional = isOptional,
            };

            var attendees = requiredGuests.Where(x => !IsCalendarOwner(x)).Select(x => Attendee(x, false))
                .Concat(optionalGuests.Where(x => !IsCalendarOwner(x)).Select(x => Attendee(x, true)))
                .ToList();

            return new Event
            {
                Summary = scheduleInterview.subject,
                Location = string.IsNullOrWhiteSpace(scheduleInterview.location) ? null : scheduleInterview.location,
                Description = string.IsNullOrWhiteSpace(scheduleInterview.notes) ? null : scheduleInterview.notes,
                Start = new EventDateTime { DateTimeDateTimeOffset = scheduleInterview.start },
                End = new EventDateTime { DateTimeDateTimeOffset = scheduleInterview.start.AddMinutes(scheduleInterview.durationMinutes) },
                Attendees = attendees,
                GuestsCanModify = false,
                Status = "confirmed",
            };
        }

        /// <summary>
        /// A calendar client on a fresh access token, or null when the user is not connected.
        /// A refresh token Google no longer accepts (revoked by the user, or expired) clears
        /// the connection, so the user sees they have to connect again.
        /// </summary>
        private async Task<(CalendarService? calendarService, string? googleEmail)> CalendarFor(int companyId, int userId)
        {
            if (!IsConfigured)
            {
                return (null, null);
            }

            var (googleEmail, encryptedToken) = await _googleCalendarQueries.GetGoogleCalendar(companyId, userId);

            if (string.IsNullOrEmpty(encryptedToken))
            {
                return (null, null);
            }

            var refreshToken = Decrypt(encryptedToken);

            if (refreshToken == null)
            {
                _logger.LogError("Google refresh token of user {UserId} cannot be decrypted, was the encryption key changed?", userId);
                return (null, null);
            }

            TokenResponse token;

            try
            {
                token = await Flow().RefreshTokenAsync(userId.ToString(), refreshToken, CancellationToken.None);
            }
            catch (TokenResponseException ex) when (ex.Error?.Error == "invalid_grant")
            {
                _logger.LogWarning("Google refresh token of user {UserId} was refused, the connection is cleared", userId);
                await _googleCalendarQueries.SaveGoogleCalendar(companyId, userId, null, null);
                return (null, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Google token refresh failed, user {UserId}", userId);
                return (null, null);
            }

            var calendarService = new CalendarService(new BaseClientService.Initializer
            {
                HttpClientInitializer = GoogleCredential.FromAccessToken(token.AccessToken),
                ApplicationName = "CvUp",
            });

            return (calendarService, googleEmail);
        }

        // No data store: the refresh token lives in the users table, encrypted
        private GoogleAuthorizationCodeFlow Flow()
        {
            return new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
            {
                ClientSecrets = new ClientSecrets { ClientId = _clientId, ClientSecret = _clientSecret },
                Scopes = Scopes,
            });
        }

        private record OAuthState(int companyId, int userId, long expires);

        // Encrypted (AES-GCM is authenticated), so the user id in it cannot be forged
        private string ProtectState(OAuthState state)
        {
            var encrypted = Encrypt(JsonSerializer.Serialize(state));

            return encrypted.Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }

        private OAuthState? UnprotectState(string? state)
        {
            if (string.IsNullOrWhiteSpace(state))
            {
                return null;
            }

            var base64 = state.Replace('-', '+').Replace('_', '/');
            base64 = base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '=');

            var json = Decrypt(base64);

            if (json == null)
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<OAuthState>(json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        // nonce | tag | cipher, in base64
        private string Encrypt(string plainText)
        {
            var plainBytes = Encoding.UTF8.GetBytes(plainText);
            var nonce = RandomNumberGenerator.GetBytes(AesGcm.NonceByteSizes.MaxSize);
            var tag = new byte[AesGcm.TagByteSizes.MaxSize];
            var cipher = new byte[plainBytes.Length];

            using (var aes = new AesGcm(_encryptionKey!, tag.Length))
            {
                aes.Encrypt(nonce, plainBytes, cipher, tag);
            }

            return Convert.ToBase64String(nonce.Concat(tag).Concat(cipher).ToArray());
        }

        private string? Decrypt(string? encrypted)
        {
            if (string.IsNullOrEmpty(encrypted) || _encryptionKey == null)
            {
                return null;
            }

            try
            {
                var bytes = Convert.FromBase64String(encrypted);
                var nonceSize = AesGcm.NonceByteSizes.MaxSize;
                var tagSize = AesGcm.TagByteSizes.MaxSize;

                if (bytes.Length < nonceSize + tagSize)
                {
                    return null;
                }

                var nonce = bytes.AsSpan(0, nonceSize);
                var tag = bytes.AsSpan(nonceSize, tagSize);
                var cipher = bytes.AsSpan(nonceSize + tagSize);
                var plainBytes = new byte[cipher.Length];

                using (var aes = new AesGcm(_encryptionKey, tagSize))
                {
                    aes.Decrypt(nonce, cipher, tag, plainBytes);
                }

                return Encoding.UTF8.GetString(plainBytes);
            }
            catch (Exception ex) when (ex is FormatException || ex is CryptographicException)
            {
                return null;
            }
        }
    }
}
