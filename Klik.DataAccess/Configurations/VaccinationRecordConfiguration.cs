using Klik.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Klik.DataAccess.Configurations;

public class VaccinationRecordConfiguration : IEntityTypeConfiguration<VaccinationRecord>
{
    public void Configure(EntityTypeBuilder<VaccinationRecord> builder)
    {
        builder.Property(r => r.VaccineName).IsRequired().HasMaxLength(120);
        builder.Property(r => r.Notes).HasMaxLength(500);

        builder.HasOne(r => r.Pet)
        .WithMany(p => p.VaccinationRecords)
        .HasForeignKey(r => r.PetId)
        .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.Veterinarian)
        .WithMany(v => v.VaccinationRecords)
        .HasForeignKey(r => r.VeterinarianId)
        .OnDelete(DeleteBehavior.SetNull);
    }
}