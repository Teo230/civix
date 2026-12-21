using Civix.Domain.Entities;
using Xunit;

namespace Civix.Domain.Tests;

public sealed class AssociationRulesTests
{
    [Theory]
    [InlineData("  ", "#1557a0")]
    [InlineData("Civix", "blue")]
    [InlineData("Civix", "#12345678")]
    public void IdentityRequiresNameAndRgbColor(string name, string color)
    {
        Assert.Throws<InvalidDataException>(() => Association.ValidateIdentity(name, "", color));
    }

    [Fact]
    public void RolesRequireOneAdministratorAndUniqueNames()
    {
        Role.ValidateSet([Role.Admin, "Volontario"]);
        Assert.Throws<InvalidDataException>(() => Role.ValidateSet(["Volontario"]));
        Assert.Throws<InvalidDataException>(() => Role.ValidateSet([Role.Admin, "Volontario", "volontario"]));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1441)]
    public void ScheduleRejectsInvalidIntervals(int minutes)
    {
        Assert.Throws<InvalidDataException>(new Schedule { IntervalMinutes = minutes }.Validate);
    }
}
