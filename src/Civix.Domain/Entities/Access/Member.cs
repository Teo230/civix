namespace Civix.Domain.Entities.Access;

public sealed record Member(Guid Id, string Name, string Team, Guid? AccountId, string? Email, bool Disabled,
    bool Activated, bool Linked, Guid[] Roles);
