namespace Klik.Web.ViewModels.Clinics;

public class ClinicWorkingHoursPageViewModel
{
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public List<ClinicWorkingHourItemViewModel> Days { get; set; } = [];
}

public class ClinicWorkingHourItemViewModel
{
    public int Id { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public TimeOnly? OpenTime { get; set; }
    public TimeOnly? CloseTime { get; set; }
    public bool IsClosed { get; set; }
}
