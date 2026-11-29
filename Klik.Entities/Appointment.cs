using System;
namespace Klik.Entities
{
    public class Appointment : BaseEntity
    {
        public int PetId {get; set;}
        public int VeterinarianId {get; set;}
        public int ServiceId {get; set;}
        public DateTime AppointmentDateTime {get; set;}
        public int DurationMinutes {get; set;}
        public decimal Price {get; set;} = 0m;
        public AppointmentStatus Status {get; set;} = AppointmentStatus.Pending;
        public string? OwnerNote {get; set;}
        public string? ExaminationNote {get; set;}
        public Pet Pet {get; set;} = null!;
        public Service Service {get; set;} = null!;
        public Veterinarian Veterinarian {get; set;} = null!; 
    }
}