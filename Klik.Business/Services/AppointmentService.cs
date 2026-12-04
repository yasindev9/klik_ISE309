using Klik.DataAccess.Context;
using Klik.Entities;
using Klik.Entities.Common;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Klik.Business.Services;

public class AppointmentService : IAppointmentService
{
    private const int SlotStepMinutes = 15;
    private readonly ApplicationDbContext _context;

    public AppointmentService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<AppointmentListDto>> GetAllAsync(string currentUserId, bool isAdmin, bool isVet)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Where(a => !a.IsDeleted && !a.Pet.IsDeleted);

        if (!isAdmin)
        {
            query = isVet
                ? query.Where(a => a.Veterinarian.UserId == currentUserId)
                : query.Where(a => a.Pet.OwnerId == currentUserId);
        }

        return await query
            .OrderByDescending(a => a.AppointmentDateTime)
            .Select(a => new AppointmentListDto
            {
                Id = a.Id,
                PetId = a.PetId,
                PetName = a.Pet.Name,
                OwnerId = a.Pet.OwnerId,
                OwnerName = a.Pet.Owner.FullName,
                ClinicId = a.Service.ClinicId,
                ClinicName = a.Service.Clinic.Name,
                ServiceId = a.ServiceId,
                ServiceName = a.Service.Name,
                VeterinarianId = a.VeterinarianId,
                VeterinarianName = a.Veterinarian.FullName,
                AppointmentDateTime = a.AppointmentDateTime,
                DurationMinutes = a.DurationMinutes,
                Price = a.Price,
                Status = a.Status,
                OwnerNote = a.OwnerNote,
                ExaminationNote = a.ExaminationNote
            })
            .ToListAsync();
    }

    public async Task<AppointmentListDto?> GetByIdAsync(int id, string currentUserId, bool isAdmin, bool isVet)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Where(a => !a.IsDeleted && a.Id == id);

        if (!isAdmin)
        {
            query = isVet
                ? query.Where(a => a.Veterinarian.UserId == currentUserId)
                : query.Where(a => a.Pet.OwnerId == currentUserId);
        }

        return await query
            .Select(a => new AppointmentListDto
            {
                Id = a.Id,
                PetId = a.PetId,
                PetName = a.Pet.Name,
                OwnerId = a.Pet.OwnerId,
                OwnerName = a.Pet.Owner.FullName,
                ClinicId = a.Service.ClinicId,
                ClinicName = a.Service.Clinic.Name,
                ServiceId = a.ServiceId,
                ServiceName = a.Service.Name,
                VeterinarianId = a.VeterinarianId,
                VeterinarianName = a.Veterinarian.FullName,
                AppointmentDateTime = a.AppointmentDateTime,
                DurationMinutes = a.DurationMinutes,
                Price = a.Price,
                Status = a.Status,
                OwnerNote = a.OwnerNote,
                ExaminationNote = a.ExaminationNote
            })
            .FirstOrDefaultAsync();
    }

    public async Task<AppointmentSlotsResultDto> GetAvailableSlotsAsync(int serviceId, int veterinarianId, DateOnly date)
    {
        var contextCheck = await LoadSchedulingContextAsync(serviceId, veterinarianId, date);
        if (contextCheck.ErrorMessage is not null)
        {
            return new AppointmentSlotsResultDto
            {
                IsAvailable = false,
                Message = contextCheck.ErrorMessage
            };
        }

        var clinicOpen = contextCheck.ClinicHour!.OpenTime!.Value;
        var clinicClose = contextCheck.ClinicHour.CloseTime!.Value;
        var duration = contextCheck.Service!.DurationMinutes;

        var existingIntervals = await GetBlockingVetIntervalsAsync(veterinarianId, date);
        var now = DateTime.Now;
        var slots = new List<AvailableSlotDto>();

        foreach (var availability in contextCheck.Availabilities)
        {
            var effectiveStart = availability.StartTime > clinicOpen ? availability.StartTime : clinicOpen;
            var effectiveEnd = availability.EndTime < clinicClose ? availability.EndTime : clinicClose;

            var cursor = effectiveStart;
            while (true)
            {
                var slotEnd = cursor.AddMinutes(duration);
                if (slotEnd <= cursor || slotEnd > effectiveEnd)
                {
                    break;
                }

                var candidateDateTime = date.ToDateTime(cursor);

                var isFuture = candidateDateTime > now;
                var hasOverlap = existingIntervals.Any(x => cursor < x.End && x.Start < slotEnd);

                if (isFuture && !hasOverlap && slots.All(s => s.StartTime != cursor))
                {
                    slots.Add(new AvailableSlotDto
                    {
                        StartTime = cursor,
                        EndTime = slotEnd,
                        DisplayText = $"{cursor:HH:mm} - {slotEnd:HH:mm}"
                    });
                }

                var next = cursor.AddMinutes(SlotStepMinutes);
                if (next <= cursor) break;
                cursor = next;
            }
        }

        if (slots.Count == 0)
        {
            return new AppointmentSlotsResultDto
            {
                IsAvailable = false,
                Message = "Seçilen gün için uygun boş saat kalmamıştır."
            };
        }

        return new AppointmentSlotsResultDto
        {
            IsAvailable = true,
            Slots = slots.OrderBy(s => s.StartTime).ToList()
        };
    }

    public async Task<ServiceResult<int>> CreateAsync(AppointmentCreateDto dto, string currentUserId, bool isAdmin)
    {
        var pet = await _context.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => !p.IsDeleted && p.Id == dto.PetId);

        if (pet is null)
        {
            return ServiceResult<int>.Fail("Evcil hayvan bulunamadı.");
        }

        if (!isAdmin && pet.OwnerId != currentUserId)
        {
            return ServiceResult<int>.Fail("Yalnızca kendi evcil hayvanınız için randevu alabilirsiniz.");
        }

        if (dto.AppointmentDateTime <= DateTime.Now)
        {
            return ServiceResult<int>.Fail("Geçmiş bir tarih ve saat için randevu alınamaz.");
        }

        var date = DateOnly.FromDateTime(dto.AppointmentDateTime);
        var reqStart = TimeOnly.FromDateTime(dto.AppointmentDateTime);

        var contextCheck = await LoadSchedulingContextAsync(dto.ServiceId, dto.VeterinarianId, date);
        if (contextCheck.ErrorMessage is not null)
        {
            return ServiceResult<int>.Fail(contextCheck.ErrorMessage);
        }

        var service = contextCheck.Service!;
        var reqEnd = reqStart.AddMinutes(service.DurationMinutes);
        if (reqEnd <= reqStart)
        {
            return ServiceResult<int>.Fail("Randevu süresi gün sonunu aşmaktadır.");
        }

        var clinicOpen = contextCheck.ClinicHour!.OpenTime!.Value;
        var clinicClose = contextCheck.ClinicHour.CloseTime!.Value;

        if (reqStart < clinicOpen || reqEnd > clinicClose)
        {
            return ServiceResult<int>.Fail(
                $"Seçilen saat aralığı kliniğin çalışma saatleri ({clinicOpen:HH:mm} - {clinicClose:HH:mm}) dışındadır.");
        }

        var fitsVetAvailability = contextCheck.Availabilities.Any(
            a => reqStart >= a.StartTime && reqEnd <= a.EndTime);

        if (!fitsVetAvailability)
        {
            return ServiceResult<int>.Fail("Seçilen saat aralığı hekimin müsaitlik saatleri içinde değildir.");
        }

        var vetIntervals = await GetBlockingVetIntervalsAsync(dto.VeterinarianId, date);
        var vetConflict = vetIntervals.Any(x => reqStart < x.End && x.Start < reqEnd);
        if (vetConflict)
        {
            return ServiceResult<int>.Fail("Seçilen saat aralığı (hizmet süresi dahil) hekimin başka bir randevusu ile çakışmaktadır.");
        }

        var petIntervals = await GetBlockingPetIntervalsAsync(dto.PetId, date);
        var petConflict = petIntervals.Any(x => reqStart < x.End && x.Start < reqEnd);
        if (petConflict)
        {
            return ServiceResult<int>.Fail("Evcil hayvanınızın bu saat aralığında başka bir randevusu zaten var.");
        }

        var appointment = new Appointment
        {
            PetId = dto.PetId,
            VeterinarianId = dto.VeterinarianId,
            ServiceId = dto.ServiceId,
            AppointmentDateTime = dto.AppointmentDateTime,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Pending,
            OwnerNote = string.IsNullOrWhiteSpace(dto.OwnerNote) ? null : dto.OwnerNote.Trim()
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        return ServiceResult<int>.Ok(appointment.Id);
    }

    public async Task<ServiceResult> ApproveAsync(int id, string currentUserId, bool isAdmin)
    {
        return await ChangePendingStatusAsync(id, currentUserId, isAdmin, AppointmentStatus.Approved);
    }

    public async Task<ServiceResult> RejectAsync(int id, string currentUserId, bool isAdmin)
    {
        return await ChangePendingStatusAsync(id, currentUserId, isAdmin, AppointmentStatus.Rejected);
    }

    public async Task<ServiceResult> CancelAsync(int id, string currentUserId, bool isAdmin)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => !a.IsDeleted && a.Id == id);

        if (appointment is null)
        {
            return ServiceResult.Fail("Randevu bulunamadı.");
        }

        if (!isAdmin && appointment.Pet.OwnerId != currentUserId)
        {
            return ServiceResult.Fail("Bu randevuyu iptal etme yetkiniz yok.");
        }

        if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Approved))
        {
            return ServiceResult.Fail("Yalnızca bekleyen veya onaylı randevular iptal edilebilir.");
        }

        appointment.Status = AppointmentStatus.Cancelled;
        await _context.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CompleteWithNoteAsync(
        int id, string examinationNote, string currentUserId, bool isAdmin)
    {
        if (string.IsNullOrWhiteSpace(examinationNote))
        {
            return ServiceResult.Fail("Muayene notu boş bırakılamaz.");
        }

        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => !a.IsDeleted && a.Id == id);

        if (appointment is null)
        {
            return ServiceResult.Fail("Randevu bulunamadı.");
        }

        if (!isAdmin && appointment.Veterinarian.UserId != currentUserId)
        {
            return ServiceResult.Fail("Yalnızca ilgili veteriner hekim veya admin muayene notu girebilir.");
        }

        if (appointment.Status is not (AppointmentStatus.Approved or AppointmentStatus.Completed))
        {
            return ServiceResult.Fail("Yalnızca onaylanmış randevular tamamlanabilir.");
        }

        appointment.ExaminationNote = examinationNote.Trim();
        appointment.Status = AppointmentStatus.Completed;

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private async Task<ServiceResult> ChangePendingStatusAsync(
        int id, string currentUserId, bool isAdmin, AppointmentStatus targetStatus)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => !a.IsDeleted && a.Id == id);

        if (appointment is null)
        {
            return ServiceResult.Fail("Randevu bulunamadı.");
        }

        if (!isAdmin && appointment.Veterinarian.UserId != currentUserId)
        {
            return ServiceResult.Fail("Yalnızca ilgili veteriner hekim veya admin bu randevuyu yanıtlayabilir.");
        }

        if (appointment.Status != AppointmentStatus.Pending)
        {
            return ServiceResult.Fail("Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir veya reddedilebilir.");
        }

        appointment.Status = targetStatus;
        await _context.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    private async Task<(Service? Service, ClinicWorkingHour? ClinicHour, List<VetAvailability> Availabilities, string? ErrorMessage)>
        LoadSchedulingContextAsync(int serviceId, int veterinarianId, DateOnly date)
    {
        if (date < DateOnly.FromDateTime(DateTime.Today))
        {
            return (null, null, [], "Geçmiş tarihler için randevu alınamaz.");
        }

        var service = await _context.Services
            .AsNoTracking()
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => !s.IsDeleted && s.IsActive && !s.Clinic.IsDeleted && s.Clinic.IsActive && s.Id == serviceId);

        if (service is null)
        {
            return (null, null, [], "Seçilen hizmet aktif değil veya bulunamadı.");
        }

        var vet = await _context.Veterinarians
            .AsNoTracking()
            .FirstOrDefaultAsync(v => !v.IsDeleted && v.IsActive && v.Id == veterinarianId);

        if (vet is null)
        {
            return (null, null, [], "Seçilen veteriner hekim aktif değil veya bulunamadı.");
        }

        if (vet.ClinicId != service.ClinicId)
        {
            return (null, null, [], "Seçilen hekim bu kliniğe bağlı değildir.");
        }

        var vetOffersService = await _context.VeterinarianServices
            .AsNoTracking()
            .AnyAsync(vs => vs.VeterinarianId == veterinarianId && vs.ServiceId == serviceId);

        if (!vetOffersService)
        {
            return (null, null, [], "Seçilen hekim bu hizmeti vermemektedir.");
        }

        var clinicHour = await _context.ClinicWorkingHours
            .AsNoTracking()
            .FirstOrDefaultAsync(w => !w.IsDeleted && w.ClinicId == service.ClinicId && w.DayOfWeek == date.DayOfWeek);

        if (clinicHour is null || clinicHour.IsClosed || !clinicHour.OpenTime.HasValue || !clinicHour.CloseTime.HasValue)
        {
            return (null, null, [], "Klinik seçilen tarihte kapalıdır.");
        }

        var availabilities = await _context.VetAvailabilities
            .AsNoTracking()
            .Where(a => !a.IsDeleted && a.IsActive && a.VeterinarianId == veterinarianId && a.DayOfWeek == date.DayOfWeek)
            .OrderBy(a => a.StartTime)
            .ToListAsync();

        if (availabilities.Count == 0)
        {
            return (null, null, [], "Hekimin seçilen günde müsaitlik saati tanımlı değildir.");
        }

        return (service, clinicHour, availabilities, null);
    }

    private async Task<List<(TimeOnly Start, TimeOnly End)>> GetBlockingVetIntervalsAsync(int veterinarianId, DateOnly date)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        var items = await _context.Appointments
            .AsNoTracking()
            .Where(a => !a.IsDeleted
                && a.VeterinarianId == veterinarianId
                && a.AppointmentDateTime >= dayStart
                && a.AppointmentDateTime < dayEnd
                && (a.Status == AppointmentStatus.Pending
                    || a.Status == AppointmentStatus.Approved
                    || a.Status == AppointmentStatus.Completed))
            .Select(a => new { a.AppointmentDateTime, a.DurationMinutes })
            .ToListAsync();

        return items
            .Select(a =>
            {
                var start = TimeOnly.FromDateTime(a.AppointmentDateTime);
                return (start, start.AddMinutes(a.DurationMinutes));
            })
            .ToList();
    }

    private async Task<List<(TimeOnly Start, TimeOnly End)>> GetBlockingPetIntervalsAsync(int petId, DateOnly date)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        var items = await _context.Appointments
            .AsNoTracking()
            .Where(a => !a.IsDeleted
                && a.PetId == petId
                && a.AppointmentDateTime >= dayStart
                && a.AppointmentDateTime < dayEnd
                && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
            .Select(a => new { a.AppointmentDateTime, a.DurationMinutes })
            .ToListAsync();

        return items
            .Select(a =>
            {
                var start = TimeOnly.FromDateTime(a.AppointmentDateTime);
                return (start, start.AddMinutes(a.DurationMinutes));
            })
            .ToList();
    }
}
