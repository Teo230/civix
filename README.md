# Civix

**Civix è un gestionale self-hosted per le associazioni di volontariato di Protezione Civile.** Ogni installazione è dedicata a una sola associazione. La versione 0.1.x è una demo senza autenticazione. Usare soltanto dati fittizi.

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

## Avvio della demo su Linux

### Immagine già compilata (Linux amd64)

Con Docker Engine e Docker Compose v2 basta scaricare [compose.yaml](https://github.com/Teo230/civix/releases/latest/download/compose.yaml) in una cartella dedicata. L’immagine è pubblica e si scarica senza account GitHub o login Docker.

```bash
mkdir -p civix-demo && cd civix-demo
curl -fL https://github.com/Teo230/civix/releases/latest/download/compose.yaml -o compose.yaml
docker compose up -d --pull always
```

Apri [Civix](http://127.0.0.1:8080). Ripeti solo l’ultimo comando per aggiornare la demo. Per fermarla esegui `docker compose down`. Le impostazioni di rete indicate sotto valgono anche per questo file.

Il pacchetto `ghcr.io/teo230/civix` viene pubblicato dopo il test HTTP su Ubuntu. Puoi scegliere il tag con `CIVIX_VERSION` in `.env`.

| Tag | Uso |
| --- | --- |
| `main` | Demo aggiornata all’ultimo push di main che supera i test |
| `sha-<primi 12 caratteri>` | Versione del commit in testa a un push su main, utile per tornare indietro |
| `X.Y.Z` | Versione specifica di una GitHub Release, ad esempio `0.1.1` |
| `latest` | Ultima release stabile contrassegnata come Latest su GitHub (predefinito) |

Ogni push su `main` che supera i test genera una [GitHub Release](https://github.com/Teo230/civix/releases) per il commit in testa al push. Da `0.1.1` ogni release include un file Compose che segue `latest`, anche se scaricato da una versione precedente. Per fissare una versione, imposta ad esempio `CIVIX_VERSION=0.1.1` nel file `.env`. I rilasci successivi incrementano la patch del tag stabile più alto. Ripetendo il workflow per lo stesso commit si riusa la versione assegnata.

Per cambiare versione minor o major si può pubblicare manualmente una release con il tag numerico senza prefisso. Il solo push di un tag Git non pubblica immagini. Le prerelease (ad esempio `0.2.0-rc.1`) ricevono il proprio tag Docker e lasciano invariato `latest`.

### Compilazione dai sorgenti

Servono Git, Docker Engine in esecuzione e il plugin Docker Compose v2. La prima build scarica le immagini .NET da Microsoft. Non serve installare .NET o Node.js sul PC.

```bash
docker compose version
git clone https://github.com/Teo230/civix.git
cd civix
docker compose up -d --build
```

Apri [Civix](http://127.0.0.1:8080) sullo stesso PC. La demo mostra i moduli previsti e il selettore del tema. Non richiede un database.

Per usare un altro dispositivo sulla stessa rete, crea un file `.env` accanto a `compose.yaml` con i valori seguenti. Sostituisci l’indirizzo di esempio con l’IPv4 LAN del PC Linux. Puoi cambiare anche la porta se è occupata.

```dotenv
CIVIX_BIND=192.168.1.100
CIVIX_PORT=8080
```

Esegui di nuovo `docker compose up -d` e apri `http://192.168.1.100:8080` usando l’indirizzo scelto. La demo usa HTTP senza autenticazione. Usala solo su una rete fidata e con dati fittizi.

### Gestione

```bash
docker compose ps
docker compose logs --tail=100 web
```

Per aggiornare la demo dalla cartella del repository esegui

```bash
git pull --ff-only
docker compose build --pull
docker compose up -d
```

Per arrestarla usa `docker compose down`. Il volume `keys` conserva le chiavi ASP.NET Core tra le ricreazioni del container.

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

Usa l’SDK .NET 10 e il runtime ASP.NET Core 10 aggiornati. Dalla radice del repository esegui

```sh
dotnet build
dotnet run --project src/Civix.Web --launch-profile http
```

Apri [Civix in locale](http://localhost:5194). La pagina iniziale mostra i moduli previsti e permette di cambiare tema durante la sessione.

- **Civix.Web** ospita la Blazor Web App con interattività server, layout e pagine.
- **Civix.UI** contiene i componenti Razor condivisi e le risorse grafiche locali.

### Risorse grafiche

La build usa i file già inclusi in `src/Civix.UI/wwwroot`. Node.js serve solo per aggiornare le risorse. Da `src/Civix.UI` esegui `npm ci --ignore-scripts` per ricostruire le dipendenze bloccate. Copia in wwwroot solo il CSS minificato di Tabler Core, outlined.css e il font Material Symbols Outlined, verificando le licenze a ogni aggiornamento.

- [Tabler Core](src/Civix.UI/wwwroot/tabler-LICENSE.txt) · MIT
- [Google Material Symbols Outlined](src/Civix.UI/wwwroot/material-symbols-LICENSE.txt) · Apache 2.0
