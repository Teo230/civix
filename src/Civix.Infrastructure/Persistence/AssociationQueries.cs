using Civix.Application.Features.Associations;
using Microsoft.EntityFrameworkCore;

namespace Civix.Infrastructure.Persistence;

internal sealed class AssociationQueries(IDbContextFactory<CivixDb> factory, AttachmentStore files) : IAssociationQueries
{
    public async Task<AssociationView?> GetIdentityAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Associations.Select(a => new AssociationView(a.Name, a.Heading, a.Color, a.LogoId, a.IconId, a.MinimumLength))
            .SingleOrDefaultAsync();
    }

    public async Task<RoleView[]> GetRolesAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Roles.OrderBy(r => r.Name)
            .Select(r => new RoleView(r.Id, r.Name, r.ReadScope, r.WriteScope, r.CanExport)).ToArrayAsync();
    }

    public async Task<PublicImage?> GetImageAsync(Guid id)
    {
        await using var db = await factory.CreateDbContextAsync();
        var file = await db.Attachments.FindAsync(id);
        return file == null ? null : new PublicImage(await files.ReadAsync(file), file.ContentType);
    }
}
