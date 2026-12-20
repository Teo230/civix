#Requires -Version 7.3
#Requires -RunAsAdministrator
[CmdletBinding()]
param(
    [ValidateRange(1, 65535)] [int] $Port = 8080,
    [string] $DatabaseService,
    [securestring] $ConnectionString
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandArgumentPassing = 'Standard'
$PSNativeCommandUseErrorActionPreference = $true
$app = Join-Path $env:ProgramFiles 'Civix'
$data = Join-Path $env:ProgramData 'Civix'
$source = Join-Path $PSScriptRoot 'app'
$exe = Join-Path $app 'Civix.Web.exe'
$settings = Join-Path $data 'service.json'
$account = 'NT SERVICE\Civix'
$url = "http://127.0.0.1:$Port"

if (-not (Test-Path -LiteralPath (Join-Path $source 'Civix.Web.exe') -PathType Leaf)) {
    throw 'Estrai il pacchetto Windows completo prima di avviare lo script.'
}
if ((Get-Service -Name Civix -ErrorAction SilentlyContinue) -or
    (Test-Path -LiteralPath $app) -or (Test-Path -LiteralPath $data)) {
    throw 'Servizio o cartelle Civix già presenti. Consulta la procedura di aggiornamento nel README.'
}
if ($DatabaseService) {
    $postgres = Get-Service -Name $DatabaseService
    if ($postgres.Name -ne $DatabaseService -or $postgres.StartType -eq 'Disabled') {
        throw 'Specifica il nome esatto di un servizio PostgreSQL abilitato.'
    }
}
if (-not $ConnectionString) {
    $ConnectionString = Read-Host 'Stringa di connessione PostgreSQL (Npgsql)' -AsSecureString
}
if ($ConnectionString.Length -eq 0) { throw 'Stringa di connessione mancante.' }

# Reserve the directory and restrict it before writing any secrets.
New-Item -ItemType Directory -Path $data | Out-Null
& icacls.exe $data '/inheritance:r' '/grant:r' '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-544:(OI)(CI)F'
if ($LASTEXITCODE -ne 0) { throw 'Impossibile proteggere la cartella dati.' }
Copy-Item -LiteralPath $source -Destination $app -Recurse
if (-not [Diagnostics.EventLog]::SourceExists('Civix')) {
    [Diagnostics.EventLog]::CreateEventSource('Civix', 'Application')
}

# No credentials on the service command line. Enable automatic startup only after provisioning.
$arguments = @('create', 'Civix', 'binPath=', ('"' + $exe + '"'), 'obj=', $account, 'start=', 'demand')
if ($DatabaseService) { $arguments += @('depend=', $DatabaseService) }
& sc.exe @arguments
if ($LASTEXITCODE -ne 0) { throw 'Registrazione del servizio non riuscita.' }
& icacls.exe $app '/grant:r' "$($account):(OI)(CI)RX"
if ($LASTEXITCODE -ne 0) { throw 'Impossibile assegnare i permessi di esecuzione.' }
& icacls.exe $data '/grant:r' "$($account):(OI)(CI)RX"
if ($LASTEXITCODE -ne 0) { throw 'Impossibile assegnare i permessi di lettura.' }
foreach ($name in 'files', 'keys') {
    $folder = New-Item -ItemType Directory -Path (Join-Path $data $name)
    & icacls.exe $folder.FullName '/grant:r' "$($account):(OI)(CI)M"
    if ($LASTEXITCODE -ne 0) { throw "Impossibile assegnare i permessi per $name." }
}
@{
    Urls = $url
    ConnectionStrings = @{ Civix = [Net.NetworkCredential]::new('', $ConnectionString).Password }
    Setup = @{ Token = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32)) }
    Logging = @{ EventLog = @{ LogLevel = @{ Default = 'Warning'; 'Civix.Web' = 'Information' } } }
} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $settings -Encoding utf8NoBOM

& sc.exe config Civix start= delayed-auto
if ($LASTEXITCODE -ne 0) { throw "Impossibile configurare l'avvio automatico." }
Start-Service -Name Civix
for ($i = 0; $i -lt 60; $i++) {
    if ((Get-Service -Name Civix).Status -eq 'Stopped') { break }
    try {
        $response = Invoke-WebRequest -Uri "$url/licenza" -TimeoutSec 3 -NoProxy
        if ($response.Content -match 'GNU AFFERO GENERAL PUBLIC LICENSE') {
            Write-Host "Civix attivo su $url. Il codice di primo avvio è in Setup.Token nel file $settings."
            return
        }
    } catch [System.Net.Http.HttpRequestException], [System.Threading.Tasks.TaskCanceledException] { }
    Start-Sleep -Seconds 1
}
throw "Civix non risponde. Controlla $settings e il registro Applicazione di Windows."
