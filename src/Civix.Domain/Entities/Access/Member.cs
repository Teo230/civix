namespace Civix.Domain.Entities.Access;

public sealed record Member(Guid Id, string Name, Guid? AccountId, string? Email, bool Disabled,
    bool Activated, bool Linked, Guid[] Roles);
