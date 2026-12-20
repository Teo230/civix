using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Civix.Web.Persistence;

public sealed class CivixDb(DbContextOptions<CivixDb> options) : DbContext(options)
{
    public DbSet<Association> Associations => Set<Association>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<Schedule> Schedules => Set<Schedule>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Association>().ToTable(t => t.HasCheckConstraint("single_association", "\"Id\" = 1"));
        model.Entity<Account>().HasIndex(a => a.Email).IsUnique();
        model.Entity<Account>().HasOne<Role>().WithMany().HasForeignKey(a => a.RoleName);
        model.Entity<Association>().HasOne<Attachment>().WithMany().HasForeignKey(a => a.LogoId);
        model.Entity<Association>().HasOne<Attachment>().WithMany().HasForeignKey(a => a.IconId);
    }
}

public sealed class Association
{
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int Id { get; set; } = 1;
    [MaxLength(100)] public required string Name { get; set; }
    [MaxLength(140)] public string Heading { get; set; } = "";
    [MaxLength(7)] public string Color { get; set; } = "#1557a0";
    public Guid? LogoId { get; set; }
    public Guid? IconId { get; set; }
}

public sealed class Role
{
    public const string Admin = "Amministratore";
    [Key, MaxLength(50)] public required string Name { get; set; }
}

public sealed class Account
{
    public Guid Id { get; set; }
    [MaxLength(254)] public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public required string RoleName { get; set; }
}

public sealed class Attachment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string ContentType { get; set; }
    public long Size { get; set; }
    public required string Sha256 { get; set; }
}

public sealed class Schedule
{
    public const string FileCheck = "attachment-check";
    [Key] public string Name { get; set; } = FileCheck;
    public int IntervalMinutes { get; set; } = 5;
    [ConcurrencyCheck] public DateTime NextRunUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastRunUtc { get; set; }
    public bool? Succeeded { get; set; }
}

public sealed class DesignFactory : IDesignTimeDbContextFactory<CivixDb>
{
    public CivixDb CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<CivixDb>().UseNpgsql().Options);
}
