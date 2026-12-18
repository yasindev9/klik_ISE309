using Klik.Entities.Common;
using Klik.Entities.DTOs;

namespace Klik.Entities.Interfaces;

public interface IVetService
{
    Task<List<VetListDto>> GetAllAsync(int? clinicId = null, bool onlyActive = false);
    Task<List<LookupItemDto>> GetVetsForServiceAsync(int serviceId);
    Task<List<VetServiceOptionDto>> GetVetOptionsForServiceAsync(int serviceId);
    Task<VetEditDataDto?> GetByIdAsync(int id);
    Task<int?> GetVetIdByUserIdAsync(string userId);
    Task<ServiceResult<int>> CreateAsync(VetCreateDto dto);
    Task<ServiceResult> UpdateAsync(VetUpdateDto dto);
    Task<ServiceResult> DeleteAsync(int id);
    Task<List<VetAvailabilityDto>> GetAvailabilitiesAsync(int veterinarianId);
    Task<ServiceResult> AddAvailabilityAsync(VetAvailabilityDto dto);
    Task<ServiceResult> DeleteAvailabilityAsync(int availabilityId, int veterinarianId);
}
