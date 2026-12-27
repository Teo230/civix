using System.Globalization;

namespace Civix.Domain.Entities;

public sealed record RegistrySettings
{
    public string[] Memberships { get; init; } = ["Socio", "Sospeso", "Ex socio", "Da verificare"];
    public string[] Statuses { get; init; } = ["Operativo", "Non operativo", "Da verificare"];
    public string Prefix { get; init; } = "V-";
    public int Digits { get; init; } = 5;
    public string CardTitle { get; init; } = "Tessera volontario";
    public RegistryField[] Fields { get; init; } =
    [
        new("cf", "Identificazione", "Codice fiscale"),
        new("nascita", "Nascita", "Data di nascita", FieldKind.Date),
        new("luogo", "Nascita", "Luogo di nascita"),
        new("residenza", "Indirizzi", "Residenza"),
        new("domicilio", "Indirizzi", "Domicilio"),
        new("telefono", "Recapiti", "Telefono", Audience: FieldAudience.Directory),
        new("posta", "Recapiti", "Email di contatto"),
        new("emergenza", "Emergenza", "Persona e telefono di emergenza"),
        new("professione", "Dati personali", "Professione"),
        new("iscrizione", "Dati associativi", "Data di iscrizione", FieldKind.Date, Audience: FieldAudience.Office)
    ];

    public RegistryField Phone => Fields.Single(f => f.Key == "telefono");

    public static string Text(string value, int limit, bool optional = false)
    {
        value = value.Trim();
        if (value.Length > limit || (!optional && value.Length == 0) || value.Any(char.IsControl))
            throw new InvalidDataException();
        return value;
    }

    public static string[] List(string[] entries, bool optional = false)
    {
        var items = entries
            .Select(i => Text(i, 60)).ToArray();
        if ((!optional && items.Length == 0) || items.Length > 40 ||
            items.Distinct(StringComparer.OrdinalIgnoreCase).Count() != items.Length)
            throw new InvalidDataException();
        return items;
    }

    public RegistrySettings AddField(string section, string label, FieldKind kind, string[] options,
        bool required, FieldAudience audience)
    {
        label = Text(label, 60);
        if (Fields.Length >= 50 || !Enum.IsDefined(kind) || !Enum.IsDefined(audience) ||
            Fields.Any(f => f.Label.Equals(label, StringComparison.OrdinalIgnoreCase)) ||
            new[] { "Nome", "Squadra", "Matricola", "Stato associativo", "Stato operativo" }
                .Contains(label, StringComparer.OrdinalIgnoreCase)) throw new InvalidDataException();
        if (options.Any(o => o.Contains('|'))) throw new InvalidDataException();
        var field = new RegistryField(Guid.NewGuid().ToString("N"), Text(section, 60), label, kind, required,
            audience, kind is FieldKind.Choice or FieldKind.Multiple ? List(options) : null);
        return this with { Fields = [.. Fields, field] };
    }

    public string NextNumber(ISet<string> used, ref int index)
    {
        string number;
        do
        {
            number = Prefix + (++index).ToString("D" + Digits, CultureInfo.InvariantCulture);
        } while (used.Contains(number));
        return number;
    }
}
