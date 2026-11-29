using System;
namespace Klik.Entities
{
    public class VetAvailability : BaseEntity
    {
        public int VeterinarianId {get; set;}
        public DayOfWeek DayOfWeek {get; set;}
        public TimeOnly StartTime {get; set;}
        public TimeOnly EndTime {get; set;}
        public bool IsActive {get; set;} = true;
        public Veterinarian Veterinarian {get; set;} = null!;
    }
}