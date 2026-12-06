using CvFilesLibrary;
using DataModelsLibrary.Models;
using DataModelsLibrary.Queries;
using EmailsLibrary;
using System.Text;

namespace CandsPositionsLibrary
{
    public class ScheduleInterviewService : IScheduleInterviewService
    {
        private IScheduleInterviewQueries _scheduleInterviewQueries;
        private IEmailService _emailService;
        private ICvsFilesService _cvsFilesService;

        public ScheduleInterviewService(IScheduleInterviewQueries scheduleInterviewQueries, IEmailService emailService,
            ICvsFilesService cvsFilesService)
        {
            _scheduleInterviewQueries = scheduleInterviewQueries;
            _emailService = emailService;
            _cvsFilesService = cvsFilesService;
        }

        public async Task<ScheduleInterviewModel?> GetScheduleInterview(int companyId, int? positionId, int? candidateId)
        {
            return await _scheduleInterviewQueries.GetScheduleInterview(companyId, positionId, candidateId);
        }

        public async Task<int> AddScheduleInterview(ScheduleInterviewModel scheduleInterview, UserModel? user)
        {
            // Built before saving, so a cv that fails to load does not leave
            // an interview behind that nobody was invited to
            var cvAttachments = CvAttachments(scheduleInterview);

            var icsUid = $"{Guid.NewGuid()}@cvup";
            var scheduleInterviewId = await _scheduleInterviewQueries.AddScheduleInterview(scheduleInterview, icsUid);

            if (user != null)
            {
                await SendInvite(scheduleInterview, user, icsUid, 0, "REQUEST", cvAttachments);
            }

            return scheduleInterviewId;
        }

        /// <summary>
        /// Reschedule / edit. Reuses the original UID so clients update the existing
        /// event in place instead of creating a duplicate.
        /// </summary>
        public async Task UpdateScheduleInterview(ScheduleInterviewModel scheduleInterview, UserModel? user)
        {
            var cvAttachments = CvAttachments(scheduleInterview);

            var (icsUid, sequence, wasHideRecipients, previousCandidates) = await _scheduleInterviewQueries.GetIcsInfo(scheduleInterview.id);

            sequence++;

            await _scheduleInterviewQueries.UpdateScheduleInterview(scheduleInterview, sequence);

            if (user != null)
            {
                // "Hide recipients" was switched: the candidate moves to another meeting,
                // so the meeting the candidate was in is cancelled for the candidate
                if (wasHideRecipients != scheduleInterview.isHideRecipients)
                {
                    await CancelCandidateMeeting(scheduleInterview, user, icsUid, sequence,
                        wasHideRecipients, previousCandidates);
                }

                await SendInvite(scheduleInterview, user, icsUid, sequence, "REQUEST", cvAttachments);
            }
        }

        public async Task CancelScheduleInterview(ScheduleInterviewModel scheduleInterview, UserModel? user)
        {
            var (icsUid, sequence, isHideRecipients, _) = await _scheduleInterviewQueries.GetIcsInfo(scheduleInterview.id);

            sequence++;

            // The meetings that were sent are the ones cancelled
            scheduleInterview.isHideRecipients = isHideRecipients;

            await _scheduleInterviewQueries.CancelScheduleInterview(scheduleInterview.id);

            if (user != null)
            {
                await SendInvite(scheduleInterview, user, icsUid, sequence, "CANCEL");
            }
        }

        // Same as the contact email - the cv goes out as a pdf with the company logo
        private List<AttachmentModel> CvAttachments(ScheduleInterviewModel scheduleInterview)
        {
            return (scheduleInterview.attachCvs ?? new List<EmailCvAttachmentModel>())
                .Where(x => !string.IsNullOrWhiteSpace(x.cvKey))
                .Select(x => new AttachmentModel
                {
                    Attachment = _cvsFilesService.AddPdfLogo(scheduleInterview.companyId, x.cvKey),
                    name = x.name,
                })
                .ToList();
        }

