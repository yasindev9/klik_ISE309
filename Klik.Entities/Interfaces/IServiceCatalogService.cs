using Klik.Entities.Common;
using Klik.Entities.DTOs;

namespace Klik.Entities.Interfaces;

public interface IServiceCatalogService
{
    Task<List<ServiceListDto>> GetAllAsync(int? clinicId = null, bool onlyActive = false);
    Task<ServiceSaveDto?> GetByIdAsync(int id);
    Task<ServiceResult<int>> CreateAsync(ServiceSaveDto dto);
    Task<ServiceResult> UpdateAsync(ServiceSaveDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}
