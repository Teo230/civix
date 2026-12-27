using System.Text.RegularExpressions;
using Civix.Domain.Entities;
using static Civix.Domain.Entities.RegistrySettings;

namespace Civix.Application.Features.Registry;

public static class RegistryRules
{
    public static Dictionary<string, string> Validate(RegistrySettings settings, Dictionary<string, string> input)
    {
        if (input.Keys.Except(ManageRegistry.Columns(settings).Keys).Any()) throw new InvalidDataException();
        string Value(string key, string fallback = "") =>
            string.IsNullOrWhiteSpace(input.GetValueOrDefault(key)) ? fallback : input[key].Trim();
        var values = new Dictionary<string, string>
        {
            ["nome"] = Text(Value("nome"), 100),
            ["squadra"] = Text(Value("squadra"), 60, true),
            ["matricola"] = Text(Value("matricola"), 40, true).ToUpperInvariant(),
            ["associativo"] = Value("associativo", settings.Memberships[0]),
            ["operativo"] = Value("operativo", settings.Statuses[0])
        };
        if (!settings.Memberships.Contains(values["associativo"]) || !settings.Statuses.Contains(values["operativo"]))
            throw new InvalidDataException();
        foreach (var field in settings.Fields)
            values[field.Key] = field.Validate(Value(field.Key));
        return values;
    }

    public static Dictionary<string, string> Propose(RegistrySettings settings, Dictionary<string, string> original,
        Dictionary<string, string> input, bool phoneAllowed)
    {
        var changes = new Dictionary<string, string>();
        foreach (var (key, value) in input)
        {
            var field = settings.Fields.SingleOrDefault(f => f.Key == key);
            if (key != "nome" && (field == null || !field.Visible(false, true) || key == "telefono" && !phoneAllowed))
                throw new InvalidDataException();
            var normalized = field == null ? Text(value, 100) : field.Validate(value);
            if (original.GetValueOrDefault(key, "") != normalized) changes.Add(key, normalized);
        }
        if (changes.Count == 0) throw new InvalidDataException();
        return changes;
    }

    public static PreviewRow[] Preview(RegistrySettings settings, Dictionary<string, string>[] rows,
        IEnumerable<(string Number, string Name, string TaxCode)> existing)
    {
        var numbers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static string Normalize(string name) => Regex.Replace(name.Trim(), @"\s+", " ");
        foreach (var person in existing)
        {
            numbers.Add(person.Number);
            names.Add(Normalize(person.Name));
            if (person.TaxCode != "") codes.Add(person.TaxCode);
        }
        var index = 0;
        return rows.Select((row, i) =>
        {
            try
            {
                var values = Validate(settings, row);
                var number = values["matricola"];
                var name = Normalize(values["nome"]);
                var code = values["cf"];
                if (numbers.Contains(number) || names.Contains(name) || codes.Contains(code))
                    return new PreviewRow(i + 2, values, "Possibile duplicato per nome, codice fiscale o matricola");
                if (number == "") values["matricola"] = settings.NextNumber(numbers, ref index);
                numbers.Add(values["matricola"]);
                names.Add(name);
                if (code != "") codes.Add(code);
                return new PreviewRow(i + 2, values, null);
            }
            catch (InvalidDataException)
            {
                return new PreviewRow(i + 2, row, "Dati mancanti, formato o stato non valido");
            }
        }).ToArray();
    }
}
