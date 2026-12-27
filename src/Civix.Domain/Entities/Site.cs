namespace Civix.Domain.Entities;

public sealed class Site
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string Kind { get; set; }
    public required string Address { get; set; }
    public required string Contacts { get; set; }
    public string[] Depots { get; set; } = [];
}
