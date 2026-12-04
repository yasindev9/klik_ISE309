using Klik.Entities.Common;
using Klik.Entities.DTOs;

namespace Klik.Entities.Interfaces;

public interface IVaccinationService
{
    Task<ServiceResult<List<VaccinationListDto>>> GetByPetIdAsync(int petId, string currentUserId, bool isAdminOrVet);
    Task<List<VaccinationListDto>> GetAllAsync(string currentUserId, bool isAdmin, bool isVet);
    Task<VaccinationSaveDto?> GetByIdAsync(int id);
    Task<ServiceResult<int>> CreateAsync(VaccinationSaveDto dto, string currentUserId, bool isAdmin);
    Task<ServiceResult> UpdateAsync(VaccinationSaveDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}
