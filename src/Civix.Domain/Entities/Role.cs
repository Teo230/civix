namespace Civix.Domain.Entities;

public sealed class Role
{
    public const string Admin = "Amministratore";
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }

    public static void ValidateSet(string[] roles)
    {
        if (roles.Length is < 1 or > 24 || !roles.Contains(Admin) ||
            roles.Any(r => string.IsNullOrWhiteSpace(r) || r.Length > 50 || r != r.Trim() || r.Contains('\0')) ||
            roles.Distinct(StringComparer.OrdinalIgnoreCase).Count() != roles.Length)
            throw new InvalidDataException();
    }
}
