using System.Text.Json;
using Civix.Application.Features.Access;
using Civix.Application.Features.Registry;
using Civix.Domain.Entities;
using Civix.Domain.Enumerations;
using Civix.Domain.Extensions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Civix.Infrastructure.Persistence;

internal sealed partial class RegistryStore
{
    internal static Dictionary<string, string> Decode(IDataProtectionProvider provider, string? data) =>
        data == null ? [] : JsonSerializer.Deserialize<Dictionary<string, string>>(
            provider.CreateProtector("Civix.Registry.v1").Unprotect(data))!;

    private Dictionary<string, string> Decode(string? data) => Decode(protection, data);

    private Dictionary<string, string> Values(Volunteer v)
    {
        var result = Decode(v.ProtectedDetails);
        result["nome"] = v.Name;
        result["squadra"] = v.Team;
        result["matricola"] = v.Number;
        result["associativo"] = v.Membership;
        result["operativo"] = v.Status;
        result["telefono"] = v.ProtectedPhone == null ? "" : phones.Unprotect(v.ProtectedPhone);
        return result;
    }

    private static Entry Summary(Volunteer v) =>
        new(v.Id, v.Number, v.Name, v.Team, v.Membership, v.Status, v.ProtectedProposal != null);

    public async Task<Entry[]> EntriesAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Volunteers.OrderByDescending(v => v.ProtectedProposal != null).ThenBy(v => v.Name)
            .Select(v => new Entry(v.Id, v.Number, v.Name, v.Team, v.Membership, v.Status, v.ProtectedProposal != null))
            .ToArrayAsync();
    }

    public async Task<RecordView?> RecordAsync(Guid id)
    {
        await using var db = await factory.CreateDbContextAsync();
        var v = await db.Volunteers.AsNoTracking().Include(v => v.History).SingleOrDefaultAsync(v => v.Id == id);
        if (v == null) return null;
        return new(Summary(v), v.Revision, Settings(await db.Companies.SingleAsync()).Fields, Values(v),
            v.ProtectedProposal == null ? null : Decode(v.ProtectedProposal), v.History.OrderByDescending(e => e.AtUtc).ToArray());
    }

    private static Task<Account> ActorAsync(CivixDb db, Guid id) =>
        db.Accounts.Include(a => a.Role).Include(a => a.AdditionalRoles).Include(a => a.Volunteer)
            .SingleAsync(a => a.Id == id && !a.Disabled);

    public async Task<RecordView?> PersonalAsync(Guid actor)
    {
        await using var db = await factory.CreateDbContextAsync();
        var account = await ActorAsync(db, actor);
        if (account.Volunteer is not { } v) return null;
        var fields = Settings(await db.Companies.SingleAsync()).Fields.Where(f => f.Visible(false, true)).ToArray();
        var visible = fields.Select(f => f.Key).ToHashSet();
        return new(Summary(v), v.Revision, fields, Values(v).Where(p => visible.Contains(p.Key)).ToDictionary(), null, []);
    }

    internal static void Record(Volunteer v, Guid? actor, string action)
    {
        v.Revision = Guid.NewGuid();
        v.History.Add(new RegistryEvent { ActorId = actor, Action = action, Membership = v.Membership, Status = v.Status });
    }

    private void Apply(RegistrySettings settings, Volunteer v, Dictionary<string, string> values, Guid? actor, string action)
    {
        v.Name = values["nome"];
        v.Team = values["squadra"];
        v.Number = values["matricola"];
        v.Membership = values["associativo"];
        v.Status = values["operativo"];
        v.ProtectedPhone = values["telefono"] == "" ? null : phones.Protect(values["telefono"]);
        var extra = settings.Fields.Where(f => f.Key != "telefono").ToDictionary(f => f.Key, f => values[f.Key]);
        v.ProtectedDetails = details.Protect(JsonSerializer.Serialize(extra));
        Record(v, actor, action);
    }

    public Task SaveAsync(Guid actor, Change change) =>
        WriteAsync("Scheda volontario salvata", async (db, Company) =>
        {
            var settings = Settings(Company);
            var values = RegistryRules.Validate(settings, change.Values);
            if (change.Id == Guid.Empty)
            {
                if (values["matricola"] == "")
                {
                    var numbers = await db.Volunteers.Select(v => v.Number).ToListAsync();
                    var index = 0;
                    values["matricola"] = settings.NextNumber(numbers.ToHashSet(), ref index);
                }
                var added = new Volunteer { Name = "", Team = "" };
                Apply(settings, added, values, actor, "Creazione");
                db.Volunteers.Add(added);
            }
            else
            {
                var current = await db.Volunteers.FindAsync(change.Id) ?? throw new InvalidDataException();
                if (current.Revision != change.Revision || current.ProtectedProposal != null ||
                    values["matricola"] != current.Number) throw new InvalidDataException();
                Apply(settings, current, values, actor, "Modifica");
            }
        });

    public Task ProposeAsync(Guid actor, Change change) =>
        WriteAsync("Modifica anagrafica richiesta", async (db, Company) =>
        {
            var account = await ActorAsync(db, actor);
            var v = account.Volunteer ?? throw new InvalidDataException();
            if (v.Id != change.Id || v.Revision != change.Revision || v.ProtectedProposal != null)
                throw new InvalidDataException();
            var proposal = RegistryRules.Propose(Settings(Company), Values(v), change.Values,
                AccessRulesExtensions.For(account).Write != AccessScope.None);
            v.ProtectedProposal = details.Protect(JsonSerializer.Serialize(proposal));
            Record(v, actor, "Richiesta");
        });

    public Task ReviewAsync(Guid actor, Guid id, Guid revision, bool approve) =>
        WriteAsync("Richiesta anagrafica esaminata", async (db, Company) =>
        {
            var v = await db.Volunteers.FindAsync(id) ?? throw new InvalidDataException();
            if (v.Revision != revision || v.ProtectedProposal == null ||
                await db.Accounts.AnyAsync(a => a.Id == actor && a.VolunteerId == id))
                throw new InvalidDataException();
            if (approve)
            {
                var settings = Settings(Company);
                var values = Values(v);
                foreach (var (key, value) in Decode(v.ProtectedProposal)) values[key] = value;
                Apply(settings, v, RegistryRules.Validate(settings, values), actor, "Approvazione");
            }
            else Record(v, actor, "Rifiuto");
            v.ProtectedProposal = null;
        });

    public async Task<PreviewRow[]> ImportAsync(Guid actor, Dictionary<string, string>[] rows, int[]? confirmedLines)
    {
        PreviewRow[] preview = [];
        async Task PreviewAsync(CivixDb db, Company Company)
        {
            var existing = await db.Volunteers.Select(v => new { v.Number, v.Name, v.ProtectedDetails }).ToArrayAsync();
            var settings = Settings(Company);
            preview = RegistryRules.Preview(settings, rows, existing.Select(v =>
                (v.Number, v.Name, Decode(v.ProtectedDetails).GetValueOrDefault("cf", ""))));
            if (confirmedLines == null) return;
            var valid = preview.Where(r => r.Error == null).ToArray();
            if (valid.Length == 0 || !valid.Select(r => r.Line).SequenceEqual(confirmedLines)) throw new InvalidDataException();
            foreach (var row in valid)
            {
                var v = new Volunteer { Name = "", Team = "" };
                Apply(settings, v, row.Values, actor, "Importazione");
                db.Volunteers.Add(v);
            }
        }
        if (confirmedLines != null) await WriteAsync("Importazione anagrafica completata", PreviewAsync);
        else
        {
            await using var db = await factory.CreateDbContextAsync();
            await PreviewAsync(db, await db.Companies.SingleAsync());
        }
        return preview;
    }

    private static Dictionary<string, string> ExportColumns(Account account, RegistrySettings settings)
    {
        var scope = AccessRulesExtensions.For(account).Export;
        if (scope == AccessScope.None) return [];
        var admin = account.AdditionalRoles.Append(account.Role).Any(r => r.Name == Role.Admin && r.CanExport);
        var allowed = ManageRegistry.Columns(settings);
        if (!admin)
        {
            foreach (var key in new[] { "matricola", "operativo", "associativo" }) allowed.Remove(key);
            foreach (var field in settings.Fields.Where(f => !f.Visible(false, scope == AccessScope.Self)))
                allowed.Remove(field.Key);
        }
        return allowed;
    }

    public async Task<Dictionary<string, string>> ExportColumnsAsync(Guid actor)
    {
        await using var db = await factory.CreateDbContextAsync();
        return ExportColumns(await ActorAsync(db, actor), Settings(await db.Companies.SingleAsync()));
    }

    public async Task<Sheet?> ExportAsync(Guid actor, string[] fields)
    {
        await using var db = await factory.CreateDbContextAsync();
        var account = await ActorAsync(db, actor);
        var rules = AccessRulesExtensions.For(account);
        if (rules.Export == AccessScope.None) return null;
        var settings = Settings(await db.Companies.SingleAsync());
        var allowed = ExportColumns(account, settings);
        if (fields.Length == 0 || fields.Distinct().Count() != fields.Length) throw new InvalidDataException();
        if (fields.Except(allowed.Keys).Any()) return null;
        var members = await db.Volunteers.AsNoTracking().Where(rules.Filter(rules.Export)).OrderBy(v => v.Name).ToArrayAsync();
        return new(fields.Select(f => allowed[f]).ToArray(), members.Select(v =>
        {
            var values = Values(v);
            return fields.Select(f => values.GetValueOrDefault(f, "")).ToArray();
        }).ToArray());
    }
}
