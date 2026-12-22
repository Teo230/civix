using Civix.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Civix.Infrastructure.Persistence.Configurations;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.Property(a => a.Stamp).IsConcurrencyToken().HasDefaultValueSql("gen_random_uuid()");
        builder.Property(a => a.Disabled).HasDefaultValue(false);
        builder.HasIndex(a => a.CodeHash).IsUnique();
        builder.HasIndex(a => a.ExternalKey).IsUnique();
        builder.HasMany(a => a.AdditionalRoles).WithMany().UsingEntity(
            right => right.HasOne(typeof(Role)).WithMany().OnDelete(DeleteBehavior.Restrict),
            left => left.HasOne(typeof(Account)).WithMany());
        builder.Property(a => a.DisplayName).HasMaxLength(60);
        builder.Property(a => a.Email).HasMaxLength(254);
        builder.HasIndex(a => a.Email).IsUnique();

        builder.HasOne(a => a.Role).WithMany().HasForeignKey(a => a.RoleId).OnDelete(DeleteBehavior.Restrict);
    }
}
