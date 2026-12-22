using System.Security.Claims;
using System.Threading.RateLimiting;
using Civix.Application.Common.Interfaces;
using Civix.Domain.Entities;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.RateLimiting;

namespace Civix.Web.Extensions;

internal static class SecurityExtensions
{
    public static IServiceCollection AddCivixSecurity(this IServiceCollection services)
    {
        services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);
        services.AddSingleton<OidcSettings>();
        services.AddOptions<OpenIdConnectOptions>(OidcSettings.Scheme)
            .Configure<OidcSettings>((options, settings) => settings.Configure(options));
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
        {
            options.LoginPath = "/";
            options.AccessDeniedPath = "/";
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.SlidingExpiration = false;
            options.ExpireTimeSpan = TimeSpan.FromHours(4);
            options.Events.OnValidatePrincipal = ValidatePrincipalAsync;
        }).AddOpenIdConnect(OidcSettings.Scheme, _ => { });
        services.AddAuthorizationBuilder().AddPolicy("admin", p => p.RequireRole(Role.Admin));
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("access", http => RateLimitPartition.GetFixedWindowLimiter(
                (http.Connection.RemoteIpAddress, http.GetEndpoint()?.DisplayName),
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 20,
                    Window = TimeSpan.FromMinutes(1)
                }));
        });
        return services;
    }

    internal static ClaimsPrincipal Principal(SignedInAccount account, DateTimeOffset? issued = null) =>
        new(new ClaimsIdentity([
            new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new Claim(ClaimTypes.Name, account.Email),
            new Claim("display_name", account.DisplayName ?? ""),
            new Claim("stamp", account.Stamp.ToString()),
            new Claim("issued", (issued ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds().ToString()),
            .. account.Roles.Select(role => new Claim(ClaimTypes.Role, role))
        ], CookieAuthenticationDefaults.AuthenticationScheme));

    private static async Task ValidatePrincipalAsync(CookieValidatePrincipalContext context)
    {
        var accounts = context.HttpContext.RequestServices.GetRequiredService<IAccountService>();
        if (!Guid.TryParse(context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id)
            || !Guid.TryParse(context.Principal?.FindFirst("stamp")?.Value, out var stamp)
            || await accounts.SessionAsync(id, stamp) is not { } account
            || context.Properties.IssuedUtc is not { } issued
            || issued.AddMinutes(account.Minutes) <= DateTimeOffset.UtcNow)
        {
            context.RejectPrincipal();
            return;
        }
        context.ReplacePrincipal(Principal(account, issued));
    }
}
