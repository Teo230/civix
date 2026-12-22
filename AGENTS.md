# Lavorare su Civix

Civix gestisce una singola associazione per installazione. Leggi la sezione pertinente di [README.md](README.md) e le regole di [CONTRIBUTING.md](CONTRIBUTING.md). Per una modifica alla solution consulta la skill [civix-development](.agents/skills/civix-development/SKILL.md).

## Confini dei progetti

- `src/Civix.Domain` contiene entità e invarianti. Mantienilo senza dipendenze da altri progetti, EF, ASP.NET o filesystem.
- `src/Civix.Application` dipende da Domain. Organizza casi d’uso e contratti per funzionalità in `Features`. Metti solo i contratti trasversali in `Common/Interfaces`.
- `src/Civix.Infrastructure` implementa i contratti con EF Core, Npgsql, Identity, filesystem, audit e servizi in background. Registra le implementazioni in `DependencyInjection.cs`.
- `src/Migrators/Civix.Migrators.PostgreSQL` dipende da Infrastructure e contiene lo storico EF e lo snapshot. Preserva le migrazioni già distribuite.
- `src/Civix.Web` è il progetto di avvio Blazor Server. `Program.cs` coordina le fasi di avvio. Organizza le estensioni per argomento in `Extensions` e configura il servizio Windows prima di leggere la stringa di connessione. `DesignFactory.cs` configura EF per gli strumenti. Pagine ed endpoint usano i contratti e i casi d’uso di Application. Mantieni qui autorizzazione HTTP, antiforgery e gestione dei cookie.
- `src/Civix.UI` è la libreria Razor di componenti condivisi e risorse locali. Mantieni le dipendenze della libreria indipendenti dall’host.

## Convenzioni

Usa inglese per identificatori, commenti e commit. Usa italiano per interfaccia, documentazione funzionale e issue. Applica [`.editorconfig`](.editorconfig). In C# usa namespace file-scoped, direttive using esterne al namespace con System per primo, quattro spazi e parentesi graffe su nuova riga. Mantieni i nomi dei file coerenti con i tipi. Evita modifiche automatiche agli asset di terzi e alle migrazioni generate.

## Esecuzione e controlli

Dalla radice usa .NET 10 e `Civix.slnx`. Avvia con `dotnet run --project src/Civix.Web -c Debug` solo su un database di sviluppo. L’avvio applica le migrazioni. La chiave è `ConnectionStrings:Civix` negli User Secrets. Il codice del wizard può comparire nella console in ambiente Development anche con build Release. Evita di riportarlo in chat, nei test o nei log condivisi.

Esegui i test pertinenti in `tests/Civix.*.Tests`, poi `dotnet test Civix.slnx` per modifiche trasversali. Verifica la formattazione con `dotnet format whitespace Civix.slnx --no-restore --verify-no-changes`. Per modifiche alla distribuzione controlla [verify.yml](.github/workflows/verify.yml). Il test del servizio Windows modifica il sistema e va eseguito sul runner GitHub temporaneo. Documenta ogni cambio a configurazione, avvio o installazione.
