using Civix.Application.Features.Access;
using Civix.Domain.Entities;
using Civix.Domain.Entities.Access;
using Civix.Domain.Enumerations;
using Civix.Domain.Extensions;
using Xunit;

namespace Civix.Application.Tests;

public sealed class AccessTests
{
    private readonly Volunteer self = new() { Id = Guid.NewGuid(), Name = "Ada" };

    private Account CreateAccount() => new()
    {
        Email = "ada@example.test",
        PasswordHash = "",
        Volunteer = self,
        VolunteerId = self.Id,
        RoleId = Guid.NewGuid(),
        Role = new Role { Name = "Socio", ReadScope = AccessScope.Self, WriteScope = AccessScope.Self },
        AdditionalRoles = [new Role { Name = "Caposquadra" }]
    };

    [Fact]
    public void ExportOnlyAccumulatesScopesFromRolesThatGrantIt()
    {
        var account = CreateAccount();
        account.Role.CanExport = true;
        var rules = AccessRulesExtensions.For(account);
        Assert.Equal(AccessScope.Self, rules.Export);
        account.AdditionalRoles.Single().CanExport = true;
    }

    [Fact]
    public void AdministratorStillNeedsExportGrantAndRevocationOverridesAllRoles()
    {
        var account = CreateAccount();
        account.AdditionalRoles.Add(new Role { Name = Role.Admin });
        Assert.Equal(AccessScope.None, AccessRulesExtensions.For(account).Export);
        account.Role.CanExport = true;
        Assert.Equal(AccessScope.Self, AccessRulesExtensions.For(account).Export);
        account.Disabled = true;
        Assert.Throws<UnauthorizedAccessException>(() => AccessRulesExtensions.For(account));
    }
}
