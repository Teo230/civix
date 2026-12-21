namespace Civix.Application.Common.Interfaces;

public sealed record SignedInAccount(Guid Id, string Email, string RoleName);

public interface IAccountService
{
    Task<SignedInAccount?> AuthenticateAsync(string email, string password);
    Task<bool> IsAdministratorAsync(Guid id);
}
