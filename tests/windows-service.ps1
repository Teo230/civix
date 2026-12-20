#Requires -Version 7.3
#Requires -RunAsAdministrator
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

# This test changes the disposable runner's PostgreSQL and service configuration.
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') {
    throw 'Run this test only on a fresh GitHub-hosted Windows runner.'
}
$postgres = (Get-Service -Name 'postgresql-x64-*' | Select-Object -First 1).Name
Set-Service -Name $postgres -StartupType Manual
Start-Service -Name $postgres
$password = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
$env:PGPASSWORD = 'root'
"CREATE ROLE civix LOGIN PASSWORD '$password'; CREATE DATABASE civix OWNER civix;" |
    & "$env:PGBIN\psql.exe" -h 127.0.0.1 -U postgres -d postgres -v ON_ERROR_STOP=1
Remove-Item Env:PGPASSWORD

$package = Join-Path $env:RUNNER_TEMP 'Civix package'
Expand-Archive -LiteralPath 'artifacts/Civix-win-x64.zip' -DestinationPath $package
$connection = ConvertTo-SecureString "Host=127.0.0.1;Database=civix;Username=civix;Password=$password" -AsPlainText -Force
$env:TEST_URL = 'http://127.0.0.1:18080'
$env:TEST_ARCHIVE = Join-Path $env:RUNNER_TEMP 'civix-test.json'
$data = Join-Path $env:ProgramData 'Civix'
$config = Join-Path $data 'service.json'

try {
    & "$package\Install-Civix.ps1" -ConnectionString $connection -Port 18080 -DatabaseService $postgres
    $service = Get-CimInstance Win32_Service -Filter "Name='Civix'"
    if ($service.StartName -ne 'NT SERVICE\Civix' -or $service.StartMode -ne 'Auto') {
        throw 'Unexpected service identity or startup mode.'
    }
    $settings = Get-Content -LiteralPath $config -Raw | ConvertFrom-Json -AsHashtable
    $env:CIVIX_SETUP_TOKEN = $settings.Setup.Token
    node tests/smoke.mjs new
    if ($LASTEXITCODE -ne 0) { throw 'First start failed.' }
    if (!(Get-ChildItem "$data\keys\*.xml") -or !(Get-ChildItem "$data\files" -File)) {
        throw 'Keys or attachments missing.'
    }

    Stop-Service -Name Civix
    $settings.Remove('Setup')
    $settings | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $config
    Start-Service -Name Civix
    curl.exe --retry 20 --retry-delay 1 --retry-all-errors -fsS "$env:TEST_URL/sorgenti" -o "$env:RUNNER_TEMP\source.zip"
    if ((Get-FileHash "$env:RUNNER_TEMP\source.zip").Hash -ne (Get-FileHash "$package\app\civix-source.zip").Hash) {
        throw 'Unexpected corresponding source.'
    }
    node tests/smoke.mjs restart
    if ($LASTEXITCODE -ne 0) { throw 'Service restart failed.' }
    Get-WinEvent -FilterHashtable @{ LogName = 'Application'; ProviderName = 'Civix' } -MaxEvents 1 |
        Select-Object ProviderName, TimeCreated, Id
}
catch {
    Get-WinEvent -FilterHashtable @{ LogName = 'Application'; ProviderName = 'Civix','.NET Runtime' } -MaxEvents 5 -ErrorAction SilentlyContinue |
        Format-List ProviderName, Message
    throw
}
finally {
    if (Get-Service -Name Civix -ErrorAction SilentlyContinue) {
        Stop-Service -Name Civix
        Remove-Service -Name Civix
    }
}
