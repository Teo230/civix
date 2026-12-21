using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.RegularExpressions;
using Civix.Web.Operations;
using Civix.Web.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Civix.Web.Installation;

public sealed record Branding(string Name, string Heading, string Color, byte[]? Logo, byte[]? Icon);
public sealed record Snapshot(int Version, Branding Brand, string[] Roles, Schedule Schedule)
{
    public const int Limit = 3 * 1024 * 1024;
    public static Snapshot Read(byte[] data)
    {
        try
        {
            if (data.Length <= Limit && JsonSerializer.Deserialize<Snapshot>(data) is
                { Version: 1, Brand: not null, Roles: not null, Schedule.Name: Schedule.FileCheck } snapshot)
                return snapshot;
        }
        catch (JsonException) { }
        throw new InvalidDataException();
    }

    public static Snapshot New(Branding brand, string roles) =>
        new(1, brand, roles.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Prepend(Role.Admin).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), new Schedule());
}

public sealed class Installer(CivixDb db, AttachmentStore files, IPasswordHasher<Account> hasher, ServiceLog log,
    SetupAudit audit, IHostEnvironment environment)
{
    public const string DefaultRoles = "Coordinatore, Volontario";

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await db.Database.MigrateAsync(cancellationToken);
        files.Probe();
        log.Write("Schema PostgreSQL e archivio verificati");
        audit.Initialize(await db.Associations.AnyAsync(cancellationToken), environment);
    }

    private static void Validate(Snapshot snapshot)
    {
        if (snapshot.Roles.Length is < 1 or > 24 || !snapshot.Roles.Contains(Role.Admin) ||
            snapshot.Roles.Any(r => string.IsNullOrWhiteSpace(r) || r.Length > 50 || r != r.Trim() || r.Contains('\0')) ||
            snapshot.Roles.Distinct(StringComparer.OrdinalIgnoreCase).Count() != snapshot.Roles.Length ||
            snapshot.Schedule.IntervalMinutes is < 1 or > 1440 ||
            snapshot.Schedule.NextRunUtc.Kind != DateTimeKind.Utc ||
            snapshot.Schedule.LastRunUtc is { Kind: not DateTimeKind.Utc })
            throw new InvalidDataException();
    }

    public async Task CreateAsync(Snapshot snapshot, string email, string password)
    {
        Validate(snapshot);
        email = email.Trim().ToLowerInvariant();
        if (email.Length > 254 || !new EmailAddressAttribute().IsValid(email) ||
            password.Length is < 12 or > 128 || string.IsNullOrWhiteSpace(password))
            throw new InvalidDataException();

        db.Roles.AddRange(snapshot.Roles.Select(name => new Role { Name = name }));
        var admin = new Account { Email = email, PasswordHash = "", RoleName = Role.Admin };
        admin.PasswordHash = hasher.HashPassword(admin, password);
        db.Accounts.Add(admin);
        db.Schedules.Add(snapshot.Schedule);
        var association = new Association { Name = "" };
        db.Associations.Add(association);
        // All rows, including the singleton key, commit in one SaveChanges transaction.
        await SaveAsync(association, snapshot.Brand);
        audit.Complete();
        log.Write("Configurazione iniziale completata");
    }

    public async Task RestoreAsync(Snapshot snapshot)
    {
        Validate(snapshot);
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
        await SaveAsync(association, snapshot.Brand, restoring: true);
        log.Write("Configurazione ripristinata dall’amministratore");
    }

    public async Task SaveAsync(Association association, Branding brand, bool restoring = false)
    {
        if (string.IsNullOrWhiteSpace(brand.Name) || brand.Name.Length > 100 ||
            brand.Heading is not { Length: <= 140 } || brand.Color is null ||
            !Regex.IsMatch(brand.Color, @"\A#[0-9a-fA-F]{6}\z"))
            throw new InvalidDataException();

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
