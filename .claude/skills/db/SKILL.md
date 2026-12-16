---
name: db
description: Work with the CvUp PostgreSQL databases (dev and prod). Use for any database question or change - queries, reports, schema changes, data fixes, slow queries, migrations to prod, comparing dev with prod, importing a prod backup file into dev.
---

# CvUp database work

All tools are in `CvUpSolution/DataModelsLibrary/Sql/tools` (Windows PowerShell 5.1).

| Task | Command |
|---|---|
| Read query | `.\query.ps1 "select ..."` (add `-Env prod` for prod, `-File x.sql` for long or Hebrew SQL) |
| Change data on dev | `.\query.ps1 -Write "update ..."` |
| Which migrations are missing | `.\migrate.ps1` / `.\migrate.ps1 -Env prod` |
| Run missing migrations on dev | `.\migrate.ps1 -Apply` |
| Compare dev with prod | `.\compare-schema.ps1` |
| Replace dev with a prod backup | `.\import-backup.ps1 -File <path>` |
| Refresh the agent's grants | `.\setup-roles.ps1 -Env dev` |

## Rules

1. **Never change prod.** `migrate.ps1 -Env prod` with `-Apply`, `-Init` or `-MarkApplied`, and
   `setup-roles.ps1 -Env prod`, are run by the user in their own terminal. Give them the command.
2. Connect only through these scripts. Do not take the admin login from an `.env` file to run SQL.
3. Every schema change is a new file in `Sql/migrations`, also on dev. So is every data fix that prod needs.
4. Never edit or rename a migration that has run anywhere. Write a new one.
5. **Dev holds real candidate data.** "permission denied" from `cvup_agent_ro` usually means the column is
   personal data. Do not get around it with `-Write`. Use counts, ids or `select` without those columns, and
   ask the user if the values are really needed. `select *` fails on most tables, so name the columns.
6. Almost every table has `company_id`. Filter by it, and join on it, unless the question is about all companies.

## Schema change

1. Read the current definition in `DataModelsLibrary/DBModels` and find the code that uses it.
2. Write `Sql/migrations/NNNN_short_name.sql` with the next number. Plain SQL with no `BEGIN`/`COMMIT` and no
   psql `\` commands: the runner wraps each file in one transaction. Explain why in a comment at the top.
   `CREATE INDEX CONCURRENTLY` cannot run this way; tell the user if a table is too big for a normal index.
3. Make it safe for the data that prod already has (defaults, backfill before `NOT NULL`, duplicates before `UNIQUE`).
4. Show the file to the user, then `.\migrate.ps1 -Apply` and `.\setup-roles.ps1 -Env dev`.
   A new text column stays hidden from the agent unless it is added to `allowed_text` in `roles/agent_ro.sql`.
   Add it only if it cannot hold personal data.
5. Re-scaffold `DBModels` (see `DataModelsLibrary/ReadMe.txt`), then build the solution.
6. Commit the migration together with the code that needs it.

## Data fix

1. Count the affected rows with a `select` that uses the same `where`, and show the number to the user.
2. Run it on dev in a transaction, and check that the row count is the same.
3. If prod needs it, write it as a migration whose `where` is still correct when the data differs from dev.

## Moving to prod

1. The migrations are merged to `main`. `.\migrate.ps1 -Env prod` shows what is missing.
2. Give the user, in order: check that a fresh backup exists and is a sensible size, the command to run, and how to undo it.
3. Order with the code: additions run before the API is published. Dropping or renaming runs after it.
4. After the run, `.\compare-schema.ps1` should show no differences except migrations still waiting.

## Slow query

Run `explain` with `cvup_agent_ro`. Use `explain analyze` only for a `select`, and first on dev.

## Importing a prod backup into dev

The user can also do this alone, in the app on dev, under Settings > Database. It runs the same script.

1. The user names the file. Do not pick one yourself. If only a name or folder is given, check that exactly that file exists.
2. Run `.\import-backup.ps1 -File <path>` in the background; it takes several minutes. It loads into
   `cvupdb_import`, checks the row counts, runs the missing migrations, compares the schema, and only then swaps the names.
3. If it stops because something is connected to `cvupdb`, tell the user what to close. Do not end the connections yourself.
4. If it stops after loading, `cvupdb` is unchanged. Fix the cause and run the same command with `-Continue`.
5. The previous dev database stays as `cvupdb_before_<time>`. Report its name and size. Drop it, or a leftover
   `cvupdb_import`, only when the user asks for that one by name.
6. Remind the user that the local Lucene index is not rebuilt (`LuceneConsoleApp`), and that dev now holds prod's
   `job_queue`: the local scheduler will run the waiting jobs if it is started.
