namespace Klik.Entities.DTOs;

public class ServiceRevenueReportDto
{
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int TotalAppointments { get; set; }
    public int PendingCount { get; set; }
    public int ApprovedCount { get; set; }
    public int CompletedCount { get; set; }
    public decimal CompletedRevenue { get; set; }
    public decimal ProjectedRevenue { get; set; }
}

public class VetAvailabilitySearchResultDto
{
    public int VeterinarianId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
    public List<AvailableSlotDto> AvailableSlots { get; set; } = [];
}

public class PetVaccinationSummaryDto
{
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public List<VaccinationListDto> PastVaccinations { get; set; } = [];
    public List<VaccinationListDto> UpcomingVaccinations { get; set; } = [];
}

public class DashboardSummaryDto
{
    public int TotalClinics { get; set; }
    public int TotalVeterinarians { get; set; }
    public int TotalPets { get; set; }
    public int PendingAppointments { get; set; }
    public decimal TotalCompletedRevenue { get; set; }
}
