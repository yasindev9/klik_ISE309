using Klik.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Klik.DataAccess.Configurations;

public class ClinicWorkingHourConfiguration : IEntityTypeConfiguration<ClinicWorkingHour>
{
    public void Configure(EntityTypeBuilder<ClinicWorkingHour> builder)
    {
        builder.HasIndex(w => new {w.ClinicId, w.DayOfWeek}).IsUnique();
        
        builder.HasOne(w => w.Clinic)
        .WithMany(c => c.WorkingHours)
        .HasForeignKey(w => w.ClinicId)
        .OnDelete(DeleteBehavior.Cascade);
    }
}