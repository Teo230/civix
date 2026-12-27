using Civix.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Civix.Infrastructure.Persistence.Configurations;

internal sealed class VolunteerConfiguration : IEntityTypeConfiguration<Volunteer>
{
    public void Configure(EntityTypeBuilder<Volunteer> builder)
    {
        builder.Property(v => v.Number).HasMaxLength(40);
        builder.HasIndex(v => v.Number).IsUnique();
        builder.Property(v => v.Membership).HasMaxLength(60).HasDefaultValue("Socio");
        builder.Property(v => v.Status).HasMaxLength(60).HasDefaultValue("Operativo");
        builder.Property(v => v.Revision).IsConcurrencyToken().HasDefaultValueSql("gen_random_uuid()");
        builder.HasMany(v => v.History).WithOne().HasForeignKey(e => e.VolunteerId);
    }
}
