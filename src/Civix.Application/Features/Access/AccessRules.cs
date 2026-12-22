using System.Linq.Expressions;
using Civix.Domain.Entities;

namespace Civix.Application.Features.Access;

public sealed record AccessRules(Guid? MemberId, string? Team, AccessScope Read, AccessScope Write, AccessScope Export)
{
    public static AccessRules For(Account account)
    {
        if (account.Disabled) throw new UnauthorizedAccessException();
        var roles = account.AdditionalRoles.Append(account.Role).ToArray();
        static AccessScope ReadFor(Role role) => role.Name == Role.Admin ? AccessScope.Association : role.ReadScope;

        // A broader read-only grant must never expand another role's export permission.
        return new(account.VolunteerId, account.Volunteer?.Team, roles.Max(ReadFor),
            roles.Max(r => r.Name == Role.Admin ? AccessScope.Association : r.WriteScope),
            roles.Max(r => r.CanExport ? ReadFor(r) : AccessScope.None));
    }

    public Expression<Func<Volunteer, bool>> Filter(AccessScope scope) => scope switch
    {
        AccessScope.Association => _ => true,
        AccessScope.Team when !string.IsNullOrEmpty(Team) => target => target.Id == MemberId || Team == target.Team,
        AccessScope.Team or AccessScope.Self => target => target.Id == MemberId,
        _ => _ => false
    };
}
