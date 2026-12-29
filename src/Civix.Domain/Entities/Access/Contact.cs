namespace Civix.Domain.Entities.Access;

public sealed record Contact(Guid Id, string Name, string? Phone, bool Editable,
    Dictionary<string, string> Fields);
