namespace Civix.Application.Features.Associations.Commands;

public sealed class RestoreConfiguration(IAssociationStore store)
{
    public async Task HandleAsync(byte[] archive)
    {
        var snapshot = Snapshot.Read(archive);
        snapshot.Validate();
        await store.RestoreAsync(snapshot);
    }
}
