using Civix.Domain.Entities;
using static Civix.Domain.Entities.RegistrySettings;

namespace Civix.Application.Features.Registry;

public sealed class ManageRegistry(IRegistryStore store)
{
    public Task OrganizationAsync(string legal, string contacts, string registrations, string representative, string[] labels, string[] values)
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (labels.Length != values.Length || labels.Length > 40) throw new InvalidDataException();
        for (var i = 0; i < labels.Length; i++)
        {
            if (!fields.TryAdd(Text(labels[i], 60), Text(values[i], 240)))
                throw new InvalidDataException();
        }
        return store.SaveOrganizationAsync(new(Text(legal, 400, true), Text(contacts, 400, true),
            Text(registrations, 400, true), Text(representative, 100, true), fields));
    }

    public Task SiteAsync(Guid id, string name, string kind, string address, string contacts, string[] depots) =>
        store.SaveSiteAsync(new Site
        {
            Id = id, Name = Text(name, 100), Kind = Text(kind, 60), Address = Text(address, 240),
            Contacts = Text(contacts, 240, true), Depots = List(depots, true)
        });

    public Task TermAsync(Guid member, string title, DateOnly start, DateOnly end, byte[]? document)
    {
        if (start > end || document != null && (document.Length > 2097152 || !document.AsSpan().StartsWith("%PDF-"u8)))
            throw new InvalidDataException();
        return store.AddTermAsync(member, Text(title, 100), start, end, document);
    }

    public Task SettingsAsync(string[] memberships, string[] statuses, string prefix, int digits, string card)
    {
        if (digits is < 1 or > 10) throw new InvalidDataException();
        return store.ConfigureAsync(s => s with
        {
            Memberships = List(memberships),
            Statuses = List(statuses),
            Prefix = Text(prefix, 20, true).ToUpperInvariant(),
            Digits = digits,
            CardTitle = Text(card, 80)
        });
    }

    public Task FieldAsync(string key, string section, string label, FieldKind kind, string[] options,
        bool required, FieldAudience audience)
    {
        if (!Enum.IsDefined(audience)) throw new InvalidDataException();
        return store.ConfigureAsync(s =>
        {
            if (key == "") return s.AddField(section, label, kind, options, required, audience);
            if (!s.Fields.Any(f => f.Key == key)) throw new InvalidDataException();
            return s with
            {
                Fields = s.Fields.Select(f => f.Key == key ? f with { Required = required, Audience = audience } : f).ToArray()
            };
        });
    }

    public static Dictionary<string, string> Columns(RegistrySettings settings)
    {
        var result = new Dictionary<string, string>
        {
            ["nome"] = "Nome", ["squadra"] = "Squadra", ["matricola"] = "Matricola",
            ["associativo"] = "Stato associativo", ["operativo"] = "Stato operativo"
        };
        foreach (var field in settings.Fields) result.Add(field.Key, field.Label);
        return result;
    }

    public static Dictionary<string, string>[] Map(Sheet sheet, string[] keys, RegistrySettings settings)
    {
        var assigned = keys.Where(k => k != "").ToArray();
        if (keys.Length != sheet.Headers.Length || !assigned.Contains("nome") ||
            assigned.Distinct().Count() != assigned.Length || assigned.Except(Columns(settings).Keys).Any())
            throw new InvalidDataException();
        var dates = settings.Fields.Where(f => f.Kind == FieldKind.Date).Select(f => f.Key).ToHashSet();
        string Value(string[] row, string key)
        {
            var value = row.ElementAtOrDefault(Array.IndexOf(keys, key)) ?? "";
            if (dates.Contains(key) && sheet.Excel && int.TryParse(value, out var serial) && serial is > 60 and <= 2958465)
                return DateTime.FromOADate(serial).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            return value;
        }
        return sheet.Rows.Select(row => assigned.ToDictionary(key => key, key => Value(row, key))).ToArray();
    }
}
