namespace Civix.Domain.Entities.Access;

public sealed record PersonalData(string Email, string[] Roles, string? Name, string? Team, string? Phone, string? DisplayName);
