using Civix.Web.Components;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
if (!app.Configuration.GetValue<bool>("DOTNET_RUNNING_IN_CONTAINER"))
{
    app.UseHttpsRedirection();
}

app.UseAntiforgery();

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
