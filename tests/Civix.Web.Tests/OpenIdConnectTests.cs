using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Civix.Application.Common.Interfaces;
using Civix.Application.Features.Access;
using Civix.Domain.Entities;
using Civix.Domain.Entities.Access;
using Civix.Web.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Civix.Web.Tests;

public sealed class OpenIdConnectTests
{
    private const string Issuer = "https://issuer.example.test";

    [Theory]
    [InlineData("member", false, true)]
    [InlineData("unknown", false, false)]
    [InlineData("member", true, false)]
    public async Task OnlyLinkedSubjectsFromTheCurrentProviderReceiveLocalRoles(string subject, bool changeProvider, bool linked)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddCivixSecurity();
        builder.Services.AddSingleton<IAccountService, Accounts>();
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "test" };
        using var handler = new TokenEndpoint();
        using var client = new HttpClient(handler);
        builder.Services.Configure<OpenIdConnectOptions>(OidcSettings.Scheme, options =>
        {
            options.Configuration = new OpenIdConnectConfiguration
            {
                Issuer = Issuer,
                AuthorizationEndpoint = Issuer + "/authorize",
                TokenEndpoint = Issuer + "/token"
            };
            options.Configuration.SigningKeys.Add(key);
            options.Backchannel = client;
        });
        await using var app = builder.Build();
        var settings = app.Services.GetRequiredService<OidcSettings>();
        settings.Set(new Provider(Issuer, "test", "test-secret"));

        using var scope = app.Services.CreateScope();
        var start = Request(scope);
        await start.ChallengeAsync(OidcSettings.Scheme, new AuthenticationProperties { RedirectUri = "/" });
        var location = new Uri(start.Response.Headers.Location.ToString());
        var query = QueryHelpers.ParseQuery(location.Query);
        Assert.True(query.ContainsKey("code_challenge"));
        Assert.Equal("issuer.example.test", location.Host);
        handler.Token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = "test",
            Expires = DateTime.UtcNow.AddMinutes(2),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = subject, ["nonce"] = query["nonce"].ToString(), ["role"] = Role.Admin
            }
        });

        if (changeProvider) settings.Set(new Provider(Issuer, "another-client", "another-secret"));
        using var callbackScope = app.Services.CreateScope();
        var callback = Request(callbackScope);
        callback.Request.Method = "POST";
        callback.Request.ContentType = "application/x-www-form-urlencoded";
        callback.Request.Path = "/signin-oidc";
        callback.Request.Headers.Cookie = string.Join("; ", start.Response.GetTypedHeaders().SetCookie
            .Select(c => c.Name + "=" + c.Value));
        callback.Request.Form = new FormCollection(new() { ["code"] = "one", ["state"] = query["state"] });
        var handlers = callback.RequestServices.GetRequiredService<IAuthenticationHandlerProvider>();
        var remote = await handlers.GetHandlerAsync(callback, OidcSettings.Scheme);
        await Assert.IsAssignableFrom<IAuthenticationRequestHandler>(remote).HandleRequestAsync();
        var cookie = callback.Response.GetTypedHeaders().SetCookie
            .SingleOrDefault(c => c.Name.ToString() == ".AspNetCore.Cookies");
        Assert.Equal(!changeProvider, handler.Called);
        if (!linked)
        {
            Assert.Null(cookie);
            Assert.Equal("/?esito=accesso", callback.Response.Headers.Location.ToString());
            return;
        }

        Assert.NotNull(cookie);
        var options = callback.RequestServices.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);
        var ticket = options.TicketDataFormat.Unprotect(cookie.Value.ToString());
        Assert.NotNull(ticket);
        Assert.True(ticket.Principal.IsInRole("Volontario"));
        Assert.False(ticket.Principal.IsInRole(Role.Admin));
    }

    private static DefaultHttpContext Request(IServiceScope scope)
    {
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("client.example.test");
        return context;
    }

    private sealed class TokenEndpoint : HttpMessageHandler
    {
        public string Token { get; set; } = "";
        public bool Called { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Called = true;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { id_token = Token, access_token = "test", token_type = "Bearer" })
            });
        }
    }

    private sealed class Accounts : IAccountService
    {
        public Task<SignedInAccount?> AuthenticateAsync(string email, string password) => throw new NotSupportedException();
        public Task<SignedInAccount?> SessionAsync(Guid id, Guid stamp) => throw new NotSupportedException();

        public Task<SignedInAccount?> ExternalAsync(string issuer, string subject) =>
            Task.FromResult<SignedInAccount?>(issuer == Issuer && subject == "member" ?
                new(Guid.NewGuid(), "test@example.test", ["Volontario"], Guid.NewGuid(), 240) : null);
    }
}
