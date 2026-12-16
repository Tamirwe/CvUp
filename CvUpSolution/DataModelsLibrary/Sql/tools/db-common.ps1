# Shared helpers, dot-sourced by the other scripts. Windows PowerShell 5.1, ASCII only.
$ErrorActionPreference = 'Stop'
$SqlRoot = Split-Path $PSScriptRoot -Parent
$Utf8 = New-Object System.Text.UTF8Encoding($false)

function Get-SettingsPath([string]$Env) { Join-Path $PSScriptRoot ".env.$Env" }

# -Database points the tools at another dev database, used while importing a backup.
function Read-Settings([string]$Env, [string]$Database) {
    $path = Get-SettingsPath $Env
    if (-not (Test-Path $path)) {
        throw "Missing $path. Copy .env.example to .env.$Env and fill in the server."
    }
    $settings = @{}
    foreach ($line in [IO.File]::ReadAllLines($path)) {
        if ($line -match '^\s*([A-Z_]+)\s*=\s*(.*?)\s*$') { $settings[$matches[1]] = $matches[2] }
    }
    foreach ($key in 'HOST', 'PORT', 'DATABASE', 'ADMIN_USER') {
        if (-not $settings[$key]) { throw "$key is missing in $path" }
    }
    $settings.CONFIG_DATABASE = $settings.DATABASE
    if ($Database) {
        if ($Env -ne 'dev') { throw '-Database is for dev only.' }
        $settings.DATABASE = $Database
    }
    $settings
}

# Never stored: dev takes it from CvUpAPI/.env, prod always asks for it.
function Get-AdminPassword([string]$Env, $Settings) {
    if ($Env -eq 'dev') {
        $apiEnv = Join-Path $SqlRoot '..\..\CvUpAPI\.env'
        $line = [IO.File]::ReadAllLines($apiEnv) | Where-Object { $_ -match '^\s*DB_CONNECTION_STRING\s*=' } | Select-Object -First 1
        $value = ($line -replace '^\s*DB_CONNECTION_STRING\s*=\s*', '').Trim().Trim('"').Trim("'")
        $builder = New-Object System.Data.Common.DbConnectionStringBuilder
        $builder.set_ConnectionString($value)
        if ($builder['host'] -ne $Settings.HOST -or $builder['database'] -ne $Settings.CONFIG_DATABASE) {
            throw "CvUpAPI/.env and .env.dev point at different databases."
        }
        return [string]$builder['password']
    }
    $secure = Read-Host "Password for $($Settings.ADMIN_USER) on $($Settings.HOST)" -AsSecureString
    (New-Object System.Net.NetworkCredential('', $secure)).Password
}

function Find-Psql {
    $cmd = Get-Command psql.exe -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $found = Get-ChildItem "$env:ProgramFiles\PostgreSQL\*\bin\psql.exe" -ErrorAction SilentlyContinue |
        Sort-Object { [int]($_.Directory.Parent.Name -replace '\D', '') } -Descending | Select-Object -First 1
    if (-not $found) { throw 'psql.exe was not found. Install the PostgreSQL client tools.' }
    $found.FullName
}

# Runs SQL files in one psql call. SQL goes through files, not arguments or a pipe,
# because PowerShell 5.1 breaks quotes and Hebrew text in both.
function Invoke-Psql($Settings, [string]$User, [string]$Password, [string[]]$Files,
                     [switch]$SingleTransaction, [switch]$TuplesOnly, [switch]$Csv) {
    $psqlArgs = @('-X', '-w', '-v', 'ON_ERROR_STOP=1', '-P', 'pager=off',
        '-h', $Settings.HOST, '-p', $Settings.PORT, '-U', $User, '-d', $Settings.DATABASE)
    if ($SingleTransaction) { $psqlArgs += '--single-transaction' }
    if ($TuplesOnly) { $psqlArgs += @('-q', '-t', '-A') }
    if ($Csv) { $psqlArgs += @('-q', '--csv') }
    foreach ($file in $Files) { $psqlArgs += @('-f', $file) }

    # psql writes harmless NOTICE lines to stderr. With 'Stop', PowerShell 5.1 would treat
    # them as a failure when the output is redirected. The exit code decides instead.
    $ErrorActionPreference = 'Continue'
    $oldEncoding = [Console]::OutputEncoding
    try {
        [Console]::OutputEncoding = $Utf8
        $env:PGPASSWORD = $Password
        $env:PGCLIENTENCODING = 'UTF8'
        $env:PGCONNECT_TIMEOUT = '10'
        & (Find-Psql) @psqlArgs
        if ($LASTEXITCODE -ne 0) { throw "psql failed (exit code $LASTEXITCODE)" }
    }
    finally {
        [Console]::OutputEncoding = $oldEncoding
        Remove-Item Env:PGPASSWORD, Env:PGCLIENTENCODING, Env:PGCONNECT_TIMEOUT -ErrorAction SilentlyContinue
    }
}

function Invoke-SqlText($Settings, [string]$User, [string]$Password, [string]$Sql,
                        [switch]$TuplesOnly, [switch]$Csv) {
    $temp = [IO.Path]::GetTempFileName()
    try {
        [IO.File]::WriteAllText($temp, $Sql, $Utf8)
        Invoke-Psql $Settings $User $Password @($temp) -TuplesOnly:$TuplesOnly -Csv:$Csv
    }
    finally { Remove-Item $temp -ErrorAction SilentlyContinue }
}

function Confirm-Prod([string]$Env, $Settings, [string]$Action) {
    if ($Env -ne 'prod') { return }
    $target = "$($Settings.DATABASE)@$($Settings.HOST)"
    Write-Host "PRODUCTION: $Action on $target" -ForegroundColor Yellow
    if ((Read-Host "Type $target to continue") -cne $target) { throw 'Cancelled.' }
}
