namespace Civix.Domain.Entities.Access;

public sealed record PersonalData(string Email, string[] Roles, string? Name, string? Phone, string? DisplayName);
