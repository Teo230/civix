# Contribuire a Civix

Parti dalla [Wiki](https://github.com/Teo230/civix/wiki) e dal [Backlog](https://github.com/users/Teo230/projects/1/views/3). Anche una descrizione precisa di una procedura associativa è un contributo utile.

## Prima di scrivere codice

- Cerca una issue esistente. Descrivi il caso d’uso, il risultato atteso e come verificarlo, usando dati fittizi. Non pubblicare informazioni personali, credenziali o dati operativi riservati.
- Per problemi di sicurezza usa il [canale privato](SECURITY.md).
- Per cambiamenti di processo concorda i criteri di accettazione con chi usa la funzione. Leggi [governance](GOVERNANCE.md) e [codice di condotta](CODE_OF_CONDUCT.md).

## Preparare la modifica

Crea un branch temporaneo da `main`. Scrivi codice, commenti e messaggi di commit in inglese. Usa l’italiano per le issue, il testo dell’interfaccia e la documentazione funzionale.

```sh
dotnet build Civix.slnx
dotnet test Civix.slnx --no-build
dotnet format whitespace Civix.slnx --no-restore --verify-no-changes
dotnet run --project src/Civix.Web
```

Per il primo avvio con PostgreSQL e per eseguire il debug con F5 segui la [guida allo sviluppo locale](README.md#sviluppo-locale). Consulta [AGENTS.md](AGENTS.md) per i confini dei progetti e le convenzioni. Per modifiche all’interfaccia verifica la panoramica, il cambio tema e il collegamento ai sorgenti. Per una modifica a Docker segui anche la [verifica di distribuzione](README.md#distribuzione-docker). Aggiungi prove ripetibili per il comportamento modificato, compresi casi negativi e permessi quando pertinenti.

## Diritti e dipendenze

Inviando un contributo originale al software Civix, lo offri con la stessa licenza del progetto, **AGPL-3.0-only**, conservando i tuoi diritti. Invia soltanto materiale che hai facoltà di concedere in questi termini. Non è richiesta la cessione del copyright.

Se includi materiale di terzi, indica origine, versione, licenza e modifiche. Conserva gli avvisi richiesti, verifica la compatibilità e aggiorna [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). Segnala ogni dubbio prima del merge.

## Pull request

Collega l’issue, descrivi le prove effettuate, gli effetti sui dati e gli eventuali passaggi di aggiornamento. Per modifiche visive allega schermate prive di dati reali. Aggiorna i documenti interessati e segnala le pagine Wiki da allineare. Un manutentore verifica le modifiche prima dell’integrazione.
