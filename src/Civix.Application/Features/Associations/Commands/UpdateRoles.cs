using Civix.Domain.Entities;

namespace Civix.Application.Features.Associations.Commands;

public sealed class UpdateRoles(IAssociationStore store)
{
    public Task SaveAsync(Guid? id, string name)
    {
        name = name.Trim();
        Role.ValidateSet([Role.Admin, name]);
        return store.UpdateRoleAsync(id, name);
    }

    public Task DeleteAsync(Guid id) => store.UpdateRoleAsync(id, null);
}
