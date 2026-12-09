using Klik.Entities.Common;
using Klik.Entities.DTOs;

namespace Klik.Entities.Interfaces;

public interface IReportService
{
    Task<List<VetListDto>> GetVeterinariansAsync(int? clinicId = null, int? specialtyId = null, bool onlyActive = true);
    Task<ServiceResult<List<VetAvailabilitySearchResultDto>>> GetAvailableVetsForServiceAsync(int serviceId, DateOnly date);
    Task<PetVaccinationSummaryDto?> GetPetVaccinationSummaryAsync(int petId, string currentUserId, bool isAdminOrVet);
    Task<List<ServiceRevenueReportDto>> GetServiceRevenueReportAsync(
        int? clinicId = null, DateOnly? startDate = null, DateOnly? endDate = null);
    Task<DashboardSummaryDto> GetDashboardSummaryAsync();
}
