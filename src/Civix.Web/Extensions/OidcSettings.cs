using Civix.Application.Common.Interfaces;
using Civix.Application.Features.Access;
using Civix.Domain.Entities.Access;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;

namespace Civix.Web.Extensions;

internal sealed class OidcSettings(IOptionsMonitorCache<OpenIdConnectOptions> cache)
{
    internal const string Scheme = "CivixOidc";
    private volatile Provider? current;
    public bool Enabled => current != null;

    public void Set(Provider? provider)
    {
        current = provider;
        cache.TryRemove(Scheme);
    }

    public void Configure(OpenIdConnectOptions options)
    {
        var provider = current;
        options.Authority = provider?.Authority ?? "https://disabled.invalid";
        options.ClientId = provider?.ClientId ?? "disabled";
        options.ClientSecret = provider?.Secret;
        options.ResponseType = "code";
        options.UsePkce = true;
        options.MapInboundClaims = false;
        // Bind a pending authorization to the exact configuration that initiated it.
        const string revisionKey = "civix.provider";
        var revision = Guid.NewGuid().ToString("N");
        options.Events.OnRedirectToIdentityProvider = context =>
        {
            context.Properties.Items[revisionKey] = revision;
            return Task.CompletedTask;
        };
        options.Events.OnAuthorizationCodeReceived = context =>
        {
            if (provider == null || !ReferenceEquals(provider, current) ||
                context.Properties?.Items.Remove(revisionKey, out var original) != true || original != revision)
                context.Fail("Provider changed during authentication.");
            return Task.CompletedTask;
        };
        options.Events.OnTokenValidated = async context =>
        {
            var subject = context.Principal?.FindFirst("sub")?.Value;
            if (provider == null || !ReferenceEquals(provider, current) || string.IsNullOrWhiteSpace(subject) ||
                context.SecurityToken.Issuer != provider.Authority)
            {
                context.Fail("Unknown provider.");
                return;
            }
            var accounts = context.HttpContext.RequestServices.GetRequiredService<IAccountService>();
            var account = await accounts.ExternalAsync(provider.Authority, subject);
            if (account == null) context.Fail("Unknown account.");
            else
            {
                context.Principal = SecurityExtensions.Principal(account);
                context.Properties!.ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(account.Minutes);
            }
        };
        options.Events.OnRemoteFailure = context =>
        {
            context.HandleResponse();
            context.Response.Redirect("/?esito=accesso");
            return Task.CompletedTask;
        };
    }
}
