using System;

namespace Klik.Entities 
{
    public class Clinic : BaseEntity
    {
        public string Name{get; set;} = string.Empty;
        public string Address{get; set;} = string.Empty;
        public string Phone{get; set;} = string.Empty;
        public string Email{get; set;} = string.Empty;
        public bool IsActive{get; set;} = true;
        public ICollection<ClinicWorkingHour> WorkingHours {get; set;} = [];
        public ICollection<Service> Services {get; set;} = [];
        public ICollection<Veterinarian> Veterinarians {get; set;} = [];
    }
}