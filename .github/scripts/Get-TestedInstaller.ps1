#Requires -Version 7.3
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
if ($env:INSTALLER_ID -notmatch '^[0-9]+$' -or $env:INSTALLER_SHA256 -notmatch '^[0-9a-f]{64}$') {
    throw 'Missing or invalid installer ID or SHA-256.'
}

# An earlier run attempt may have produced another archive with the same file name.
$url = "$env:GITHUB_API_URL/repos/$env:GITHUB_REPOSITORY/actions/artifacts/$env:INSTALLER_ID/zip"
$archive = Join-Path $env:RUNNER_TEMP "artifact-$env:INSTALLER_ID.zip"
$file = 'Civix-win-x64.zip'
$target = Join-Path $env:RUNNER_TEMP $file
Invoke-WebRequest -Uri $url -Headers @{ Authorization = "Bearer $env:GH_TOKEN" } -OutFile $archive `
    -MaximumRetryCount 4 -RetryIntervalSec 3
$zip = [IO.Compression.ZipFile]::OpenRead($archive)
try {
    $entry = $zip.GetEntry($file)
    if (!$entry -or $zip.Entries.Count -ne 1) { throw 'Unexpected installer archive contents.' }
    [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $target, $true)
} finally {
    $zip.Dispose()
}
$actual = (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash
if ($actual -ne $env:INSTALLER_SHA256) { throw 'Downloaded installer differs from the tested package.' }
Write-Host "Verified artifact $env:INSTALLER_ID, $file SHA256 $actual"
