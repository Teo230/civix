using Civix.Application.Features.Associations;
using Civix.Domain.Entities;
using Civix.Infrastructure.Operations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Civix.Infrastructure.Persistence;

internal sealed class AssociationStore(CivixDb db, AttachmentStore files, IPasswordHasher<Account> hasher,
    ServiceLog log) : IAssociationStore
{
    public Task<bool> IsConfiguredAsync() => db.Associations.AnyAsync();

    public async Task<bool> TryCreateAsync(Snapshot snapshot, string email, string password)
    {
        db.Roles.AddRange(snapshot.Roles.Select(name => new Role { Name = name }));
        var admin = new Account { Email = email, PasswordHash = "", RoleName = Role.Admin };
        admin.PasswordHash = hasher.HashPassword(admin, password);
        db.Accounts.Add(admin);
        db.Schedules.Add(snapshot.Schedule);
        var association = new Association { Name = "" };
        db.Associations.Add(association);
        // All rows, including the singleton key, commit in one SaveChanges transaction.
        try
        {
            await SaveAsync(association, snapshot.Brand);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            return false;
        }
        log.Write("Configurazione iniziale completata");
        return true;
    }

    public async Task UpdateIdentityAsync(Branding brand)
    {
        await SaveAsync(await db.Associations.SingleAsync(), brand);
        log.Write("Identità associativa aggiornata");
    }

    public async Task RestoreAsync(Snapshot snapshot)
    {
        var association = await db.Associations.SingleAsync();
        var roles = await db.Roles.ToListAsync();
        var removed = roles.Where(r => !snapshot.Roles.Contains(r.Name)).ToArray();
        var removedNames = removed.Select(r => r.Name).ToArray();
        if (removed.Length > 0 && await db.Accounts.AnyAsync(a => removedNames.Contains(a.RoleName)))
            throw new InvalidDataException();

        db.Roles.RemoveRange(removed);
        foreach (var name in snapshot.Roles.Except(roles.Select(r => r.Name)))
            db.Roles.Add(new Role { Name = name });

        var schedule = await db.Schedules.SingleAsync();
        db.Entry(schedule).CurrentValues.SetValues(snapshot.Schedule);
        // Persist roles, schedule and branding together. Accounts are never imported or replaced.
        try
        {
            await SaveAsync(association, snapshot.Brand, restoring: true);
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidDataException("Unable to apply configuration.", ex);
        }
        log.Write("Configurazione ripristinata dall’amministratore");
    }

    private async Task SaveAsync(Association association, Branding brand, bool restoring = false)
    {
        association.Name = brand.Name.Trim();
        association.Heading = brand.Heading.Trim();
        association.Color = brand.Color;
        var added = new List<Guid>();
        var replaced = new List<Guid>();
        async Task<Guid?> ReplaceAsync(string name, Guid? previous, byte[]? data)
        {
            if (data is null && !restoring) return previous;
            Guid? next = null;
            if (data is not null)
            {
                var file = await files.WriteAsync(name, data);
                added.Add(file.Id);
                db.Attachments.Add(file);
                next = file.Id;
            }
            if (previous is Guid id)
            {
                db.Attachments.Remove(await db.Attachments.SingleAsync(f => f.Id == id));
                replaced.Add(id);
            }
            return next;
        }

        try
        {
            association.LogoId = await ReplaceAsync("logo.png", association.LogoId, brand.Logo);
            association.IconId = await ReplaceAsync("favicon.png", association.IconId, brand.Icon);
            await db.SaveChangesAsync();
        }
        catch
        {
            foreach (var id in added) files.Delete(id);
            throw;
        }
        foreach (var id in replaced) files.Delete(id);
    }

    public async Task<Snapshot> ExportAsync()
    {
        var current = await db.Associations.SingleAsync();
        async Task<byte[]?> ReadAsync(Guid? id) => id is null ? null :
            await files.ReadAsync(await db.Attachments.SingleAsync(f => f.Id == id));
        return new Snapshot(1, new Branding(current.Name, current.Heading, current.Color,
            await ReadAsync(current.LogoId), await ReadAsync(current.IconId)),
            await db.Roles.Select(r => r.Name).ToArrayAsync(), await db.Schedules.SingleAsync());
    }
}
