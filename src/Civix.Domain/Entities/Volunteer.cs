namespace Civix.Domain.Entities;

public sealed class Volunteer
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string Team { get; set; }
    public string? ProtectedPhone { get; set; }
    public string Number { get; set; } = "";
    public string Membership { get; set; } = "Socio";
    public string Status { get; set; } = "Operativo";
    public string? ProtectedDetails { get; set; }
    public string? ProtectedProposal { get; set; }
    public Guid Revision { get; set; } = Guid.NewGuid();
    public List<RegistryEvent> History { get; set; } = [];
    public Account? Account { get; set; }
}
