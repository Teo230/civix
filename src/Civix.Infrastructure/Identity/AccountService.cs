using Civix.Application.Common.Interfaces;
using Civix.Domain.Entities;
using Civix.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Civix.Infrastructure.Identity;

internal sealed class AccountService(CivixDb db, IPasswordHasher<Account> hasher) : IAccountService
{
    public Task<bool> IsAdministratorAsync(Guid id) =>
        db.Accounts.AnyAsync(a => a.Id == id && a.Role.Name == Role.Admin);

    public async Task<SignedInAccount?> AuthenticateAsync(string email, string password)
    {
        email = email.Trim().ToLowerInvariant();
        var account = await db.Accounts.AsNoTracking().Include(a => a.Role).SingleOrDefaultAsync(a => a.Email == email);
        if (account is null || password.Length > 128 ||
            hasher.VerifyHashedPassword(account, account.PasswordHash, password) == PasswordVerificationResult.Failed)
            return null;

        return new SignedInAccount(account.Id, account.Email, account.Role.Name);
    }
}
