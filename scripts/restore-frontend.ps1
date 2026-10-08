$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$vendorRoot = Join-Path $repoRoot 'src/BashaHishab.Web/wwwroot/lib/bootstrap'
$manifest = Get-Content -LiteralPath (Join-Path $vendorRoot 'vendor.json') -Raw | ConvertFrom-Json
$archivePath = Join-Path $repoRoot '.tools/bootstrap-download.tgz'
New-Item -ItemType Directory -Path (Split-Path -Parent $archivePath) -Force | Out-Null
Invoke-WebRequest -Uri $manifest.url -OutFile $archivePath

$hash = [Convert]::FromHexString((Get-FileHash -LiteralPath $archivePath -Algorithm SHA512).Hash)
$integrity = 'sha512-' + [Convert]::ToBase64String($hash)
if ($integrity -ne $manifest.integrity) {
    throw 'Bootstrap archive checksum mismatch. No assets will be installed.'
}

# Only these exact entries can be written; no arbitrary archive paths are extracted.
$entries = @{
    'package/dist/css/bootstrap.min.css' = 'css/bootstrap.min.css'
    'package/dist/js/bootstrap.bundle.min.js' = 'js/bootstrap.bundle.min.js'
    'package/LICENSE' = 'LICENSE'
}
$copied = @()
$fileStream = [IO.File]::OpenRead($archivePath)
$gzipStream = [IO.Compression.GZipStream]::new($fileStream, [IO.Compression.CompressionMode]::Decompress)
$tarReader = [System.Formats.Tar.TarReader]::new($gzipStream)
try {
    while ($null -ne ($entry = $tarReader.GetNextEntry())) {
        if ($entries.ContainsKey($entry.Name)) {
            $destination = Join-Path $vendorRoot $entries[$entry.Name]
            New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
            $output = [IO.File]::Create($destination)
            try { $entry.DataStream.CopyTo($output) } finally { $output.Dispose() }
            $copied += $entry.Name
        }
    }
}
finally {
    $tarReader.Dispose()
    $gzipStream.Dispose()
    $fileStream.Dispose()
}

if ($copied.Count -ne $entries.Count) {
    throw 'The Bootstrap archive is missing required files.'
}
Write-Output "Verified and restored Bootstrap $($manifest.version) locally, including license."
