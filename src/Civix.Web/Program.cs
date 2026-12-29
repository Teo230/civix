using System.Reflection;
using Civix.Application.Features.Access;
using Civix.Infrastructure.Installation;
using Civix.Web.Components;
using Civix.Web.Extensions;
using Civix.Web.Installation;
using Microsoft.Extensions.Hosting.WindowsServices;

if (args is ["--provision-postgres", var port])
{
    Environment.ExitCode = await PostgresProvisioning.RunAsync(port);
    return;
}

var recovery = args.Contains("--recover-admin");
if (recovery && (args is not ["--recover-admin", _] || string.IsNullOrWhiteSpace(args[1])))
{
    Console.Error.WriteLine("Uso: Civix.Web --recover-admin email");
    Environment.ExitCode = 2;
    return;
}
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = recovery ? [] : args,
    ContentRootPath = WindowsServiceHelpers.IsWindowsService() ? AppContext.BaseDirectory : null
});
builder.Configuration.AddUserSecrets<Program>();

builder.ConfigureWindowsService(recovery);
builder.Services.AddCivixServices(builder.Configuration);
builder.Services.AddCivixSecurity();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (recovery)
{
    await using var scope = app.Services.CreateAsyncScope();
    try
    {
        var store = scope.ServiceProvider.GetRequiredService<IAccessStore>();
        Console.WriteLine(await store.RecoverAsync(args[1].Trim().ToLowerInvariant()));
    }
    catch (InvalidDataException)
    {
        Console.Error.WriteLine("Amministratore attivo non trovato.");
        Environment.ExitCode = 1;
    }
    return;
}

app.UseCivixPipeline();
app.MapInstallation();
app.MapDistribution();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
