namespace Civix.Domain.Entities.Access;

public sealed record Provider(string Authority, string ClientId, string Secret);