        // With "hide recipients" the candidate has a meeting of its own, next to the contacts meeting
        private string CandidateIcsUid(string icsUid)
        {
            return $"cand-{icsUid}";
        }

        private EmailAddress Organizer(UserModel user)
        {
            return new EmailAddress
            {
                Name = $"{user.firstName} {user.lastName}".Trim(),
                Address = user.email,
            };
        }

        private bool IsSameAddress(EmailAddress guest, EmailAddress other)
        {
            return guest.Address.Trim().Equals(other.Address?.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The candidate meeting of before the switch is cancelled for the candidates of before.
        /// The user gets the cancellation too when a copy of the candidate meeting was sent to them.
        /// </summary>
        private async Task CancelCandidateMeeting(ScheduleInterviewModel scheduleInterview, UserModel user,
            string icsUid, int sequence, bool wasHideRecipients, List<EmailAddress> previousCandidates)
        {
            var organizer = Organizer(user);
            var candidates = DistinctGuests(previousCandidates);

            if (!candidates.Any())
            {
                return;
            }

            var to = candidates.ToList();
            var uid = icsUid;

            if (wasHideRecipients)
            {
                uid = CandidateIcsUid(icsUid);

                if (scheduleInterview.optionalParticipants.Any(x => !string.IsNullOrWhiteSpace(x.Address) && IsSameAddress(x, organizer)))
                {
                    to.Add(organizer);
                }
            }

            var icsContent = BuildIcs(scheduleInterview, organizer, candidates, new List<EmailAddress>(),
                uid, sequence, "CANCEL");

            await SendInviteEmail(DistinctGuests(to), $"בוטל: {scheduleInterview.subject}",
                InviteBody(scheduleInterview, user, true), icsContent, "CANCEL", organizer, user, null);
        }

        private async Task SendInvite(ScheduleInterviewModel scheduleInterview, UserModel user,
            string icsUid, int sequence, string method, List<AttachmentModel>? cvAttachments = null)
        {
            var organizer = Organizer(user);

            var candidateGuests = DistinctGuests(scheduleInterview.candidates);
            var requiredGuests = DistinctGuests(scheduleInterview.candidates.Concat(scheduleInterview.contacts));

            var optional = scheduleInterview.optionalParticipants.ToList();

            if (scheduleInterview.isAddMeAsOptionalGuest)
            {
                optional.Add(organizer);
            }

            // A guest that is already invited as required is not invited again as optional
            var optionalGuests = DistinctGuests(optional)
                .Where(x => !requiredGuests.Any(y => IsSameAddress(x, y)))
                .ToList();

            if (!requiredGuests.Any() && !optionalGuests.Any())
            {
                return;
            }

            var isCancel = method.Equals("CANCEL", StringComparison.OrdinalIgnoreCase);

            var subject = isCancel ? $"בוטל: {scheduleInterview.subject}" : scheduleInterview.subject;
            var body = InviteBody(scheduleInterview, user, isCancel);

            if (isCancel || cvAttachments == null || !cvAttachments.Any())
            {
                cvAttachments = null;
            }

            if (scheduleInterview.isHideRecipients)
            {
                // The contacts meeting: the contacts and the optional participants, with the cv
                var contactGuests = requiredGuests
                    .Where(x => !candidateGuests.Any(y => IsSameAddress(x, y)))
                    .ToList();

                if (contactGuests.Any() || optionalGuests.Any())
                {
                    var contactsIcs = BuildIcs(scheduleInterview, organizer, contactGuests, optionalGuests,
                        icsUid, sequence, method);

                    await SendInviteEmail(contactGuests.Concat(optionalGuests).ToList(), subject, body,
                        contactsIcs, method, organizer, user, cvAttachments);
                }

                // The candidate meeting: only the candidate and the user (the organizer), without the cv.
                // The user gets a copy when the user is an optional participant.
                if (candidateGuests.Any())
                {
                    var candidateIcs = BuildIcs(scheduleInterview, organizer, candidateGuests, new List<EmailAddress>(),
                        CandidateIcsUid(icsUid), sequence, method);

                    var candidateTo = candidateGuests
                        .Concat(optionalGuests.Where(x => IsSameAddress(x, organizer)))
                        .ToList();

                    await SendInviteEmail(candidateTo, subject, body, candidateIcs, method, organizer, user, null);
                }

                return;
            }

            var icsContent = BuildIcs(scheduleInterview, organizer, requiredGuests, optionalGuests,
                icsUid, sequence, method);

            var allGuests = requiredGuests.Concat(optionalGuests).ToList();

            if (cvAttachments == null)
            {
                await SendInviteEmail(allGuests, subject, body, icsContent, method, organizer, user, null);
                return;
            }

            // The candidate must not get the cv, so the invite goes out twice.
            // Both carry the same ics (same UID, full guest list), so every
            // calendar still shows it as one meeting.
            var candidatesTo = allGuests
                .Where(x => candidateGuests.Any(y => IsSameAddress(x, y)))
                .ToList();

            var cvGuests = allGuests
                .Where(x => !candidateGuests.Any(y => IsSameAddress(x, y)))
                .ToList();

            if (candidatesTo.Any())
            {
                await SendInviteEmail(candidatesTo, subject, body, icsContent, method, organizer, user, null);
            }

            if (cvGuests.Any())
            {
                await SendInviteEmail(cvGuests, subject, body, icsContent, method, organizer, user, cvAttachments);
            }
        }

        private async Task SendInviteEmail(List<EmailAddress> to, string subject, string body, string icsContent,
            string method, EmailAddress organizer, UserModel user, List<AttachmentModel>? attachments)
        {
            var email = new EmailModel
            {
                To = to,
                Subject = subject,
                Body = body,
                From = organizer,
                Attachments = attachments,
                IcsContent = icsContent,
                IcsMethod = method,
                MailSenderUserName = user.mailUsername,
                MailSenderPassword = user.mailPassword,
            };

            await _emailService.Send(email);
        }

        private List<EmailAddress> DistinctGuests(IEnumerable<EmailAddress> guests)
        {
            return guests
                .Where(x => !string.IsNullOrWhiteSpace(x.Address))
                .GroupBy(x => x.Address.Trim().ToLower())
                .Select(x => x.First())
                .ToList();
        }

        private string InviteBody(ScheduleInterviewModel scheduleInterview, UserModel user, bool isCancel)
        {
            var body = new StringBuilder();

            if (isCancel)
            {
                body.Append("<p style=\"text-align: right; direction: rtl;\">הפגישה בוטלה.</p>");
            }

            body.Append($"<p style=\"text-align: right; direction: rtl;\">{scheduleInterview.subject}</p>");
            body.Append($"<p style=\"text-align: right; direction: rtl;\">{scheduleInterview.start.ToLocalTime():dd/MM/yyyy HH:mm} ({scheduleInterview.durationMinutes} minutes)</p>");

            if (!string.IsNullOrWhiteSpace(scheduleInterview.location))
            {
                body.Append($"<p style=\"text-align: right; direction: rtl;\">{scheduleInterview.location}</p>");
            }

            if (!string.IsNullOrWhiteSpace(scheduleInterview.notes))
            {
                body.Append($"<p style=\"text-align: right; direction: rtl;\">{scheduleInterview.notes}</p>");
            }

            body.Append(user.signature);

            return body.ToString();
        }

        private string BuildIcs(ScheduleInterviewModel scheduleInterview, EmailAddress organizer,
            List<EmailAddress> requiredGuests, List<EmailAddress> optionalGuests,
            string icsUid, int sequence, string method)
        {
            var isCancel = method.Equals("CANCEL", StringComparison.OrdinalIgnoreCase);

            var startUtc = scheduleInterview.start.UtcDateTime;
            var endUtc = startUtc.AddMinutes(scheduleInterview.durationMinutes);

            var ics = new StringBuilder();

            void Add(string line) => ics.Append(Fold(line));

            Add("BEGIN:VCALENDAR");
            Add("PRODID:-//CvUp//Interviews//EN");
            Add("VERSION:2.0");
            Add("CALSCALE:GREGORIAN");
            Add($"METHOD:{method}");
            Add("BEGIN:VEVENT");
            Add($"UID:{icsUid}");
            Add($"DTSTAMP:{IcsDate(DateTime.UtcNow)}");
            Add($"DTSTART:{IcsDate(startUtc)}");
            Add($"DTEND:{IcsDate(endUtc)}");
            Add($"SUMMARY:{IcsText(scheduleInterview.subject)}");

            if (!string.IsNullOrWhiteSpace(scheduleInterview.location))
            {
                Add($"LOCATION:{IcsText(scheduleInterview.location)}");
            }

            if (!string.IsNullOrWhiteSpace(scheduleInterview.notes))
            {
                Add($"DESCRIPTION:{IcsText(scheduleInterview.notes)}");
            }

            Add($"ORGANIZER;CN={IcsParam(organizer.Name)}:mailto:{organizer.Address}");

            // Organizer as CHAIR, already accepted — some clients expect this.
            Add($"ATTENDEE;CN={IcsParam(organizer.Name)};ROLE=CHAIR;PARTSTAT=ACCEPTED;RSVP=FALSE:mailto:{organizer.Address}");

            foreach (var guest in requiredGuests)
            {
                Add(IcsAttendee(guest, "REQ-PARTICIPANT", isCancel));
            }

            foreach (var guest in optionalGuests)
            {
                Add(IcsAttendee(guest, "OPT-PARTICIPANT", isCancel));
            }

            Add($"SEQUENCE:{sequence}");
            Add(isCancel ? "STATUS:CANCELLED" : "STATUS:CONFIRMED");
            Add("TRANSP:OPAQUE");
            Add("END:VEVENT");
            Add("END:VCALENDAR");

            return ics.ToString();
        }

        private string IcsAttendee(EmailAddress guest, string role, bool isCancel)
        {
            var name = string.IsNullOrWhiteSpace(guest.Name) ? guest.Address : guest.Name;

            // A cancellation asks for no response.
            var partstat = isCancel
                ? "PARTSTAT=NEEDS-ACTION;RSVP=FALSE"
                : "PARTSTAT=NEEDS-ACTION;RSVP=TRUE";

            return $"ATTENDEE;CN={IcsParam(name)};ROLE={role};{partstat}:mailto:{guest.Address}";
        }

        private string IcsDate(DateTime utcDate)
        {
            return utcDate.ToString("yyyyMMdd'T'HHmmss'Z'");
        }

        /// <summary>
        /// Escapes a property VALUE (the part after the colon).
        /// </summary>
        private string IcsText(string? txt)
        {
            return (txt ?? string.Empty)
                .Replace("\\", "\\\\")
                .Replace(";", "\\;")
                .Replace(",", "\\,")
                .Replace("\r\n", "\\n")
                .Replace("\n", "\\n");
        }

        /// <summary>
        /// Escapes a PARAMETER value (e.g. CN=). Parameters are not backslash-escaped;
        /// values containing ; : or , must be wrapped in double quotes instead.
        /// </summary>
        private string IcsParam(string? txt)
        {
            var value = (txt ?? string.Empty)
                .Replace("\"", "'")
                .Replace("\r", " ")
                .Replace("\n", " ");

            return value.IndexOfAny(new[] { ';', ':', ',' }) >= 0 ? $"\"{value}\"" : value;
        }

        /// <summary>
        /// RFC 5545 line folding. The 75 limit is in OCTETS, not characters, so Hebrew
        /// (2 bytes per char in UTF-8) must be measured by rune to avoid splitting a
        /// character across the fold and corrupting the output.
        /// </summary>
        private static string Fold(string line)
        {
            var sb = new StringBuilder();
            var octets = 0;

            foreach (var rune in line.EnumerateRunes())
            {
                var size = rune.Utf8SequenceLength;

                if (octets + size > 75)
                {
                    sb.Append("\r\n ");
                    octets = 1;
                }

                sb.Append(rune.ToString());
                octets += size;
            }

            sb.Append("\r\n");

            return sb.ToString();
        }
    }
}
