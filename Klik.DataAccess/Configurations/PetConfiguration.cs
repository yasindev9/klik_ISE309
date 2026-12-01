using Klik.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Klik.DataAccess.Configurations;

public class PetConfiguration : IEntityTypeConfiguration<Pet>
{
    public void Configure(EntityTypeBuilder<Pet> builder)
    {
        builder.Property(p => p.Name).IsRequired().HasMaxLength(80);
        builder.Property(p => p.Species).IsRequired().HasMaxLength(50);
        builder.Property(p => p.Breed).IsRequired().HasMaxLength(80);
        builder.Property(p => p.WeightKg).HasPrecision(5, 2);
        builder.Property(p => p.PhotoPath).HasMaxLength(300);

        builder.HasOne(p => p.Owner)
        .WithMany(o => o.Pets)
        .HasForeignKey(p => p.OwnerId)
        .OnDelete(DeleteBehavior.Restrict);
    }
}