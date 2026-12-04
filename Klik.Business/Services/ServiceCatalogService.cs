using Klik.DataAccess.Context;
using Klik.Entities;
using Klik.Entities.Common;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Klik.Business.Services;

public class ServiceCatalogService : IServiceCatalogService
{
    private readonly ApplicationDbContext _context;

    public ServiceCatalogService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<ServiceListDto>> GetAllAsync(int? clinicId = null, bool onlyActive = false)
    {
        var query = _context.Services
            .AsNoTracking()
            .Where(s => !s.IsDeleted && !s.Clinic.IsDeleted);

        if (clinicId.HasValue)
        {
            query = query.Where(s => s.ClinicId == clinicId.Value);
        }

        if (onlyActive)
        {
            query = query.Where(s => s.IsActive && s.Clinic.IsActive);
        }

        return await query
            .OrderBy(s => s.Clinic.Name)
            .ThenBy(s => s.Name)
            .Select(s => new ServiceListDto
            {
                Id = s.Id,
                ClinicId = s.ClinicId,
                ClinicName = s.Clinic.Name,
                Name = s.Name,
                Description = s.Description,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price,
                IsActive = s.IsActive
            })
            .ToListAsync();
    }

    public async Task<ServiceSaveDto?> GetByIdAsync(int id)
    {
        return await _context.Services
            .AsNoTracking()
            .Where(s => !s.IsDeleted && s.Id == id)
            .Select(s => new ServiceSaveDto
            {
                Id = s.Id,
                ClinicId = s.ClinicId,
                Name = s.Name,
                Description = s.Description,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price,
                IsActive = s.IsActive
            })
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult<int>> CreateAsync(ServiceSaveDto dto)
    {
        var error = await ValidateAsync(dto);
        if (error is not null)
        {
            return ServiceResult<int>.Fail(error);
        }

        var service = new Service
        {
            ClinicId = dto.ClinicId,
            Name = dto.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
            DurationMinutes = dto.DurationMinutes,
            Price = dto.Price,
            IsActive = dto.IsActive
        };

        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        return ServiceResult<int>.Ok(service.Id);
    }

    public async Task<ServiceResult> UpdateAsync(ServiceSaveDto dto)
    {
        var service = await _context.Services
            .FirstOrDefaultAsync(s => !s.IsDeleted && s.Id == dto.Id);

        if (service is null)
        {
            return ServiceResult.Fail("Hizmet bulunamadı.");
        }

        var error = await ValidateAsync(dto);
        if (error is not null)
        {
            return ServiceResult.Fail(error);
        }

        if (service.ClinicId != dto.ClinicId)
        {
            var hasVetMappings = await _context.VeterinarianServices
                .AnyAsync(vs => vs.ServiceId == dto.Id && !vs.Veterinarian.IsDeleted);

            if (hasVetMappings)
            {
                return ServiceResult.Fail("Veterinerlere atanmış bir hizmetin kliniği değiştirilemez.");
            }
        }

        service.ClinicId = dto.ClinicId;
        service.Name = dto.Name.Trim();
        service.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        service.DurationMinutes = dto.DurationMinutes;
        service.Price = dto.Price;
        service.IsActive = dto.IsActive;

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var service = await _context.Services
            .FirstOrDefaultAsync(s => !s.IsDeleted && s.Id == id);

        if (service is null)
        {
            return ServiceResult.Fail("Hizmet bulunamadı.");
        }

        var hasActiveAppointments = await _context.Appointments
            .AnyAsync(a => !a.IsDeleted
                && a.ServiceId == id
                && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved));

        if (hasActiveAppointments)
        {
            return ServiceResult.Fail("Aktif randevusu bulunan hizmet silinemez.");
        }

        service.IsDeleted = true;
        service.DeletedAt = DateTime.UtcNow;
        service.IsActive = false;

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private async Task<string?> ValidateAsync(ServiceSaveDto dto)
    {
        var clinicExists = await _context.Clinics
            .AnyAsync(c => !c.IsDeleted && c.Id == dto.ClinicId);

        if (!clinicExists)
        {
            return "Seçilen klinik bulunamadı.";
        }

        if (dto.DurationMinutes <= 0)
        {
            return "Hizmet süresi 0 dakikadan büyük olmalıdır.";
        }

        if (dto.Price < 0)
        {
            return "Hizmet ücreti negatif olamaz.";
        }

        return null;
    }
}
