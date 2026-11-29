using System;

namespace Klik.Entities
{
    public class Service : BaseEntity
    {
        public int ClinicId {get; set;}
        public string Name {get; set;} = string.Empty;
        public string? Description {get; set;}
        public int DurationMinutes {get; set;}
        public decimal Price {get; set;} = 0m;
        public bool IsActive {get; set;} = true;
        public Clinic Clinic {get; set;} = null!;
        public ICollection<VeterinarianService> VeterinarianServices {get; set;} = [];
        public ICollection<Appointment> Appointments {get; set;} = [];
    }
}