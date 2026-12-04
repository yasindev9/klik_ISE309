using Klik.Entities.Common;
using Klik.Entities.DTOs;

namespace Klik.Entities.Interfaces;

public interface IAppointmentService
{
    Task<List<AppointmentListDto>> GetAllAsync(string currentUserId, bool isAdmin, bool isVet);
    Task<AppointmentListDto?> GetByIdAsync(int id, string currentUserId, bool isAdmin, bool isVet);
    Task<AppointmentSlotsResultDto> GetAvailableSlotsAsync(int serviceId, int veterinarianId, DateOnly date);
    Task<ServiceResult<int>> CreateAsync(AppointmentCreateDto dto, string currentUserId, bool isAdmin);
    Task<ServiceResult> ApproveAsync(int id, string currentUserId, bool isAdmin);
    Task<ServiceResult> RejectAsync(int id, string currentUserId, bool isAdmin);
    Task<ServiceResult> CancelAsync(int id, string currentUserId, bool isAdmin);
    Task<ServiceResult> CompleteWithNoteAsync(int id, string examinationNote, string currentUserId, bool isAdmin);
}
