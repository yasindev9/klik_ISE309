using Klik.DataAccess.Context;
using Klik.Entities;
using Klik.Entities.Common;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Klik.Business.Services;

public class PetService : IPetService
{
    private readonly ApplicationDbContext _context;

    public PetService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<PetListDto>> GetAllAsync(string currentUserId, bool isAdmin)
    {
        var query = _context.Pets
            .AsNoTracking()
            .Where(p => !p.IsDeleted);

        if (!isAdmin)
        {
            query = query.Where(p => p.OwnerId == currentUserId);
        }

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new PetListDto
            {
                Id = p.Id,
                OwnerId = p.OwnerId,
                OwnerName = p.Owner.FullName,
                Name = p.Name,
                Species = p.Species,
                Breed = p.Breed,
                BirthDate = p.BirthDate,
                WeightKg = p.WeightKg,
                PhotoPath = p.PhotoPath
            })
            .ToListAsync();
    }

    public async Task<PetDetailDto?> GetDetailsAsync(int id, string currentUserId, bool isAdminOrVet)
    {
        var query = _context.Pets
            .AsNoTracking()
            .Where(p => !p.IsDeleted && p.Id == id);

        if (!isAdminOrVet)
        {
            query = query.Where(p => p.OwnerId == currentUserId);
        }

        return await query
            .Select(p => new PetDetailDto
            {
                Id = p.Id,
                OwnerId = p.OwnerId,
                OwnerName = p.Owner.FullName,
                OwnerEmail = p.Owner.Email ?? string.Empty,
                Name = p.Name,
                Species = p.Species,
                Breed = p.Breed,
                BirthDate = p.BirthDate,
                WeightKg = p.WeightKg,
                PhotoPath = p.PhotoPath,
                VaccinationCount = p.VaccinationRecords.Count(v => !v.IsDeleted),
                AppointmentCount = p.Appointments.Count(a => !a.IsDeleted)
            })
            .FirstOrDefaultAsync();
    }

    public async Task<PetSaveDto?> GetByIdForEditAsync(int id, string currentUserId, bool isAdmin)
    {
        var query = _context.Pets
            .AsNoTracking()
            .Where(p => !p.IsDeleted && p.Id == id);

        if (!isAdmin)
        {
            query = query.Where(p => p.OwnerId == currentUserId);
        }

        return await query
            .Select(p => new PetSaveDto
            {
                Id = p.Id,
                OwnerId = p.OwnerId,
                Name = p.Name,
                Species = p.Species,
                Breed = p.Breed,
                BirthDate = p.BirthDate,
                WeightKg = p.WeightKg,
                PhotoPath = p.PhotoPath
            })
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult<int>> CreateAsync(PetSaveDto dto)
    {
        var error = ValidatePet(dto);
        if (error is not null)
        {
            return ServiceResult<int>.Fail(error);
        }

        var pet = new Pet
        {
            OwnerId = dto.OwnerId,
            Name = dto.Name.Trim(),
            Species = dto.Species.Trim(),
            Breed = dto.Breed.Trim(),
            BirthDate = dto.BirthDate,
            WeightKg = dto.WeightKg,
            PhotoPath = dto.PhotoPath
        };

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();

        return ServiceResult<int>.Ok(pet.Id);
    }

    public async Task<ServiceResult> UpdateAsync(PetSaveDto dto, string currentUserId, bool isAdmin)
    {
        var pet = await _context.Pets
            .FirstOrDefaultAsync(p => !p.IsDeleted && p.Id == dto.Id);

        if (pet is null)
        {
            return ServiceResult.Fail("Evcil hayvan bulunamadı.");
        }

        if (!isAdmin && pet.OwnerId != currentUserId)
        {
            return ServiceResult.Fail("Bu evcil hayvanı düzenleme yetkiniz yok.");
        }

        var error = ValidatePet(dto);
        if (error is not null)
        {
            return ServiceResult.Fail(error);
        }

        pet.Name = dto.Name.Trim();
        pet.Species = dto.Species.Trim();
        pet.Breed = dto.Breed.Trim();
        pet.BirthDate = dto.BirthDate;
        pet.WeightKg = dto.WeightKg;

        if (!string.IsNullOrWhiteSpace(dto.PhotoPath))
        {
            pet.PhotoPath = dto.PhotoPath;
        }

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id, string currentUserId, bool isAdmin)
    {
        var pet = await _context.Pets
            .FirstOrDefaultAsync(p => !p.IsDeleted && p.Id == id);

        if (pet is null)
        {
            return ServiceResult.Fail("Evcil hayvan bulunamadı.");
        }

        if (!isAdmin && pet.OwnerId != currentUserId)
        {
            return ServiceResult.Fail("Bu evcil hayvanı silme yetkiniz yok.");
        }

        var hasActiveAppointments = await _context.Appointments
            .AnyAsync(a => !a.IsDeleted
                && a.PetId == id
                && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved));

        if (hasActiveAppointments)
        {
            return ServiceResult.Fail("Aktif randevusu bulunan evcil hayvan silinemez.");
        }

        pet.IsDeleted = true;
        pet.DeletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private static string? ValidatePet(PetSaveDto dto)
    {
        if (dto.BirthDate > DateOnly.FromDateTime(DateTime.Today))
        {
            return "Doğum tarihi bugünden ileri olamaz.";
        }

        if (dto.WeightKg <= 0 || dto.WeightKg > 500)
        {
            return "Kilo 0 ile 500 kg arasında olmalıdır.";
        }

        return null;
    }
}
