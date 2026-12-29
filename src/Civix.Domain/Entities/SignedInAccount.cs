namespace Civix.Domain.Entities;

public sealed record SignedInAccount(Guid Id, string Email, string[] Roles, Guid Stamp, int Minutes, string? DisplayName = null);
