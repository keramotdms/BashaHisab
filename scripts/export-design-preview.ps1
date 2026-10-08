[CmdletBinding()]
param([string]$BaseUrl = 'https://localhost:7143')
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$origin = [uri]$BaseUrl
if ($origin.Host -notin @('localhost', '127.0.0.1', '::1')) { throw 'Export only from your local development server.' }
$destination = Join-Path $repoRoot 'artifacts/design-preview/site'
New-Item -ItemType Directory -Path $destination -Force | Out-Null
$atlas = (Invoke-WebRequest "$($BaseUrl.TrimEnd('/'))/design").Content
$routes = @('/design') + @([regex]::Matches($atlas, 'href="(/design/[a-z-]+/[a-z-]+)"') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique)
if ($routes.Count -lt 2) { throw 'The design atlas did not contain preview routes.' }
foreach ($route in $routes) {
    $html = if ($route -eq '/design') { $atlas } else { (Invoke-WebRequest "$($BaseUrl.TrimEnd('/'))$route").Content }
    if ($html -notmatch 'noindex,nofollow') { throw "Not a design page: $route" }
    $html = $html.Replace('/design/preview.css', 'preview.css').Replace('/design/preview.js', 'preview.js').Replace('/brand/bashahishab-logo.png', 'logo.png').Replace('/images/editorial/home-corner.png', 'home-corner.png')
    $html = [regex]::Replace($html, '/design/([a-z-]+)/([a-z-]+)', { param($match) "$($match.Groups[1].Value)-$($match.Groups[2].Value).html" })
    $html = $html.Replace('"/design"', '"index.html"')
    $filename = if ($route -eq '/design') { 'index.html' } else { $route.Substring(8).Replace('/', '-') + '.html' }
    [IO.File]::WriteAllText((Join-Path $destination $filename), $html)
}
$webRoot = Join-Path $repoRoot 'src/BashaHishab.Web/wwwroot'
Copy-Item -LiteralPath (Join-Path $webRoot 'design/preview.css') -Destination (Join-Path $destination 'preview.css')
Copy-Item -LiteralPath (Join-Path $webRoot 'design/preview.js') -Destination (Join-Path $destination 'preview.js')
Copy-Item -LiteralPath (Join-Path $webRoot 'brand/bashahishab-logo.png') -Destination (Join-Path $destination 'logo.png')
Copy-Item -LiteralPath (Join-Path $webRoot 'images/editorial/home-corner.png') -Destination (Join-Path $destination 'home-corner.png')
foreach ($file in Get-ChildItem $destination -Filter '*.html') {
    foreach ($match in [regex]::Matches([IO.File]::ReadAllText($file.FullName), '(?:href|src)="([^"]+)"')) {
        $link = [Net.WebUtility]::HtmlDecode($match.Groups[1].Value)
        if ($link.StartsWith('#')) { continue }
        if ($link -match '^https?://' -or $link.StartsWith('/')) { throw "Unexpected external/live reference in $($file.Name): $link" }
        if (-not (Test-Path -LiteralPath (Join-Path $destination $link))) { throw "Broken reference in $($file.Name): $link" }
    }
}
@'
BashaHishab frontend visual preview
Extract the entire ZIP, then open index.html in your browser.
All records are fictional. No login, database, uploads or network connection required.
Search filters and form steps work in the browser. Demo saves, replies and drafts stay in this browser tab. Use Reset demo to clear them.
Buttons marked preview explain the intended workflow; no real transactions occur.
Policy text is draft content for review, not a published legal policy.
'@ | Set-Content (Join-Path $destination 'README.txt')
$archive = Join-Path $repoRoot 'artifacts/design-preview/BashaHishab-design-preview.zip'
Compress-Archive -Path (Join-Path $destination '*') -DestinationPath $archive -Force
Write-Output "Exported $($routes.Count) pages. All local references verified."
Write-Output "Open: $(Join-Path $destination 'index.html')"
Write-Output "Share: $archive"

