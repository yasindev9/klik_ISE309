using Klik.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Klik.DataAccess.Configurations;

public class VetAvailabilityConfiguration : IEntityTypeConfiguration<VetAvailability>
{
    public void Configure(EntityTypeBuilder<VetAvailability> builder)
    {
        builder.HasIndex(a => new{a.VeterinarianId, a.DayOfWeek});

        builder.HasOne(a => a.Veterinarian)
        .WithMany(v => v.Availabilities)
        .HasForeignKey(a => a.VeterinarianId)
        .OnDelete(DeleteBehavior.Cascade);
    }
}