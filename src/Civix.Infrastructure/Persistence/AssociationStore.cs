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
        var roles = snapshot.Roles.Select(name => new Role { Name = name }).ToArray();
        db.Roles.AddRange(roles);
        var admin = new Account { Email = email, PasswordHash = "", RoleId = roles.Single(r => r.Name == Role.Admin).Id };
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

    public async Task UpdateRoleAsync(Guid? id, string? name)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var roles = await LoadRolesForUpdateAsync();
        if (id is null)
        {
            var added = new Role { Name = name ?? throw new InvalidDataException() };
            roles.Add(added);
            db.Roles.Add(added);
        }
        else
        {
            var role = roles.SingleOrDefault(r => r.Id == id) ?? throw new InvalidDataException();
            if (role.Name == Role.Admin) throw new InvalidDataException();
            if (name is null)
            {
                if (await db.Accounts.AnyAsync(a => a.RoleId == role.Id || a.AdditionalRoles.Any(r => r.Id == role.Id))) throw new InvalidDataException();
                roles.Remove(role);
                db.Roles.Remove(role);
            }
            else
            {
                role.Name = name;
            }
        }
        Role.ValidateSet(roles.Select(r => r.Name).ToArray());
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        log.Write("Ruoli associativi aggiornati");
    }

    private async Task<List<Role>> LoadRolesForUpdateAsync()
    {
        // Serialize edits and restores before checking the role count and case-insensitive uniqueness.
        await db.Database.ExecuteSqlRawAsync("""LOCK TABLE "Roles" IN SHARE ROW EXCLUSIVE MODE""");
        return await db.Roles.ToListAsync();
    }

    private async Task SaveWithRolesAsync(string[] names)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var roles = await LoadRolesForUpdateAsync();
        var removed = roles.Where(r => !names.Contains(r.Name)).ToArray();
        var removedIds = removed.Select(r => r.Id).ToArray();
        if (removed.Length > 0 && await db.Accounts.AnyAsync(a => removedIds.Contains(a.RoleId) || a.AdditionalRoles.Any(r => removedIds.Contains(r.Id))))
            throw new InvalidDataException();

        db.Roles.RemoveRange(removed);
        foreach (var name in names.Except(roles.Select(r => r.Name)))
            db.Roles.Add(new Role { Name = name });

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task RestoreAsync(Snapshot snapshot)
    {
        var association = await db.Associations.SingleAsync();
        var schedule = await db.Schedules.SingleAsync();
        db.Entry(schedule).CurrentValues.SetValues(snapshot.Schedule);
        // Persist roles, schedule and branding together. Accounts are never imported or replaced.
        try
        {
            await SaveAsync(association, snapshot.Brand, snapshot.Roles);
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidDataException("Unable to apply configuration.", ex);
        }
        log.Write("Configurazione ripristinata dall’amministratore");
    }

    private async Task SaveAsync(Association association, Branding brand, string[]? restoredRoles = null)
    {
        association.Name = brand.Name.Trim();
        association.Heading = brand.Heading.Trim();
        association.Color = brand.Color;
        var added = new List<Guid>();
        var replaced = new List<Guid>();
        async Task<Guid?> ReplaceAsync(string name, Guid? previous, byte[]? data)
        {
            if (data is null && restoredRoles is null) return previous;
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
            if (restoredRoles is null)
            {
                await db.SaveChangesAsync();
            }
            else
            {
                await SaveWithRolesAsync(restoredRoles);
            }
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
