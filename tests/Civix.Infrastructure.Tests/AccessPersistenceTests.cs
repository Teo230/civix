using Civix.Application.Common.Interfaces;
using Civix.Application.Features.Access;
using Civix.Application.Features.Registry;
using Civix.Domain.Entities;
using Civix.Domain.Entities.Access;
using Civix.Domain.Enumerations;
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
                INSERT INTO "Companies" ("Id", "Name", "Heading", "Color") VALUES (1, 'Demo', '', '#1557a0');
                INSERT INTO "Roles" ("Name") VALUES ('Amministratore'), ('Socio');
                """);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "Accounts" ("Id", "Email", "PasswordHash", "RoleName")
                VALUES ({admin.Id}, {admin.Email}, {hash}, 'Amministratore')
                """);
            await db.GetService<IMigrator>().MigrateAsync("20261222191359_ProfileDisplayName");
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO "Volunteers" ("Id", "Name", "Team")
                VALUES (gen_random_uuid(), 'Ada', 'Nord'), (gen_random_uuid(), 'Bruno', 'Sud');
                """);
            await db.Database.MigrateAsync();
            var registry = scope.ServiceProvider.GetRequiredService<IRegistryStore>();
            var legacy = await registry.EntriesAsync();
            Assert.Equal(2, legacy.Select(p => p.Number).Distinct().Count());
            Assert.All(legacy, p => Assert.Equal("Da verificare", p.Status));
            var ada = (await registry.RecordAsync(legacy.Single(p => p.Name == "Ada").Id))!;
            Assert.Equal("Migrazione 0.3.0", Assert.Single(ada.History).Action);
            ada.Values["operativo"] = "Operativo";
            await registry.SaveAsync(admin.Id, new(ada.Person.Id, ada.Revision, ada.Values));
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                registry.SaveAsync(admin.Id, new(ada.Person.Id, ada.Revision, ada.Values)));
            var current = (await registry.RecordAsync(ada.Person.Id))!;
            current.Values["operativo"] = "Non operativo";
            await registry.SaveAsync(admin.Id, new(ada.Person.Id, current.Revision, current.Values));
            var archived = (await registry.RecordAsync(ada.Person.Id))!;
            Assert.Equal(ada.Person.Number, archived.Person.Number);
            Assert.Equal(["Non operativo", "Operativo", "Da verificare"], archived.History.Select(e => e.Status));
            var accounts = scope.ServiceProvider.GetRequiredService<IAccountService>();
            var original = await accounts.AuthenticateAsync(admin.Email, password);
            Assert.NotNull(original);
            Assert.Equal(admin.Id, original.Id);
            Assert.Equal([Role.Admin], original.Roles);
            var store = scope.ServiceProvider.GetRequiredService<IAccessStore>();
            var role = await db.Roles.AsNoTracking().SingleAsync(r => r.Name == "Socio");
            Assert.Equal(AccessScope.None, role.ReadScope);
            async Task<Member> MemberAsync() => (await store.MembersAsync()).Single(m => m.Name == "Ada");
            var member = await MemberAsync();
            const string email = "ada@example.test";
            var invite = await store.InviteAsync(member.Id, email, [role.Id]);
            var id = (await MemberAsync()).AccountId!.Value;
            await Assert.ThrowsAsync<InvalidDataException>(() => store.LinkAdministratorAsync(admin.Id, member.Id));
            var bruno = legacy.Single(p => p.Name == "Bruno");
            await store.LinkAdministratorAsync(admin.Id, bruno.Id);
            Assert.Equal(admin.Id, (await store.MembersAsync()).Single(m => m.Id == bruno.Id).AccountId);
            Assert.Equal(original.Roles, (await accounts.AuthenticateAsync(admin.Email, password))!.Roles);
            await Assert.ThrowsAsync<InvalidDataException>(() => store.LinkAdministratorAsync(admin.Id, bruno.Id));
            var command = new ManageRegistry(registry);
            await command.TermAsync(member.Id, "Presidente", new(2020, 1, 1), new(2020, 12, 31), null);
            Assert.Equal("Presidente", Assert.Single((await registry.StructureAsync()).Terms).Title);
            Assert.Equal([role.Id], (await MemberAsync()).Roles);
            var proposed = new Change(member.Id, archived.Revision, new() { ["residenza"] = "Via di prova" });
            await registry.ProposeAsync(id, proposed);
            var pending = (await registry.RecordAsync(member.Id))!;
            Assert.Equal("Via di prova", pending.Proposal!["residenza"]);
            Assert.Empty(pending.Values["residenza"]);
            await Assert.ThrowsAsync<InvalidDataException>(() => registry.ReviewAsync(id, member.Id, pending.Revision, true));
            await registry.ReviewAsync(admin.Id, member.Id, pending.Revision, false);
            var rejected = (await registry.RecordAsync(member.Id))!;
            Assert.Null(rejected.Proposal);
            Assert.Empty(rejected.Values["residenza"]);
            await Assert.ThrowsAsync<InvalidDataException>(() => registry.ReviewAsync(admin.Id, member.Id, pending.Revision, true));
            await command.SettingsAsync(["Socio", "Da verificare"], ["Operativo", "Non operativo", "Da verificare"], "PC-", 3, "Socio");
            await command.FieldAsync("", "Sede", "Zona", FieldKind.Choice, ["Est", "Ovest"], true, FieldAudience.Office);
            await Assert.ThrowsAsync<InvalidDataException>(() => store.RegisterAsync(admin.Id, "Carla", "Nord"));
            var zone = (await registry.SettingsAsync()).Fields.Last();
            Dictionary<string, string>[] rows = [new() { ["nome"] = "Carla", [zone.Key] = "Est" }];
            Assert.Equal("PC-001", Assert.Single(await registry.ImportAsync(admin.Id, rows, null)).Values["matricola"]);
            await registry.ImportAsync(admin.Id, rows, [2]);
            await Assert.ThrowsAsync<InvalidDataException>(() => registry.ImportAsync(admin.Id, rows, [2]));
            Assert.Equal(3, (await registry.EntriesAsync()).Length);
            await Assert.ThrowsAsync<InvalidDataException>(() => store.RecoverAsync(email));
            await db.Accounts.Where(a => a.Id == id).ExecuteUpdateAsync(setters =>
                setters.SetProperty(a => a.ExpiresUtc, DateTime.UtcNow.AddMinutes(-1)));
            Assert.False(await store.ActivateAsync(invite, password));
            Assert.True(await store.ActivateAsync(await store.ResetAsync(id), password));
            const string issuer = "https://issuer.example.test";
            var settings = new Provider(issuer, "client", "test-secret");
            await store.ConfigureProviderAsync(settings);
            Assert.Equal(settings, await store.ProviderAsync());
            Assert.NotEqual(settings.Secret, (await db.Companies.AsNoTracking().SingleAsync()).ProtectedSecret);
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
            Assert.Equal(member.Id, (await MemberAsync()).Id);
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"DROP SCHEMA {schema} CASCADE", connection);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
