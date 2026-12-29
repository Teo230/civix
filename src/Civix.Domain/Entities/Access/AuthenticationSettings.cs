namespace Civix.Domain.Entities.Access;

public sealed record AuthenticationSettings(int MinimumLength, int SessionMinutes,
    string? Authority, string? ClientId);
