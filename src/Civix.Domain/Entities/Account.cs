namespace Civix.Domain.Entities;

public sealed class Account
{
    public Guid Id { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public required Guid RoleId { get; set; }
    public Role Role { get; set; } = null!;
}
