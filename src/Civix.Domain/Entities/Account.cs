namespace Civix.Domain.Entities;

public sealed class Account
{
    public string? DisplayName { get; set; }
    public Guid? VolunteerId { get; set; }
    public Volunteer? Volunteer { get; set; }
    public List<Role> AdditionalRoles { get; set; } = [];
    public bool Disabled { get; set; }
    public Guid Stamp { get; set; } = Guid.NewGuid();
    public string? CodeHash { get; set; }
    public DateTime? ExpiresUtc { get; set; }
    public string? ExternalKey { get; set; }

    public Guid Id { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public required Guid RoleId { get; set; }
    public Role Role { get; set; } = null!;
}
