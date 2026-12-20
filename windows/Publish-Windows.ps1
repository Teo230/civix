#Requires -Version 7.3
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$root = Split-Path -Parent $PSScriptRoot
$artifacts = Join-Path $root 'artifacts'
$stage = Join-Path $artifacts ([guid]::NewGuid().ToString('N'))
$app = Join-Path $stage 'app'
$zip = Join-Path $artifacts 'Civix-win-x64.zip'

Push-Location $root
try {
    if (git status --porcelain --untracked-files=normal) {
        throw 'Salva le modifiche in Git prima di creare il pacchetto con i sorgenti corrispondenti.'
    }
    New-Item -ItemType Directory -Path $app | Out-Null
    dotnet publish src/Civix.Web -c Release -r win-x64 --self-contained true -o $app
    if ($LASTEXITCODE -ne 0) { throw 'Pubblicazione di Civix non riuscita.' }
    $assets = Get-Content 'src/Civix.Web/obj/project.assets.json' -Raw | ConvertFrom-Json -AsHashtable
    foreach ($pack in $assets.project.frameworks.Values.downloadDependencies) {
        if ($pack.name -notmatch '^Microsoft\.(NETCore|AspNetCore)\.App\.Runtime\.win-x64$') { continue }
        $version = $pack.version.TrimStart('[').Split(',')[0]
        $notices = New-Item -ItemType Directory -Path (Join-Path $app "notices/$($pack.name)-$version")
        $path = $assets.packageFolders.Keys | ForEach-Object {
            Join-Path $_ $pack.name.ToLowerInvariant() $version
        } | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
        foreach ($file in 'LICENSE.txt', 'THIRD-PARTY-NOTICES.TXT') {
            Copy-Item -LiteralPath (Join-Path $path $file) -Destination $notices.FullName
        }
    }
    git archive --format=zip --prefix=civix/ -o (Join-Path $app 'civix-source.zip') HEAD
    if ($LASTEXITCODE -ne 0) { throw 'Creazione archivio dei sorgenti non riuscita.' }
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Install-Civix.ps1') -Destination $stage
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'README.md') -Destination $stage
    $package = "$stage.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($stage, $package)
    Move-Item -LiteralPath $package -Destination $zip -Force
    Write-Host "Pacchetto pronto in $zip"
}
finally {
    Pop-Location
    if (Test-Path -LiteralPath $stage) {
        $resolved = (Resolve-Path -LiteralPath $stage).Path
        if ((Split-Path -Parent $resolved) -eq $artifacts -and (Split-Path -Leaf $resolved) -match '^[a-f0-9]{32}$') {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}
