using System.Security.Cryptography;
using Civix.Application.Features.Access;
using Civix.Application.Features.Associations;
using Civix.Application.Features.Associations.Commands;
using Civix.Infrastructure.Installation;

namespace Civix.Web.Extensions;

internal sealed class AccessStartup(IServiceScopeFactory factory, OidcSettings oidc,
    SetupAudit audit, IHostEnvironment environment, ILogger<AccessStartup> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = factory.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var email = Environment.GetEnvironmentVariable("CIVIX_ADMIN_EMAIL");
        var password = Environment.GetEnvironmentVariable("CIVIX_ADMIN_PASSWORD");
        var name = Environment.GetEnvironmentVariable("CIVIX_ASSOCIATION_NAME");
        if (email != null || password != null || name != null)
        {
            await services.GetRequiredService<ConfigureAssociation>().InitializeAsync(email ?? "", password ?? "",
                new Branding(name ?? "", "", "#1557a0", null, null));
        }
        // Only a database still waiting for the wizard needs a setup code.
        audit.Initialize(await services.GetRequiredService<IAssociationStore>().IsConfiguredAsync(), environment);
        try { oidc.Set(await services.GetRequiredService<IAccessStore>().ProviderAsync()); }
        catch (CryptographicException)
        {
            logger.LogError("Impossibile decifrare il segreto OpenID Connect. Verifica le chiavi del servizio.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
