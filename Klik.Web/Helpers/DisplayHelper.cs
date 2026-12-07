using Klik.Entities;

namespace Klik.Web.Helpers;

public static class DisplayHelper
{
    public static string GetTurkishDayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => day.ToString()
    };

    public static (string Label, string BadgeClass) GetAppointmentStatusBadge(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => ("Bekliyor", "bg-warning text-dark"),
        AppointmentStatus.Approved => ("Onaylandı", "bg-primary"),
        AppointmentStatus.Rejected => ("Reddedildi", "bg-danger"),
        AppointmentStatus.Completed => ("Tamamlandı", "bg-success"),
        AppointmentStatus.Cancelled => ("İptal Edildi", "bg-secondary"),
        _ => (status.ToString(), "bg-secondary")
    };
}
