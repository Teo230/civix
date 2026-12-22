namespace Civix.Application.Common.Interfaces;

public sealed record SignedInAccount(Guid Id, string Email, string[] Roles, Guid Stamp, int Minutes, string? DisplayName = null);

public interface IAccountService
{
    Task<SignedInAccount?> AuthenticateAsync(string email, string password);
    Task<SignedInAccount?> ExternalAsync(string issuer, string subject);
    Task<SignedInAccount?> SessionAsync(Guid id, Guid stamp);
}
