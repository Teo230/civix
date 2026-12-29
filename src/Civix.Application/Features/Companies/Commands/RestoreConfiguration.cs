namespace Civix.Application.Features.Companies.Commands;

public sealed class RestoreConfiguration(ICompanyStore store)
{
    public async Task HandleAsync(byte[] archive)
    {
        var snapshot = Snapshot.Read(archive);
        snapshot.Validate();
        await store.RestoreAsync(snapshot);
    }
}
