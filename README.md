# Civix

**Civix è un gestionale self-hosted per le associazioni di volontariato di Protezione Civile.** Ogni installazione è dedicata a una sola associazione. La 0.2.0 introduce PostgreSQL, configurazione iniziale e pannello amministrativo. Per le prove usa solo dati fittizi.

Chi può partecipare alla prossima esercitazione? Quali attrezzature sono disponibili? Quali corsi hanno seguito i volontari?

Civix nasce per aiutare chi coordina l’associazione a trovare queste risposte in un unico posto, dalla gestione quotidiana alla preparazione delle attività sul territorio.

[Prova la demo](https://civix-demo.teo230-homelab.dev/) · [Consulta la roadmap](ROADMAP.md) · [Wiki](https://github.com/Teo230/civix/wiki) · [Progetto GitHub](https://github.com/Teo230/civix/projects)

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

Su Windows x64 puoi installare Civix come servizio ad avvio automatico. Con PostgreSQL locale già attivo, lo script PowerShell chiede la password di `postgres` e crea automaticamente il database e l’utente `civix`. Puoi anche usare un database esistente o remoto. Consulta la [guida Windows](windows/README.md) per preparare il pacchetto con il runtime .NET incluso, installarlo, aggiornarlo e rimuoverlo.

## Installazione su Linux AMD64 e ARM64

Usa Docker Engine e Docker Compose v2 su un server dedicato alle prove. Per provare il branch prima della release, dalla radice del checkout esegui questi comandi in una cartella senza un file `.env` preesistente.

```bash
umask 077
test ! -e .env && printf 'CIVIX_DB_PASSWORD=%s\nCIVIX_SETUP_TOKEN=%s\n' \
  "$(openssl rand -hex 32)" "$(openssl rand -hex 32)" > .env
docker compose up -d --build
docker compose ps
```

Dopo la pubblicazione della 0.2.0 potrai anche scaricare il file `compose.yaml` allegato alla [release](https://github.com/Teo230/civix/releases), preparare lo stesso `.env` e usare `docker compose up -d --pull always`. Il file di distribuzione deriva da [compose.image.yaml](compose.image.yaml) e usa `ghcr.io/teo230/civix` con tag `latest`. Imposta `CIVIX_VERSION=0.2.0` per fissare la versione. Per passare dalla demo 0.1.x sostituisci il vecchio Compose e prepara il file di configurazione. La demo non conteneva dati associativi da migrare.

### Primo avvio

1. Apri [Civix](http://127.0.0.1:8080) sul server. Tieni il file `.env` fuori da Git e dai log. Inserisci il valore di `CIVIX_SETUP_TOKEN` (almeno 24 caratteri) e scegli **Nuova installazione** o **Ripristina configurazione**.
2. Imposta email e password del primo amministratore (12–128 caratteri). Su nuova installazione scegli denominazione e ruoli aggiuntivi. Solo l’amministratore può accedere in questa versione.
3. Puoi scegliere intestazione, colore, logo e favicon anche dopo l’accesso in **Associazione**. Le due immagini sono pubbliche, in formato PNG, al massimo 1 MiB ciascuna.
4. Accedi e apri **Diagnostica**. Rimuovi da `.env` il codice di installazione e le eventuali variabili di inizializzazione, quindi esegui `docker compose up -d`. Conserva `CIVIX_DB_PASSWORD`. Cambiarla nel file non modifica la password di un database esistente.

Per inizializzare senza wizard imposta in `.env` **CIVIX_NAME**, **CIVIX_ADMIN_EMAIL** e **CIVIX_ADMIN_PASSWORD** al posto del codice. Sono facoltativi `CIVIX_HEADING`, `CIVIX_COLOR` (es. `'#1557a0'`) e `CIVIX_ROLES` (nomi separati da virgola). L’avvio con parametri incompleti si interrompe. Un database già configurato ignora questi valori. L’amministratore iniziale e i ruoli vengono creati nella stessa transazione.

### Rete e PWA

- **LAN** — Per impostazione iniziale la porta 8080 risponde su loopback. Per la sola rete interna imposta `CIVIX_BIND` sull’IP privato del server e `CIVIX_PORT` sulla porta desiderata. Esegui `docker compose up -d`. Per inserire credenziali da altri dispositivi usa HTTPS.
- **Reverse proxy** — Sullo stesso host lascia il binding locale. Configura un nome DNS, un certificato attendibile e il proxy dell’intera origine verso `http://127.0.0.1:8080`, inclusi WebSocket e richieste a `/_blazor`. Imposta `CIVIX_SECURE_COOKIES=true` per l’accesso solo via HTTPS.
- **Cloudflare Tunnel** — Se il connettore gira sull’host, indirizza il nome HTTPS del tunnel all’origine locale indicata sopra. Se gira in Docker, collega il connettore alla rete privata di Civix e usa `http://web:8080`. Limita gli utenti ammessi a monte e mantieni il login Civix.
- **VPN** — Usa il nome DNS interno del reverse proxy e limita l’accesso alla rete VPN. Se il proxy è su un altro nodo, associa la porta web all’indirizzo VPN del server. PostgreSQL non pubblica porte sull’host.
- **Smartphone** — Apri l’origine HTTPS nel browser e scegli l’installazione dell’app o l’aggiunta alla schermata Home. Il menu in basso include le azioni rapide. Il tema automatico segue il sistema. Il service worker richiede la rete e non archivia pagine e allegati offline.

### Gestione e ripristino

```bash
docker compose logs --tail=100 web db
docker compose down
docker compose up -d
```

Il volume `postgres` contiene dati e pianificazioni, `attachments` i file e `keys` le chiavi ASP.NET Core. Evita `down -v` sulle installazioni da conservare. All’avvio EF Core applica le migrazioni. Prima di aggiornare conserva una copia coerente dei tre volumi a servizi fermi e del file di configurazione. **Diagnostica** mostra lo stato dei servizi, la verifica periodica di integrità degli allegati e gli ultimi 50 eventi operativi inviati dal processo web a Docker. Il pannello non richiede il socket Docker. Se il server non parte, consulta i log da terminale.

Da **Associazione → Esporta configurazione** scarica il JSON Civix 0.2.0 e custodiscilo in un luogo protetto. Su una nuova istanza con volumi vuoti seleziona **Ripristina configurazione**, carica il file (max 3 MiB) e crea le nuove credenziali. Il trasferimento include identità, immagini, ruoli e controllo periodico. Sono esclusi credenziali, chiavi e segreti dell’host. Il backup completo dell’MVP resta previsto dalla [roadmap](ROADMAP.md).

Per il ripristino automatico monta l’archivio in sola lettura nel servizio web, ad esempio con un file `compose.override.yaml`.

```yaml
services:
  web:
    volumes:
      - ./civix-0.2.0.json:/restore/config.json:ro
```

Assicurati che l’utente del container possa leggere il file. Imposta `CIVIX_RESTORE=/restore/config.json`, `CIVIX_ADMIN_EMAIL` e `CIVIX_ADMIN_PASSWORD`. Dopo il primo avvio rimuovi il mount e le tre variabili.

## Distribuzione Docker

Dall’introduzione della licenza, ogni nuova immagine ufficiale include il testo della licenza, gli avvisi di terzi e un archivio ZIP del commit usato per compilarla. Le release precedenti fino alla 0.1.3 restano invariate. Le nuove release allegano `civix-source.zip`, `LICENSE` e `THIRD-PARTY-NOTICES.md` insieme a `compose.yaml`. Il tag `latest` può cambiare nel tempo. Per identificare i sorgenti usa la revisione dell’immagine effettivamente installata.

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

Senza archivio, una build di sviluppo rimanda al repository Civix. Per un’installazione modificata puoi impostare `Civix__SourceUrl` su un URL pubblico o accessibile a tutti gli utenti interessati che punti ai sorgenti esatti. L’archivio incorporato ha la precedenza. Non distribuire una build modificata con un collegamento generico al progetto originale.

## Sviluppo locale

### Configurazione

[appsettings.json](src/Civix.Web/appsettings.json) elenca i parametri di Civix. [appsettings.Development.json](src/Civix.Web/appsettings.Development.json) seleziona PostgreSQL su `127.0.0.1:5432`, database e ruolo `civix_debug`. I profili `http` e `https` impostano `Development`. La scelta dell’ambiente è indipendente da `-c Debug` e `-c Release`.

| Chiavi | Uso |
| --- | --- |
| `Database:Host`, `Port`, `Name`, `Username`, `Password` | Parametri PostgreSQL. Una stringa completa in `ConnectionStrings:Civix` ha la precedenza sull’intera sezione. |
| `Civix:Storage` | Directory degli allegati. Con `null` usa la cartella dati locale `Civix/Debug/files` in sviluppo, `%ProgramData%\Civix\files` come servizio Windows o `files` accanto all’eseguibile negli altri casi. Compose imposta `/data/files`. |
| `Civix:SecureCookies`, `Civix:SourceUrl` | Richiede HTTPS per i cookie e specifica il collegamento ai sorgenti quando manca lo ZIP. |
| `Setup:Token` | Codice del wizard, almeno 24 caratteri. Si può rimuovere dopo il primo avvio completato. |
| `Setup:Name`, `Email`, `Password`, `Heading`, `Color`, `Roles`, `Restore` | Inizializzazione automatica o ripristino da file. Lascia vuoti nome, email, password e percorso per usare il wizard. Vedi [primo avvio](#primo-avvio). |
| `Urls`, `AllowedHosts`, `Logging` | Indirizzi di ascolto, host ammessi e livelli dei log. Lascia `Urls` commentato per usare gli indirizzi dei profili o del container. |

### Debug in Visual Studio o da terminale

Servono .NET 10 e PostgreSQL. Solo per un database nuovo, crea il ruolo e il database con gli strumenti PostgreSQL.

```sh
createuser -h 127.0.0.1 -U postgres --pwprompt civix_debug
createdb -h 127.0.0.1 -U postgres -O civix_debug civix_debug
```

Dalla radice del repository imposta gli User Secrets di **Civix.Web** con la password del ruolo `civix_debug` e un codice casuale per il wizard. Sostituisci i segnaposto o usa **Gestisci segreti utente** in Visual Studio. I valori sono locali al profilo utente, in chiaro e fuori dal repository.

```sh
dotnet user-secrets set "Database:Password" "<password di civix_debug>" --project src/Civix.Web
dotnet user-secrets set "Setup:Token" "<codice casuale di almeno 24 caratteri>" --project src/Civix.Web
dotnet run --project src/Civix.Web -c Debug
```

In Visual Studio apri `Civix.slnx`, scegli **Civix.Web**, **Debug**, profilo **http** o **https** e premi **F5**. Civix applica le migrazioni all’avvio. Apri [Civix](http://localhost:5194) e usa `Setup:Token` per completare il wizard.

Per avviare senza profilo e specificare l’ambiente da terminale

```sh
dotnet run --project src/Civix.Web --no-launch-profile -e DOTNET_ENVIRONMENT=Development -e ASPNETCORE_URLS=http://localhost:5194
```

Le variabili d’ambiente e gli argomenti da riga di comando prevalgono sugli User Secrets e sui file JSON. Verifica eventuali `ConnectionStrings__Civix`, `Database__*` e `Setup__*` ereditati dalla shell prima dell’avvio. Per generare una migrazione usa `dotnet ef migrations add Nome -p src/Civix.Web -o Persistence/Migrations` con dotnet-ef 10.

### Prova ripetibile 0.2.0

Su Linux con Docker, Compose v2, Bash, Node.js 22+, npm, OpenSSL e curl esegui

```bash
(cd tests && npm ci --ignore-scripts && npx playwright install --with-deps --no-shell chromium)
bash tests/compose.sh
```

La [verifica automatica](.github/workflows/verify.yml) usa runner nativi AMD64 e ARM64. Lo [script](tests/compose.sh) crea progetti isolati sulla porta 18080 (modificabile con `TEST_PORT`) e rimuove i soli volumi di prova al termine. Il [test browser](tests/smoke.mjs) controlla anche gli accessi negati, un archivio incompatibile, i temi, la navigazione a 375 px, la diagnostica e il comportamento senza rete. Su GitHub Actions Chromium installa, avvia e rimuove la PWA in un profilo temporaneo.

### Esito delle prove 0.2.0

La [verifica del commit ec566c7](https://github.com/Teo230/civix/actions/runs/50658513041) ha superato i quattro scenari su entrambi i runner. Le prove mobile usano la finestra ridimensionata di Chromium. Restano da verificare i dispositivi fisici e le configurazioni di rete di ogni sede.

| Scenario | Risultato osservato | Linux [AMD64](https://github.com/Teo230/civix/actions/runs/50658513041/job/156315847547) | Linux [ARM64](https://github.com/Teo230/civix/actions/runs/50658513041/job/156315847920) |
| --- | --- | --- | --- |
| `new` | Rifiutato il codice errato, creato il primo amministratore, eseguito il controllo degli allegati e avviata la PWA | OK | OK |
| `restart` | Dopo `down` e `up` sono rimasti gli stessi dati, immagini, ruoli e prossimo controllo | OK | OK |
| `restore` | Rifiutata una versione incompatibile, poi ripristinata la configurazione su volumi nuovi | OK | OK |
| `env` | Configurazione automatica e accesso alla diagnostica riusciti | OK | OK |

### Risorse grafiche

La build usa i file già inclusi in `src/Civix.UI/wwwroot`. Node.js serve solo per aggiornare le risorse. Da `src/Civix.UI` esegui `npm ci --ignore-scripts` per ricostruire le dipendenze bloccate. Copia in wwwroot solo il CSS minificato di Tabler Core, outlined.css e il font Material Symbols Outlined, verificando le licenze a ogni aggiornamento.

- [Tabler Core](src/Civix.UI/wwwroot/tabler-LICENSE.txt) · MIT
- [Google Material Symbols Outlined](src/Civix.UI/wwwroot/material-symbols-LICENSE.txt) · Apache 2.0
