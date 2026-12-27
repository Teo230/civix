using System.Text.RegularExpressions;

namespace Civix.Domain.Entities;

public sealed class Association
{
    public string? RegistryConfiguration { get; set; }
    public string? OrganizationDetails { get; set; }
    public int MinimumLength { get; set; } = 12;
    public int SessionMinutes { get; set; } = 240;
    public string? Authority { get; set; }
    public string? ClientId { get; set; }
    public string? ProtectedSecret { get; set; }

    public int Id { get; set; } = 1;
    public required string Name { get; set; }
    public string Heading { get; set; } = "";
    public string Color { get; set; } = "#1557a0";
    public Guid? LogoId { get; set; }
    public Guid? IconId { get; set; }

    public static void ValidateIdentity(string name, string heading, string color)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100 ||
            heading is not { Length: <= 140 } || color is null ||
            !Regex.IsMatch(color, @"\A#[0-9a-fA-F]{6}\z"))
            throw new InvalidDataException();
    }
}
