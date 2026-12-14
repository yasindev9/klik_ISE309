using Klik.Entities.DTOs;

namespace Klik.Web.ViewModels.Home;

public class HomeDashboardViewModel
{
    public bool IsAuthenticated { get; set; }
    public bool IsAdmin { get; set; }
    public bool IsVeterinarian { get; set; }
    public bool IsMember { get; set; }
    public string UserEmail { get; set; } = string.Empty;

    public DashboardSummaryDto? AdminSummary { get; set; }
    public List<ClinicListDto> ActiveClinics { get; set; } = [];
    public List<ServiceListDto> ActiveServices { get; set; } = [];
    public List<PetListDto> MemberPets { get; set; } = [];
    public List<AppointmentListDto> RecentAppointments { get; set; } = [];
    public int PendingAppointmentCount { get; set; }
}
