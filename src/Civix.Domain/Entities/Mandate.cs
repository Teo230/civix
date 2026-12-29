namespace Civix.Domain.Entities;

public sealed class Mandate
{
    public Guid Id { get; set; }
    public Guid VolunteerId { get; set; }
    public Volunteer Volunteer { get; set; } = null!;
    public required string Title { get; set; }
    public DateOnly Start { get; set; }
    public DateOnly End { get; set; }
    public byte[]? ProtectedDocument { get; set; }
}
