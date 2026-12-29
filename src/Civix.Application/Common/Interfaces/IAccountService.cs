using Civix.Domain.Entities;

namespace Civix.Application.Common.Interfaces;

public interface IAccountService
{
    Task<SignedInAccount?> AuthenticateAsync(string email, string password);
    Task<SignedInAccount?> ExternalAsync(string issuer, string subject);
    Task<SignedInAccount?> SessionAsync(Guid id, Guid stamp);
}
