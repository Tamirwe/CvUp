-- Google Calendar: an interview is written straight into the user's own Google Calendar.
-- An email from a user to themselves, with themselves as the organizer, never reaches
-- their calendar, so the iCal invite alone cannot do it.
--
-- users.google_refresh_token is encrypted by the API (GOOGLE_TOKEN_ENCRYPTION_KEY),
-- it is never stored in clear.
-- schedule_interviews.google_event_user_id is the user whose calendar holds the event:
-- an update or a cancel by another user still has to reach that calendar.
--
-- After running it, re-scaffold DataModelsLibrary (see DataModelsLibrary/ReadMe.txt).

ALTER TABLE users
    ADD COLUMN IF NOT EXISTS google_email varchar(255),
    ADD COLUMN IF NOT EXISTS google_refresh_token text;

ALTER TABLE schedule_interviews
    ADD COLUMN IF NOT EXISTS google_event_id varchar(1024),
    ADD COLUMN IF NOT EXISTS google_event_user_id integer;
