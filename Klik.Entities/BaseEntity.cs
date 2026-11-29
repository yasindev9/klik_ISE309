using System;

namespace Klik.Entities 
{
    public abstract class BaseEntity
    {
        public int Id {get; set;}
        public bool IsDeleted {get; set;} = false;
        public DateTime? DeletedAt {get; set;}
        public DateTime CreatedAt {get; set;} = DateTime.UtcNow;
    }
}