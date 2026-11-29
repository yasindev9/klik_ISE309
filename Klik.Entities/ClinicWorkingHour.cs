using System;

namespace Klik.Entities
{
    public class ClinicWorkingHour : BaseEntity
    {
        public int ClinicId {get; set;}
        public System.DayOfWeek DayOfWeek {get; set;}
        public TimeOnly? OpenTime {get; set;}
        public TimeOnly? CloseTime {get; set;}
        public bool IsClosed {get; set;} = true;
        public Clinic Clinic {get; set;} = null!;
    }
}