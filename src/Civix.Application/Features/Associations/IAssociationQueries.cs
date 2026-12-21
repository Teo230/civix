namespace Civix.Application.Features.Associations;

public sealed record AssociationView(string Name, string Heading, string Color, Guid? LogoId, Guid? IconId);
public sealed record PublicImage(byte[] Data, string ContentType);

public interface IAssociationQueries
{
    Task<AssociationView?> GetIdentityAsync();
    Task<string[]> GetRolesAsync();
    Task<PublicImage?> GetImageAsync(Guid id);
}
