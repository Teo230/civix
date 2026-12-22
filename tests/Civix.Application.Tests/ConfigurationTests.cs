using System.Text.Json;
using Civix.Application.Common.Interfaces;
using Civix.Application.Features.Associations;
using Civix.Application.Features.Associations.Commands;
using Civix.Domain.Entities;
using Xunit;

namespace Civix.Application.Tests;

public sealed class ConfigurationTests
{
    private static readonly Branding Brand = new("Gruppo", "Sede", "#1557a0", null, null);
    private readonly Store store = new();
    private readonly Audit audit = new();

    [Fact]
    public async Task ServerInitializationCannotReplaceTheFirstAdministrator()
    {
        var command = new ConfigureAssociation(store, audit);
        store.CanCommit = true;
        Assert.Equal(SetupResult.Created, await command.InitializeAsync("first@example.test", "Example-12345", Brand));
        store.Configured = true;
        Assert.Equal(SetupResult.AlreadyConfigured, await command.InitializeAsync("next@example.test", "Example-12345", Brand));
        Assert.Equal("first@example.test", store.Email);
    }

    [Theory]
    [InlineData(false, "wrong", true, SetupResult.InvalidCode)]
    [InlineData(true, "valid", true, SetupResult.AlreadyConfigured)]
    [InlineData(false, "valid", false, SetupResult.AlreadyConfigured)]
    [InlineData(false, "valid", true, SetupResult.Created)]
    public async Task OnlySuccessfulCreationConsumesTheCode(bool exists, string code, bool commit, SetupResult expected)
    {
        store.Configured = exists;
        store.CanCommit = commit;
        var result = await new ConfigureAssociation(store, audit)
            .HandleAsync(code, "  Admin@Example.test ", "Example-12345", Brand);
        Assert.Equal(expected, result);
        Assert.Equal(expected == SetupResult.Created, audit.Completed);
        if (result == SetupResult.Created)
        {
            Assert.Equal("admin@example.test", store.Email);
            Assert.Equal(["Amministratore", "Coordinatore", "Consigliere", "Contabile", "Caposquadra", "Volontario"],
                store.Saved!.Roles);
        }
        else Assert.Null(store.Saved);
    }

    [Fact]
    public async Task RoleEditsKeepTheIdentifierAndReserveTheAdministratorName()
    {
        var command = new UpdateRoles(store);
        var id = Guid.NewGuid();
        await command.SaveAsync(id, " Socio ");
        Assert.Equal(id, store.Edit!.Value.Id);
        Assert.Equal("Socio", store.Edit.Value.Name);
        await Assert.ThrowsAsync<InvalidDataException>(() => command.SaveAsync(id, "amministratore"));
        await Assert.ThrowsAsync<InvalidDataException>(() => command.SaveAsync(id, " "));
        Assert.Equal("Socio", store.Edit.Value.Name);
        await command.DeleteAsync(id);
        Assert.Equal(id, store.Edit.Value.Id);
        Assert.Null(store.Edit.Value.Name);
    }

    [Fact]
    public async Task RestoreRejectsUnsupportedVersionAndInvalidRolesBeforeWriting()
    {
        var restore = new RestoreConfiguration(store);
        var snapshot = Snapshot.New(Brand) with { Roles = [Role.Admin, "Socio"] };
        foreach (var invalid in new[] { snapshot with { Version = 2 }, snapshot with { Roles = ["Socio"] } })
        {
            await Assert.ThrowsAsync<InvalidDataException>(() => restore.HandleAsync(JsonSerializer.SerializeToUtf8Bytes(invalid)));
            Assert.Null(store.Saved);
        }
        await restore.HandleAsync(JsonSerializer.SerializeToUtf8Bytes(snapshot));
        Assert.Equal(Brand, store.Saved!.Brand);
        Assert.Equal(snapshot.Roles, store.Saved.Roles);
        Assert.Null(store.Email);
    }

    private sealed class Audit : ISetupAudit
    {
        public bool Completed { get; private set; }
        public bool Accepts(string value) => value == "valid";
        public void Complete() => Completed = true;
    }

    private sealed class Store : IAssociationStore
    {
        public bool Configured { get; set; }
        public bool CanCommit { get; set; }
        public Snapshot? Saved { get; private set; }
        public string? Email { get; private set; }
        public (Guid? Id, string? Name)? Edit { get; private set; }
        public Task UpdateRoleAsync(Guid? id, string? name)
        {
            Edit = (id, name);
            return Task.CompletedTask;
        }
        public Task<bool> IsConfiguredAsync() => Task.FromResult(Configured);
        public Task<bool> TryCreateAsync(Snapshot snapshot, string email, string password)
        {
            if (CanCommit) (Saved, Email) = (snapshot, email);
            return Task.FromResult(CanCommit);
        }

        public Task RestoreAsync(Snapshot snapshot)
        {
            Saved = snapshot;
            return Task.CompletedTask;
        }

        public Task UpdateIdentityAsync(Branding brand) => throw new NotSupportedException();
        public Task<Snapshot> ExportAsync() => throw new NotSupportedException();
    }
}
