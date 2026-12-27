using Civix.Application.Features.Registry;
using Civix.Infrastructure.Persistence;
using Civix.Migrators.PostgreSQL;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UglyToad.PdfPig;
using Xunit;

namespace Civix.Infrastructure.Tests;

public sealed class PersistenceTests
{
    [Fact]
    public void CardContainsTheAssociationAndThePermanentNumber()
    {
        var services = new ServiceCollection();
        services.AddInfrastructure("Host=localhost", PostgreSqlMigrations.AssemblyName);
        using var provider = services.BuildServiceProvider();
        var writer = provider.GetRequiredService<ICardWriter>();
        var bytes = writer.Create("Gruppo", "Unità locale", "#1557a0", null, "Tessera",
            new(Guid.NewGuid(), "V-00001", "Luca Rossi", "Nord", "Socio", "Operativo", false));
        using var pdf = PdfDocument.Open(bytes);
        var page = Assert.Single(pdf.GetPages());
        Assert.Contains("Gruppo", page.Text);
        Assert.Contains("V-00001", page.Text);
        Assert.Contains("Unità locale", page.Text);
    }

    [Fact]
    public void PostgreSqlModelMatchesTheVersionedSchema()
    {
        var options = new DbContextOptionsBuilder<CivixDb>()
            .UseNpgsql(pg => pg.MigrationsAssembly(PostgreSqlMigrations.AssemblyName)).Options;
        using var db = new CivixDb(options);
        Assert.Contains("20261220172356_Foundation", db.Database.GetMigrations());
        Assert.Contains("20261222183046_VolunteerAccess", db.Database.GetMigrations());
        Assert.Contains("20261222191359_ProfileDisplayName", db.Database.GetMigrations());
        Assert.Contains("20261226220204_AssociationRegistry", db.Database.GetMigrations());
        Assert.False(db.Database.HasPendingModelChanges());
    }
}
