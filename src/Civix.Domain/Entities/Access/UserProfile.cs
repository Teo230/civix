namespace Civix.Domain.Entities.Access;

public sealed record UserProfile(PersonalData Data, bool CanEditPhone);
