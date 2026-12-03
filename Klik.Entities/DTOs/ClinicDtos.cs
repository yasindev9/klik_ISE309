namespace Klik.Entities.DTOs
{
    public class ClinicListDto
    {
        public int Id {get; set;}
        public string Name {get; set;} = string.Empty;
        public string Address {get; set;} = string.Empty;
        public string Phone {get; set;} = string.Empty;
        public string Email {get; set;} = string.Empty;
        public bool IsActive {get; set;}
        public int ServiceCount {get; set;}
        public int VeterinarianCount {get; set;}
    }

    public class ClinicSaveDto
    {
        public int Id {get; set;}
        public string Name {get; set;} = string.Empty;
        public string Address {get; set;} = string.Empty;
        public string Phone {get; set;} = string.Empty;
        public string Email {get; set;} = string.Empty;
        public bool IsActive {get; set;} = true;
    }

    public class ClinicWorkingHourDto
    {
        public int Id {get; set;} 
        public int ClinicId {get; set;}
        public DayOfWeek DayOfWeek {get; set;}
        public TimeOnly? OpenTime {get; set;}
        public TimeOnly? CloseTime {get; set;}
        public bool IsClosed {get; set;} = true;
    }
}