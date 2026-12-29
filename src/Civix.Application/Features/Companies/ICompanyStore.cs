namespace Civix.Application.Features.Companies;

public interface ICompanyStore
{
    Task<bool> IsConfiguredAsync();
    Task<bool> TryCreateAsync(Snapshot snapshot, string email, string password);
    Task UpdateIdentityAsync(Branding brand);
    Task UpdateRoleAsync(Guid? id, string? name);
    Task RestoreAsync(Snapshot snapshot);
    Task<Snapshot> ExportAsync();
}
