# Civix

**Civix è una piattaforma gestionale per le associazioni di volontariato di Protezione Civile di ogni dimensione.**

Chi può partecipare alla prossima esercitazione? Quali attrezzature sono disponibili? Quali corsi hanno seguito i volontari?

Civix nasce per aiutare chi coordina l’associazione a trovare queste risposte in un unico posto, dalla gestione quotidiana alla preparazione delle attività sul territorio.

## Funzionalità previste

| Area | Come aiuta l’associazione |
| --- | --- |
| **Anagrafica del personale** | Raccogli e aggiorna i dati e i recapiti dei volontari. |
| **Materiali e attrezzature** | Tieni aggiornato l’inventario e verifica quali dotazioni sono disponibili. |
| **Attività** | Organizza servizi, esercitazioni ed eventi e tieni traccia delle partecipazioni. |
| **Formazione** | Registra i corsi e consulta il percorso formativo di ciascun volontario. |
| **Previsioni e segnalazioni** | Consulta le previsioni e raccogli le segnalazioni dal territorio per pianificare le attività. |

## Esempio d’uso previsto

Per preparare un’esercitazione, il coordinatore consulta i percorsi formativi dei volontari, individua le persone da coinvolgere e verifica le dotazioni disponibili. Prima dell’uscita, controlla le previsioni e le segnalazioni relative alla zona. Al termine, registra le presenze.

In una piccola associazione, una sola persona può seguire l’intera organizzazione. In una realtà più grande, i responsabili della formazione, del magazzino e delle attività possono fare riferimento alle stesse informazioni.

## Avvio della demo su Linux

### Immagine già compilata (Linux amd64)

Con Docker Engine e Docker Compose v2 basta scaricare [compose.image.yaml](compose.image.yaml) in una cartella dedicata oppure usare il clone del repository. L’immagine è pubblica e si scarica senza account GitHub o login Docker.

```bash
docker compose -f compose.image.yaml up -d --pull always
```

Apri [Civix](http://127.0.0.1:8080). Ripeti il comando per aggiornare la demo. Per fermarla esegui `docker compose -f compose.image.yaml down`. Le impostazioni di rete indicate sotto valgono anche per questo file.

Il pacchetto `ghcr.io/teo230/civix` viene pubblicato dopo il test HTTP su Ubuntu. Puoi scegliere il tag con `CIVIX_VERSION` in `.env`.

| Tag | Uso |
| --- | --- |
| `main` | Demo aggiornata all’ultimo push di main che supera i test (predefinito) |
| `sha-<primi 12 caratteri>` | Versione del commit in testa a un push su main, utile per tornare indietro |
| `vX.Y.Z` | Versione di una GitHub Release pubblicata, ad esempio `v0.1.0` |
| `latest` | Disponibile dalla prima release stabile contrassegnata come Latest su GitHub |

Ogni push su `main` che supera i test genera una [GitHub Release](https://github.com/Teo230/civix/releases) per il commit in testa al push. La prima versione è `v0.1.0`. I rilasci successivi incrementano la patch del tag stabile più alto. Ripetendo il workflow per lo stesso commit si riusa la versione assegnata.

Per cambiare versione minor o major si può pubblicare manualmente una release con il tag desiderato. Il solo push di un tag Git non pubblica immagini. Le prerelease (ad esempio `v0.2.0-rc.1`) ricevono il proprio tag Docker e lasciano invariato `latest`.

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
