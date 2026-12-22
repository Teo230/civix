using Civix.Application.Common.Interfaces;
using Civix.Application.Features.Access;
using Civix.Domain.Entities;
using Civix.Infrastructure.Persistence;
using Civix.Migrators.PostgreSQL;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Civix.Infrastructure.Tests;

public sealed class AccessPersistenceTests
{
    private const string Variable = "CIVIX_TEST_POSTGRES";

    private sealed class PostgreSqlFactAttribute : FactAttribute
    {
        public PostgreSqlFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
                Skip = $"Set {Variable} to run the isolated PostgreSQL test.";
        }
    }

    [PostgreSqlFact]
    public async Task UpgradePreservesCredentialsAndEnforcesRevocationAcrossSignInMethods()
    {
        var schema = "civix_test_" + Guid.NewGuid().ToString("N");
        var builder = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable(Variable))
        {
            SearchPath = schema, Pooling = false
        };
        await using var connection = new NpgsqlConnection(builder.ConnectionString);
        await connection.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE SCHEMA {schema}", connection);
        await create.ExecuteNonQueryAsync();
        try
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            services.AddInfrastructure(builder.ConnectionString, PostgreSqlMigrations.AssemblyName);
            await using var provider = services.BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<CivixDb>();
            Assert.Equal(schema, await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
            await db.GetService<IMigrator>().MigrateAsync("20261220172356_Foundation");
            var admin = new Account { Id = Guid.NewGuid(), Email = "admin@example.test", PasswordHash = "", RoleId = default };
            var password = Guid.NewGuid().ToString("N");
            var hash = new PasswordHasher<Account>().HashPassword(admin, password);
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO "Associations" ("Id", "Name", "Heading", "Color") VALUES (1, 'Demo', '', '#1557a0');
                INSERT INTO "Roles" ("Name") VALUES ('Amministratore'), ('Socio');
                """);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "Accounts" ("Id", "Email", "PasswordHash", "RoleName")
                VALUES ({admin.Id}, {admin.Email}, {hash}, 'Amministratore')
                """);
            await db.Database.MigrateAsync();
            var accounts = scope.ServiceProvider.GetRequiredService<IAccountService>();
            var original = await accounts.AuthenticateAsync(admin.Email, password);
            Assert.NotNull(original);
            Assert.Equal(admin.Id, original.Id);
            Assert.Equal([Role.Admin], original.Roles);
            var store = scope.ServiceProvider.GetRequiredService<IAccessStore>();
            var role = await db.Roles.AsNoTracking().SingleAsync(r => r.Name == "Socio");
            Assert.Equal(AccessScope.None, role.ReadScope);
            await store.RegisterAsync("Ada", "Nord");
            var member = Assert.Single(await store.MembersAsync());
            const string email = "ada@example.test";
            var invite = await store.InviteAsync(member.Id, email, [role.Id]);
            var id = Assert.Single(await store.MembersAsync()).AccountId!.Value;
            await Assert.ThrowsAsync<InvalidDataException>(() => store.RecoverAsync(email));
            await db.Accounts.Where(a => a.Id == id).ExecuteUpdateAsync(setters =>
                setters.SetProperty(a => a.ExpiresUtc, DateTime.UtcNow.AddMinutes(-1)));
            Assert.False(await store.ActivateAsync(invite, password));
            Assert.True(await store.ActivateAsync(await store.ResetAsync(id), password));
            const string issuer = "https://issuer.example.test";
            var settings = new Provider(issuer, "client", "test-secret");
            await store.ConfigureProviderAsync(settings);
            Assert.Equal(settings, await store.ProviderAsync());
            Assert.NotEqual(settings.Secret, (await db.Associations.AsNoTracking().SingleAsync()).ProtectedSecret);
            await store.ChangeAsync(id, "link", [], "member");
            Assert.Null(await accounts.ExternalAsync(issuer, "other"));
            Assert.Null(await accounts.ExternalAsync("https://other.example.test", "member"));
            var session = await accounts.ExternalAsync(issuer, "member");
            Assert.NotNull(session);
            Assert.Equal(id, session.Id);
            await store.ConfigureProviderAsync(null);
            Assert.Null(await accounts.ExternalAsync(issuer, "member"));
            await store.ConfigureProviderAsync(settings);
            var reset = await store.ResetAsync(id);
            Assert.Null(await accounts.SessionAsync(id, session.Stamp));
            Assert.Null(await accounts.AuthenticateAsync(email, password));
            Assert.Null(await accounts.ExternalAsync(issuer, "member"));
            Assert.True(await store.ActivateAsync(reset, password));
            Assert.NotNull(await accounts.ExternalAsync(issuer, "member"));
            await store.ChangeAsync(id, "disable", [], "");
            Assert.Null(await accounts.ExternalAsync(issuer, "member"));
            Assert.Null(await accounts.AuthenticateAsync(email, password));
            Assert.Equal(member.Id, Assert.Single(await store.MembersAsync()).Id);
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"DROP SCHEMA {schema} CASCADE", connection);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
