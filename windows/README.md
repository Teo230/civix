# Civix come servizio Windows

Scarica **Civix-win-x64.zip** dagli allegati della [release](https://github.com/Teo230/civix/releases) a partire dalla 0.2.0. Il pacchetto x64 include ASP.NET Core, .NET 10 e il driver PostgreSQL. Servono Windows x64, PowerShell 7.3 o successivo (`pwsh`) e un server PostgreSQL in esecuzione. Il servizio funziona senza Docker e IIS. Per il primo avvio usa dati fittizi.

## Preparare il pacchetto dai sorgenti

Se hai già lo ZIP passa all’installazione. Da un checkout Git pulito della revisione scelta, con SDK .NET 10 e Git installati, esegui nella radice di Civix

```powershell
.\windows\Publish-Windows.ps1
```

Trovi `Civix-win-x64.zip` in `artifacts`. Contiene la cartella `app`, i sorgenti della revisione, le licenze, questa guida e lo script di installazione. Rigenera il pacchetto per aggiornare anche il runtime incluso.

## Installazione

1. Per una nuova installazione verifica che PostgreSQL locale sia attivo e che l’utente `postgres` possa creare ruoli e database. Lo script si collega a `127.0.0.1:5432` sul database di manutenzione `postgres`. Non occorre preparare il database Civix né installare `psql`.
2. Estrai lo ZIP in una cartella temporanea. Apri **PowerShell 7 come amministratore**, entra nella cartella estratta ed esegui

```powershell
.\Install-Civix.ps1
```

3. Inserisci la password di `postgres` alla richiesta con input nascosto. Lo script crea l’utente PostgreSQL `civix` con una password casuale e il database `civix` di sua proprietà. Il servizio usa questo nuovo account senza privilegi di superutente. Se uno dei nomi è già occupato, lo script si ferma senza sovrascrivere dati o cambiare password. In tal caso verifica l’istanza scelta o segui la procedura per un database esistente.
4. Su un database vuoto il servizio genera il codice di installazione al primo avvio. Leggi il valore dopo `token=` dal registro di audit sul server, in una console amministrativa.

```powershell
Get-Content "$env:ProgramData\Civix\files\audit\setup.log"
```

5. Apri [Civix](http://127.0.0.1:8080), inserisci il codice e configura amministratore e associazione. Il codice resta valido dopo un riavvio a wizard incompleto e viene oscurato nel registro alla creazione dell’amministratore. Proteggi anche le copie del registro. Se il database è già configurato accedi direttamente.
6. Per ripristinare un archivio dopo il primo accesso, apri **Archivio configurazione**, esporta una copia della configurazione, seleziona l’archivio JSON e conferma **Ripristina configurazione**. Gli account e le password rimangono invariati.

La password di `postgres` serve solo durante la creazione. Lo script salva la stringa di connessione dell’utente dedicato in chiaro in `%ProgramData%\Civix\service.json`, leggibile da amministratori, SYSTEM e servizio. Proteggi anche le copie del file.

### Porte e dipendenza dal servizio PostgreSQL

Per far attendere a Civix l’avvio di PostgreSQL a ogni riavvio di Windows, specifica il nome del servizio locale. Puoi identificarlo con `Get-Service -Name 'postgresql*'`. Per esempio con PostgreSQL 19 esegui al punto 2

```powershell
.\Install-Civix.ps1 -DatabaseService postgresql-x64-19
```

Il parametro `-PostgresPort` cambia la porta di PostgreSQL. Il parametro `-Port` cambia la porta web di Civix. Per le installazioni automatiche puoi passare la password di `postgres` come `SecureString` con `-PostgresPassword`.

### Database esistente o remoto

Per usare un database già predisposto, esegui questi comandi al posto dei punti 2 e 3. Inserisci una stringa Npgsql per un utente dedicato con i permessi necessari alle migrazioni, ad esempio `Host=127.0.0.1;Port=5432;Database=civix;Username=civix;Password=PASSWORD_DA_SOSTITUIRE`.

```powershell
$connection = Read-Host 'Stringa di connessione Npgsql' -AsSecureString
.\Install-Civix.ps1 -ConnectionString $connection
```

Questa modalità salta la creazione del ruolo e del database. Le migrazioni di Civix si applicano comunque all’avvio. Per un server remoto ometti `-DatabaseService`.

## Gestione

Il servizio **Civix** parte automaticamente con avvio ritardato e usa l’account virtuale `NT SERVICE\Civix`. Il programma risiede in `%ProgramFiles%\Civix`. Le cartelle `files` e `keys` in `%ProgramData%\Civix` contengono allegati e chiavi di protezione dei dati. Le chiavi sono protette con DPAPI della macchina. Mantieni i permessi impostati dallo script. Non usare gli stessi dati da due istanze contemporaneamente.

```powershell
Get-Service -Name Civix
Get-WinEvent -FilterHashtable @{ LogName = 'Application'; ProviderName = 'Civix' } -MaxEvents 10
Stop-Service -Name Civix
Start-Service -Name Civix
```

Puoi anche usare `services.msc`. Se il servizio si arresta, controlla il registro Applicazione, la connessione PostgreSQL, i permessi delle cartelle e la porta. Correggi `service.json` e riavvia. Per impostazione iniziale Civix ascolta solo su loopback. Per gli altri dispositivi configura un reverse proxy HTTPS con WebSocket verso l’indirizzo locale. Il servizio imposta automaticamente il flag Secure sui cookie delle richieste HTTPS. Configura il proxy locale su loopback per sostituire l’intestazione `X-Forwarded-Proto` con lo schema effettivo della richiesta.

## Aggiornamento e rimozione

Prima di aggiornare arresta il servizio e conserva una copia coerente del database e di `%ProgramData%\Civix`. Rinomina la vecchia cartella del programma, copia la cartella `app` del nuovo pacchetto in `%ProgramFiles%\Civix` e verifica i permessi di lettura ed esecuzione per `NT SERVICE\Civix`. Avvia il servizio e controlla **Diagnostica**. All’avvio vengono applicate le migrazioni. L’installatore rifiuta di sovrascrivere una configurazione esistente.

Per rimuovere soltanto la registrazione del servizio esegui da PowerShell amministrativo

```powershell
Stop-Service -Name Civix
Remove-Service -Name Civix
```

I binari, la configurazione, il database, gli allegati e le chiavi restano sul server. L’installatore è destinato alle installazioni nuove.

## Collaudo

Il job `windows-service` di GitHub Actions esegue `tests/windows-service.ps1` su una macchina Windows temporanea. Controlla il rifiuto di un ruolo preesistente, la creazione del database, il proprietario e i privilegi dell’utente. Verifica anche il primo avvio, il riavvio senza codice, la persistenza e l’accesso dal browser. Il test usa un database dedicato e rimuove il servizio alla fine.
