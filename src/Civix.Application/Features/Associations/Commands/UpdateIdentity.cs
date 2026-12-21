namespace Civix.Application.Features.Associations.Commands;

public sealed class UpdateIdentity(IAssociationStore store)
{
    public Task HandleAsync(Branding brand)
    {
        brand.Validate();
        return store.UpdateIdentityAsync(brand);
    }
}
