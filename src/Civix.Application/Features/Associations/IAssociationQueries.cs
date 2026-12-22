using Civix.Domain.Entities;

namespace Civix.Application.Features.Associations;

public sealed record AssociationView(string Name, string Heading, string Color, Guid? LogoId, Guid? IconId, int MinimumLength);
public sealed record PublicImage(byte[] Data, string ContentType);
public sealed record RoleView(Guid Id, string Name, AccessScope Read, AccessScope Write, bool Export);

public interface IAssociationQueries
{
    Task<AssociationView?> GetIdentityAsync();
    Task<RoleView[]> GetRolesAsync();
    Task<PublicImage?> GetImageAsync(Guid id);
}
