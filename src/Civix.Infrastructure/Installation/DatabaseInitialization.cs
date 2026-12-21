using Civix.Infrastructure.Operations;
using Civix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace Civix.Infrastructure.Installation;

// Finish migrations and setup before the scheduler and Kestrel start.
internal sealed class DatabaseInitialization(IDbContextFactory<CivixDb> factory, AttachmentStore files,
    SetupAudit audit, IHostEnvironment environment, ServiceLog log) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);
        files.Probe();
        log.Write("Schema PostgreSQL e archivio verificati");
        audit.Initialize(await db.Associations.AnyAsync(cancellationToken), environment);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
