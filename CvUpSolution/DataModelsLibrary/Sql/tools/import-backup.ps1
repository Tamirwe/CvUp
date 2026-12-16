# Replaces the dev database with a prod backup (a pg_dump .sql.gz file). Dev only.
#   .\import-backup.ps1 -File C:\...\cvupdb_2026-12-16-01-00.sql.gz
#   .\import-backup.ps1 -File <same file> -Continue    finish an import that stopped after the data was
#                                                      loaded. The row counts are checked again.
#   -LoadOnly stops before the swap, and -SwapOnly does only the swap. The database page uses them,
#   so that the API can keep working while the data loads.
#
# The backup is loaded into a separate database (cvupdb_import), checked, and brought up to
# date with the migrations. Only then the names are swapped. The previous dev database is kept
# as cvupdb_before_<time> and is never deleted here. If any step fails, cvupdb is untouched.
param([string]$File, [switch]$Continue, [switch]$LoadOnly, [switch]$SwapOnly)
. "$PSScriptRoot\db-common.ps1"

if ([bool]$File -eq [bool]$SwapOnly) { throw 'Give either -File or -SwapOnly.' }
if ($SwapOnly -and ($Continue -or $LoadOnly)) { throw '-SwapOnly goes alone.' }
$settings = Read-Settings 'dev'
$live = $settings.DATABASE
$import = "${live}_import"
if ($settings.HOST -notin 'localhost', '127.0.0.1', '::1') { throw 'The dev database must be on this computer.' }
$user = $settings.ADMIN_USER
$password = Get-AdminPassword 'dev' $settings

function Use-Database([string]$Name) { $copy = $settings.Clone(); $copy.DATABASE = $Name; $copy }
function Get-Rows([string]$Name, [string]$Sql) {
    @(Invoke-SqlText (Use-Database $Name) $user $password $Sql -TuplesOnly | Where-Object { $_ })
}
function Assert-NoConnections([string[]]$Names, [int]$WaitSeconds = 0) {
    $list = ($Names | ForEach-Object { "'$_'" }) -join ', '
    $until = (Get-Date).AddSeconds($WaitSeconds)
    while ($true) {
        $open = Get-Rows 'postgres' "SELECT format('%s (pid %s)', coalesce(nullif(application_name, ''), 'unknown program'), pid) FROM pg_stat_activity WHERE datname IN ($list);"
        if (-not $open) { return }
        if ((Get-Date) -ge $until) { throw "Close these connections first: $($open -join ', ')" }
        Start-Sleep -Milliseconds 500
    }
}
# The state of the import is kept as a comment on cvupdb_import:
#   loading         the load did not finish, so there is nothing in it to keep
#   loaded:<file>   the data is in, the checks are not finished
#   checked:<file>  ready for the swap
function Set-ImportState([string]$State) {
    Invoke-SqlText (Use-Database 'postgres') $user $password "COMMENT ON DATABASE $import IS '$($State.Replace("'", "''"))';" | Out-Null
}

$marker = Get-Rows $live "SELECT coalesce(obj_description(to_regclass('public.schema_migrations'), 'pg_class'), 'none');"
if ($marker -ne 'environment=dev') { throw "$live is not marked as dev ('$marker')." }
$importExists = [bool](Get-Rows 'postgres' "SELECT 1 FROM pg_database WHERE datname = '$import';")
$state = ''
if ($importExists) { $state = [string](Get-Rows 'postgres' "SELECT shobj_description(oid, 'pg_database') FROM pg_database WHERE datname = '$import';") }

