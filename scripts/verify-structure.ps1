$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot

$expectedReferences = @{
    'src/BashaHishab.Domain/BashaHishab.Domain.csproj' = @()
    'src/BashaHishab.Application/BashaHishab.Application.csproj' = @('BashaHishab.Domain')
    'src/BashaHishab.Infrastructure/BashaHishab.Infrastructure.csproj' = @('BashaHishab.Application', 'BashaHishab.Domain')
    'src/BashaHishab.Web/BashaHishab.Web.csproj' = @('BashaHishab.Application', 'BashaHishab.Infrastructure')
    'tests/BashaHishab.UnitTests/BashaHishab.UnitTests.csproj' = @('BashaHishab.Application', 'BashaHishab.Domain')
    'tests/BashaHishab.IntegrationTests/BashaHishab.IntegrationTests.csproj' = @('BashaHishab.Web')
    'tests/BashaHishab.EndToEndTests/BashaHishab.EndToEndTests.csproj' = @('BashaHishab.Web')
}

foreach ($entry in $expectedReferences.GetEnumerator()) {
    $projectPath = Join-Path $repoRoot $entry.Key
    [xml]$project = Get-Content -LiteralPath $projectPath -Raw
    $references = @($project.SelectNodes('//ProjectReference') | ForEach-Object {
        $referencePath = Join-Path (Split-Path -Parent $projectPath) $_.Include
        if (-not (Test-Path -LiteralPath $referencePath)) {
            throw "Missing project reference: $referencePath"
        }
        [IO.Path]::GetFileNameWithoutExtension($_.Include)
    })
    $actualDependencies = ($references | Sort-Object) -join ','
    $requiredDependencies = ($entry.Value | Sort-Object) -join ','
    if ($actualDependencies -ne $requiredDependencies) {
        throw "Dependency boundary mismatch in $($entry.Key)"
    }
}

foreach ($xmlFile in @('Directory.Build.props', 'Directory.Packages.props', 'NuGet.Config')) {
    [xml]$null = Get-Content -LiteralPath (Join-Path $repoRoot $xmlFile) -Raw
}

$jsonFiles = @('global.json', '.config/dotnet-tools.json', 'src/BashaHishab.Web/wwwroot/lib/bootstrap/vendor.json', 'src/BashaHishab.Web/appsettings.json',
    'src/BashaHishab.Web/appsettings.Development.json', 'src/BashaHishab.Web/appsettings.Production.json',
    'src/BashaHishab.Web/Properties/launchSettings.json')
foreach ($jsonFile in $jsonFiles) {
    $null = Get-Content -LiteralPath (Join-Path $repoRoot $jsonFile) -Raw | ConvertFrom-Json
}

$modules = @('Accounts', 'PropertyUnits', 'Marketplace', 'Inquiries', 'Tenancies', 'Billing',
    'Payments', 'Advances', 'Maintenance', 'Reports', 'Administration')
foreach ($module in $modules) {
    foreach ($parent in @('src/BashaHishab.Application', 'src/BashaHishab.Domain',
        'src/BashaHishab.Web/Contracts', 'src/BashaHishab.Web/ViewModels', 'src/BashaHishab.Web/Views')) {
        if (-not (Test-Path -LiteralPath (Join-Path $repoRoot "$parent/$module"))) {
            throw "Missing feature boundary: $parent/$module"
        }
    }
}

Write-Output 'PASS: project dependency boundaries, module folders, XML and JSON configuration.'
