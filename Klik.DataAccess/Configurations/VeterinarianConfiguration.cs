using Klik.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Klik.DataAccess.Configurations;

public class VeterinarianConfiguration : IEntityTypeConfiguration<Veterinarian>
{
    public void Configure(EntityTypeBuilder<Veterinarian> builder)
    {
        builder.Property(v => v.FullName).IsRequired().HasMaxLength(100);
        builder.Property(v => v.Title).IsRequired().HasMaxLength(80);
        builder.Property(v => v.Bio).HasMaxLength(1000);
        builder.Property(v => v.UserId).IsRequired();
        builder.HasIndex(v => v.UserId).IsUnique();

        builder.HasOne(v => v.Clinic)
        .WithMany(c => c.Veterinarians)
        .HasForeignKey(v => v.ClinicId)
        .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.User)
        .WithOne(u => u.VeterinarianProfile)
        .HasForeignKey<Veterinarian>(v => v.UserId)
        .OnDelete(DeleteBehavior.Restrict);
    }
}