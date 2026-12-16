# Compares the schema of dev and prod. Reads only, as cvup_agent_ro.
#   .\compare-schema.ps1                   dev against prod
#   .\compare-schema.ps1 -SaveDev <file>   only write the dev schema to a file
param([string]$SaveDev)
. "$PSScriptRoot\db-common.ps1"

function Get-SchemaLines([string]$Env) {
    $settings = Read-Settings $Env
    if (-not $settings.RO_PASSWORD) { throw "No agent password yet. Run setup-roles.ps1 -Env $Env first." }
    Invoke-Psql $settings 'cvup_agent_ro' $settings.RO_PASSWORD @("$PSScriptRoot\schema_lines.sql") -TuplesOnly
}

$dev = @(Get-SchemaLines 'dev')
if ($SaveDev) {
    $target = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($SaveDev)
    [IO.File]::WriteAllLines($target, [string[]]$dev, $Utf8)
    Write-Host "$($dev.Count) lines written to $target"
    return
}
$prod = @(Get-SchemaLines 'prod')
$diff = @(Compare-Object $dev $prod -CaseSensitive | Sort-Object InputObject)
if (-not $diff) { Write-Host "The schemas are the same ($($dev.Count) objects)."; return }
foreach ($d in $diff) {
    $side = if ($d.SideIndicator -eq '<=') { 'only in dev ' } else { 'only in prod' }
    Write-Host "$side  $($d.InputObject)"
}
Write-Host "$($diff.Count) differences."
