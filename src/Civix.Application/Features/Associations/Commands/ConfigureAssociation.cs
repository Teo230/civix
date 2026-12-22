using System.ComponentModel.DataAnnotations;
using Civix.Application.Common.Interfaces;

namespace Civix.Application.Features.Associations.Commands;

public enum SetupResult
{
    Created,
    AlreadyConfigured,
    InvalidCode
}

public sealed class ConfigureAssociation(IAssociationStore store, ISetupAudit audit)
{
    public async Task<SetupResult> HandleAsync(string code, string email, string password, Branding brand)
    {
        if (await store.IsConfiguredAsync()) return SetupResult.AlreadyConfigured;
        if (!audit.Accepts(code)) return SetupResult.InvalidCode;

        return await CreateAsync(email, password, brand);
    }

    public async Task<SetupResult> InitializeAsync(string email, string password, Branding brand)
    {
        if (await store.IsConfiguredAsync()) return SetupResult.AlreadyConfigured;
        return await CreateAsync(email, password, brand);
    }

    private async Task<SetupResult> CreateAsync(string email, string password, Branding brand)
    {
        var snapshot = Snapshot.New(brand);
        snapshot.Validate();
        email = email.Trim().ToLowerInvariant();
        if (email.Length > 254 || !new EmailAddressAttribute().IsValid(email) ||
            password.Length is < 12 or > 128 || string.IsNullOrWhiteSpace(password))
            throw new InvalidDataException();

        if (!await store.TryCreateAsync(snapshot, email, password)) return SetupResult.AlreadyConfigured;
        audit.Complete();
        return SetupResult.Created;
    }
}
