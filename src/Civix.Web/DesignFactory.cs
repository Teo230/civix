using Civix.Infrastructure.Persistence;
using Civix.Migrators.PostgreSQL;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Civix.Web;

public sealed class DesignFactory : IDesignTimeDbContextFactory<CivixDb>
{
    public CivixDb CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<CivixDb>()
            .UseNpgsql(options => options.MigrationsAssembly(PostgreSqlMigrations.AssemblyName)).Options);
}
