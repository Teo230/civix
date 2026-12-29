using System.Security.Cryptography;
using Civix.Application.Features.Access;
using Civix.Application.Features.Registry;
using Civix.Domain.Entities;
using Civix.Domain.Entities.Access;
using Civix.Domain.Enumerations;
using Civix.Infrastructure.Operations;
using Civix.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Civix.Infrastructure.Identity;

internal sealed partial class AccessStore(IDbContextFactory<CivixDb> factory, IPasswordHasher<Account> hasher,
    IDataProtectionProvider protection, ServiceLog log, IRegistryStore registry) : IAccessStore
{
    private readonly IDataProtector secrets = protection.CreateProtector("Civix.Oidc.v1");
    private readonly IDataProtector phones = protection.CreateProtector("Civix.Phone.v1");

    private async Task SaveAsync(CivixDb db, string message)
    {
        try
        {
            await db.SaveChangesAsync();
            log.Write(message);
        }
        catch (DbUpdateConcurrencyException ex) { throw new InvalidDataException("Stale account.", ex); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" or "23503" })
        {
            throw new InvalidDataException("Duplicate or missing reference.", ex);
        }
    }

    public async Task<AuthenticationSettings> AuthenticationAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Companies.Select(a => new AuthenticationSettings(a.MinimumLength, a.SessionMinutes,
            a.Authority, a.ClientId)).SingleAsync();
    }

    public async Task<Member[]> MembersAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        var members = await db.Volunteers.AsNoTracking().Include(v => v.Account)!.ThenInclude(a => a!.AdditionalRoles)
            .OrderBy(v => v.Name).ToArrayAsync();
        return members.Select(v => new Member(v.Id, v.Name, v.Team, v.Account?.Id, v.Account?.Email,
            v.Account?.Disabled == true, v.Account?.PasswordHash.Length > 0, v.Account?.ExternalKey != null,
            v.Account is { } a ? a.AdditionalRoles.Select(r => r.Id).Prepend(a.RoleId).ToArray() : [])).ToArray();
    }

    public async Task LinkAdministratorAsync(Guid actor, Guid member)
    {
        await using var db = await factory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"""SELECT "Id" FROM "Accounts" WHERE "Id" = {actor} FOR UPDATE""");
        var account = await ActorAsync(db, actor);
        if (!Admin(account) || account.VolunteerId != null ||
            !await db.Volunteers.AnyAsync(v => v.Id == member && v.Account == null))
            throw new InvalidDataException();

        account.VolunteerId = member;
        await SaveAsync(db, "Amministratore associato alla propria scheda");
        await transaction.CommitAsync();
    }

    public Task RegisterAsync(Guid actor, string name, string team) =>
        registry.SaveAsync(actor, new(Guid.Empty, Guid.Empty, new() { ["nome"] = name, ["squadra"] = team }));

    private static async Task AssignAsync(CivixDb db, Account account, Guid[] ids)
    {
        if (ids.Length is < 1 or > 24) throw new InvalidDataException();
        var roles = await db.Roles.Where(r => ids.Contains(r.Id)).ToListAsync();
        if (roles.Count != ids.Length) throw new InvalidDataException();
        account.RoleId = ids[0];
        account.AdditionalRoles = roles.Where(r => r.Id != ids[0]).ToList();
    }

    public async Task<string> InviteAsync(Guid member, string email, Guid[] roles)
    {
        await using var db = await factory.CreateDbContextAsync();
        var account = new Account { Email = email, PasswordHash = "", RoleId = default, VolunteerId = member };
        await AssignAsync(db, account, roles);
        db.Accounts.Add(account);
        return await IssueAsync(db, account);
    }

    public async Task<string> ResetAsync(Guid account)
    {
        await using var db = await factory.CreateDbContextAsync();
        var target = await db.Accounts.SingleOrDefaultAsync(a => a.Id == account && !a.Disabled && a.VolunteerId != null);
        return await IssueAsync(db, target ?? throw new InvalidDataException());
    }

    public async Task<string> RecoverAsync(string email)
    {
        await using var db = await factory.CreateDbContextAsync();
        var target = await db.Accounts.SingleOrDefaultAsync(a => a.Email == email && !a.Disabled &&
            (a.Role.Name == Role.Admin || a.AdditionalRoles.Any(r => r.Name == Role.Admin)));
        return await IssueAsync(db, target ?? throw new InvalidDataException());
    }

    private async Task<string> IssueAsync(CivixDb db, Account account)
    {
        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        // A reset suspends local and federated sign-in until the new credential is confirmed.
        account.PasswordHash = "";
        account.CodeHash = AccountService.Digest(code);
        account.ExpiresUtc = DateTime.UtcNow.AddMinutes(30);
        account.Stamp = Guid.NewGuid();
        await SaveAsync(db, "Codice di accesso monouso emesso");
        return code;
    }

    public async Task<bool> ActivateAsync(string code, string password)
    {
        if (code.Length != 64 || password.Length > 128 || string.IsNullOrWhiteSpace(password)) return false;
        await using var db = await factory.CreateDbContextAsync();
        var hash = AccountService.Digest(code);
        var account = await db.Accounts.SingleOrDefaultAsync(a => a.CodeHash == hash && !a.Disabled);
        if (account?.ExpiresUtc is not DateTime expiry || expiry <= DateTime.UtcNow ||
            password.Length < await db.Companies.Select(a => a.MinimumLength).SingleAsync()) return false;
        account.PasswordHash = hasher.HashPassword(account, password);
        Invalidate(account);
        try { await SaveAsync(db, "Password impostata"); }
        catch (InvalidDataException) { return false; }
        return true;
    }

    private static void Invalidate(Account account)
    {
        account.CodeHash = null;
        account.ExpiresUtc = null;
        account.Stamp = Guid.NewGuid();
    }

    public async Task ChangeAsync(Guid account, string action, Guid[] roles, string subject)
    {
        await using var db = await factory.CreateDbContextAsync();
        var target = await db.Accounts.Include(a => a.AdditionalRoles)
            .SingleOrDefaultAsync(a => a.Id == account && a.VolunteerId != null) ?? throw new InvalidDataException();
        switch (action)
        {
            case "disable": target.Disabled = true; break;
            case "enable": target.Disabled = false; break;
            case "roles": await AssignAsync(db, target, roles); break;
            case "unlink": target.ExternalKey = null; break;
            case "link" when subject.Length is > 0 and <= 255 && !string.IsNullOrWhiteSpace(subject):
                var issuer = await db.Companies.Select(a => a.Authority).SingleAsync() ?? throw new InvalidDataException();
                target.ExternalKey = AccountService.ExternalKey(issuer, subject);
                break;
            default: throw new InvalidDataException();
        }
        Invalidate(target);
        await SaveAsync(db, "Accesso volontario aggiornato");
    }

    public async Task PolicyAsync(Guid role, AccessScope read, AccessScope write, bool export)
    {
        await using var db = await factory.CreateDbContextAsync();
        var target = await db.Roles.FindAsync(role) ?? throw new InvalidDataException();
        target.ReadScope = read;
        target.WriteScope = write;
        target.CanExport = export;
        await SaveAsync(db, "Permessi aggiornati");
    }

    public async Task SettingsAsync(int minimumLength, int sessionMinutes)
    {
        await using var db = await factory.CreateDbContextAsync();
        var settings = await db.Companies.SingleAsync();
        settings.MinimumLength = minimumLength;
        settings.SessionMinutes = sessionMinutes;
        await SaveAsync(db, "Criteri di accesso aggiornati");
    }

    public async Task ConfigureProviderAsync(Provider? provider)
    {
        await using var db = await factory.CreateDbContextAsync();
        var settings = await db.Companies.SingleAsync();
        settings.Authority = provider?.Authority;
        settings.ClientId = provider?.ClientId;
        settings.ProtectedSecret = provider == null ? null : secrets.Protect(provider.Secret);
        await SaveAsync(db, "OpenID Connect aggiornato");
    }

    public async Task<Provider?> ProviderAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        var settings = await db.Companies.SingleOrDefaultAsync();
        return settings?.Authority == null ? null :
            new(settings.Authority, settings.ClientId!, secrets.Unprotect(settings.ProtectedSecret!));
    }
}
