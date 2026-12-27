# Civix

**Civix è un gestionale self-hosted per le associazioni di volontariato di Protezione Civile.** Ogni installazione è dedicata a una sola associazione. La [0.4.0](docs/release-notes/0.4.0.md) aggiunge sedi, incarichi, anagrafica, tessere PDF e importazione ed esportazione CSV ed Excel. Per le prove usa solo dati fittizi.

Chi può partecipare alla prossima esercitazione? Quali attrezzature sono disponibili? Quali corsi hanno seguito i volontari?

Civix nasce per aiutare chi coordina l’associazione a trovare queste risposte in un unico posto, dalla gestione quotidiana alla preparazione delle attività sul territorio.

[Demo online](https://civix-demo.teo230-homelab.dev/) **solo su invito Cloudflare** · [Consulta la roadmap](ROADMAP.md) · [Wiki](https://github.com/Teo230/civix/wiki) · [Progetto GitHub](https://github.com/Teo230/civix/projects)

## Licenza e comunità

Copyright © 2026 Teo230 e contributori di Civix.

Il codice originale di Civix è distribuito con la **GNU Affero General Public License, esclusivamente versione 3** (SPDX `AGPL-3.0-only`). È possibile usarlo, modificarlo e ridistribuirlo secondo il [testo integrale della licenza](LICENSE). Civix viene fornito senza garanzie nei limiti previsti dalla legge. Restano valide le [licenze dei componenti di terzi](THIRD-PARTY-NOTICES.md).

La distribuzione ufficiale è gratuita. Sono consentiti hosting e assistenza a pagamento. Se modifichi Civix e lo rendi accessibile in rete, offri in modo evidente a tutti gli utenti remoti l’accesso gratuito ai sorgenti corrispondenti della tua versione, come previsto dalla sezione 13. Per distribuire copie modificate rispetta anche gli obblighi di attribuzione, indicazione delle modifiche, licenza e disponibilità del sorgente delle sezioni 4–6.

[Manifesto](MANIFESTO.md) · [Governance](GOVERNANCE.md) · [Nome e logo](TRADEMARK.md) · [Contribuire](CONTRIBUTING.md) · [Codice di condotta](CODE_OF_CONDUCT.md) · [Segnalare una vulnerabilità](SECURITY.md)

## Funzionalità previste

| Area | Come aiuta l’associazione |
| --- | --- |
| **Anagrafica del personale** | Raccogli e aggiorna i dati e i recapiti dei volontari. |
| **Materiali e attrezzature** | Tieni aggiornato l’inventario e verifica quali dotazioni sono disponibili. |
| **Attività** | Organizza servizi, esercitazioni ed eventi e tieni traccia delle partecipazioni. |
| **Formazione** | Registra i corsi e consulta il percorso formativo di ciascun volontario. |
| **Meteo e allerte** | Consulta le previsioni e verifica le allerte ufficiali per pianificare le attività. |

## Esempio d’uso previsto

Per preparare un’esercitazione, il coordinatore consulta i percorsi formativi dei volontari, individua le persone da coinvolgere e verifica le dotazioni disponibili. Prima dell’uscita, controlla le previsioni e le allerte relative alla zona. Al termine, registra le presenze.

In una piccola associazione, una sola persona può seguire l’intera organizzazione. In una realtà più grande, i responsabili della formazione, del magazzino e delle attività possono fare riferimento alle stesse informazioni.

## Installazione come servizio Windows

A partire dalla 0.2.0 scarica `Civix-win-x64.zip` dagli allegati della [release](https://github.com/Teo230/civix/releases) per installare Civix come servizio ad avvio automatico. Con PostgreSQL locale già attivo, lo script PowerShell chiede la password di `postgres` e crea automaticamente il database e l’utente `civix`. Puoi anche usare un database esistente o remoto. Consulta la [guida Windows](windows/README.md) per preparare il pacchetto con il runtime .NET incluso, installarlo, aggiornarlo e rimuoverlo.

## Installazione su Linux AMD64 e ARM64

Per provare la 0.4.0 dal checkout usa il [Compose dei sorgenti](compose.yaml) con `docker compose up -d --build` e il file `.env` descritto sotto. Per installare la precedente versione pubblicata usa Docker Engine e Docker Compose v2 su un server dedicato alle prove. Scarica [compose.yaml della 0.2.0](https://github.com/Teo230/civix/releases/download/0.2.0/compose.yaml) in una cartella vuota. Apri un terminale in quella cartella ed esegui

```bash
umask 077
test ! -e .env && printf 'CIVIX_VERSION=0.2.0\nCIVIX_DB_PASSWORD=%s\n' "$(openssl rand -hex 32)" > .env
docker compose up -d --pull always
docker compose ps
```

Il file di distribuzione deriva da [compose.image.yaml](compose.image.yaml) e usa `ghcr.io/teo230/civix`. Senza `CIVIX_VERSION` segue il tag `latest`. Per compilare dai sorgenti usa il [Compose del repository](compose.yaml) e `docker compose up -d --build` dalla radice del checkout con lo stesso `.env`. Per passare dalla demo 0.1.x sostituisci il vecchio Compose e prepara il file di configurazione. La demo non conteneva dati associativi da migrare.

### Primo avvio

Lascia l’applicazione su loopback fino al completamento del wizard. Su un database vuoto il servizio genera un codice monouso. Leggi il valore dopo `token=` nel registro di audit locale con un account autorizzato sul server.

```sh
docker compose exec -T web cat /data/files/audit/setup.log
```

1. Apri [Civix](http://127.0.0.1:8080) sul server e inserisci il codice.
2. Crea il primo amministratore con email e password (12–128 caratteri) e inserisci la denominazione dell’associazione. **Amministratore** è obbligatorio e permanente. Civix crea anche cinque ruoli predefiniti e modificabili, Coordinatore, Consigliere, Contabile, Caposquadra e Volontario.
3. Imposta intestazione, colore, logo e favicon. Puoi aggiornare l’identità visiva anche dopo l’accesso in **Identità visiva**. Le immagini sono pubbliche, in formato PNG, al massimo 1 MiB ciascuna.
4. Accedi e verifica **Diagnostica**. Solo ora esponi il servizio agli utenti.

Il codice resta valido dopo un riavvio fino alla creazione del primo amministratore. Il servizio lo oscura nel registro a configurazione conclusa. L’audit risiede in `audit/setup.log` dentro la cartella degli allegati. Proteggi questa cartella e le sue copie. I log ordinari indicano il percorso. Mantieni `CIVIX_DB_PASSWORD` in `.env` fuori da Git. Compose la usa per PostgreSQL e per costruire la stringa di connessione. Usa il formato esadecimale dell’esempio.

### Associazione e anagrafica nella 0.4.0

In **Associazione** registra i dati legali. Apri **Sedi** per le sedi e i depositi e **Il Direttivo** per le nomine. I mandati conservano lo storico e i documenti senza cambiare i permessi. In **Volontari → Campi e stati** configura gli stati, i campi e il formato delle matricole. Crea una scheda oppure importa un elenco CSV o XLSX. Controlla l’anteprima prima della conferma. Da ogni scheda puoi scaricare la tessera PDF.

In **Il mio profilo** puoi chiedere la modifica dei dati personali. L’amministratore trova le richieste nella Panoramica e in cima all’elenco dei volontari. Per esportare le schede abilita il permesso di esportazione in **Ruoli e permessi** e seleziona le colonne autorizzate.

Prima di aggiornare dalla 0.3.0 conserva una copia completa di database, file, chiavi e configurazione. Al primo avvio la migrazione assegna le matricole e imposta gli stati delle schede esistenti su **Da verificare**. Consulta la [guida della 0.4.0](docs/release-notes/0.4.0.md) per migrazione, limiti dei file e verifiche.

### Accessi e permessi

In alternativa al wizard imposta insieme `CIVIX_ADMIN_EMAIL`, `CIVIX_ADMIN_PASSWORD` e `CIVIX_ASSOCIATION_NAME` nel processo web prima del primo avvio. Valgono gli stessi limiti del wizard. Se manca un valore su database vuoto, l’avvio fallisce. Con un’associazione esistente il servizio ignora le tre variabili. Rimuovile dopo la configurazione. In Compose passale esplicitamente al servizio web tramite un override privato.

La **Panoramica** mostra la data, i riepiloghi e le azioni rapide. Gli amministratori vedono le richieste da esaminare, le schede da verificare e le prossime scadenze dei mandati. Gli altri utenti trovano i recapiti autorizzati e lo stato della propria richiesta. Sul computer usa il menu laterale. Su tablet e smartphone apri il menu in alto a destra. Premi Esc per chiuderlo con la tastiera.

Se sei amministratore e hai una scheda senza account, apri **Volontari → Volontari e accessi**, seleziona **La mia scheda** e premi **Associa al mio account**. Se manca la scheda, creala prima. Il collegamento conserva email, password e ruoli.

In **Volontari** cerca per nome, matricola o squadra e filtra per stato operativo. Seleziona un nome per consultare i dati, lo storico e la tessera. Apri **Modifica anagrafica** per aggiornare la scheda. Chi non amministra Civix trova sotto **Volontari** i recapiti autorizzati e il filtro per squadra. In **Sistema → Ruoli e permessi** confronta i permessi nella tabella e scegli **Modifica** sulla riga del ruolo. Nelle finestre di dialogo premi **Chiudi** o Esc per scartare le modifiche non salvate. Le tabelle scorrono orizzontalmente sugli schermi stretti.

In **Sistema** trovi identità visiva, ruoli e permessi, autenticazione, archivio e diagnostica. In fondo al menu scegli il tema o seleziona il tuo nome per aprire **Il mio profilo**, modificare il nome visualizzato e scaricare i dati personali in JSON. Se il tuo ruolo consente la modifica del recapito personale, puoi proporre il nuovo telefono alla segreteria.

In **Volontari e accessi** crea una scheda, premi **Invita**, assegna uno o più ruoli e genera un invito. Per gli account esistenti usa **Gestisci**. Comunica il codice in privato. Il destinatario apre **Imposta password con un codice** entro 30 minuti. Per il recupero del primo amministratore esegui sul server `docker compose exec -T web dotnet Civix.Web.dll --recover-admin email@example.org` sostituendo l’email. Usa il codice con la stessa procedura. Ogni reset, anche da server, revoca le sessioni e sospende l’accesso locale e federato finché il titolare imposta la nuova password. Se il codice scade ripeti il recupero. Evita di condividere l’output.

Consulta la [guida della versione](docs/release-notes/0.3.0.md) per criteri di accesso, OpenID Connect, esportazioni e verifiche.

### Rete e PWA

- **LAN** — Per impostazione iniziale la porta 8080 risponde su loopback. Per la sola rete interna imposta `CIVIX_BIND` sull’IP privato del server e `CIVIX_PORT` sulla porta desiderata. Esegui `docker compose up -d`. Per inserire credenziali da altri dispositivi usa HTTPS.
- **Reverse proxy** — Sullo stesso host lascia il binding locale. Configura un nome DNS, un certificato attendibile e il proxy dell’intera origine verso `http://127.0.0.1:8080`, inclusi WebSocket e richieste a `/_blazor`. I cookie seguono lo schema della richiesta ricevuta da Civix. Con un proxy locale su loopback inoltra `X-Forwarded-Proto` sostituendo l’eventuale intestazione ricevuta dal client. Per un proxy esterno o in un altro container usa HTTPS anche verso Civix oppure configura il proxy attendibile in ASP.NET Core.
- **Cloudflare Tunnel** — Se il connettore gira sull’host, indirizza il nome HTTPS del tunnel all’origine locale indicata sopra. Se gira in Docker, collega il connettore alla rete privata di Civix e usa `http://web:8080`. Limita gli utenti ammessi a monte e mantieni il login Civix.
- **VPN** — Usa il nome DNS interno del reverse proxy e limita l’accesso alla rete VPN. Se il proxy è su un altro nodo, associa la porta web all’indirizzo VPN del server. PostgreSQL non pubblica porte sull’host.
- **Smartphone** — Apri l’origine HTTPS nel browser e scegli l’installazione dell’app o l’aggiunta alla schermata Home. Trovi le azioni rapide nella Panoramica e il menu in alto a destra. Il tema automatico segue il sistema. Il service worker richiede la rete e non archivia pagine e allegati offline.

### Gestione e ripristino

```bash
docker compose logs --tail=100 web db
docker compose down
docker compose up -d
```

Il volume `postgres` contiene dati e pianificazioni, `attachments` i file e `keys` le chiavi ASP.NET Core. Evita `down -v` sulle installazioni da conservare. All’avvio EF Core applica le migrazioni. Prima di aggiornare conserva una copia coerente dei tre volumi a servizi fermi e del file di configurazione. **Diagnostica** mostra lo stato dei servizi, la verifica periodica di integrità degli allegati e gli ultimi 50 eventi operativi inviati dal processo web a Docker. Il pannello non richiede il socket Docker. Se il server non parte, consulta i log da terminale.

Da **Ruoli e permessi** puoi aggiungere, rinominare o eliminare i ruoli facoltativi. Ogni ruolo ha un identificativo stabile. La rinomina conserva le assegnazioni. Prima di eliminare un ruolo riassegna gli account che lo usano. Amministratore resta obbligatorio e non può essere rinominato.

Al primo avvio dopo la 0.2.0 la migrazione `StableRoleIds` associa gli account esistenti ai nuovi identificativi tramite il nome precedente. Esegui un backup del database prima di aggiornare. Gli archivi JSON versione 1 continuano a identificare i ruoli per nome. Dopo una rinomina esporta un nuovo archivio. Il ripristino di un archivio precedente viene rifiutato se rimuoverebbe un ruolo assegnato.

Da **Archivio configurazione → Esporta configurazione** salva l’archivio JSON. Dopo il primo avvio, accedi come amministratore e apri **Archivio configurazione**. Esporta prima la configurazione corrente, seleziona il JSON Civix (max 3 MiB), conferma la sostituzione e scegli **Ripristina configurazione**. L’importazione sostituisce identità, immagini, nomi dei ruoli e pianificazione. Il JSON esclude le schede, le impostazioni anagrafiche, le sedi, i mandati, i permessi, il provider e i criteri di accesso. Gli account e le password restano invariati. Un archivio che rimuoverebbe un ruolo assegnato viene rifiutato. Per un backup completo conserva anche database, allegati e chiavi.

## Distribuzione Docker

Dall’introduzione della licenza, ogni nuova immagine ufficiale include il testo della licenza, gli avvisi di terzi e un archivio ZIP del commit usato per compilarla. Le release precedenti fino alla 0.1.3 restano invariate. Le nuove release allegano `civix-source.zip`, `LICENSE` e `THIRD-PARTY-NOTICES.md` insieme a `compose.yaml` e, dalla 0.2.0, `Civix-win-x64.zip`. Il tag `latest` può cambiare nel tempo. Per identificare i sorgenti usa la revisione dell’immagine effettivamente installata.

Nel piè di pagina apri **Codice sorgente**, **AGPL-3.0-only** e **Licenze di terzi**. Puoi controllare anche da terminale, adattando l’indirizzo alla tua installazione.

```sh
docker inspect --format '{{json .Config.Labels}}' "$(docker compose ps -q web)"
curl -fsS http://127.0.0.1:8080/sorgenti -o civix-source.zip
unzip -t civix-source.zip
curl -fsS http://127.0.0.1:8080/licenza
curl -fsS http://127.0.0.1:8080/attribuzioni
```

### Pubblicare una build derivata

1. Conserva licenze e attribuzioni, identifica il tuo progetto e indica modifiche e date. Includi il codice necessario per generare, installare ed eseguire la versione distribuita, con gli script pertinenti. Tieni fuori dati degli utenti, chiavi e segreti.
2. Usa un checkout pulito della revisione da distribuire. Prima della build prepara l’archivio come nel [workflow](.github/workflows/demo.yml). Esegui i comandi seguenti dalla radice con una shell POSIX. Aggiorna l’URL del repository e la versione per la tua distribuzione.

```sh
mkdir -p src/Civix.Web/Distribution
git archive --format=zip --prefix=civix/ -o src/Civix.Web/Distribution/civix-source.zip HEAD
docker build --label "org.opencontainers.image.source=https://github.com/OWNER/REPOSITORY" \
  --label "org.opencontainers.image.revision=$(git rev-parse HEAD)" \
  --label "org.opencontainers.image.version=sha-$(git rev-parse --short=12 HEAD)" \
  -t civix-local .
```

3. Rigenera il file ignorato da Git a ogni modifica. Verifica che il download sia possibile anche senza permessi amministrativi e coincida con l’archivio di build. Accanto al download dell’immagine indica come ottenere i sorgenti corrispondenti senza costi aggiuntivi.

Senza archivio una build locale rimanda al repository Civix. Includi sempre lo ZIP dei sorgenti esatti nelle build distribuite.

## Sviluppo locale

### Struttura della solution

La struttura segue le [linee guida di CleanArchitectureWithBlazorServer](https://github.com/neozhu/CleanArchitectureWithBlazorServer/blob/main/AGENTS.md). Civix mantiene .NET 10, il proprio host Blazor Server, la libreria Razor condivisa e il solo provider PostgreSQL.

| Progetto | Responsabilità |
| --- | --- |
| Civix.Domain | Entità e regole condivise, senza dipendenze da altri progetti |
| Civix.Application | Casi d’uso, DTO e interfacce organizzati per funzionalità |
| Civix.Infrastructure | PostgreSQL, persistenza EF, autenticazione, allegati, audit e servizi in background |
| Civix.Migrators.PostgreSQL | Migrazioni e snapshot EF Core |
| Civix.Web | Avvio, composizione dei servizi, pagine Blazor ed endpoint HTTP |
| Civix.UI | Componenti Razor condivisi e risorse grafiche |
| Civix.Web.Tests | Verifica del flusso OpenID Connect con provider simulato in memoria |

Esegui `dotnet test Civix.slnx` per verificare le regole di dominio, i casi d’uso e la corrispondenza tra modello e migrazioni senza collegarti al database. Vedi [AGENTS.md](AGENTS.md) e [civix-development](.agents/skills/civix-development/SKILL.md) per le convenzioni di sviluppo e formattazione.

### Configurazione

[appsettings.json](src/Civix.Web/appsettings.json) elenca i parametri di Civix. [appsettings.Development.json](src/Civix.Web/appsettings.Development.json) seleziona PostgreSQL su `127.0.0.1:5432`, database e ruolo `civix_debug`. I profili `http` e `https` impostano `Development`. La scelta dell’ambiente è indipendente da `-c Debug` e `-c Release`.

| Chiavi | Uso |
| --- | --- |
| `ConnectionStrings:Civix` | Stringa di connessione Npgsql completa. In Docker corrisponde a `ConnectionStrings__Civix`. |
| `Civix:Storage` | Directory degli allegati. Con `null` usa la cartella dati locale `Civix/Debug/files` in sviluppo, `%ProgramData%\Civix\files` come servizio Windows o `files` accanto all’eseguibile negli altri casi. Compose imposta `/data/files`. |
| `AllowedHosts`, `Logging` | Host ammessi e livelli dei log. Gli indirizzi di ascolto sono definiti dai profili, dal container o da `service.json` su Windows. |

### Debug in Visual Studio o da terminale

Servono .NET 10 e PostgreSQL. Solo per un database nuovo, crea il ruolo e il database con gli strumenti PostgreSQL.

```sh
createuser -h 127.0.0.1 -U postgres --pwprompt civix_debug
createdb -h 127.0.0.1 -U postgres -O civix_debug civix_debug
```

Dalla radice imposta la stringa completa negli User Secrets di **Civix.Web**. Sostituisci il segnaposto oppure usa **Gestisci segreti utente** in Visual Studio. Il valore locale sostituisce l’intera stringa in `appsettings.Development.json`. Gli User Secrets sono in chiaro e fuori dal repository.

```sh
dotnet user-secrets set "ConnectionStrings:Civix" "Host=127.0.0.1;Port=5432;Database=civix_debug;Username=civix_debug;Password=<password>" --project src/Civix.Web
dotnet run --project src/Civix.Web -c Debug
```

In Visual Studio apri `Civix.slnx`, scegli **Civix.Web**, **Debug**, profilo **http** o **https** e premi **F5**. Civix applica le migrazioni all’avvio. Con ambiente **Development**, sia in Debug sia in Release, copia dalla console il **Codice di primo avvio Civix** e inseriscilo nel [wizard](http://localhost:5194). Il codice viene mostrato a ogni avvio fino alla creazione del primo amministratore. Evita di condividere l’output della console durante questa fase.

Il servizio Windows e gli ambienti diversi da Development scrivono il codice solo nel [registro di audit](#primo-avvio). Per leggerlo in sviluppo su Windows usa PowerShell.

```powershell
Get-Content "$env:LOCALAPPDATA\Civix\Debug\files\audit\setup.log"
```

Per avviare senza profilo e specificare l’ambiente da terminale

```sh
dotnet run --project src/Civix.Web --no-launch-profile -e DOTNET_ENVIRONMENT=Development -e ASPNETCORE_URLS=http://localhost:5194
```

Le variabili d’ambiente e gli argomenti da riga di comando prevalgono sugli User Secrets e sui file JSON. Verifica l’eventuale `ConnectionStrings__Civix` ereditata dalla shell prima dell’avvio. Per generare una migrazione usa dotnet-ef 10 dalla radice.

```sh
dotnet ef migrations add Nome -p src/Migrators/Civix.Migrators.PostgreSQL -s src/Civix.Web -c CivixDb -o Migrations
```

### Prova ripetibile 0.4.0

Esegui `dotnet test Civix.slnx -c Release`. Per includere il test di migrazione e revoca imposta `CIVIX_TEST_POSTGRES` con una stringa Npgsql per un database di prova dove puoi creare schemi. Il test usa uno schema temporaneo con nome casuale, verifica la migrazione dalla 0.2.0 passando per schede della 0.3.0, l’assegnazione delle matricole e lo storico, quindi rimuove solo quello schema. Senza la variabile il test viene saltato. Il job `tests` di GitHub Actions lo esegue con PostgreSQL 17.

Con Bash esegui `bash tests/release-version.sh` per controllare la numerazione delle release. Il workflow della demo usa la versione del progetto web come base della serie e incrementa la patch per i push successivi su `main`.

Su Linux con Docker, Compose v2, Bash, Node.js 22+, npm, OpenSSL e curl esegui

```bash
(cd tests && npm ci --ignore-scripts && npx playwright install --with-deps --no-shell chromium)
bash tests/compose.sh
```

La [verifica automatica](.github/workflows/verify.yml) usa runner nativi AMD64 e ARM64. Lo [script](tests/compose.sh) crea progetti isolati sulla porta 18080 (modificabile con `TEST_PORT`) e rimuove i soli volumi di prova al termine. Su un terzo progetto usa [l’override di prova](tests/compose.bootstrap.yaml) per cambiare le variabili al secondo avvio e verificare che rimanga un solo amministratore. La [prova di accessi e anagrafica](tests/access.mjs) controlla anche approvazioni, importazione CSV ed Excel, tessere e mandati. Il [test browser](tests/smoke.mjs) controlla anche gli accessi negati, un archivio incompatibile, i temi, la navigazione a 375 px, la diagnostica e il comportamento senza rete. Su GitHub Actions Chromium installa, avvia e rimuove la PWA in un profilo temporaneo.

Consulta [Verify Civix](https://github.com/Teo230/civix/actions/workflows/verify.yml) per i risultati della revisione. Gli scenari coprono il primo avvio, la persistenza dopo il riavvio e il ripristino amministrativo con conservazione dell’account. Le prove mobile usano la finestra ridimensionata di Chromium. Restano da verificare i dispositivi fisici e le configurazioni di rete di ogni sede.

### Risorse grafiche

La build usa i file già inclusi in `src/Civix.UI/wwwroot`. Node.js serve solo per aggiornare le risorse. Da `src/Civix.UI` esegui `npm ci --ignore-scripts` per ricostruire le dipendenze bloccate. Copia in wwwroot solo il CSS minificato di Tabler Core, outlined.css e il font Material Symbols Outlined, verificando le licenze a ogni aggiornamento.

- [Tabler Core](src/Civix.UI/wwwroot/tabler-LICENSE.txt) · MIT
- [Google Material Symbols Outlined](src/Civix.UI/wwwroot/material-symbols-LICENSE.txt) · Apache 2.0
