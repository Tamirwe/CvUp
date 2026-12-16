# Creates or refreshes the agent logins and their grants.
#   dev:  cvup_agent_ro + cvup_agent_dev
#   prod: cvup_agent_ro only. Run it yourself, it asks for the admin password.
# The agent passwords are random and kept in the gitignored .env.<env>.
param([Parameter(Mandatory)][ValidateSet('dev', 'prod')][string]$Env, [string]$Database)
. "$PSScriptRoot\db-common.ps1"

$settings = Read-Settings $Env $Database
Confirm-Prod $Env $settings 'create or refresh the read-only agent login'
$path = Get-SettingsPath $Env

$needed = @('RO_PASSWORD')
if ($Env -eq 'dev') { $needed += 'RW_PASSWORD' }
foreach ($key in $needed) {
    if (-not $settings[$key]) {
        $bytes = New-Object byte[] 24
        $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
        $rng.GetBytes($bytes); $rng.Dispose()
        $settings[$key] = ([BitConverter]::ToString($bytes) -replace '-', '').ToLower()
        $text = [IO.File]::ReadAllText($path) -replace "(?m)^$key=.*(\r?\n|$)", ''
        [IO.File]::WriteAllText($path, $text.TrimEnd() + "`r`n$key=$($settings[$key])`r`n", $Utf8)
    }
}

$files = @("$SqlRoot\roles\agent_ro.sql")
if ($Env -eq 'dev') { $files += "$SqlRoot\roles\agent_dev.sql" }
$admin = Get-AdminPassword $Env $settings
try {
    $env:AGENT_RO_PASSWORD = $settings.RO_PASSWORD
    $env:AGENT_RW_PASSWORD = $settings.RW_PASSWORD
    Invoke-Psql $settings $settings.ADMIN_USER $admin $files -SingleTransaction | Out-Null
}
finally { Remove-Item Env:AGENT_RO_PASSWORD, Env:AGENT_RW_PASSWORD -ErrorAction SilentlyContinue }
Write-Host "Agent logins are ready on $Env."
