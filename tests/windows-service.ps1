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
$admin = ConvertTo-SecureString 'root' -AsPlainText -Force

function Invoke-TestPostgres([string] $Sql, [string] $Database = 'postgres') {
    $env:PGPASSWORD = [Net.NetworkCredential]::new('', $admin).Password
    try {
        & "$env:PGBIN\psql.exe" -X -w -qAt -h 127.0.0.1 -U postgres -d $Database -v ON_ERROR_STOP=1 -c $Sql
        if ($LASTEXITCODE) { throw 'PostgreSQL test query failed.' }
    } finally {
        Remove-Item Env:PGPASSWORD
    }
}

function Test-CivixDebug([switch] $FirstStart) {
    $process = [Diagnostics.Process]::new()
    $process.StartInfo.FileName = (Get-Command dotnet.exe).Source
    $process.StartInfo.Arguments = 'run --project src/Civix.Web -c Debug --no-build'
    $database = 'civix_debug'
    if (!$FirstStart) {
        $process.StartInfo.Arguments += ' --no-launch-profile -e DOTNET_ENVIRONMENT=Development -e ASPNETCORE_URLS=http://localhost:5194'
        $database = 'civix_override'
        Invoke-TestPostgres 'CREATE DATABASE civix_override OWNER civix_debug'
        $process.StartInfo.Environment['ConnectionStrings__Civix'] = "Host=127.0.0.1;Database=$database;Username=civix_debug;Password=runner-only"
        $process.StartInfo.Environment['Civix__Storage'] = Join-Path $env:RUNNER_TEMP 'override-files'
    }
    $process.StartInfo.UseShellExecute = $false
    $process.StartInfo.RedirectStandardInput = $true
    $process.StartInfo.RedirectStandardOutput = $true
    try {
        $null = $process.Start()
        $output = $process.StandardOutput.ReadToEndAsync()
        $process.StandardInput.Close()
        $debugPage = curl.exe --retry 20 --retry-delay 1 --retry-all-errors -fsS http://localhost:5194/
        if ($process.HasExited -or ($debugPage -join '') -notmatch 'id="wizard"') {
            throw 'Development must use its own empty database.'
        }
        $migrations = Invoke-TestPostgres 'SELECT count(*) FROM "__EFMigrationsHistory"' $database
        if ([int]$migrations -lt 1) { throw "No migrations applied to $database." }
        if (!$FirstStart -and !(Test-Path -LiteralPath $process.StartInfo.Environment['Civix__Storage'])) {
            throw 'Storage override was ignored.'
        }
        $storage = if ($FirstStart) { Join-Path $env:LOCALAPPDATA 'Civix/Debug/files' }
                   else { $process.StartInfo.Environment['Civix__Storage'] }
        $audit = Get-Content -Raw -LiteralPath (Join-Path $storage 'audit/setup.log')
        if ($audit -notmatch 'token=([A-F0-9]{64})') { throw 'Debug setup code missing.' }
        $code = $Matches[1]
        if (($debugPage -join '').Contains($code)) { throw 'Setup code exposed in the wizard.' }
    } finally {
        if (!$process.HasExited) { $process.Kill($true); $process.WaitForExit() }
        $process.Dispose()
    }
    if (!$output.GetAwaiter().GetResult().Contains("Codice di primo avvio Civix: $code")) {
        throw 'Debug console did not show the current setup code.'
    }
}

$package = Join-Path $env:RUNNER_TEMP 'Civix package'
Expand-Archive -LiteralPath 'artifacts/Civix-win-x64.zip' -DestinationPath $package
$env:TEST_URL = 'http://127.0.0.1:18080'
$env:TEST_ARCHIVE = Join-Path $env:RUNNER_TEMP 'civix-test.json'
$data = Join-Path $env:ProgramData 'Civix'
$config = Join-Path $data 'service.json'

