using System;

namespace Klik.Entities
{
    public class Pet : BaseEntity
    {
        public string OwnerId {get; set;} = string.Empty;
        public string Name {get; set;} = string.Empty;
        public string Species {get; set;} = string.Empty;
        public string Breed {get; set;} = string.Empty;
        public DateOnly BirthDate {get; set;}
        public decimal WeightKg {get; set;} = 0m;
        public string? PhotoPath {get; set;}
        public ApplicationUser Owner {get; set;} = null!;
        public ICollection<VaccinationRecord> VaccinationRecords {get; set;} = [];
        public ICollection<Appointment> Appointments {get; set;} = [];
    }
}