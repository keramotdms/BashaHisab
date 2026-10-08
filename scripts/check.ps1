[CmdletBinding()]
param([switch]$SkipRestore)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot

function Invoke-DotnetCheck {
    param([string[]]$CommandArguments)
    & (Join-Path $PSScriptRoot 'dotnet.ps1') @CommandArguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet check failed: $($CommandArguments -join ' ')"
    }
}

Push-Location $repoRoot
try {
    & (Join-Path $PSScriptRoot 'verify-structure.ps1')
    if (-not $SkipRestore) {
        Invoke-DotnetCheck -CommandArguments @('restore', 'BashaHishab.sln', '--locked-mode')
    }
    Invoke-DotnetCheck -CommandArguments @('build', 'BashaHishab.sln', '--configuration', 'Release', '--no-restore', '--disable-build-servers', '-m:1')
    Invoke-DotnetCheck -CommandArguments @('format', 'BashaHishab.sln', '--verify-no-changes', '--no-restore')
    Invoke-DotnetCheck -CommandArguments @('test', 'BashaHishab.sln', '--configuration', 'Release', '--no-build', '--no-restore')

    $nodeExecutable = Get-Command node -ErrorAction SilentlyContinue
    if ($nodeExecutable) {
        $javascriptFiles = Get-ChildItem 'src/BashaHishab.Web/wwwroot/js', 'src/BashaHishab.Web/wwwroot/design' -Filter '*.js' -Recurse
        foreach ($javascriptFile in $javascriptFiles) {
            & $nodeExecutable.Source --check $javascriptFile.FullName
            if ($LASTEXITCODE -ne 0) {
                throw "JavaScript syntax check failed: $($javascriptFile.Name)"
            }
        }
        Write-Output 'PASS: JavaScript syntax.'
    }
    else {
        Write-Warning 'Node.js not found; JavaScript syntax check was skipped.'
    }
    Write-Output 'Foundation checks completed. End-to-end business tests are not implemented.'
}
finally {
    Pop-Location
}
