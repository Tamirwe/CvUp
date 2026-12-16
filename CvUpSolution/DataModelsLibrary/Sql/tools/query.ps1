# Runs a query as the agent. Read-only unless -Write is given, and -Write is dev only.
#   .\query.ps1 "select count(*) from candidates"
#   .\query.ps1 -Env prod -File C:\temp\report.sql -Csv
param(
    [Parameter(Position = 0)][string]$Sql,
    [string]$File,
    [ValidateSet('dev', 'prod')][string]$Env = 'dev',
    [switch]$Write,
    [switch]$Csv
)
. "$PSScriptRoot\db-common.ps1"

if ([bool]$Sql -eq [bool]$File) { throw 'Give either a query or -File.' }
if ($Write -and $Env -eq 'prod') { throw 'Writing to prod is done only with a migration (migrate.ps1).' }
$settings = Read-Settings $Env
if ($File) { $Sql = [IO.File]::ReadAllText((Resolve-Path $File).ProviderPath, $Utf8) }
$user = 'cvup_agent_ro'; $password = $settings.RO_PASSWORD
if ($Write) { $user = 'cvup_agent_dev'; $password = $settings.RW_PASSWORD }
if (-not $password) { throw "No agent password yet. Run setup-roles.ps1 -Env $Env first." }
Invoke-SqlText $settings $user $password $Sql -Csv:$Csv
