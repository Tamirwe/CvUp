# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Repository layout

CvUp is a recruiting / CV-management system. This one git repo holds:

- `CvUpSolution/`: the .NET 10 backend (`CvUpSolution.sln`): a web API, a scheduler worker service, console tools and shared class libraries.
- `cvup-ui-app/`: the React + Vite + MobX frontend. **See [cvup-ui-app/CLAUDE.md](cvup-ui-app/CLAUDE.md)** for its commands and architecture.
- `AwsS3Library/` and `TradovateIndicators/`: unrelated side projects, not part of the solution or the app.

Setup notes for a new machine (IIS sites, ports, DB import) are in `CvUpSolution/ReadMe.txt`.

## Backend commands

Run these from `CvUpSolution/`:

- `dotnet build CvUpSolution.sln`
- `dotnet run --project CvUpAPI`: serves the API on `http://localhost:7218`, the default target of the UI dev proxy. Swagger is at `/swagger`.
- `dotnet test CvUp.Tests`: xUnit + Moq. For a single test: `dotnet test CvUp.Tests --filter "FullyQualifiedName~LuceneSearchServiceTests"`.
- Production deploys use Visual Studio publish profiles (`Properties/PublishProfiles`) to IIS: the API is the `CvUpUI/api` application, whose folder is `C:\CvUpAPI` (not `C:\inetpub\wwwroot\CvUpAPI`, an old copy that is not served). `SchedulerWorkerService` is installed as a Windows service.

### Configuration

`CvUpAPI` loads secrets from a gitignored `CvUpAPI/.env` through DotNetEnv (`builder.Configuration.AddDotNetEnv(".env")`). Each host project (API, worker, console apps) has its own `.env`, and every one needs `DB_CONNECTION_STRING`. Each host copies it into the static `cvupdbContext.ConnectionString` at startup, falling back to the environment variable for tooling. The API's `.env` also holds the JWT settings, Gmail SMTP credentials, the AI API key, the Qdrant host, `CVS_ROOT_FOLDER` (the CV files and DB backups, synced to Google Drive) and `APP_LOCAL_ROOT_FOLDER` (the Lucene index and temp files). `appsettings.json` holds only logging settings. CORS origins are hard-coded in `CvUpAPI/Program.cs`, so a new UI host or port must be added there.

## Backend architecture

The request path is **Controller → `*Service` (domain library) → `*Queries` (DataModelsLibrary) → `cvupdbContext` (EF Core, PostgreSQL)**.

- **CvUpAPI**: thin controllers, each with `[Route("[controller]")]` and an explicit `[Route("ActionName")]` per action, so URLs look like `Folders/GetFolders`. They match the UI's `store/api/*Api.ts` calls one-to-one. JSON uses camelCase. All services are registered as transients in `Startup/DependencyInjectionSetup.cs`, so new services and queries must be added there. In Development the API runs under path base `/api`.
- **Tenancy/auth:** a middleware in `Program.cs` reads the `CompanyId` and `UserId` claims from the JWT into the **static** `Globals.CompanyId` / `Globals.UserId`. Controllers pass `Globals.CompanyId` into every service call, and every query filters by `companyId`. Because these are static fields, they are shared across concurrent requests. Keep this in mind when touching auth or adding long-running async handlers.
- **Database page:** the UI page `/dbadmin`, only for the user in `DB_ADMIN_USER_ID` (API `.env`). `DbStatusController` only reads and also exists on production, where the page shows the backups, the migrations and what to run by hand. `DbAdminController` (importing a prod backup, running migrations, deleting old copies, through the scripts in `Sql/tools`) is removed outside Development and answers only this computer. Never put an action in `DbStatusController`.
- **Domain libraries:** `AuthLibrary`, `CandsPositionsLibrary` (candidates, positions, cand lists, translation, duplicate merging), `CustomersContactsLibrary`, `FoldersLibrary`, `CvFilesLibrary` (Word/PDF handling with FreeSpire), `EmailsLibrary` (MailKit), `ImportCvsLibrary` (pulls CVs from Gmail and parses them).
- **DataModelsLibrary:**
  - `DBModels/` is **scaffolded from the database** with `Scaffold-DbContext ... -UseDatabaseNames -Force`, which is why the entity and column names are snake_case. Do not hand-edit these files: they are regenerated (see `DataModelsLibrary/ReadMe.txt`). Put customizations (keyless result sets, the connection string) in the partial class `Models/Context.cs`.
  - DTOs live in `Models/` (camelCase).
  - Each `Queries/*Queries.cs` method opens its own `new cvupdbContext()` instead of taking one from DI.
  - There are no EF migrations. Schema changes are numbered SQL files in `DataModelsLibrary/Sql/migrations/`, run with `Sql/tools/migrate.ps1` (dev and prod) and followed by a re-scaffold. See the `db` skill in `.claude/skills/db`.
- **Search:** `LuceneLibrary` maintains a local Lucene.Net full-text index of CV text. `AiLibrary` and `OpenAiLibrary` provide AI CV analysis, semantic CV search (embeddings / pgvector), and position ad and requirement writers.
- **Background work:**
  - `QueueLibrary` is a database-backed job queue (`job_queue` table: enqueue, dequeue, complete, fail with retry).
  - The API and the importer enqueue string-named jobs. Examples: `"index cv"` when a candidate is updated, and `"analyze and index new cv"` after a CV is imported.
  - `SchedulerWorkerService` runs Quartz jobs (`Jobs/`) that consume these queues. Other Quartz jobs import Gmail CVs on a cron schedule, back up the DB, and clean up queues and search terms. Several jobs are commented out in its `Program.cs`, so check there before assuming a job runs.
- **Console apps** (`AiConsoleApp`, `LuceneConsoleApp`, `GeneralConsoleApp`) are one-off maintenance and indexing tools that reuse the libraries.

## Full-stack changes

A new endpoint usually touches all of these:

1. A query and its interface in `DataModelsLibrary/Queries`.
2. A service method.
3. The controller action.
4. The DI registration, if the service or query is new.
5. On the UI side, the method in `cvup-ui-app/src/store/api/*Api.ts`, the store action, and the TS model in `src/models/GeneralModels.ts`.
