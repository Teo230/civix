using System.Text.Json;
using Civix.Application.Features.Registry;
using Civix.Domain.Entities;
using Civix.Infrastructure.Operations;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Civix.Infrastructure.Persistence;

internal sealed partial class RegistryStore(IDbContextFactory<CivixDb> factory, IDataProtectionProvider protection,
    ServiceLog log) : IRegistryStore
{
    private readonly IDataProtector details = protection.CreateProtector("Civix.Registry.v1");
    private readonly IDataProtector documents = protection.CreateProtector("Civix.Mandates.v1");
    private readonly IDataProtector phones = protection.CreateProtector("Civix.Phone.v1");

    internal static RegistrySettings Settings(Association association) =>
        association.RegistryConfiguration == null ? new() :
            JsonSerializer.Deserialize<RegistrySettings>(association.RegistryConfiguration)!;

    public async Task<RegistrySettings> SettingsAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return Settings(await db.Associations.AsNoTracking().SingleAsync());
    }

    private async Task WriteAsync(string message, Func<CivixDb, Association, Task> apply)
    {
        await using var db = await factory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        // Serialize numbering, duplicate checks and configuration changes on the installation singleton.
        var association = await db.Associations.FromSqlRaw("""SELECT * FROM "Associations" FOR UPDATE""").SingleAsync();
        await apply(db, association);
        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            log.Write(message);
        }
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException ||
            ex.InnerException is PostgresException { SqlState: "23505" or "23503" })
        {
            throw new InvalidDataException("Stale or duplicate record.", ex);
        }
    }

    public Task ConfigureAsync(Func<RegistrySettings, RegistrySettings> update) =>
        WriteAsync("Configurazione anagrafica aggiornata", async (db, association) =>
        {
            var next = update(Settings(association));
            if (await db.Volunteers.AnyAsync(v => !next.Statuses.Contains(v.Status) || !next.Memberships.Contains(v.Membership)))
                throw new InvalidDataException();
            association.RegistryConfiguration = JsonSerializer.Serialize(next);
        });

    public async Task<Structure> StructureAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        var raw = await db.Associations.Select(a => a.OrganizationDetails).SingleAsync();
        var organization = raw == null ? new Organization("", "", "", "", []) : JsonSerializer.Deserialize<Organization>(raw)!;
        return new(organization, await db.Sites.AsNoTracking().OrderBy(s => s.Name).ToArrayAsync(),
            await db.Mandates.OrderByDescending(m => m.End).Select(m => new Term(m.Id, m.Volunteer.Name,
                m.Title, m.Start, m.End, m.ProtectedDocument != null)).ToArrayAsync());
    }

    public Task SaveOrganizationAsync(Organization data) =>
        WriteAsync("Dati associativi aggiornati", (_, association) =>
        {
            association.OrganizationDetails = JsonSerializer.Serialize(data);
            return Task.CompletedTask;
        });

    public Task SaveSiteAsync(Site site) =>
        WriteAsync("Sede aggiornata", async (db, _) =>
        {
            if (site.Id == Guid.Empty) db.Sites.Add(site);
            else
            {
                var current = await db.Sites.FindAsync(site.Id) ?? throw new InvalidDataException();
                db.Entry(current).CurrentValues.SetValues(site);
            }
        });

    public Task AddTermAsync(Guid member, string title, DateOnly start, DateOnly end, byte[]? document) =>
        WriteAsync("Mandato registrato", (db, _) =>
        {
            db.Mandates.Add(new Mandate
            {
                VolunteerId = member, Title = title, Start = start, End = end,
                ProtectedDocument = document == null ? null : documents.Protect(document)
            });
            return Task.CompletedTask;
        });

    public async Task<byte[]?> DocumentAsync(Guid id)
    {
        await using var db = await factory.CreateDbContextAsync();
        var data = await db.Mandates.Where(m => m.Id == id).Select(m => m.ProtectedDocument).SingleOrDefaultAsync();
        return data == null ? null : documents.Unprotect(data);
    }
}
