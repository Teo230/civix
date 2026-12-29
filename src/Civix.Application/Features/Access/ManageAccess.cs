using System.ComponentModel.DataAnnotations;
using Civix.Domain.Entities.Access;
using Civix.Domain.Enumerations;

namespace Civix.Application.Features.Access;

public sealed class ManageAccess(IAccessStore store)
{
    public Task RegisterAsync(Guid actor, string name, string team) =>
        store.RegisterAsync(actor, Text(name, 100), Text(team, 60, true));

    public Task<string> InviteAsync(Guid member, string email, Guid[] roles)
    {
        email = Text(email, 254).ToLowerInvariant();
        if (!new EmailAddressAttribute().IsValid(email)) throw new InvalidDataException();
        return store.InviteAsync(member, email, roles);
    }

    public Task PolicyAsync(Guid id, AccessScope read, AccessScope write, bool export)
    {
        if (!Enum.IsDefined(read) || !Enum.IsDefined(write) || write > read || (export && read == AccessScope.None))
            throw new InvalidDataException();
        return store.PolicyAsync(id, read, write, export);
    }

    public Task SettingsAsync(int minimumLength, int sessionMinutes)
    {
        if (minimumLength is < 12 or > 64 || sessionMinutes is < 15 or > 240) throw new InvalidDataException();
        return store.SettingsAsync(minimumLength, sessionMinutes);
    }

    public Task ProviderAsync(Provider? provider)
    {
        if (provider != null && (Text(provider.Authority, 512) != provider.Authority ||
            !Uri.TryCreate(provider.Authority, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo != "" || uri.Query != "" || uri.Fragment != ""
            || Text(provider.ClientId, 256) != provider.ClientId || Text(provider.Secret, 4096) != provider.Secret))
            throw new InvalidDataException();
        return store.ConfigureProviderAsync(provider);
    }

    public Task<bool> ProfileAsync(Guid actor, string displayName, string? phone) =>
        store.UpdateProfileAsync(actor, Text(displayName, 60, true), phone == null ? null : Text(phone, 40, true));

    public Task<bool> PhoneAsync(Guid actor, Guid member, string phone) =>
        store.UpdatePhoneAsync(actor, member, Text(phone, 40, true));

    public Task<Dictionary<string, string?>[]?> ExportAsync(Guid actor, string[] fields)
    {
        if (fields.Length == 0 || fields.Any(f => f is not ("nome" or "squadra" or "telefono" or "email")))
            throw new InvalidDataException();
        return store.ExportAsync(actor, fields.Distinct().ToArray());
    }

    private static string Text(string value, int limit, bool optional = false)
    {
        value = value.Trim();
        if ((!optional && value.Length == 0) || value.Length > limit || value.Any(char.IsControl))
            throw new InvalidDataException();
        return value;
    }
}
