using Klik.DataAccess.Context;
using Klik.Entities;
using Klik.Entities.Common;
using Klik.Entities.Constants;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Klik.Business.Services;

public class VetService : IVetService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VetService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<List<VetListDto>> GetAllAsync(int? clinicId = null, bool onlyActive = false)
    {
        var query = _context.Veterinarians
            .AsNoTracking()
            .Where(v => !v.IsDeleted && !v.Clinic.IsDeleted);

        if (clinicId.HasValue)
        {
            query = query.Where(v => v.ClinicId == clinicId.Value);
        }

        if (onlyActive)
        {
            query = query.Where(v => v.IsActive && v.Clinic.IsActive);
        }

        return await query
            .OrderBy(v => v.Clinic.Name)
            .ThenBy(v => v.FullName)
            .Select(v => new VetListDto
            {
                Id = v.Id,
                ClinicId = v.ClinicId,
                ClinicName = v.Clinic.Name,
                FullName = v.FullName,
                Title = v.Title,
                Email = v.User.Email ?? string.Empty,
                IsActive = v.IsActive,
                Specialties = v.VeterinarianSpecialties
                    .Where(vs => !vs.Specialty.IsDeleted)
                    .Select(vs => vs.Specialty.Name)
                    .OrderBy(n => n)
                    .ToList(),
                Services = v.VeterinarianServices
                    .Where(vs => !vs.Service.IsDeleted)
                    .Select(vs => vs.Service.Name)
                    .OrderBy(n => n)
                    .ToList(),
                AvailabilityCount = v.Availabilities.Count(a => !a.IsDeleted && a.IsActive)
            })
            .ToListAsync();
    }

    public async Task<List<LookupItemDto>> GetVetsForServiceAsync(int serviceId)
    {
        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => !s.IsDeleted && s.IsActive && s.Id == serviceId);

        if (service is null)
        {
            return [];
        }

        return await _context.Veterinarians
            .AsNoTracking()
            .Where(v => !v.IsDeleted
                && v.IsActive
                && v.ClinicId == service.ClinicId
                && v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
            .OrderBy(v => v.FullName)
            .Select(v => new LookupItemDto
            {
                Id = v.Id,
                Name = string.IsNullOrWhiteSpace(v.Title) ? v.FullName : $"{v.Title} {v.FullName}"
            })
            .ToListAsync();
    }

    public async Task<List<VetServiceOptionDto>> GetVetOptionsForServiceAsync(int serviceId)
    {
        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => !s.IsDeleted && s.IsActive && s.Id == serviceId);

        if (service is null)
        {
            return [];
        }

        return await _context.Veterinarians
            .AsNoTracking()
            .Where(v => !v.IsDeleted
                && v.IsActive
                && v.ClinicId == service.ClinicId
                && v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
            .OrderBy(v => v.FullName)
            .Select(v => new VetServiceOptionDto
            {
                Id = v.Id,
                Name = string.IsNullOrWhiteSpace(v.Title) ? v.FullName : $"{v.Title} {v.FullName}",
                Bio = v.Bio,
                Specialties = v.VeterinarianSpecialties
                    .Where(vs => !vs.Specialty.IsDeleted)
                    .Select(vs => vs.Specialty.Name)
                    .OrderBy(n => n)
                    .ToList()
            })
            .ToListAsync();
    }

    public async Task<VetEditDataDto?> GetByIdAsync(int id)
    {
        return await _context.Veterinarians
            .AsNoTracking()
            .Where(v => !v.IsDeleted && v.Id == id)
            .Select(v => new VetEditDataDto
            {
                Id = v.Id,
                ClinicId = v.ClinicId,
                FullName = v.FullName,
                Title = v.Title,
                Bio = v.Bio,
                Email = v.User.Email ?? string.Empty,
                IsActive = v.IsActive,
                SpecialtyIds = v.VeterinarianSpecialties.Select(vs => vs.SpecialtyId).ToList(),
                ServiceIds = v.VeterinarianServices.Select(vs => vs.ServiceId).ToList()
            })
            .FirstOrDefaultAsync();
    }

    public async Task<int?> GetVetIdByUserIdAsync(string userId)
    {
        return await _context.Veterinarians
            .AsNoTracking()
            .Where(v => !v.IsDeleted && v.UserId == userId)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult<int>> CreateAsync(VetCreateDto dto)
    {
        if (dto.IsActive && dto.SpecialtyIds.Count == 0)
        {
            return ServiceResult<int>.Fail("Aktif bir veteriner hekim için en az bir uzmanlık alanı seçilmelidir.");
        }

        if (dto.IsActive && dto.ServiceIds.Count == 0)
        {
            return ServiceResult<int>.Fail("Aktif bir veteriner hekim için verebildiği en az bir hizmet seçilmelidir.");
        }

        var validationError = await ValidateClinicSpecialtiesAndServicesAsync(
            dto.ClinicId, dto.SpecialtyIds, dto.ServiceIds);

        if (validationError is not null)
        {
            return ServiceResult<int>.Fail(validationError);
        }

        var email = dto.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            return ServiceResult<int>.Fail("Bu e-posta adresi ile kayıtlı bir kullanıcı zaten var.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = dto.FullName.Trim(),
            EmailConfirmed = true
        };

        var createUserResult = await _userManager.CreateAsync(user, dto.Password);
        if (!createUserResult.Succeeded)
        {
            await transaction.RollbackAsync();
            var errors = string.Join(" ", createUserResult.Errors.Select(e => e.Description));
            return ServiceResult<int>.Fail(errors);
        }

        var addRoleResult = await _userManager.AddToRoleAsync(user, AppRoles.Veterinarian);
        if (!addRoleResult.Succeeded)
        {
            await transaction.RollbackAsync();
            var errors = string.Join(" ", addRoleResult.Errors.Select(e => e.Description));
            return ServiceResult<int>.Fail(errors);
        }

        var vet = new Veterinarian
        {
            ClinicId = dto.ClinicId,
            UserId = user.Id,
            FullName = dto.FullName.Trim(),
            Title = dto.Title.Trim(),
            Bio = string.IsNullOrWhiteSpace(dto.Bio) ? null : dto.Bio.Trim(),
            IsActive = dto.IsActive
        };

        foreach (var specialtyId in dto.SpecialtyIds.Distinct())
        {
            vet.VeterinarianSpecialties.Add(new VeterinarianSpecialty { SpecialtyId = specialtyId });
        }

        foreach (var serviceId in dto.ServiceIds.Distinct())
        {
            vet.VeterinarianServices.Add(new VeterinarianService { ServiceId = serviceId });
        }

        // Kliniğin açık olduğu günler için varsayılan müsaitlik saatlerini ekle
        var clinicHours = await _context.ClinicWorkingHours
            .AsNoTracking()
            .Where(w => !w.IsDeleted && w.ClinicId == dto.ClinicId && !w.IsClosed && w.OpenTime.HasValue && w.CloseTime.HasValue)
            .ToListAsync();

        foreach (var wh in clinicHours)
        {
            vet.Availabilities.Add(new VetAvailability
            {
                DayOfWeek = wh.DayOfWeek,
                StartTime = wh.OpenTime!.Value,
                EndTime = wh.CloseTime!.Value,
                IsActive = true
            });
        }

        _context.Veterinarians.Add(vet);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return ServiceResult<int>.Ok(vet.Id);
    }

    public async Task<ServiceResult> UpdateAsync(VetUpdateDto dto)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.VeterinarianSpecialties)
            .Include(v => v.VeterinarianServices)
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => !v.IsDeleted && v.Id == dto.Id);

        if (vet is null)
        {
            return ServiceResult.Fail("Veteriner hekim bulunamadı.");
        }

        if (dto.IsActive && dto.SpecialtyIds.Count == 0)
        {
            return ServiceResult.Fail("Aktif bir veteriner hekim için en az bir uzmanlık alanı seçilmelidir.");
        }

        if (dto.IsActive && dto.ServiceIds.Count == 0)
        {
            return ServiceResult.Fail("Aktif bir veteriner hekim için verebildiği en az bir hizmet seçilmelidir.");
        }

        if (vet.ClinicId != dto.ClinicId)
        {
            var hasActiveAppointments = await _context.Appointments
                .AnyAsync(a => !a.IsDeleted
                    && a.VeterinarianId == vet.Id
                    && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved));

            if (hasActiveAppointments)
            {
                return ServiceResult.Fail("Aktif randevusu bulunan veterinerin kliniği değiştirilemez.");
            }
        }

        var validationError = await ValidateClinicSpecialtiesAndServicesAsync(
            dto.ClinicId, dto.SpecialtyIds, dto.ServiceIds);

        if (validationError is not null)
        {
            return ServiceResult.Fail(validationError);
        }

        vet.ClinicId = dto.ClinicId;
        vet.FullName = dto.FullName.Trim();
        vet.Title = dto.Title.Trim();
        vet.Bio = string.IsNullOrWhiteSpace(dto.Bio) ? null : dto.Bio.Trim();
        vet.IsActive = dto.IsActive;
        vet.User.FullName = vet.FullName;

        vet.VeterinarianSpecialties.Clear();
        foreach (var specialtyId in dto.SpecialtyIds.Distinct())
        {
            vet.VeterinarianSpecialties.Add(new VeterinarianSpecialty
            {
                VeterinarianId = vet.Id,
                SpecialtyId = specialtyId
            });
        }

        vet.VeterinarianServices.Clear();
        foreach (var serviceId in dto.ServiceIds.Distinct())
        {
            vet.VeterinarianServices.Add(new VeterinarianService
            {
                VeterinarianId = vet.Id,
                ServiceId = serviceId
            });
        }

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var vet = await _context.Veterinarians
            .FirstOrDefaultAsync(v => !v.IsDeleted && v.Id == id);

        if (vet is null)
        {
            return ServiceResult.Fail("Veteriner hekim bulunamadı.");
        }

        var hasActiveAppointments = await _context.Appointments
            .AnyAsync(a => !a.IsDeleted
                && a.VeterinarianId == id
                && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved));

        if (hasActiveAppointments)
        {
            return ServiceResult.Fail("Aktif randevusu bulunan veteriner hekim silinemez.");
        }

        vet.IsDeleted = true;
        vet.DeletedAt = DateTime.UtcNow;
        vet.IsActive = false;

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<List<VetAvailabilityDto>> GetAvailabilitiesAsync(int veterinarianId)
    {
        return await _context.VetAvailabilities
            .AsNoTracking()
            .Where(a => !a.IsDeleted && a.VeterinarianId == veterinarianId)
            .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
            .ThenBy(a => a.StartTime)
            .Select(a => new VetAvailabilityDto
            {
                Id = a.Id,
                VeterinarianId = a.VeterinarianId,
                DayOfWeek = a.DayOfWeek,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                IsActive = a.IsActive
            })
            .ToListAsync();
    }

    public async Task<ServiceResult> AddAvailabilityAsync(VetAvailabilityDto dto)
    {
        if (dto.StartTime >= dto.EndTime)
        {
            return ServiceResult.Fail("Başlangıç saati bitiş saatinden önce olmalıdır.");
        }

        var vet = await _context.Veterinarians
            .AsNoTracking()
            .FirstOrDefaultAsync(v => !v.IsDeleted && v.Id == dto.VeterinarianId);

        if (vet is null)
        {
            return ServiceResult.Fail("Veteriner hekim bulunamadı.");
        }

        var clinicHour = await _context.ClinicWorkingHours
            .AsNoTracking()
            .FirstOrDefaultAsync(w => !w.IsDeleted && w.ClinicId == vet.ClinicId && w.DayOfWeek == dto.DayOfWeek);

        if (clinicHour is null || clinicHour.IsClosed || !clinicHour.OpenTime.HasValue || !clinicHour.CloseTime.HasValue)
        {
            return ServiceResult.Fail("Klinik seçilen günde kapalı olduğu için müsaitlik eklenemez.");
        }

        if (dto.StartTime < clinicHour.OpenTime.Value || dto.EndTime > clinicHour.CloseTime.Value)
        {
            return ServiceResult.Fail(
                $"Müsaitlik saati kliniğin çalışma saatleri ({clinicHour.OpenTime:HH:mm} - {clinicHour.CloseTime:HH:mm}) içinde olmalıdır.");
        }

        var overlapsExisting = await _context.VetAvailabilities
            .AnyAsync(a => !a.IsDeleted
                && a.IsActive
                && a.VeterinarianId == dto.VeterinarianId
                && a.DayOfWeek == dto.DayOfWeek
                && dto.StartTime < a.EndTime
                && a.StartTime < dto.EndTime);

        if (overlapsExisting)
        {
            return ServiceResult.Fail("Bu gün için mevcut bir müsaitlik dilimiyle çakışıyor.");
        }

        var entity = new VetAvailability
        {
            VeterinarianId = dto.VeterinarianId,
            DayOfWeek = dto.DayOfWeek,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            IsActive = dto.IsActive
        };

        _context.VetAvailabilities.Add(entity);
        await _context.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAvailabilityAsync(int availabilityId, int veterinarianId)
    {
        var entity = await _context.VetAvailabilities
            .FirstOrDefaultAsync(a => !a.IsDeleted && a.Id == availabilityId && a.VeterinarianId == veterinarianId);

        if (entity is null)
        {
            return ServiceResult.Fail("Müsaitlik kaydı bulunamadı.");
        }

        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.IsActive = false;

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private async Task<string?> ValidateClinicSpecialtiesAndServicesAsync(
        int clinicId, List<int> specialtyIds, List<int> serviceIds)
    {
        var clinicExists = await _context.Clinics
            .AnyAsync(c => !c.IsDeleted && c.Id == clinicId);

        if (!clinicExists)
        {
            return "Seçilen klinik bulunamadı.";
        }

        var distinctSpecialtyIds = specialtyIds.Distinct().ToList();
        if (distinctSpecialtyIds.Count > 0)
        {
            var validSpecialtyCount = await _context.Specialties
                .CountAsync(s => !s.IsDeleted && distinctSpecialtyIds.Contains(s.Id));

            if (validSpecialtyCount != distinctSpecialtyIds.Count)
            {
                return "Seçilen uzmanlık alanlarından bazıları geçersiz.";
            }
        }

        var distinctServiceIds = serviceIds.Distinct().ToList();
        if (distinctServiceIds.Count > 0)
        {
            var validServiceCount = await _context.Services
                .CountAsync(s => !s.IsDeleted && s.ClinicId == clinicId && distinctServiceIds.Contains(s.Id));

            if (validServiceCount != distinctServiceIds.Count)
            {
                return "Seçilen hizmetlerin tamamı veterinerin bağlı olduğu kliniğe ait olmalıdır.";
            }
        }

        return null;
    }
}
