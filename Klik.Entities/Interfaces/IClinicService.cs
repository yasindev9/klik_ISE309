using Klik.Entities.Common;
using Klik.Entities.DTOs;

namespace Klik.Entities.Interfaces;

public interface IClinicService
{
    Task<List<ClinicListDto>> GetAllAsync();
    Task<ClinicSaveDto?> GetByIdAsync(int id);
    Task<ServiceResult<int>> CreateAsync(ClinicSaveDto dto);
    Task<ServiceResult> UpdateAsync(ClinicSaveDto dto);
    Task<ServiceResult> DeleteAsync(int id);
    Task<List<ClinicWorkingHourDto>> GetWorkingHoursAsync(int clinicId);
    Task<ServiceResult> SaveWorkingHoursAsync(int clinicId, List<ClinicWorkingHourDto> hours);
}