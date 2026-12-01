using Klik.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Klik.DataAccess.Configurations;

public class VeterinarianSpecialtyConfiguration : IEntityTypeConfiguration<VeterinarianSpecialty>
{
    public void Configure(EntityTypeBuilder<VeterinarianSpecialty> builder)
    {
        builder.HasKey(vs => new { vs.VeterinarianId, vs.SpecialtyId});

        builder.HasOne(vs => vs.Veterinarian)
        .WithMany(v => v.VeterinarianSpecialties)
        .HasForeignKey(vs => vs.VeterinarianId)
        .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(vs => vs.Specialty)
        .WithMany(v => v.VeterinarianSpecialties)
        .HasForeignKey(vs => vs.SpecialtyId)
        .OnDelete(DeleteBehavior.Cascade);
    }
}