try {
    # Refuse a name collision without changing the existing role or creating a service.
    Invoke-TestPostgres 'CREATE ROLE civix NOLOGIN'
    try {
        & "$package\Install-Civix.ps1" -PostgresPassword $admin -Port 18080 -DatabaseService $postgres
        throw 'Installer accepted an existing role.'
    } catch {
        if ($_.Exception.Message -notlike 'Ruolo o database civix*') { throw }
    }
    if ((Test-Path -LiteralPath $data) -or (Get-Service Civix -ErrorAction SilentlyContinue) -or
        (Invoke-TestPostgres "SELECT rolcanlogin FROM pg_roles WHERE rolname='civix'") -ne 'f' -or
        (Invoke-TestPostgres "SELECT count(*) FROM pg_database WHERE datname='civix'") -ne '0') {
        throw 'Installer modified a conflicting installation.'
    }
    Invoke-TestPostgres 'DROP ROLE civix'

    & "$package\Install-Civix.ps1" -PostgresPassword $admin -Port 18080 -DatabaseService $postgres
    $role = Invoke-TestPostgres @'
SELECT rolcanlogin AND NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole
FROM pg_roles JOIN pg_database ON datdba = pg_roles.oid
WHERE datname='civix' AND rolname='civix'
'@
    if ($role -ne 't') { throw 'Incorrect owner or privileges for civix.' }
    $service = Get-CimInstance Win32_Service -Filter "Name='Civix'"
    if ($service.StartName -ne 'NT SERVICE\Civix' -or $service.StartMode -ne 'Auto') {
        throw 'Unexpected service identity or startup mode.'
    }
    $settings = Get-Content -LiteralPath $config -Raw | ConvertFrom-Json -AsHashtable
    if ($settings.ConnectionStrings.Civix -notmatch 'Username=civix(;|$)' -or
        $settings.ConnectionStrings.Civix -match 'Password=root(;|$)') {
        throw 'Service configuration should only use the dedicated application login.'
    }
    $audit = Join-Path $data 'files/audit/setup.log'
    if ((Get-Content -Raw -LiteralPath $audit) -notmatch 'token=([A-F0-9]{64})') { throw 'Missing setup code.' }
    $env:TEST_SETUP_CODE = $Matches[1]
    node tests/smoke.mjs new
    if ($LASTEXITCODE -ne 0) { throw 'First start failed.' }
    if (!(Get-ChildItem "$data\keys\*.xml") -or !(Get-ChildItem "$data\files" -File)) {
        throw 'Keys or attachments missing.'
    }

    Stop-Service -Name Civix
    if ((Get-Content -Raw -LiteralPath $audit) -match 'token=[A-F0-9]{64}') { throw 'Code retained after setup.' }
    Remove-Item Env:TEST_SETUP_CODE
    Start-Service -Name Civix
    curl.exe --retry 20 --retry-delay 1 --retry-all-errors -fsS "$env:TEST_URL/sorgenti" -o "$env:RUNNER_TEMP\source.zip"
    if ((Get-FileHash "$env:RUNNER_TEMP\source.zip").Hash -ne (Get-FileHash "$package\app\civix-source.zip").Hash) {
        throw 'Unexpected corresponding source.'
    }
    node tests/smoke.mjs restart
    if ($LASTEXITCODE -ne 0) { throw 'Service restart failed.' }
    Get-WinEvent -FilterHashtable @{ LogName = 'Application'; ProviderName = 'Civix' } -MaxEvents 1 |
        Select-Object ProviderName, TimeCreated, Id

    dotnet build Civix.slnx -c Debug
    Invoke-TestPostgres "CREATE ROLE civix_debug LOGIN PASSWORD 'runner-only'"
    Invoke-TestPostgres 'CREATE DATABASE civix_debug OWNER civix_debug'
    dotnet user-secrets set 'ConnectionStrings:Civix' 'Host=127.0.0.1;Database=civix_debug;Username=civix_debug;Password=runner-only' --project src/Civix.Web
    Test-CivixDebug -FirstStart
    Test-CivixDebug
    if ((Get-Service Civix).Status -ne 'Running') { throw 'Windows service was interrupted.' }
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
