namespace Civix.Domain.Entities;

public sealed class Schedule
{
    public const string FileCheck = "attachment-check";
    public string Name { get; set; } = FileCheck;
    public int IntervalMinutes { get; set; } = 5;
    public DateTime NextRunUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastRunUtc { get; set; }
    public bool? Succeeded { get; set; }

    public void Validate()
    {
        if (Name != FileCheck || IntervalMinutes is < 1 or > 1440 ||
            NextRunUtc.Kind != DateTimeKind.Utc || LastRunUtc is { Kind: not DateTimeKind.Utc })
            throw new InvalidDataException();
    }
}
