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

public sealed class Installer(CivixDb db, AttachmentStore files, IPasswordHasher<Account> hasher, ServiceLog log)
{
    public const string DefaultRoles = "Coordinatore, Volontario";

    public async Task InitializeAsync(IConfiguration config, CancellationToken cancellationToken)
    {
        await db.Database.MigrateAsync(cancellationToken);
        files.Probe();
        log.Write("Schema PostgreSQL e archivio verificati");
        if (await db.Associations.AnyAsync(cancellationToken)) return;

        var setup = config.GetSection("Setup");
        if (string.IsNullOrEmpty(setup["Email"]) && string.IsNullOrEmpty(setup["Password"])
            && string.IsNullOrEmpty(setup["Name"]) && string.IsNullOrEmpty(setup["Restore"]))
        {
            if (setup["Token"] is not { Length: >= 24 })
                throw new InvalidOperationException("Set Setup__Token (at least 24 characters) or supply installation settings.");
            return;
        }

        Snapshot snapshot;
        if (setup["Restore"] is { Length: > 0 } path)
        {
            if (new FileInfo(path).Length > Snapshot.Limit) throw new InvalidDataException();
            snapshot = Snapshot.Read(await File.ReadAllBytesAsync(path, cancellationToken));
        }
        else
        {
            snapshot = Snapshot.New(new Branding(setup["Name"] ?? "", setup["Heading"] ?? "",
                setup["Color"] ?? "#1557a0", null, null), setup["Roles"] ?? DefaultRoles);
        }
        await CreateAsync(snapshot, setup["Email"] ?? "", setup["Password"] ?? "");
    }

    public async Task CreateAsync(Snapshot snapshot, string email, string password)
    {
        email = email.Trim().ToLowerInvariant();
        if (email.Length > 254 || !new EmailAddressAttribute().IsValid(email) ||
            password.Length is < 12 or > 128 || string.IsNullOrWhiteSpace(password) ||
            snapshot.Roles.Length is < 1 or > 24 || !snapshot.Roles.Contains(Role.Admin) ||
            snapshot.Roles.Any(r => string.IsNullOrWhiteSpace(r) || r.Length > 50) ||
            snapshot.Roles.Distinct(StringComparer.OrdinalIgnoreCase).Count() != snapshot.Roles.Length ||
            snapshot.Schedule.IntervalMinutes is < 1 or > 1440)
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
        log.Write("Configurazione iniziale completata");
    }

    public async Task SaveAsync(Association association, Branding brand)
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
            if (data is null) return previous;
            var file = await files.WriteAsync(name, data);
            added.Add(file.Id);
            db.Attachments.Add(file);
            if (previous is Guid id)
            {
                db.Attachments.Remove(await db.Attachments.SingleAsync(f => f.Id == id));
                replaced.Add(id);
            }
            return file.Id;
        }

        try
        {
            association.LogoId = await ReplaceAsync("logo.png", association.LogoId, brand.Logo);
            association.IconId = await ReplaceAsync("favicon.png", association.IconId, brand.Icon);
            await db.SaveChangesAsync();
        }
        catch (Exception ex) when (ex is InvalidDataException or DbUpdateException)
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
