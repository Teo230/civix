---
name: civix-development
description: Implementare, modificare e verificare funzionalità nella solution Civix .NET e Blazor. Usare per casi d’uso, pagine Razor, persistenza PostgreSQL, migrazioni EF Core, formattazione e test del repository.
---

# Sviluppo Civix

Parti dalla radice con `Civix.slnx`. Leggi [AGENTS.md](../../../AGENTS.md) per i confini dei progetti e [CONTRIBUTING.md](../../../CONTRIBUTING.md) per le convenzioni. Cerca un flusso analogo prima di aggiungere tipi o dipendenze.

## Seguire una funzionalità

Per una scrittura, segui `src/Civix.Web/Installation/Endpoints.cs` → `src/Civix.Application/Features/Associations/Commands/ConfigureAssociation.cs` → `IAssociationStore` → `src/Civix.Infrastructure/Persistence/AssociationStore.cs`.

1. Colloca le invarianti riutilizzabili in Domain. Per esempio `Role.ValidateSet` è condiviso da creazione e ripristino.
2. Mantieni nei casi d’uso l’ordine delle operazioni, la validazione dei dati e gli esiti. Usa i contratti della feature per l’I/O. Verifica gli esiti con test senza database, come `tests/Civix.Application.Tests/ConfigurationTests.cs`.
3. Concentrati sulla persistenza in Infrastructure. In una modifica a identità o ripristino preserva il singolo salvataggio, la pulizia delle immagini e gli account esistenti. Il codice di primo avvio viene invalidato solo dopo il commit.
4. Per le letture Blazor usa proiezioni come `IAssociationQueries.GetIdentityAsync`. Crea e rilascia un contesto per operazione con `IDbContextFactory` nell’implementazione. Evita di mantenere entità tracciate per tutta la durata del circuito.
5. Registra le implementazioni in Infrastructure e i comandi nell’host. Mantieni i POST nel gruppo con filtro antiforgery e applica la policy `admin` alle operazioni amministrative. Conserva l’accesso anonimo solo dove previsto.

## Evolvere il database

Mappa chiavi, relazioni, concorrenza e limiti in una classe `IEntityTypeConfiguration<T>` per entità in `src/Civix.Infrastructure/Persistence/Configurations`. `CivixDb` registra le configurazioni con `ApplyConfigurationsFromAssembly`. Se bastano le convenzioni EF Core, evita classi vuote.

Verifica la migrazione generata e il relativo snapshot prima di applicarla. Con dotnet-ef 10 usa il progetto migratore come destinazione e l’host come startup.

```sh
dotnet ef migrations add NomeModifica --project src/Migrators/Civix.Migrators.PostgreSQL --startup-project src/Civix.Web --context CivixDb --output-dir Migrations
dotnet ef migrations has-pending-model-changes --project src/Migrators/Civix.Migrators.PostgreSQL --startup-project src/Civix.Web --context CivixDb
```

Per una riorganizzazione senza cambio di schema controlla che il test `PersistenceTests` resti verde. Evita di creare una migrazione vuota.

## Verificare e consegnare

- Formatta i file C# modificati con `dotnet format whitespace Civix.slnx --no-restore --include percorso`. Controlla il diff e usa `git diff --check`. Per Razor verifica anche la compilazione e il markup prodotto.
- Per UI, login, wizard, export o ripristino, aggiorna `tests/smoke.mjs` e verifica il flusso sui volumi di prova di `tests/compose.sh`. Le istruzioni sono nel [README](../../../README.md#prova-ripetibile-020).
- Se cambia il grafo dei progetti controlla `Civix.slnx`, le istruzioni COPY prima del restore nel Dockerfile, `.dockerignore` e la pubblicazione Windows. Lo ZIP contiene i sorgenti del commit. Generarlo con `windows/Publish-Windows.ps1` richiede un checkout pulito.
- Distingui nel resoconto le verifiche locali da quelle sui runner. Indica limiti e modifiche ai percorsi di avvio o ai dati esistenti.
