using System.Security.Cryptography;
using System.Text;
using Civix.Application.Common.Interfaces;
using Civix.Domain.Entities;
using Civix.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Civix.Infrastructure.Identity;

internal sealed class AccountService(IDbContextFactory<CivixDb> factory, IPasswordHasher<Account> hasher) : IAccountService
{
    internal static string Digest(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    internal static string ExternalKey(string issuer, string subject) => Digest($"{issuer.Length}:{issuer}{subject}");

    private static IQueryable<Account> Active(CivixDb db) =>
        db.Accounts.AsNoTracking().Include(a => a.Role).Include(a => a.AdditionalRoles)
            .Where(a => !a.Disabled && a.PasswordHash != "");

    public async Task<SignedInAccount?> SessionAsync(Guid id, Guid stamp)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await DescribeAsync(db, await Active(db).SingleOrDefaultAsync(a => a.Id == id && a.Stamp == stamp));
    }

    public async Task<SignedInAccount?> ExternalAsync(string issuer, string subject)
    {
        await using var db = await factory.CreateDbContextAsync();
        if (string.IsNullOrWhiteSpace(subject) || subject.Length > 255) return null;
        var key = ExternalKey(issuer, subject);
        var account = await Active(db).SingleOrDefaultAsync(a => a.ExternalKey == key &&
            db.Associations.Any(org => org.Authority == issuer && org.ProtectedSecret != null));
        return await DescribeAsync(db, account);
    }

    public async Task<SignedInAccount?> AuthenticateAsync(string email, string password)
    {
        await using var db = await factory.CreateDbContextAsync();
        email = email.Trim().ToLowerInvariant();
        if (email.Length > 254 || email.Contains('\0') || password.Length > 128) return null;
        var account = await Active(db).SingleOrDefaultAsync(a => a.Email == email);
        if (account == null)
        {
            // Keep the password hashing cost comparable for unknown, pending and disabled accounts.
            hasher.HashPassword(new Account { Email = email, PasswordHash = "", RoleId = default }, password);
            return null;
        }
        if (hasher.VerifyHashedPassword(account, account.PasswordHash, password) == PasswordVerificationResult.Failed)
            return null;
        return await DescribeAsync(db, account);
    }

    private static async Task<SignedInAccount?> DescribeAsync(CivixDb db, Account? account) =>
        account == null ? null : new(account.Id, account.Email,
            account.AdditionalRoles.Prepend(account.Role).Select(r => r.Name).ToArray(),
            account.Stamp, await db.Associations.Select(a => a.SessionMinutes).SingleAsync(), account.DisplayName);
}
