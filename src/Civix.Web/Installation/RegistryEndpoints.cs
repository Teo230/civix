using System.Globalization;
using System.Security.Claims;
using Civix.Application.Features.Associations;
using Civix.Application.Features.Registry;
using Civix.Domain.Entities;
using Microsoft.Extensions.Caching.Memory;

namespace Civix.Web.Installation;

internal sealed record ImportSession(Sheet Sheet, string[]? Mapping = null, PreviewRow[]? Preview = null);

internal static class RegistryEndpoints
{
    internal static void MapRegistry(this RouteGroupBuilder forms)
    {
        forms.MapPost("/registro", AdminAsync).RequireAuthorization("admin");
        forms.MapPost("/richiesta", async (HttpContext http, IRegistryStore store) =>
        {
            try
            {
                await store.ProposeAsync(http.User.Actor(), ReadChange(await http.Request.ReadFormAsync()));
                return Results.Redirect("/profilo?esito=inviata");
            }
            catch (Exception ex) when (ex is InvalidDataException or FormatException)
            {
                return Results.Redirect("/profilo?esito=errore");
            }
        }).RequireAuthorization();
        forms.MapPost("/tabella", async (HttpContext http, IRegistryStore store) =>
        {
            var form = await http.Request.ReadFormAsync();
            try
            {
                var sheet = await store.ExportAsync(http.User.Actor(), form["field"].ToArray()!);
                if (sheet == null) return Results.StatusCode(403);
                return form["format"].ToString() switch
                {
                    "csv" => Results.File(RegistryFile.Csv(sheet), "text/csv; charset=utf-8", "volontari.csv"),
                    "xlsx" => Results.File(RegistryFile.Excel(sheet),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "volontari.xlsx"),
                    _ => Results.BadRequest()
                };
            }
            catch (InvalidDataException) { return Results.BadRequest(); }
        }).RequireAuthorization();
        forms.MapGet("/mandato/{id:guid}", async (Guid id, IRegistryStore store) =>
            await store.DocumentAsync(id) is { } file ? Results.File(file, "application/pdf", "mandato.pdf")
                : Results.NotFound()).RequireAuthorization("admin");
        forms.MapGet("/tessera/{id:guid}", CardAsync).RequireAuthorization("admin");
    }

    private static async Task<IResult> CardAsync(Guid id, IRegistryStore store, IAssociationQueries queries, ICardWriter writer)
    {
        var record = await store.RecordAsync(id);
        var association = await queries.GetIdentityAsync();
        if (record == null || association == null) return Results.NotFound();
        var logo = association.LogoId is Guid logoId ? await queries.GetImageAsync(logoId) : null;
        var card = writer.Create(association.Name, association.Heading, association.Color, logo?.Data,
            (await store.SettingsAsync()).CardTitle, record.Person);
        return Results.File(card, "application/pdf", "tessera.pdf");
    }

    private static Change ReadChange(IFormCollection form)
    {
        var values = form.Keys.Where(k => k.StartsWith("v.", StringComparison.Ordinal))
            .ToDictionary(k => k[2..], k => string.Join("|", form[k].Where(v => v != "")));
        return new(Guid.Parse(form["id"].ToString()), Guid.Parse(form["revision"].ToString()), values);
    }

    private static async Task<IResult> AdminAsync(HttpContext http, ManageRegistry command, IRegistryStore store, IMemoryCache cache)
    {
        var form = await http.Request.ReadFormAsync();
        string Value(string key) => form[key].ToString();
        string[] Rows(string key) => form[key].Select(v => v ?? "").ToArray();
        Guid Id() => Guid.Parse(Value("id"));
        var actor = http.User.Actor();
        var action = Value("action");
        var page = action switch
        {
            "site" => "/sedi",
            "term" => "/direttivo",
            "organization" => "/struttura",
            "settings" or "field" => "/anagrafica/campi",
            "upload" or "preview" or "confirm" => "/anagrafica/importa",
            _ => "/anagrafica"
        };
        try
        {
            switch (action)
            {
                case "organization":
                    await command.OrganizationAsync(Value("legal"), Value("contacts"), Value("registrations"),
                        Value("representative"), Rows("extraLabel"), Rows("extraValue"));
                    break;
                case "site":
                    await command.SiteAsync(Id(), Value("name"), Value("kind"), Value("address"), Value("contacts"), Rows("depots"));
                    break;
                case "term":
                    DateOnly Date(string key) => DateOnly.ParseExact(Value(key), "yyyy-MM-dd", CultureInfo.InvariantCulture);
                    await command.TermAsync(Id(), Value("title"), Date("start"), Date("end"),
                        await Endpoints.UploadAsync(form, "document", 2097152));
                    break;
                case "settings":
                    await command.SettingsAsync(Rows("memberships"), Rows("statuses"), Value("prefix"),
                        int.Parse(Value("digits")), Value("card"));
                    break;
                case "field":
                    await command.FieldAsync(Value("key"), Value("section"), Value("label"),
                        (FieldKind)int.Parse(Value("kind")), Rows("options"), Value("required") == "yes",
                        (FieldAudience)int.Parse(Value("audience")));
                    break;
                case "save":
                    var change = ReadChange(form);
                    await store.SaveAsync(actor, change);
                    if (change.Id != Guid.Empty) page += "/" + change.Id;
                    break;
                case "approve":
                case "reject":
                    await store.ReviewAsync(actor, Id(), Guid.Parse(Value("revision")), action == "approve");
                    page += "/" + Id();
                    break;
                case "upload":
                case "preview":
                case "confirm":
                    return await ImportAsync(actor, form, cache, store);
                default: return Results.BadRequest();
            }
            return Results.Redirect(page + "?esito=ok");
        }
        catch (Exception ex) when (ex is InvalidDataException or FormatException or OverflowException)
        {
            return Results.Redirect(page + "?esito=errore");
        }
    }

    private static async Task<IResult> ImportAsync(Guid actor, IFormCollection form, IMemoryCache cache, IRegistryStore store)
    {
        IResult Show(ImportSession session)
        {
            var token = Guid.NewGuid();
            cache.Set((actor, token), session, TimeSpan.FromMinutes(10));
            return Results.Redirect("/anagrafica/importa?file=" + token);
        }
        if (form["action"] == "upload")
        {
            var bytes = await Endpoints.UploadAsync(form, "file", 2097152) ?? throw new InvalidDataException();
            return Show(new(RegistryFile.Read(bytes, Path.GetExtension(form.Files.GetFile("file")!.FileName))));
        }
        var key = (actor, Guid.Parse(form["token"].ToString()));
        var session = cache.Get<ImportSession>(key) ?? throw new InvalidDataException();
        if (form["action"] == "preview")
        {
            var mapping = form["column"].Select(v => v ?? "").ToArray();
            var rows = ManageRegistry.Map(session.Sheet, mapping, await store.SettingsAsync());
            var preview = await store.ImportAsync(actor, rows, null);
            return Show(new(session.Sheet, mapping, preview));
        }
        if (session.Preview == null || form["confirm"] != "yes") throw new InvalidDataException();
        var valid = session.Preview.Where(r => r.Error == null).ToArray();
        // Pin even the generated numbers and defaults to the values actually reviewed.
        await store.ImportAsync(actor, valid.Select(r => r.Values).ToArray(), Enumerable.Range(2, valid.Length).ToArray());
        cache.Remove(key);
        return Results.Redirect("/anagrafica?esito=importato");
    }
}
