# Civix come servizio Windows

Il pacchetto x64 include ASP.NET Core e .NET 10. Servono Windows x64, PowerShell 7.3 o successivo (`pwsh`) e un database PostgreSQL raggiungibile. Il servizio funziona senza Docker e IIS. Per il primo avvio usa dati fittizi.

## Preparare il pacchetto dai sorgenti

Se hai già lo ZIP passa all’installazione. Da un checkout Git pulito della revisione scelta, con SDK .NET 10 e Git installati, esegui nella radice di Civix

```powershell
.\windows\Publish-Windows.ps1
```

Trovi `Civix-win-x64.zip` in `artifacts`. Contiene la cartella `app`, i sorgenti della revisione, le licenze, questa guida e lo script di installazione. Rigenera il pacchetto per aggiornare anche il runtime incluso.

## Installazione

1. Crea in PostgreSQL un database dedicato e un ruolo di accesso che ne sia proprietario. Il ruolo deve poter creare e modificare lo schema. Puoi usare PostgreSQL locale o remoto. Verifica che il database sia raggiungibile prima di proseguire.
2. Estrai lo ZIP in una cartella temporanea. Apri **PowerShell 7 come amministratore**, entra nella cartella estratta ed esegui

```powershell
.\Install-Civix.ps1
```

3. Alla richiesta inserisci la stringa di connessione Npgsql. Il testo rimane nascosto. Un esempio da adattare è `Host=127.0.0.1;Port=5432;Database=civix;Username=civix;Password=PASSWORD_DA_SOSTITUIRE`. Lo script conserva la stringa in chiaro in `%ProgramData%\Civix\service.json`, leggibile da amministratori, SYSTEM e servizio. Proteggi anche le copie del file.
4. Per vedere solo il codice iniziale nella console amministrativa esegui

```powershell
$config = Join-Path $env:ProgramData 'Civix\service.json'
(Get-Content -LiteralPath $config -Raw | ConvertFrom-Json).Setup.Token
```

5. Apri [Civix](http://127.0.0.1:8080), scegli nuova installazione o ripristino della configurazione e usa il codice appena letto. Su un database Civix già configurato accedi direttamente con le credenziali esistenti. Dopo il primo accesso rimuovi il codice e verifica il riavvio.

```powershell
$settings = Get-Content -LiteralPath $config -Raw | ConvertFrom-Json -AsHashtable
$settings.Remove('Setup')
$settings | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $config
Restart-Service -Name Civix
```

Per una porta diversa o per attendere un servizio PostgreSQL locale, usa ad esempio `.\Install-Civix.ps1 -Port 8090 -DatabaseService postgresql-x64-17` al posto del comando del punto 2. Trova il nome effettivo con `Get-Service -Name 'postgresql*'`. Il parametro è facoltativo. Con un database remoto omettilo.

## Gestione

Il servizio **Civix** parte automaticamente con avvio ritardato e usa l’account virtuale `NT SERVICE\Civix`. Il programma risiede in `%ProgramFiles%\Civix`. Le cartelle `files` e `keys` in `%ProgramData%\Civix` contengono allegati e chiavi di protezione dei dati. Le chiavi sono protette con DPAPI della macchina. Mantieni i permessi impostati dallo script. Non usare gli stessi dati da due istanze contemporaneamente.

```powershell
Get-Service -Name Civix
Get-WinEvent -FilterHashtable @{ LogName = 'Application'; ProviderName = 'Civix' } -MaxEvents 10
Stop-Service -Name Civix
Start-Service -Name Civix
```

Puoi anche usare `services.msc`. Se il servizio si arresta, controlla il registro Applicazione, la connessione PostgreSQL, i permessi delle cartelle e la porta. Correggi `service.json` e riavvia. Per impostazione iniziale Civix ascolta solo su loopback. Per gli altri dispositivi configura un reverse proxy HTTPS con WebSocket verso l’indirizzo locale. In `service.json` puoi impostare `Civix.SecureCookies` a `true` nella sezione `Civix` se accedi soltanto tramite HTTPS.

## Aggiornamento e rimozione

Prima di aggiornare arresta il servizio e conserva una copia coerente del database e di `%ProgramData%\Civix`. Rinomina la vecchia cartella del programma, copia la cartella `app` del nuovo pacchetto in `%ProgramFiles%\Civix` e verifica i permessi di lettura ed esecuzione per `NT SERVICE\Civix`. Avvia il servizio e controlla **Diagnostica**. All’avvio vengono applicate le migrazioni. L’installatore rifiuta di sovrascrivere una configurazione esistente.

Per rimuovere soltanto la registrazione del servizio esegui da PowerShell amministrativo

```powershell
Stop-Service -Name Civix
Remove-Service -Name Civix
```

I binari, la configurazione, il database, gli allegati e le chiavi restano sul server. L’installatore è destinato alle installazioni nuove.

## Collaudo

Il job `windows-service` di GitHub Actions esegue `tests/windows-service.ps1` su una macchina Windows temporanea. Controlla la creazione del servizio, il primo avvio, il riavvio senza codice, la persistenza e l’accesso dal browser. Il test usa un database dedicato e rimuove il servizio alla fine.
