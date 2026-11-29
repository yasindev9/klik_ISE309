using System;
using Microsoft.AspNetCore.Identity;

namespace Klik.Entities 
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName {get; set;} = string.Empty;
        public DateTime CreatedAt {get; set;} = DateTime.UtcNow;
        public ICollection<Pet> Pets {get; set;} = [];
        public Veterinarian? VeterinarianProfile {get; set;}
    }
}