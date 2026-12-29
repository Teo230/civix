namespace Civix.Application.Features.Companies.Commands;

public sealed class UpdateIdentity(ICompanyStore store)
{
    public Task HandleAsync(Branding brand)
    {
        brand.Validate();
        return store.UpdateIdentityAsync(brand);
    }
}
