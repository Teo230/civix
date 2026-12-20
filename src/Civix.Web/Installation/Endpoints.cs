using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Civix.Web.Operations;
using Civix.Web.Persistence;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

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

        forms.MapPost("/identita", async (HttpRequest request, CivixDb db, Installer installer, ServiceLog log) =>
        {
            try
            {
                await installer.SaveAsync(await db.Associations.SingleAsync(), await BrandAsync(await request.ReadFormAsync()));
                log.Write("Identità associativa aggiornata");
                return Results.Redirect("/associazione?esito=ok");
            }
            catch (InvalidDataException) { return Results.Redirect("/associazione?esito=errore"); }
        }).RequireAuthorization("admin");

        app.MapGet("/configurazione.json", async (Installer installer) =>
            Results.File(JsonSerializer.SerializeToUtf8Bytes(await installer.ExportAsync()),
                "application/json", "civix-0.2.0.json")).RequireAuthorization("admin");

        app.MapGet("/immagini/{id:guid}", async (Guid id, CivixDb db, AttachmentStore files) =>
        {
            var file = await db.Attachments.FindAsync(id);
            if (file is null) return Results.NotFound();
            return Results.File(await files.ReadAsync(file), file.ContentType);
        });
    }

    private static async Task<IResult> ConfigureAsync(HttpRequest request, IConfiguration config,
        CivixDb db, Installer installer)
    {
        if (await db.Associations.AnyAsync()) return Results.Conflict();
        var form = await request.ReadFormAsync();
        if (config["Setup:Token"] is not { Length: >= 24 } token ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(token),
                Encoding.UTF8.GetBytes(form["token"].ToString())))
            return Results.Redirect("/?esito=codice");

        try
        {
            var snapshot = form["mode"].ToString() switch
            {
                "new" => Snapshot.New(await BrandAsync(form), form["roles"].ToString()),
                "restore" => Snapshot.Read(await UploadAsync(form, "backup", Snapshot.Limit)
                    ?? throw new InvalidDataException()),
                _ => throw new InvalidDataException()
            };
            await installer.CreateAsync(snapshot, form["email"].ToString(), form["password"].ToString());
            return Results.Redirect("/?esito=creato");
        }
        catch (InvalidDataException) { return Results.Redirect("/?esito=errore"); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            return Results.Conflict();
        }
    }

    private static async Task<IResult> LoginAsync(HttpContext http, CivixDb db, IPasswordHasher<Account> hasher)
    {
        var form = await http.Request.ReadFormAsync();
        var email = form["email"].ToString().Trim().ToLowerInvariant();
        var password = form["password"].ToString();
        var account = await db.Accounts.SingleOrDefaultAsync(a => a.Email == email);
        if (account is null || password.Length > 128 ||
            hasher.VerifyHashedPassword(account, account.PasswordHash, password) == PasswordVerificationResult.Failed)
            return Results.Redirect("/?esito=accesso");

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
            await UploadAsync(form, "logo", AttachmentStore.Limit), await UploadAsync(form, "icon", AttachmentStore.Limit));

    private static async Task<byte[]?> UploadAsync(IFormCollection form, string name, int limit)
    {
        if (form.Files.GetFile(name) is not { } file) return null;
        if (file.Length > limit) throw new InvalidDataException();
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer);
        return buffer.ToArray();
    }
}
