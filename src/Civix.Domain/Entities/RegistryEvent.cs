namespace Civix.Domain.Entities;

public sealed class RegistryEvent
{
    public Guid Id { get; set; }
    public Guid VolunteerId { get; set; }
    public Guid? ActorId { get; set; }
    public DateTime AtUtc { get; set; } = DateTime.UtcNow;
    public required string Action { get; set; }
    public required string Membership { get; set; }
    public required string Status { get; set; }
}
