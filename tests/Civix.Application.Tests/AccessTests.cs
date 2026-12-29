using Civix.Application.Features.Access;
using Civix.Domain.Entities;
using Civix.Domain.Entities.Access;
using Civix.Domain.Enumerations;
using Civix.Domain.Extensions;
using Xunit;

namespace Civix.Application.Tests;

public sealed class AccessTests
{
    private readonly Volunteer self = new() { Id = Guid.NewGuid(), Name = "Ada", Team = "Nord" };

    private Account CreateAccount() => new()
    {
        Email = "ada@example.test",
        PasswordHash = "",
        Volunteer = self,
        VolunteerId = self.Id,
        RoleId = Guid.NewGuid(),
        Role = new Role { Name = "Socio", ReadScope = AccessScope.Self, WriteScope = AccessScope.Self },
        AdditionalRoles = [new Role { Name = "Caposquadra", ReadScope = AccessScope.Team }]
    };

    [Fact]
    public void ScopesAccumulateIndependentlyAndEmptyTeamsNeverMatch()
    {
        var account = CreateAccount();
        var peer = new Volunteer { Id = Guid.NewGuid(), Name = "Bruno", Team = "Nord" };
        var rules = AccessRulesExtensions.For(account);
        Assert.True(rules.Filter(rules.Read).Compile()(peer));
        Assert.False(rules.Filter(rules.Write).Compile()(peer));
        Assert.True(rules.Filter(rules.Write).Compile()(self));
        Assert.Equal(AccessScope.None, rules.Export);
        peer.Team = "Sud";
        Assert.False(rules.Filter(rules.Read).Compile()(peer));
        self.Team = peer.Team = "";
        Assert.False(AccessRulesExtensions.For(account).Filter(AccessScope.Team).Compile()(peer));
        Assert.False(rules.Filter((AccessScope)42).Compile()(self));
    }

    [Fact]
    public void ExportOnlyAccumulatesScopesFromRolesThatGrantIt()
    {
        var account = CreateAccount();
        account.Role.CanExport = true;
        var rules = AccessRulesExtensions.For(account);
        Assert.Equal(AccessScope.Team, rules.Read);
        Assert.Equal(AccessScope.Self, rules.Export);
        account.AdditionalRoles.Single().CanExport = true;
        Assert.Equal(AccessScope.Team, AccessRulesExtensions.For(account).Export);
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

    [Fact]
    public void RejectsInvalidPoliciesBeforePersistence()
    {
        var command = new ManageAccess(null!);
        Assert.Throws<InvalidDataException>(() => { _ = command.SettingsAsync(11, 240); });
        Assert.Throws<InvalidDataException>(() => { _ = command.SettingsAsync(12, 241); });
        Assert.Throws<InvalidDataException>(() => { _ = command.PolicyAsync(Guid.Empty, AccessScope.Self, AccessScope.Team, false); });
        Assert.Throws<InvalidDataException>(() => { _ = command.ProviderAsync(new Provider("http://example.test", "client", "secret")); });
        Assert.Throws<InvalidDataException>(() => { _ = command.PolicyAsync(Guid.Empty, AccessScope.None, AccessScope.None, true); });
        Assert.Throws<InvalidDataException>(() => { _ = command.ExportAsync(Guid.Empty, []); });
    }
}
