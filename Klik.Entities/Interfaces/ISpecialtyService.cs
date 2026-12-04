using Klik.Entities.Common;
using Klik.Entities.DTOs;

namespace Klik.Entities.Interfaces;

public interface ISpecialtyService
{
    Task<List<SpecialtyListDto>> GetAllAsync();
    Task<SpecialtySaveDto?> GetByIdAsync(int id);
    Task<ServiceResult<int>> CreateAsync(SpecialtySaveDto dto);
    Task<ServiceResult> UpdateAsync(SpecialtySaveDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}
