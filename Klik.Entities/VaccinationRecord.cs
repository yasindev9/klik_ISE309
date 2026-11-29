using System;
namespace Klik.Entities
{
    public class VaccinationRecord : BaseEntity
    {
        public int PetId {get; set;}
        public int? VeterinarianId {get; set;}
        public string VaccineName {get; set;} = string.Empty;
        public string? Notes { get; set; }
        public DateOnly AdministeredDate {get; set;}
        public DateOnly? NextDoseDate {get; set;}
        public Pet Pet {get; set;} = null!;
        public Veterinarian? Veterinarian {get; set;}
    }
}