using Civix.Application.Features.Access;
using Civix.Domain.Entities;
using Civix.Domain.Entities.Access;
using Civix.Domain.Enumerations;
using Civix.Domain.Extensions;
using Civix.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Civix.Infrastructure.Identity;

internal sealed partial class AccessStore
{
    private static Task<Account> ActorAsync(CivixDb db, Guid id) =>
        db.Accounts.Include(a => a.Role).Include(a => a.AdditionalRoles).Include(a => a.Volunteer)
            .SingleAsync(a => a.Id == id && !a.Disabled);

    private static bool Admin(Account account) => account.AdditionalRoles.Append(account.Role).Any(r => r.Name == Role.Admin);

    private string? Phone(Volunteer? member) =>
        member?.ProtectedPhone is string value ? phones.Unprotect(value) : null;

    public async Task<Contact[]> ContactsAsync(Guid actor)
    {
        await using var db = await factory.CreateDbContextAsync();
        var account = await ActorAsync(db, actor);
        var rules = AccessRulesExtensions.For(account);
        var settings = RegistryStore.Settings(await db.Companies.SingleAsync());
        var field = settings.Phone;
        var directory = settings.Fields.Where(f => f.Key != "telefono" && f.Audience == FieldAudience.Directory).ToArray();
        var members = await db.Volunteers.AsNoTracking().Where(rules.Filter(rules.Read))
            .OrderBy(v => v.Name).ToArrayAsync();
        var canEdit = rules.Filter(rules.Write).Compile(preferInterpretation: true);
        return members.Select(v =>
        {
            var visible = field.Visible(Admin(account), v.Id == rules.MemberId);
            var editable = visible && canEdit(v) && v.ProtectedProposal == null;
            var phone = visible ? Phone(v) : null;
            if (!editable && v.Id != rules.MemberId && phone != null)
                phone = "••••" + (phone.Length > 4 ? phone[^3..] : "");
            var values = directory.Length == 0 ? [] : RegistryStore.Decode(protection, v.ProtectedDetails);
            var fields = directory.Where(f => !string.IsNullOrEmpty(values.GetValueOrDefault(f.Key)))
                .ToDictionary(f => f.Label, f => values[f.Key]);
            return new Contact(v.Id, v.Name, v.Team, phone, editable, fields);
        }).ToArray();
    }

    public async Task<bool> UpdatePhoneAsync(Guid actor, Guid member, string phone)
    {
        await using var db = await factory.CreateDbContextAsync();
        var account = await ActorAsync(db, actor);
        var rules = AccessRulesExtensions.For(account);
        var field = RegistryStore.Settings(await db.Companies.SingleAsync()).Phone;
        var target = await db.Volunteers.Where(rules.Filter(rules.Write)).SingleOrDefaultAsync(v => v.Id == member);
        if (target == null || !field.Visible(Admin(account), target.Id == rules.MemberId) ||
            target.ProtectedProposal != null) return false;
        if (target.Id == rules.MemberId)
        {
            await registry.ProposeAsync(actor, new(member, target.Revision, new() { ["telefono"] = phone }));
            return true;
        }
        field.Validate(phone);
        target.ProtectedPhone = phone.Length == 0 ? null : phones.Protect(phone);
        RegistryStore.Record(target, actor, "Recapito aggiornato");
        await SaveAsync(db, "Recapito aggiornato");
        return true;
    }

    public async Task<UserProfile> ProfileAsync(Guid actor)
    {
        await using var db = await factory.CreateDbContextAsync();
        var a = await ActorAsync(db, actor);
        var visible = RegistryStore.Settings(await db.Companies.SingleAsync()).Phone.Visible(false, true);
        return new(new PersonalData(a.Email, a.AdditionalRoles.Prepend(a.Role).Select(r => r.Name).ToArray(),
            a.Volunteer?.Name, a.Volunteer?.Team, visible ? Phone(a.Volunteer) : null, a.DisplayName), visible && CanEditPhone(a));
    }

    private static bool CanEditPhone(Account account)
    {
        var rules = AccessRulesExtensions.For(account);
        return account.Volunteer != null && rules.Write != AccessScope.None;
    }

    public async Task<bool> UpdateProfileAsync(Guid actor, string displayName, string? phone)
    {
        await using var db = await factory.CreateDbContextAsync();
        var account = await ActorAsync(db, actor);
        // Registry changes are submitted separately for review.
        if (phone != null) return false;
        account.DisplayName = displayName.Length == 0 ? null : displayName;
        await SaveAsync(db, "Profilo personale aggiornato");
        return true;
    }

    public async Task<Dictionary<string, string?>[]?> ExportAsync(Guid actor, string[] fields)
    {
        await using var db = await factory.CreateDbContextAsync();
        var account = await ActorAsync(db, actor);
        var rules = AccessRulesExtensions.For(account);
        var field = RegistryStore.Settings(await db.Companies.SingleAsync()).Phone;
        if (rules.Export == AccessScope.None) return null;
        var name = fields.Contains("nome");
        var team = fields.Contains("squadra");
        var phone = fields.Contains("telefono");
        if (phone && !field.Visible(account.AdditionalRoles.Append(account.Role).Any(r => r.Name == Role.Admin && r.CanExport),
            rules.Export == AccessScope.Self)) return null;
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
