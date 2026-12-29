using System.Linq.Expressions;
using Civix.Domain.Entities;
using Civix.Domain.Enumerations;

namespace Civix.Domain.Entities;

public record AccessRules(Guid? MemberId, string? Team, AccessScope Read, AccessScope Write, AccessScope Export)
{
    public Expression<Func<Volunteer, bool>> Filter(AccessScope scope) => scope switch
    {
        AccessScope.Company => _ => true,
        AccessScope.Team when !string.IsNullOrEmpty(Team) => target => target.Id == MemberId || Team == target.Team,
        AccessScope.Team or AccessScope.Self => target => target.Id == MemberId,
        _ => _ => false
    };
}
