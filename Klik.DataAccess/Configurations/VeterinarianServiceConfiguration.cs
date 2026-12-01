using Klik.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Klik.DataAccess.Configurations;

public class VeterinarianServiceConfiguration : IEntityTypeConfiguration<VeterinarianService>
{
    public void Configure(EntityTypeBuilder<VeterinarianService> builder)
    {
        builder.HasKey(vs => new {vs.VeterinarianId, vs.ServiceId});

        builder.HasOne(vs => vs.Veterinarian)
        .WithMany(v => v.VeterinarianServices)
        .HasForeignKey(vs => vs.VeterinarianId)
        .OnDelete(DeleteBehavior.Cascade);
        
        builder.HasOne(vs => vs.Service)
        .WithMany(s => s.VeterinarianServices)
        .HasForeignKey(vs => vs.ServiceId)
        .OnDelete(DeleteBehavior.Restrict);
    }
}