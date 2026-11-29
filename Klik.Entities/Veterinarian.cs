using System;

namespace Klik.Entities
{
    public class Veterinarian : BaseEntity
    {
        public int ClinicId {get; set;}
        public string UserId {get; set;} = string.Empty;
        public string FullName {get; set;} = string.Empty;
        public string Title {get; set;} = string.Empty;
        public string? Bio {get; set;}
        public bool IsActive {get; set;} = true;
        public Clinic Clinic {get; set;} = null!;
        public ApplicationUser User {get; set;} = null!;
        public ICollection<VeterinarianSpecialty> VeterinarianSpecialties {get; set;} = [];
        public ICollection<VeterinarianService> VeterinarianServices {get; set;} = [];
        public ICollection<VetAvailability> Availabilities {get; set;} = [];
        public ICollection<Appointment> Appointments {get; set;} = [];
        public ICollection<VaccinationRecord> VaccinationRecords {get; set;} = [];
    }
}