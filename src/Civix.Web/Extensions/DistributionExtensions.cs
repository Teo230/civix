namespace Civix.Web.Extensions;

internal static class DistributionExtensions
{
    public static void MapDistribution(this IEndpointRouteBuilder app)
    {
        // Keep the source offer available independently of the Blazor circuit.
        app.MapGet("/licenza", () => Results.File(Path.Combine(AppContext.BaseDirectory, "LICENSE"), "text/plain; charset=utf-8"));
        app.MapGet("/attribuzioni", () => Results.File(Path.Combine(AppContext.BaseDirectory, "THIRD-PARTY-NOTICES.md"), "text/plain; charset=utf-8"));
        app.MapGet("/sorgenti", () =>
        {
            var archive = Path.Combine(AppContext.BaseDirectory, "civix-source.zip");
            if (File.Exists(archive))
                return Results.File(archive, "application/zip", "civix-source.zip");

            return Results.Redirect("https://github.com/Teo230/civix");
        });
    }
}
