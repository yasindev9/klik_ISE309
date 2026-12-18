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
        AppointmentStatus.Pending => ("Bekliyor", "klik-badge klik-badge-pending"),
        AppointmentStatus.Approved => ("Onaylandı", "klik-badge klik-badge-approved"),
        AppointmentStatus.Rejected => ("Reddedildi", "klik-badge klik-badge-rejected"),
        AppointmentStatus.Completed => ("Tamamlandı", "klik-badge klik-badge-completed"),
        AppointmentStatus.Cancelled => ("İptal Edildi", "klik-badge klik-badge-cancelled"),
        _ => (status.ToString(), "klik-badge klik-badge-cancelled")
    };

    public static (string IconClass, string BgStyle, string AccentColor) GetSpeciesVisual(string? species)
    {
        var s = (species ?? string.Empty).Trim().ToLowerInvariant();
        const string standardIcon = "bi-heart-pulse";
        if (s.Contains("kedi") || s.Contains("cat"))
            return (standardIcon, "linear-gradient(135deg, #fff1f2 0%, #ffe4e6 100%)", "#be123c");
        if (s.Contains("köpek") || s.Contains("kopek") || s.Contains("dog"))
            return (standardIcon, "linear-gradient(135deg, #fef3c7 0%, #fde68a 100%)", "#b45309");
        if (s.Contains("kuş") || s.Contains("kus") || s.Contains("bird"))
            return (standardIcon, "linear-gradient(135deg, #e0f2fe 0%, #bae6fd 100%)", "#0369a1");
        if (s.Contains("tavşan") || s.Contains("tavsan") || s.Contains("rabbit"))
            return (standardIcon, "linear-gradient(135deg, #f3e8ff 0%, #e9d5ff 100%)", "#7e22ce");
        if (s.Contains("kaplumbağa") || s.Contains("kaplumbaga") || s.Contains("sürüngen"))
            return (standardIcon, "linear-gradient(135deg, #ecfdf5 0%, #d1fae5 100%)", "#047857");
        return (standardIcon, "linear-gradient(135deg, #f0fdfa 0%, #ccfbf1 100%)", "#0f766e");
    }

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
