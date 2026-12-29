using Civix.Domain.Enumerations;

namespace Civix.Application.Features.Companies;

public sealed record CompanyView(string Name, string Heading, string Color, Guid? LogoId, Guid? IconId, int MinimumLength);
public sealed record PublicImage(byte[] Data, string ContentType);
public sealed record RoleView(Guid Id, string Name, AccessScope Read, AccessScope Write, bool Export);

public interface ICompanyQueries
{
    Task<CompanyView?> GetIdentityAsync();
    Task<RoleView[]> GetRolesAsync();
    Task<PublicImage?> GetImageAsync(Guid id);
}
