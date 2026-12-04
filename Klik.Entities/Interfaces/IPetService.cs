using Klik.Entities.Common;
using Klik.Entities.DTOs;

namespace Klik.Entities.Interfaces;

public interface IPetService
{
    Task<List<PetListDto>> GetAllAsync(string currentUserId, bool isAdmin);
    Task<PetDetailDto?> GetDetailsAsync(int id, string currentUserId, bool isAdminOrVet);
    Task<PetSaveDto?> GetByIdForEditAsync(int id, string currentUserId, bool isAdmin);
    Task<ServiceResult<int>> CreateAsync(PetSaveDto dto);
    Task<ServiceResult> UpdateAsync(PetSaveDto dto, string currentUserId, bool isAdmin);
    Task<ServiceResult> DeleteAsync(int id, string currentUserId, bool isAdmin);
}
