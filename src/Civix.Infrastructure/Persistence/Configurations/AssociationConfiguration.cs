using Civix.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Civix.Infrastructure.Persistence.Configurations;

internal sealed class AssociationConfiguration : IEntityTypeConfiguration<Association>
{
    public void Configure(EntityTypeBuilder<Association> builder)
    {
        builder.Property(a => a.MinimumLength).HasDefaultValue(12);
        builder.Property(a => a.SessionMinutes).HasDefaultValue(240);
        builder.ToTable(t => t.HasCheckConstraint("single_association", "\"Id\" = 1"));

        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.Name).HasMaxLength(100);
        builder.Property(a => a.Heading).HasMaxLength(140);
        builder.Property(a => a.Color).HasMaxLength(7);
        builder.HasOne<Attachment>().WithMany().HasForeignKey(a => a.LogoId);
        builder.HasOne<Attachment>().WithMany().HasForeignKey(a => a.IconId);
    }
}
