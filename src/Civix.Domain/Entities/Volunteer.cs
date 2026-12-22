namespace Civix.Domain.Entities;

public sealed class Volunteer
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string Team { get; set; }
    public string? ProtectedPhone { get; set; }
    public Account? Account { get; set; }
}
