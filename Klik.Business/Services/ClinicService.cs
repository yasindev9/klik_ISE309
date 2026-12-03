using Klik.DataAccess.Context;
using Klik.Entities;
using Klik.Entities.Common;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Klik.Business.Services;

public class ClinicService : IClinicService
{
    private readonly ApplicationDbContext _context;

    public ClinicService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<ClinicListDto>> GetAllAsync()
    {
        return await _context.Clinics
            .AsNoTracking()
            .Where(c => !c.IsDeleted)
            .OrderBy(c => c.Name)
            .Select(c => new ClinicListDto
            {
                Id = c.Id,
                Name = c.Name,
                Address = c.Address,
                Phone = c.Phone,
                Email = c.Email,
                IsActive = c.IsActive,
                ServiceCount = c.Services.Count(s => !s.IsDeleted),
                VeterinarianCount = c.Veterinarians.Count(v => !v.IsDeleted)
            })
            .ToListAsync();
    }

    public async Task<ClinicSaveDto?> GetByIdAsync(int id)
    {
        return await _context.Clinics
            .AsNoTracking()
            .Where(c => !c.IsDeleted && c.Id == id)
            .Select(c => new ClinicSaveDto
            {
                Id = c.Id,
                Name = c.Name,
                Address = c.Address,
                Phone = c.Phone,
                Email = c.Email,
                IsActive = c.IsActive
            })
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult<int>> CreateAsync(ClinicSaveDto dto)
    {
        var clinic = new Clinic
        {
            Name = dto.Name.Trim(),
            Address = dto.Address.Trim(),
            Phone = dto.Phone.Trim(),
            Email = dto.Email.Trim(),
            IsActive = dto.IsActive
        };

        foreach (DayOfWeek day in Enum.GetValues<DayOfWeek>())
        {
            var isWeekend = day is DayOfWeek.Saturday or DayOfWeek.Sunday;
            clinic.WorkingHours.Add(new ClinicWorkingHour
            {
                DayOfWeek = day,
                IsClosed = isWeekend,
                OpenTime = isWeekend ? null : new TimeOnly(9, 0),
                CloseTime = isWeekend ? null : new TimeOnly(18, 0)
            });
        }

        _context.Clinics.Add(clinic);
        await _context.SaveChangesAsync();

        return ServiceResult<int>.Ok(clinic.Id);
    }

    public async Task<ServiceResult> UpdateAsync(ClinicSaveDto dto)
    {
        var clinic = await _context.Clinics
            .FirstOrDefaultAsync(c => !c.IsDeleted && c.Id == dto.Id);

        if (clinic is null)
        {
            return ServiceResult.Fail("Klinik bulunamadı.");
        }

        clinic.Name = dto.Name.Trim();
        clinic.Address = dto.Address.Trim();
        clinic.Phone = dto.Phone.Trim();
        clinic.Email = dto.Email.Trim();
        clinic.IsActive = dto.IsActive;

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var clinic = await _context.Clinics
            .FirstOrDefaultAsync(c => !c.IsDeleted && c.Id == id);

        if (clinic is null)
        {
            return ServiceResult.Fail("Klinik bulunamadı.");
        }

        var hasActiveVets = await _context.Veterinarians
            .AnyAsync(v => !v.IsDeleted && v.ClinicId == id);

        if (hasActiveVets)
        {
            return ServiceResult.Fail("Bu kliniğe bağlı veteriner hekimler varken silinemez.");
        }

        clinic.IsDeleted = true;
        clinic.DeletedAt = DateTime.UtcNow;
        clinic.IsActive = false;

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<List<ClinicWorkingHourDto>> GetWorkingHoursAsync(int clinicId)
    {
        return await _context.ClinicWorkingHours
            .AsNoTracking()
            .Where(w => !w.IsDeleted && w.ClinicId == clinicId)
            .OrderBy(w => w.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)w.DayOfWeek)
            .Select(w => new ClinicWorkingHourDto
            {
                Id = w.Id,
                ClinicId = w.ClinicId,
                DayOfWeek = w.DayOfWeek,
                OpenTime = w.OpenTime,
                CloseTime = w.CloseTime,
                IsClosed = w.IsClosed
            })
            .ToListAsync();
    }

    public async Task<ServiceResult> SaveWorkingHoursAsync(int clinicId, List<ClinicWorkingHourDto> hours)
    {
        var clinicExists = await _context.Clinics
            .AnyAsync(c => !c.IsDeleted && c.Id == clinicId);

        if (!clinicExists)
        {
            return ServiceResult.Fail("Klinik bulunamadı.");
        }

        foreach (var item in hours)
        {
            if (!item.IsClosed)
            {
                if (!item.OpenTime.HasValue || !item.CloseTime.HasValue)
                {
                    return ServiceResult.Fail("Açık günlerde açılış ve kapanış saati girilmelidir.");
                }

                if (item.OpenTime.Value >= item.CloseTime.Value)
                {
                    return ServiceResult.Fail("Açılış saati kapanış saatinden önce olmalıdır.");
                }
            }
        }

        var existingHours = await _context.ClinicWorkingHours
            .Where(w => !w.IsDeleted && w.ClinicId == clinicId)
            .ToListAsync();

        foreach (var entity in existingHours)
        {
            var updated = hours.FirstOrDefault(h => h.DayOfWeek == entity.DayOfWeek);
            if (updated is null) continue;

            entity.IsClosed = updated.IsClosed;
            entity.OpenTime = updated.IsClosed ? null : updated.OpenTime;
            entity.CloseTime = updated.IsClosed ? null : updated.CloseTime;
        }

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
