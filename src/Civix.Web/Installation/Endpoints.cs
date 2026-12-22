using System.Security.Claims;
using System.Text.Json;
using Civix.Application.Common.Interfaces;
using Civix.Application.Features.Associations;
using Civix.Application.Features.Associations.Commands;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Civix.Web.Installation;

public static class Endpoints
{
    public static void MapInstallation(this WebApplication app)
    {
        var forms = app.MapGroup("/azioni").AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            if (!await http.RequestServices.GetRequiredService<IAntiforgery>().IsRequestValidAsync(http))
                return Results.BadRequest();
            return await next(context);
        });
        forms.MapPost("/configura", ConfigureAsync).RequireRateLimiting("access");
        forms.MapPost("/accedi", LoginAsync).RequireRateLimiting("access");
        forms.MapPost("/esci", async (HttpContext http) =>
        {
            await http.SignOutAsync();
            return Results.Redirect("/");
        }).RequireAuthorization();

        forms.MapPost("/identita", async (HttpRequest request, UpdateIdentity command) =>
        {
            try
            {
                await command.HandleAsync(await BrandAsync(await request.ReadFormAsync()));
                return Results.Redirect("/associazione?esito=ok");
            }
            catch (InvalidDataException) { return Results.Redirect("/associazione?esito=errore"); }
        }).RequireAuthorization("admin");

        forms.MapPost("/ruoli", async (HttpRequest request, UpdateRoles command) =>
        {
            var form = await request.ReadFormAsync();
            Guid? id = null;
            if (form.ContainsKey("roleId"))
            {
                if (!Guid.TryParse(form["roleId"], out var roleId)) return Results.BadRequest();
                id = roleId;
            }
            try
            {
                if (form["action"] == "delete" && id.HasValue)
                    await command.DeleteAsync(id.Value);
                else if (form["action"] == "save")
                    await command.SaveAsync(id, form["roleName"].ToString());
                else
                    return Results.BadRequest();
                return Results.Redirect("/associazione?esito=ruoli#ruoli");
            }
            catch (InvalidDataException)
            {
                return Results.Redirect("/associazione?esito=ruoli-errore#ruoli");
            }
        }).RequireAuthorization("admin");

        forms.MapPost("/ripristina", async (HttpRequest request, RestoreConfiguration command) =>
        {
            try
            {
                var form = await request.ReadFormAsync();
                if (form["confirm"] != "yes") throw new InvalidDataException();
                var data = await UploadAsync(form, "backup", Snapshot.Limit) ?? throw new InvalidDataException();
                await command.HandleAsync(data);
                return Results.Redirect("/associazione?esito=ripristinato");
            }
            catch (InvalidDataException)
            {
                return Results.Redirect("/associazione?esito=archivio");
            }
        }).RequireAuthorization("admin");

        app.MapGet("/configurazione.json", async (IAssociationStore store) =>
            Results.File(JsonSerializer.SerializeToUtf8Bytes(await store.ExportAsync()),
                "application/json", "civix-0.2.0.json")).RequireAuthorization("admin");

        app.MapGet("/immagini/{id:guid}", async (Guid id, IAssociationQueries queries) =>
        {
            var file = await queries.GetImageAsync(id);
            if (file is null) return Results.NotFound();
            return Results.File(file.Data, file.ContentType);
        });
    }

    private static async Task<IResult> ConfigureAsync(HttpRequest request, ConfigureAssociation command)
    {
        var form = await request.ReadFormAsync();
        try
        {
            if (form.ContainsKey("mode") || form.Files.GetFile("backup") != null) return Results.BadRequest();
            var result = await command.HandleAsync(form["token"].ToString(), form["email"].ToString(),
                form["password"].ToString(), await BrandAsync(form));
            return result switch
            {
                SetupResult.AlreadyConfigured => Results.Conflict(),
                SetupResult.InvalidCode => Results.Redirect("/?esito=codice"),
                SetupResult.Created => Results.Redirect("/?esito=creato"),
                _ => throw new InvalidOperationException()
            };
        }
        catch (InvalidDataException) { return Results.Redirect("/?esito=errore"); }
    }

    private static async Task<IResult> LoginAsync(HttpContext http, IAccountService accounts)
    {
        var form = await http.Request.ReadFormAsync();
        var account = await accounts.AuthenticateAsync(form["email"].ToString(), form["password"].ToString());
        if (account is null) return Results.Redirect("/?esito=accesso");

        var identity = new ClaimsIdentity([
            new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new Claim(ClaimTypes.Name, account.Email),
            new Claim(ClaimTypes.Role, account.RoleName)
        ], CookieAuthenticationDefaults.AuthenticationScheme);
        await http.SignInAsync(new ClaimsPrincipal(identity));
        return Results.Redirect("/");
    }

    private static async Task<Branding> BrandAsync(IFormCollection form) =>
        new(form["name"].ToString(), form["heading"].ToString(), form["color"].ToString(),
            await UploadAsync(form, "logo", Branding.ImageLimit), await UploadAsync(form, "icon", Branding.ImageLimit));

    private static async Task<byte[]?> UploadAsync(IFormCollection form, string name, int limit)
    {
        if (form.Files.GetFile(name) is not { } file) return null;
        if (file.Length > limit) throw new InvalidDataException();
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer);
        return buffer.ToArray();
    }
}
