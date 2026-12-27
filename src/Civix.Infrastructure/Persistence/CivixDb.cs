using Civix.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Civix.Infrastructure.Persistence;

public sealed class CivixDb(DbContextOptions<CivixDb> options) : DbContext(options)
{
    public DbSet<Association> Associations => Set<Association>();
    public DbSet<Volunteer> Volunteers => Set<Volunteer>();
    public DbSet<Site> Sites => Set<Site>();
    public DbSet<Mandate> Mandates => Set<Mandate>();
    public DbSet<RegistryEvent> RegistryEvents => Set<RegistryEvent>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<Schedule> Schedules => Set<Schedule>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.ApplyConfigurationsFromAssembly(typeof(CivixDb).Assembly);
    }
}
