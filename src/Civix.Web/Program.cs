using Civix.Web.Components;
using Civix.Web.Installation;
using Civix.Web.Operations;
using Civix.Web.Persistence;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connection = builder.Configuration.GetConnectionString("Civix") ??
    new NpgsqlConnectionStringBuilder
    {
        Host = "db", Database = "civix", Username = "civix",
        Password = builder.Configuration["Database:Password"] ??
            throw new InvalidOperationException("Set Database__Password or ConnectionStrings__Civix.")
    }.ConnectionString;
builder.Services.AddDbContextFactory<CivixDb>(o => o.UseNpgsql(connection));
builder.Services.AddScoped<Installer>();
builder.Services.AddScoped<IPasswordHasher<Account>, PasswordHasher<Account>>();
builder.Services.AddSingleton<AttachmentStore>();
builder.Services.AddSingleton<ServiceLog>();
builder.Services.AddHostedService<Scheduler>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath = "/";
    options.AccessDeniedPath = "/";
    options.Cookie.SameSite = SameSiteMode.Strict;
    if (builder.Configuration.GetValue<bool>("Civix:SecureCookies"))
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromHours(4);
    options.Events.OnValidatePrincipal = async context =>
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<CivixDb>();
        if (!Guid.TryParse(context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var id)
            || !await db.Accounts.AnyAsync(a => a.Id == id && a.RoleName == Role.Admin))
            context.RejectPrincipal();
    };
});
builder.Services.AddAuthorizationBuilder().AddPolicy("admin", p => p.RequireRole(Role.Admin));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("access", limiter =>
    {
        limiter.PermitLimit = 20;
        limiter.Window = TimeSpan.FromMinutes(1);
    });
});
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
    await scope.ServiceProvider.GetRequiredService<Installer>().InitializeAsync(app.Configuration);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.Use(async (http, next) =>
{
    http.Response.Headers.XContentTypeOptions = "nosniff";
    http.Response.Headers.CacheControl = "no-cache, no-store";
    await next();
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapInstallation();

// Keep the source offer available independently of the Blazor circuit.
app.MapGet("/licenza", () => Results.File(Path.Combine(AppContext.BaseDirectory, "LICENSE"), "text/plain; charset=utf-8"));
app.MapGet("/attribuzioni", () => Results.File(Path.Combine(AppContext.BaseDirectory, "THIRD-PARTY-NOTICES.md"), "text/plain; charset=utf-8"));
app.MapGet("/sorgenti", () =>
{
    var archive = Path.Combine(AppContext.BaseDirectory, "civix-source.zip");
    if (File.Exists(archive))
        return Results.File(archive, "application/zip", "civix-source.zip");

    // Development builds can point to the matching repository or an external archive.
    return Results.Redirect(app.Configuration["Civix:SourceUrl"] ?? "https://github.com/Teo230/civix");
});

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
