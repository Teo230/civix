# Roadmap di Civix

[Demo online](https://civix-demo.teo230-homelab.dev/) **solo su invito Cloudflare** · [Wiki](https://github.com/Teo230/civix/wiki) · [Milestone](https://github.com/Teo230/civix/milestones) · [Projects](https://github.com/Teo230/civix/projects) · [Release](https://github.com/Teo230/civix/releases)

La serie **0.1.x** è un’anteprima dei moduli. Il primo traguardo operativo è la **1.0.0**. Un’associazione potrà installare Civix sul proprio server, invitare i volontari, organizzare un intervento e verificare le ore svolte da ciascuno.

Ogni corso, intervento o manutenzione interna parte da un’attività creata da un utente autorizzato. Il responsabile registra le ore effettive una volta sola. Per esempio, tre volontari impegnati per due ore nello stesso intervento producono sei ore-persona e due ore di durata.

## Piano di rilascio

Le versioni indicano l’ordine previsto. Le milestone non hanno ancora date di consegna.


### Fondamenta

| Versione | Milestone | Risultato atteso |
| --- | --- | --- |
| [0.2.0](https://github.com/Teo230/civix/releases/tag/0.2.0) | Architettura e database | Rilasciata con PostgreSQL, configurazione iniziale, diagnostica e ripristino amministrativo. |
| [0.3.0](docs/release-notes/0.3.0.md) | Accessi e permessi | Invitare i volontari e verificare che ogni ruolo acceda ai soli dati autorizzati. |
| [0.4.0](docs/release-notes/0.4.0.md) | Associazione e anagrafica | Importare i volontari, gestire le sedi e approvare le modifiche ai profili. |
| 0.5.0 | Documenti e scadenze | Registrare gli estremi dei documenti, le qualifiche e gli avvisi di scadenza. |

### Operatività

| Versione | Milestone | Risultato atteso |
| --- | --- | --- |
| 0.6.0 | Attività e calendario | Pianificare turni e ricorrenze, raccogliere disponibilità e confermare i partecipanti. |
| 0.7.0 | Squadre e presenze | Registrare gli accreditamenti regionali e rendicontare le ore effettive. |
| 0.8.0 | Formazione e operatività | Gestire corsi e sessioni, indicare i requisiti mancanti e anticiparne la scadenza. |
| 0.9.0 | Dashboard e statistiche | Verificare ore, partecipazioni e volontari unici nei report essenziali. |
| 1.0.0 | MVP operativo stabile | Completare una prova dalla prima installazione alla chiusura di un’attività, inclusi backup e ripristino. |

### Logistica

| Versione | Milestone | Risultato atteso |
| --- | --- | --- |
| 1.1.0 | Magazzino e inventario | Tracciare beni, consumabili, prenotazioni e rettifiche di inventario. |
| 1.2.0 | DPI e dotazioni personali | Seguire richieste, consegne, sostituzioni e restituzioni per volontario. |
| 1.3.0 | Mezzi e manutenzioni | Collegare prenotazioni e registri di marcia alle attività e pianificare le manutenzioni. |

### Comunicazioni e report

| Versione | Milestone | Risultato atteso |
| --- | --- | --- |
| 1.4.0 | Bacheca e comunicazioni | Programmare comunicazioni mirate e verificare le prese visione. |
| 1.5.0 | Meteo e allerte | Mostrare previsioni locali e allerte ufficiali con fonte e validità. |
| 1.6.0 | Connettori di comunicazione | Configurare i canali esterni e approvare le proposte di pubblicazione. |
| 1.7.0 | Reportistica avanzata | Esportare i registri completi e approvare il riepilogo annuale in PDF. |

## Requisiti comuni

- Verificare permessi, riservatezza, tracciabilità delle modifiche e accessibilità in ogni modulo.
- Prima della 1.0.0, provare installazione, migrazione e recupero dei dati su Linux AMD64 e ARM64. La PWA richiede una connessione.
- Distribuire le versioni stabili tramite un workflow avviato manualmente. Aggiornare la demo separata con dati fittizi e senza invii esterni.

## Evoluzioni senza versione assegnata

- **Organizzazione** — Contabilità, acquisti, ruoli operativi aggiuntivi, altre procedure regionali e lettura dei PDF di accreditamento.
- **Operatività** — Scansioni QR per movimentazioni e registro di marcia, pianificazione assistita dei corsi, monitoraggio ambientale e segnalazioni territoriali da rivalutare.
- **Comunicazioni** — Chat, Web Push, automazioni avanzate, registro degli invii, webhook e API esterne.
- **Interfaccia** — Uso offline, viste salvate, operazioni massive, verifiche WCAG 2.2 AA, guida integrata e relazione annuale personalizzabile.
- **Amministrazione** — Autenticazione a due fattori, cestino, cifratura di allegati e backup, destinazioni cloud e ripristino selettivo.
