using Civix.Infrastructure.Persistence;
using Civix.Migrators.PostgreSQL;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Civix.Infrastructure.Tests;

public sealed class PersistenceTests
{
    [Fact]
    public void PostgreSqlModelMatchesTheVersionedSchema()
    {
        var options = new DbContextOptionsBuilder<CivixDb>()
            .UseNpgsql(pg => pg.MigrationsAssembly(PostgreSqlMigrations.AssemblyName)).Options;
        using var db = new CivixDb(options);
        Assert.Contains("20261220172356_Foundation", db.Database.GetMigrations());
        Assert.Contains("20261222183046_VolunteerAccess", db.Database.GetMigrations());
        Assert.Contains("20261222191359_ProfileDisplayName", db.Database.GetMigrations());
        Assert.False(db.Database.HasPendingModelChanges());
    }
}