if (-not $SwapOnly) {
Assert-NoConnections @($import)
if (-not $LoadOnly) { Assert-NoConnections @($live) }

$path = (Resolve-Path $File).ProviderPath
if ($path -notmatch '\.sql\.gz$') { throw 'Expected a .sql.gz file made by pg_dump.' }
$name = Split-Path $path -Leaf
if ($importExists -and -not $Continue) {
    if ($state -ne 'loading') { throw "$import is left from an earlier import ($state). Use -Continue, or drop it first." }
    Write-Host 'Removing an earlier import that did not finish loading'
    Invoke-SqlText (Use-Database 'postgres') $user $password "DROP DATABASE $import;" | Out-Null
}
if ($Continue -and $state -notin "loaded:$name", "checked:$name") { throw "There is no loaded import of $name to continue with." }

# PowerShell is too slow for files of this size, so the copy is done in C#.
Add-Type -TypeDefinition @"
using System; using System.Collections.Generic; using System.IO; using System.IO.Compression;
using System.Text; using System.Text.RegularExpressions;
public static class DumpFilter {
    // Unpacks the dump without its leading DROP commands, which fail in an empty database.
    // Returns the number of data rows per table. Latin1 keeps every byte as it is.
    public static Dictionary<string, long> Run(string source, string target) {
        var rows = new Dictionary<string, long>();
        var bytes = Encoding.GetEncoding(28591);
        var drop = new Regex("^(DROP |ALTER .* DROP )");
        var copy = new Regex("^COPY (\\S+) .*FROM stdin;$");
        bool created = false, complete = false; string table = null;
        using (var reader = new StreamReader(new GZipStream(File.OpenRead(source), CompressionMode.Decompress), bytes, false, 1 << 20))
        using (var writer = new StreamWriter(target, false, bytes, 1 << 20)) {
            writer.NewLine = "\n"; string line;
            while ((line = reader.ReadLine()) != null) {
                if (table != null) {
                    if (line == "\\.") table = null; else rows[table]++;
                } else {
                    if (!created && line.StartsWith("CREATE ")) created = true;
                    if (!created && drop.IsMatch(line)) continue;
                    var m = copy.Match(line);
                    if (m.Success) { table = m.Groups[1].Value; rows[table] = 0; }
                    if (line == "-- PostgreSQL database dump complete") complete = true;
                }
                writer.WriteLine(line);
            }
        }
        if (!complete) throw new InvalidDataException("The backup is cut off: its closing line is missing.");
        return rows;
    }
}
"@
# The unpacked file holds personal data, so it is removed whatever happens.
$plain = [IO.Path]::GetTempFileName()
try {
    Write-Host "Unpacking $name"
    $expected = [DumpFilter]::Run($path, $plain)
    if (-not $Continue) {
        Write-Host "Loading $($expected.Count) tables into $import (takes a few minutes)"
        Invoke-SqlText (Use-Database 'postgres') $user $password "CREATE DATABASE $import TEMPLATE template0 ENCODING 'UTF8';" | Out-Null
        Set-ImportState 'loading'
        Invoke-Psql (Use-Database $import) $user $password @($plain) -SingleTransaction -TuplesOnly | Out-Null
    }
    Set-ImportState "loaded:$name"
}
finally { Remove-Item $plain -ErrorAction SilentlyContinue }

$bad = @(foreach ($table in $expected.Keys) {
    $count = [long](Get-Rows $import "SELECT count(*) FROM $table;")
    if ($count -ne $expected[$table]) { "$table has $count rows, the backup has $($expected[$table])" }
})
if ($bad) { throw "Row counts do not match: $($bad -join '; ')" }
$total = ($expected.Values | Measure-Object -Sum).Sum
Write-Host "Row counts match the backup: $total rows in $($expected.Count) tables."
Invoke-SqlText (Use-Database $import) $user $password 'ANALYZE;' | Out-Null

# A backup taken after prod got its migration log carries prod's marker.
if (Get-Rows $import "SELECT to_regclass('public.schema_migrations');") {
    Invoke-SqlText (Use-Database $import) $user $password "COMMENT ON TABLE public.schema_migrations IS 'environment=dev';" | Out-Null
}
else { & "$PSScriptRoot\migrate.ps1" -Init -Database $import }
& "$PSScriptRoot\setup-roles.ps1" -Env dev -Database $import
& "$PSScriptRoot\migrate.ps1" -Apply -Database $import
& "$PSScriptRoot\setup-roles.ps1" -Env dev -Database $import

$lines = "$PSScriptRoot\schema_lines.sql"
$old = @(Invoke-Psql (Use-Database $live) $user $password @($lines) -TuplesOnly)
$new = @(Invoke-Psql (Use-Database $import) $user $password @($lines) -TuplesOnly)
$diff = @(Compare-Object $old $new -CaseSensitive | Sort-Object InputObject)
foreach ($d in $diff) {
    $side = if ($d.SideIndicator -eq '<=') { 'only in current dev' } else { 'only in the backup ' }
    Write-Host "$side  $($d.InputObject)"
}
if ($diff | Where-Object { $_.SideIndicator -eq '<=' }) {
    throw "The current dev has schema changes that the backup and the migrations do not. Add the missing migrations and run -Continue. $live was not changed."
}

Set-ImportState "checked:$name"
if ($LoadOnly) { Write-Host "$import is loaded and checked."; return }
} # -not $SwapOnly
elseif ($state -notlike 'checked:*') { throw "There is no checked $import to swap in." }

Assert-NoConnections @($live, $import) -WaitSeconds 10
$keep = "${live}_before_$(Get-Date -Format 'yyyyMMdd_HHmm')"
Invoke-SqlText (Use-Database 'postgres') $user $password "BEGIN; ALTER DATABASE $live RENAME TO $keep; ALTER DATABASE $import RENAME TO $live; COMMENT ON DATABASE $live IS NULL; COMMIT;" | Out-Null
Write-Host "Done. $live now holds the backup. The previous dev database is kept as $keep." -ForegroundColor Green
