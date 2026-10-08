[CmdletBinding()]
param([switch]$ApplyMigration)

$ErrorActionPreference = 'Stop'
$verificationConnection = $env:BASHAHISHAB_SQL_VERIFICATION_CONNECTION
if ([string]::IsNullOrWhiteSpace($verificationConnection)) {
    throw 'Configure BASHAHISHAB_SQL_VERIFICATION_CONNECTION for an explicitly designated development database.'
}

function Invoke-VerificationCommand {
    param([string[]]$CommandArguments)
    & (Join-Path $PSScriptRoot 'dotnet.ps1') @CommandArguments
    if ($LASTEXITCODE -ne 0) {
        throw "Verification command failed: $($CommandArguments -join ' ')"
    }
}

$previousConnection = $env:ConnectionStrings__DefaultConnection
try {
    $env:ConnectionStrings__DefaultConnection = $verificationConnection
    Invoke-VerificationCommand -CommandArguments @('build', 'BashaHishab.sln', '--configuration', 'Release', '--no-restore', '--disable-build-servers', '-m:1')
    if ($ApplyMigration) {
        Invoke-VerificationCommand -CommandArguments @('ef', 'database', 'update', '--project', 'src/BashaHishab.Infrastructure',
            '--startup-project', 'src/BashaHishab.Web', '--configuration', 'Release', '--no-build')
    }
    Invoke-VerificationCommand -CommandArguments @('test', 'tests/BashaHishab.IntegrationTests', '--configuration', 'Release',
        '--no-build', '--no-restore', '--filter', 'FullyQualifiedName~SqlServerDatabaseTests')
}
finally {
    $env:ConnectionStrings__DefaultConnection = $previousConnection
}
