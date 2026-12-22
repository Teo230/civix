using Civix.Infrastructure.Operations;
using Civix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace Civix.Infrastructure.Installation;

// Finish migrations before setup, the scheduler and Kestrel start.
internal sealed class DatabaseInitialization(IDbContextFactory<CivixDb> factory, AttachmentStore files,
    ServiceLog log) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);
        files.Probe();
        log.Write("Schema PostgreSQL e archivio verificati");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
