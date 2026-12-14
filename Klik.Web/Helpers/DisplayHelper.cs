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

    public static string ExtractCityFromAddress(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return "Genel";
        }

        var slashIndex = address.LastIndexOf('/');
        if (slashIndex >= 0 && slashIndex < address.Length - 1)
        {
            return address[(slashIndex + 1)..].Trim();
        }

        var commaIndex = address.LastIndexOf(',');
        if (commaIndex >= 0 && commaIndex < address.Length - 1)
        {
            return address[(commaIndex + 1)..].Trim();
        }

        return "Genel";
    }
}
