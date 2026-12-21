using Civix.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Civix.Infrastructure.Persistence;

public sealed class CivixDb(DbContextOptions<CivixDb> options) : DbContext(options)
{
    public DbSet<Association> Associations => Set<Association>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<Schedule> Schedules => Set<Schedule>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Association>().Property(a => a.Id).ValueGeneratedNever();
        model.Entity<Association>().Property(a => a.Name).HasMaxLength(100);
        model.Entity<Association>().Property(a => a.Heading).HasMaxLength(140);
        model.Entity<Association>().Property(a => a.Color).HasMaxLength(7);
        model.Entity<Account>().Property(a => a.Email).HasMaxLength(254);
        model.Entity<Role>().HasKey(r => r.Name);
        model.Entity<Role>().Property(r => r.Name).HasMaxLength(50);
        model.Entity<Schedule>().HasKey(s => s.Name);
        model.Entity<Schedule>().Property(s => s.NextRunUtc).IsConcurrencyToken();
        model.Entity<Association>().ToTable(t => t.HasCheckConstraint("single_association", "\"Id\" = 1"));
        model.Entity<Account>().HasIndex(a => a.Email).IsUnique();
        model.Entity<Account>().HasOne<Role>().WithMany().HasForeignKey(a => a.RoleName);
        model.Entity<Association>().HasOne<Attachment>().WithMany().HasForeignKey(a => a.LogoId);
        model.Entity<Association>().HasOne<Attachment>().WithMany().HasForeignKey(a => a.IconId);
    }
}
