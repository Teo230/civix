using Civix.Domain.Entities.Access;
using Civix.Domain.Enumerations;

namespace Civix.Application.Features.Access;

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
