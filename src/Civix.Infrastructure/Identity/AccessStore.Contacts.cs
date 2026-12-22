using Civix.Application.Features.Access;
using Civix.Domain.Entities;
using Civix.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Civix.Infrastructure.Identity;

internal sealed partial class AccessStore
{
    private static Task<Account> ActorAsync(CivixDb db, Guid id) =>
        db.Accounts.Include(a => a.Role).Include(a => a.AdditionalRoles).Include(a => a.Volunteer)
            .SingleAsync(a => a.Id == id && !a.Disabled);

    private string? Phone(Volunteer? member) =>
        member?.ProtectedPhone is string value ? phones.Unprotect(value) : null;

    public async Task<bool> CanExportAsync(Guid actor)
    {
        await using var db = await factory.CreateDbContextAsync();
        return AccessRules.For(await ActorAsync(db, actor)).Export != AccessScope.None;
    }

    public async Task<Contact[]> ContactsAsync(Guid actor)
    {
        await using var db = await factory.CreateDbContextAsync();
        var rules = AccessRules.For(await ActorAsync(db, actor));
        var members = await db.Volunteers.AsNoTracking().Where(rules.Filter(rules.Read))
            .OrderBy(v => v.Name).ToArrayAsync();
        var canEdit = rules.Filter(rules.Write).Compile(preferInterpretation: true);
        return members.Select(v =>
        {
            var editable = canEdit(v);
            var phone = Phone(v);
            if (!editable && v.Id != rules.MemberId && phone != null)
                phone = "••••" + (phone.Length > 4 ? phone[^3..] : "");
            return new Contact(v.Id, v.Name, v.Team, phone, editable);
        }).ToArray();
    }

    public async Task<bool> UpdatePhoneAsync(Guid actor, Guid member, string phone)
    {
        await using var db = await factory.CreateDbContextAsync();
        var rules = AccessRules.For(await ActorAsync(db, actor));
        var target = await db.Volunteers.Where(rules.Filter(rules.Write)).SingleOrDefaultAsync(v => v.Id == member);
        if (target == null) return false;
        target.ProtectedPhone = phone.Length == 0 ? null : phones.Protect(phone);
        await SaveAsync(db, "Recapito aggiornato");
        return true;
    }

    public async Task<UserProfile> ProfileAsync(Guid actor)
    {
        await using var db = await factory.CreateDbContextAsync();
        var a = await ActorAsync(db, actor);
        return new(new PersonalData(a.Email, a.AdditionalRoles.Prepend(a.Role).Select(r => r.Name).ToArray(),
            a.Volunteer?.Name, a.Volunteer?.Team, Phone(a.Volunteer), a.DisplayName), CanEditPhone(a));
    }

    private static bool CanEditPhone(Account account)
    {
        var rules = AccessRules.For(account);
        return account.Volunteer != null && rules.Write != AccessScope.None;
    }

    public async Task<bool> UpdateProfileAsync(Guid actor, string displayName, string? phone)
    {
        await using var db = await factory.CreateDbContextAsync();
        var account = await ActorAsync(db, actor);
        if (phone != null)
        {
            if (!CanEditPhone(account)) return false;
            account.Volunteer!.ProtectedPhone = phone.Length == 0 ? null : phones.Protect(phone);
        }
        account.DisplayName = displayName.Length == 0 ? null : displayName;
        await SaveAsync(db, "Profilo personale aggiornato");
        return true;
    }

    public async Task<Dictionary<string, string?>[]?> ExportAsync(Guid actor, string[] fields)
    {
        await using var db = await factory.CreateDbContextAsync();
        var rules = AccessRules.For(await ActorAsync(db, actor));
        if (rules.Export == AccessScope.None) return null;
        var name = fields.Contains("nome");
        var team = fields.Contains("squadra");
        var phone = fields.Contains("telefono");
        var email = fields.Contains("email");
        var members = await db.Volunteers.Where(rules.Filter(rules.Export)).OrderBy(v => v.Name)
            .Select(v => new
            {
                Name = name ? v.Name : null,
                Team = team ? v.Team : null,
                Phone = phone ? v.ProtectedPhone : null,
                Email = email && v.Account != null ? v.Account.Email : null
            }).ToArrayAsync();
        return members.Select(v => fields.ToDictionary(f => f, f => f switch
        {
            "nome" => v.Name,
            "squadra" => v.Team,
            "telefono" => v.Phone == null ? null : phones.Unprotect(v.Phone),
            "email" => v.Email,
            _ => throw new InvalidDataException()
        })).ToArray();
    }
}
