# Shows and runs the files in ../migrations that a database is still missing.
#   .\migrate.ps1                       status of dev (changes nothing)
#   .\migrate.ps1 -Env prod             status of prod (changes nothing)
#   .\migrate.ps1 -Env prod -Apply      run the missing files, in order
#   .\migrate.ps1 -Init                 first time only: create the schema_migrations table
#   .\migrate.ps1 -MarkApplied <file>   record a file without running it (already in the database)
# Each file runs in one transaction together with its log row: both are kept or neither is.
param(
    [ValidateSet('dev', 'prod')][string]$Env = 'dev',
    [switch]$Apply,
    [switch]$Init,
    [string[]]$MarkApplied,
    [string]$Database
)
. "$PSScriptRoot\db-common.ps1"

if (([int][bool]$Apply + [int][bool]$Init + [int][bool]$MarkApplied) -gt 1) {
    throw 'Use only one of -Apply, -Init, -MarkApplied.'
}
$settings = Read-Settings $Env $Database
$changes = $Apply -or $Init -or $MarkApplied

# The status needs only the read-only login.
if ($changes) {
    $user = $settings.ADMIN_USER
    $password = Get-AdminPassword $Env $settings
}
else {
    $user = 'cvup_agent_ro'
    $password = $settings.RO_PASSWORD
    if (-not $password) { throw "No agent password yet. Run setup-roles.ps1 -Env $Env first." }
}

if ($Init) {
    Confirm-Prod $Env $settings 'create the schema_migrations table'
    # The comment marks which environment this database is, and is checked on every run.
    Invoke-SqlText $settings $user $password @"
BEGIN;
CREATE TABLE public.schema_migrations
(
    filename   text PRIMARY KEY,
    checksum   text NOT NULL,
    applied_at timestamptz NOT NULL DEFAULT now(),
    applied_by text NOT NULL DEFAULT session_user,
    was_run    boolean NOT NULL
);
COMMENT ON TABLE public.schema_migrations IS 'environment=$Env';
COMMIT;
"@ | Out-Null
    Write-Host "schema_migrations was created on $Env."
    return
}

$marker = Invoke-SqlText $settings $user $password "SELECT coalesce(obj_description(to_regclass('public.schema_migrations'), 'pg_class'), 'none');" -TuplesOnly
if ($marker -eq 'none') { throw "There is no schema_migrations table on $Env. Run migrate.ps1 -Env $Env -Init first." }
if ($marker -ne "environment=$Env") { throw "Wrong database: asked for $Env, but it is marked '$marker'." }

$applied = @{}
foreach ($row in @(Invoke-SqlText $settings $user $password "SELECT filename || '|' || checksum || '|' || to_char(applied_at, 'YYYY-MM-DD HH24:MI') FROM public.schema_migrations;" -TuplesOnly)) {
    if ($row) { $parts = $row.Split('|'); $applied[$parts[0]] = $parts }
}

# Line endings and a BOM are ignored, so git's autocrlf does not change the checksum.
function Get-Checksum([string]$Text) {
    $sha = [Security.Cryptography.SHA256]::Create()
    $hash = $sha.ComputeHash($Utf8.GetBytes($Text.Replace("`r`n", "`n")))
    $sha.Dispose()
    ([BitConverter]::ToString($hash) -replace '-', '').ToLower()
}

$problems = @()
$numbers = @{}
$migrations = @(foreach ($file in Get-ChildItem "$SqlRoot\migrations" -Filter *.sql | Sort-Object Name) {
    if ($file.Name -cnotmatch '^(\d{4})_[a-z0-9_]+\.sql$') { $problems += "Bad file name: $($file.Name)"; continue }
    if ($numbers[$matches[1]]) { $problems += "Number $($matches[1]) is used twice" }
    $numbers[$matches[1]] = $true
    $text = [IO.File]::ReadAllText($file.FullName)
    # These would break the one-transaction rule, or reach outside this database.
    if ($text -match '(?im)^\s*(BEGIN|COMMIT|END|ROLLBACK|START\s+TRANSACTION)\s*(TRANSACTION|WORK)?\s*;' -and $text -notmatch '\$\w*\$') {
        $problems += "$($file.Name) has its own transaction commands; remove them"
    }
    if ($text -match '(?m)^\s*\\') { $problems += "$($file.Name) has psql backslash commands; remove them" }
    $checksum = Get-Checksum $text
    $row = $applied[$file.Name]
    $state = 'missing'
    if ($row) {
        $state = 'applied ' + $row[2]
        if ($row[1] -ne $checksum) { $state = 'CHANGED'; $problems += "$($file.Name) was edited after it ran" }
    }
    [pscustomobject]@{ Name = $file.Name; Path = $file.FullName; Checksum = $checksum; State = $state }
})
foreach ($name in $applied.Keys) {
    if ($migrations.Name -notcontains $name) { $problems += "$name ran on $Env but the file is not here (another branch?)" }
}

Write-Host "$Env - $($settings.DATABASE)@$($settings.HOST)"
foreach ($m in $migrations) { Write-Host ('  {0,-70} {1}' -f $m.Name, $m.State) }
foreach ($p in $problems) { Write-Host "  PROBLEM: $p" -ForegroundColor Red }
if (-not $changes) { return }
if ($problems) { throw 'Fix the problems above first.' }

if ($MarkApplied) {
    $todo = @(foreach ($name in $MarkApplied) {
        $m = $migrations | Where-Object { $_.Name -eq $name -and $_.State -eq 'missing' }
        if (-not $m) { throw "$name does not exist or is already recorded" }
        $m
    })
    $action = "record $($todo.Count) file(s) WITHOUT running them"
}
else {
    $todo = @($migrations | Where-Object { $_.State -eq 'missing' })
    if (-not $todo) { Write-Host 'Nothing to run.'; return }
    $action = "run $($todo.Count) migration(s)"
    if ($Env -eq 'prod') { Write-Host 'Make sure there is a fresh backup that was checked.' -ForegroundColor Yellow }
}
Confirm-Prod $Env $settings $action

$wasRun = if ($MarkApplied) { 'false' } else { 'true' }
foreach ($m in $todo) {
    $log = [IO.Path]::GetTempFileName()
    try {
        [IO.File]::WriteAllText($log, "INSERT INTO public.schema_migrations (filename, checksum, was_run) VALUES ('$($m.Name)', '$($m.Checksum)', $wasRun);", $Utf8)
        $files = @($log)
        if (-not $MarkApplied) { $files = @($m.Path, $log) }
        Invoke-Psql $settings $user $password $files -SingleTransaction
        Write-Host "  done: $($m.Name)" -ForegroundColor Green
    }
    finally { Remove-Item $log -ErrorAction SilentlyContinue }
}
Write-Host "Finished. If tables or columns were added, run setup-roles.ps1 -Env $Env."
