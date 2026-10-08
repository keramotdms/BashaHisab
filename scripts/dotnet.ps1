[CmdletBinding()]
param(
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$Arguments
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$localSdk = Join-Path $repoRoot '.tools/dotnet/dotnet.exe'

if (Test-Path -LiteralPath $localSdk) {
    $dotnetExecutable = $localSdk
}
else {
    $installedSdk = Get-Command dotnet -ErrorAction SilentlyContinue
    if (-not $installedSdk) {
        throw 'Install the SDK pinned in global.json, or provide the local SDK under .tools/dotnet.'
    }
    $dotnetExecutable = $installedSdk.Source
}

$env:DOTNET_CLI_HOME = Join-Path $repoRoot '.tools/dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$env:NUGET_PACKAGES = Join-Path $repoRoot '.tools/nuget'

Push-Location $repoRoot
try {
    & $dotnetExecutable @Arguments
    $commandExitCode = $LASTEXITCODE
}
finally {
    Pop-Location
}

exit $commandExitCode
