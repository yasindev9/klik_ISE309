using Klik.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Klik.DataAccess.Configurations;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.Property(a => a.Price).HasPrecision(10, 2);
        builder.Property(a => a.OwnerNote).HasMaxLength(500);
        builder.Property(a => a.ExaminationNote).HasMaxLength(2000);

        builder.HasOne(a => a.Pet)
        .WithMany(p => p.Appointments)
        .HasForeignKey(a => a.PetId)
        .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Veterinarian)
        .WithMany(v => v.Appointments)
        .HasForeignKey(a => a.VeterinarianId)
        .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Service)
        .WithMany(s => s.Appointments)
        .HasForeignKey(a => a.ServiceId)
        .OnDelete(DeleteBehavior.Restrict);
    } 
}