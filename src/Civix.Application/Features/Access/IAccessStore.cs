using Civix.Domain.Entities;

namespace Civix.Application.Features.Access;

public sealed record Member(Guid Id, string Name, string Team, Guid? AccountId, string? Email, bool Disabled,
    bool Activated, bool Linked, Guid[] Roles);
public sealed record AuthenticationSettings(int MinimumLength, int SessionMinutes,
    string? Authority, string? ClientId);
public sealed record Provider(string Authority, string ClientId, string Secret);
public sealed record Contact(Guid Id, string Name, string Team, string? Phone, bool Editable,
    Dictionary<string, string> Fields);
public sealed record PersonalData(string Email, string[] Roles, string? Name, string? Team, string? Phone, string? DisplayName);
public sealed record UserProfile(PersonalData Data, bool CanEditPhone);

public interface IAccessStore
{
    Task<Member[]> MembersAsync();
    Task LinkAdministratorAsync(Guid actor, Guid member);
    Task<AuthenticationSettings> AuthenticationAsync();
    Task RegisterAsync(Guid actor, string name, string team);
    Task<string> InviteAsync(Guid member, string email, Guid[] roles);
    Task<string> ResetAsync(Guid account);
    Task<string> RecoverAsync(string email);
    Task<bool> ActivateAsync(string code, string password);
    Task ChangeAsync(Guid account, string action, Guid[] roles, string subject);
    Task PolicyAsync(Guid role, AccessScope read, AccessScope write, bool export);
    Task SettingsAsync(int minimumLength, int sessionMinutes);
    Task ConfigureProviderAsync(Provider? provider);
    Task<Provider?> ProviderAsync();
    Task<Contact[]> ContactsAsync(Guid actor);
    Task<bool> UpdatePhoneAsync(Guid actor, Guid member, string phone);
    Task<UserProfile> ProfileAsync(Guid actor);
    Task<bool> UpdateProfileAsync(Guid actor, string displayName, string? phone);
    Task<Dictionary<string, string?>[]?> ExportAsync(Guid actor, string[] fields);
}
