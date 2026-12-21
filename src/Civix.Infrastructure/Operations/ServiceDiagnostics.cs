using Civix.Application.Features.Diagnostics;
using Civix.Domain.Entities;
using Civix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Civix.Infrastructure.Operations;

internal sealed class ServiceDiagnostics(IDbContextFactory<CivixDb> factory, AttachmentStore files,
    ServiceLog log) : IServiceDiagnostics
{
    public async Task<ServiceStatusReport> ReadAsync()
    {
        Schedule? job = null;
        var connected = true;
        var writable = true;
        try
        {
            await using var db = await factory.CreateDbContextAsync();
            job = await db.Schedules.AsNoTracking().SingleOrDefaultAsync(s => s.Name == Schedule.FileCheck);
        }
        catch (NpgsqlException) { connected = false; }

        try { files.Probe(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { writable = false; }
        return new ServiceStatusReport(connected, writable, job, log.Recent());
    }
}
