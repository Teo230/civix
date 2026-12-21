using Civix.Domain.Entities;

namespace Civix.Application.Features.Associations;

public sealed record Branding(string Name, string Heading, string Color, byte[]? Logo, byte[]? Icon)
{
    public const int ImageLimit = 1024 * 1024;

    public void Validate()
    {
        Association.ValidateIdentity(Name, Heading, Color);
        if (Logo is { Length: > ImageLimit } || Icon is { Length: > ImageLimit })
            throw new InvalidDataException();
    }
}
