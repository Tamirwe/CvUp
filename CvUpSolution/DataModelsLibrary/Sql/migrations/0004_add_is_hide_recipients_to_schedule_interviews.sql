-- Hide recipients from each other: the candidate and the contacts get two
-- separate meetings (the candidate meeting holds only the candidate and the user).
-- Kept on the interview so an update / cancel goes to the same meetings.
-- After running it, re-scaffold DataModelsLibrary (see DataModelsLibrary/ReadMe.txt).

ALTER TABLE schedule_interviews
    ADD COLUMN IF NOT EXISTS is_hide_recipients boolean NOT NULL DEFAULT false;
