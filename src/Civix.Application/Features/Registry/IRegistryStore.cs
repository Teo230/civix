using Civix.Domain.Entities;

namespace Civix.Application.Features.Registry;

public sealed record Organization(string Legal, string Contacts, string Registrations, string Representative,
    Dictionary<string, string> Extra);
public sealed record Term(Guid Id, string Person, string Title, DateOnly Start, DateOnly End, bool Document);
public sealed record Structure(Organization Details, Site[] Sites, Term[] Terms);

public sealed record Entry(Guid Id, string Number, string Name, string Team, string Membership, string Status, bool Pending);
public sealed record RecordView(Entry Person, Guid Revision, RegistryField[] Fields, Dictionary<string, string> Values,
    Dictionary<string, string>? Proposal, RegistryEvent[] History);
public sealed record Change(Guid Id, Guid Revision, Dictionary<string, string> Values);
public sealed record Sheet(string[] Headers, string[][] Rows, bool Excel = false);
public sealed record PreviewRow(int Line, Dictionary<string, string> Values, string? Error);

public interface IRegistryStore
{
    Task<Structure> StructureAsync();
    Task SaveOrganizationAsync(Organization details);
    Task SaveSiteAsync(Site site);
    Task AddTermAsync(Guid member, string title, DateOnly start, DateOnly end, byte[]? document);
    Task<byte[]?> DocumentAsync(Guid id);
    Task<RegistrySettings> SettingsAsync();
    Task ConfigureAsync(Func<RegistrySettings, RegistrySettings> update);
    Task<Entry[]> EntriesAsync();
    Task<RecordView?> RecordAsync(Guid id);
    Task<RecordView?> PersonalAsync(Guid actor);
    Task SaveAsync(Guid actor, Change change);
    Task ProposeAsync(Guid actor, Change change);
    Task ReviewAsync(Guid actor, Guid id, Guid revision, bool approve);
    Task<PreviewRow[]> ImportAsync(Guid actor, Dictionary<string, string>[] rows, int[]? confirmedLines);
    Task<Dictionary<string, string>> ExportColumnsAsync(Guid actor);
    Task<Sheet?> ExportAsync(Guid actor, string[] fields);
}

public interface ICardWriter
{
    byte[] Create(string association, string heading, string color, byte[]? logo, string title, Entry person);
}
