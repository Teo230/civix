using System;
using System.Collections.Generic;
using System.Security.AccessControl;
using System.Text;
using Civix.Domain.Entities;
using Civix.Domain.Enumerations;

namespace Civix.Domain.Extensions;

public static class AccessRulesExtensions
{
    public static AccessRules For(Account account)
    {
        if (account.Disabled)
            throw new UnauthorizedAccessException();

        Role[] roles = account.AdditionalRoles.Append(account.Role).ToArray();

        // A broader read-only grant must never expand another role's export permission.
        return new(
            account.VolunteerId,
            account.Volunteer?.Team,
            roles.Max(ReadFor),
            roles.Max(r => r.Name == Role.Admin ? AccessScope.Company : r.WriteScope),
            roles.Max(r => r.CanExport ? ReadFor(r) : AccessScope.None)
        );
    }

    private static AccessScope ReadFor(Role role) => role.Name == Role.Admin ? AccessScope.Company : role.ReadScope;
}
