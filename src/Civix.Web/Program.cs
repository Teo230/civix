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

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = WindowsServiceHelpers.IsWindowsService() ? AppContext.BaseDirectory : null
});

builder.ConfigureWindowsService();
builder.Services.AddCivixServices(builder.Configuration);
builder.Services.AddCivixSecurity();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

app.UseCivixPipeline();
app.MapInstallation();
app.MapDistribution();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
