using Civix.Domain.Entities;
using Civix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace Civix.Infrastructure.Operations;

public sealed class Scheduler(IDbContextFactory<CivixDb> factory, AttachmentStore files, ServiceLog log)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        do
        {
            try
            {
                await using var db = await factory.CreateDbContextAsync(stoppingToken);
                var job = await db.Schedules.SingleOrDefaultAsync(
                    s => s.Name == Schedule.FileCheck && s.NextRunUtc <= DateTime.UtcNow, stoppingToken);
                if (job is null) continue;
                try
                {
                    files.Probe();
                    foreach (var file in await db.Attachments.ToListAsync(stoppingToken))
                        await files.ReadAsync(file);
                    job.Succeeded = true;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
                {
                    job.Succeeded = false;
                }

                job.LastRunUtc = DateTime.UtcNow;
                job.NextRunUtc = job.LastRunUtc.Value.AddMinutes(job.IntervalMinutes);
                await db.SaveChangesAsync(stoppingToken);
                log.Write(job.Succeeded.Value ? "Controllo allegati completato" : "Errore nel controllo degli allegati");
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                log.Write($"Pianificazione sospesa ({ex.GetType().Name}), nuovo tentativo tra 10 secondi");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
