using System.Security.Claims;
using System.Text.Json;
using Civix.Application.Features.Access;
using Civix.Application.Features.Registry;
using Civix.Domain.Entities.Access;
using Civix.Domain.Enumerations;
using Civix.Web.Extensions;

namespace Civix.Web.Installation;

internal static class AccessEndpoints
{
    internal static Guid Actor(this ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    internal static void MapAccess(this RouteGroupBuilder forms)
    {
        forms.MapPost("/accessi", AdminAsync).RequireAuthorization("admin");
        forms.MapPost("/attiva", async (HttpRequest request, IAccessStore store) =>
        {
            var form = await request.ReadFormAsync();
            var ok = await store.ActivateAsync(form["code"].ToString().Trim(), form["password"].ToString());
            return Results.Redirect(ok ? "/?esito=attivato" : "/attiva?errore=true");
        }).RequireRateLimiting("access");
        forms.MapPost("/oidc", (OidcSettings settings) => settings.Enabled
            ? Results.Challenge(new() { RedirectUri = "/" }, [OidcSettings.Scheme])
            : Results.NotFound()).RequireRateLimiting("access");

        forms.MapPost("/profilo", async (HttpContext http, ManageAccess command) =>
        {
            var form = await http.Request.ReadFormAsync();
            if (!form.ContainsKey("displayName")) return Results.BadRequest();
            try
            {
                return await command.ProfileAsync(http.User.Actor(), form["displayName"].ToString(),
                    form.TryGetValue("phone", out var phone) ? phone.ToString() : null)
                    ? Results.Redirect("/profilo?esito=ok") : Results.StatusCode(403);
            }
            catch (InvalidDataException) { return Results.Redirect("/profilo?esito=errore"); }
        }).RequireAuthorization();

        forms.MapPost("/telefono", async (HttpContext http, ManageAccess command) =>
        {
            var form = await http.Request.ReadFormAsync();
            if (!form.ContainsKey("phone") || !Guid.TryParse(form["member"], out var id)) return Results.BadRequest();
            try
            {
                return await command.PhoneAsync(http.User.Actor(), id, form["phone"].ToString())
                    ? Results.Redirect("/anagrafica?salvato=true") : Results.StatusCode(403);
            }
            catch (InvalidDataException) { return Results.BadRequest(); }
        }).RequireAuthorization();

        forms.MapGet("/personale.json", async (ClaimsPrincipal user, IAccessStore store, IRegistryStore registry) =>
        {
            var data = (await store.ProfileAsync(user.Actor())).Data;
            var record = await registry.PersonalAsync(user.Actor());
            return Results.File(JsonSerializer.SerializeToUtf8Bytes(new
            {
                data.Email,
                data.Roles,
                data.Name,
                data.Team,
                data.Phone,
                data.DisplayName,
                record?.Person.Number,
                record?.Person.Membership,
                record?.Person.Status,
                Fields = record?.Fields.ToDictionary(f => f.Label, f => record.Values.GetValueOrDefault(f.Key))
            }), "application/json", "dati-personali.json");
        }).RequireAuthorization();

        forms.MapPost("/esporta", async (HttpContext http, ManageAccess command) =>
        {
            var form = await http.Request.ReadFormAsync();
            try
            {
                var data = await command.ExportAsync(http.User.Actor(), form["field"].ToArray()!);
                return data == null ? Results.StatusCode(403) :
                    Results.File(JsonSerializer.SerializeToUtf8Bytes(data), "application/json", "volontari.json");
            }
            catch (InvalidDataException) { return Results.BadRequest(); }
        }).RequireAuthorization();
    }

    private static async Task<IResult> AdminAsync(HttpContext http, ManageAccess command,
        IAccessStore store, OidcSettings oidc)
    {
        var form = await http.Request.ReadFormAsync();
        string Value(string key) => form[key].ToString();
        Guid Id() => Guid.Parse(Value("id"));
        Guid[] Roles() => form["roles"].Select(r => Guid.Parse(r!)).ToArray();
        int Number(string key) => int.Parse(Value(key));
        var action = Value("action");
        var page = action switch
        {
            "policy" => "/ruoli",
            "settings" or "provider" or "disconnect" => "/autenticazione",
            _ => "/accessi"
        };
        try
        {
            switch (action)
            {
                case "link-self":
                    await store.LinkAdministratorAsync(http.User.Actor(), Id());
                    break;
                case "register":
                    await command.RegisterAsync(http.User.Actor(), Value("name"), Value("team"));
                    break;
                case "invite":
                    return ShowCode(await command.InviteAsync(Id(), Value("email"), Roles()));
                case "reset":
                    if (Id() == http.User.Actor()) throw new InvalidDataException();
                    return ShowCode(await store.ResetAsync(Id()));
                case "policy":
                    await command.PolicyAsync(Id(), (AccessScope)Number("read"), (AccessScope)Number("write"),
                        Value("export") == "yes");
                    break;
                case "settings":
                    await command.SettingsAsync(Number("minimum"), Number("minutes"));
                    break;
                case "provider":
                case "disconnect":
                    Provider? provider = action == "disconnect" ? null :
                        new(Value("authority"), Value("client"), Value("secret"));
                    await command.ProviderAsync(provider);
                    oidc.Set(provider);
                    break;
                default:
                    if (Id() == http.User.Actor()) throw new InvalidDataException();
                    await store.ChangeAsync(Id(), action, Roles(), Value("subject"));
                    break;
            }
            return Results.Redirect($"{page}?esito=ok");
        }
        catch (Exception ex) when (ex is InvalidDataException or FormatException or OverflowException)
        {
            return Results.Redirect($"{page}?esito=errore");
        }
    }

    private static IResult ShowCode(string code) => Results.Content($"""
        <!doctype html><html lang="it"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
        <title>Codice monouso · Civix</title><link rel="stylesheet" href="/_content/Civix.UI/tabler.min.css">
        <main class="container py-5"><h1>Codice monouso</h1>
        <p>Comunica il codice in privato. Entro 30 minuti il destinatario deve aprire “Imposta password” nella pagina di accesso.</p>
        <p><code class="text-break">{code}</code></p><a href="/accessi">Torna agli accessi</a></main></html>
        """, "text/html; charset=utf-8");
}
