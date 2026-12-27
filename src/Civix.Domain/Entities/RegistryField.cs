using System.Globalization;

namespace Civix.Domain.Entities;

public enum FieldKind { Text, Number, Date, Boolean, Choice, Multiple }
public enum FieldAudience { Office, Personal, Directory }

public sealed record RegistryField(string Key, string Section, string Label, FieldKind Kind = FieldKind.Text,
    bool Required = false, FieldAudience Audience = FieldAudience.Personal, string[]? Choices = null)
{
    public string[] Options => Kind == FieldKind.Boolean ? ["Sì", "No"] : Choices ?? [];

    public bool Visible(bool admin, bool own) =>
        admin || Audience == FieldAudience.Directory || (own && Audience == FieldAudience.Personal);

    public string Validate(string value)
    {
        value = RegistrySettings.Text(value, Key == "telefono" ? 40 : 400, !Required);
        if (value == "") return value;
        var valid = Kind switch
        {
            FieldKind.Number => decimal.TryParse(value.Replace(',', '.'), NumberStyles.AllowDecimalPoint |
                NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _),
            FieldKind.Date => DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _),
            FieldKind.Boolean or FieldKind.Choice => Options.Contains(value),
            FieldKind.Multiple => value.Split('|').All(Options.Contains),
            _ => true
        };
        return valid ? value : throw new InvalidDataException(Label);
    }
}
