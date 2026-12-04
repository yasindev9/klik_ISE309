using Klik.DataAccess.Context;
using Klik.Entities;
using Klik.Entities.Common;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Klik.Business.Services;

public class VaccinationService : IVaccinationService
{
    private readonly ApplicationDbContext _context;

    public VaccinationService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<List<VaccinationListDto>>> GetByPetIdAsync(
        int petId, string currentUserId, bool isAdminOrVet)
    {
        var pet = await _context.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => !p.IsDeleted && p.Id == petId);

        if (pet is null)
        {
            return ServiceResult<List<VaccinationListDto>>.Fail("Evcil hayvan bulunamadı.");
        }

        if (!isAdminOrVet && pet.OwnerId != currentUserId)
        {
            return ServiceResult<List<VaccinationListDto>>.Fail("Bu evcil hayvanın aşı geçmişini görme yetkiniz yok.");
        }

        var records = await _context.VaccinationRecords
            .AsNoTracking()
            .Where(v => !v.IsDeleted && v.PetId == petId)
            .OrderByDescending(v => v.AdministeredDate)
            .Select(v => new VaccinationListDto
            {
                Id = v.Id,
                PetId = v.PetId,
                PetName = v.Pet.Name,
                OwnerName = v.Pet.Owner.FullName,
                VeterinarianId = v.VeterinarianId,
                VeterinarianName = v.Veterinarian != null ? v.Veterinarian.FullName : null,
                VaccineName = v.VaccineName,
                AdministeredDate = v.AdministeredDate,
                NextDoseDate = v.NextDoseDate,
                Notes = v.Notes
            })
            .ToListAsync();

        return ServiceResult<List<VaccinationListDto>>.Ok(records);
    }

    public async Task<List<VaccinationListDto>> GetAllAsync(string currentUserId, bool isAdmin, bool isVet)
    {
        var query = _context.VaccinationRecords
            .AsNoTracking()
            .Where(v => !v.IsDeleted && !v.Pet.IsDeleted);

        if (!isAdmin && !isVet)
        {
            query = query.Where(v => v.Pet.OwnerId == currentUserId);
        }

        return await query
            .OrderByDescending(v => v.AdministeredDate)
            .Select(v => new VaccinationListDto
            {
                Id = v.Id,
                PetId = v.PetId,
                PetName = v.Pet.Name,
                OwnerName = v.Pet.Owner.FullName,
                VeterinarianId = v.VeterinarianId,
                VeterinarianName = v.Veterinarian != null ? v.Veterinarian.FullName : null,
                VaccineName = v.VaccineName,
                AdministeredDate = v.AdministeredDate,
                NextDoseDate = v.NextDoseDate,
                Notes = v.Notes
            })
            .ToListAsync();
    }

    public async Task<VaccinationSaveDto?> GetByIdAsync(int id)
    {
        return await _context.VaccinationRecords
            .AsNoTracking()
            .Where(v => !v.IsDeleted && v.Id == id)
            .Select(v => new VaccinationSaveDto
            {
                Id = v.Id,
                PetId = v.PetId,
                VeterinarianId = v.VeterinarianId,
                VaccineName = v.VaccineName,
                AdministeredDate = v.AdministeredDate,
                NextDoseDate = v.NextDoseDate,
                Notes = v.Notes
            })
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult<int>> CreateAsync(
        VaccinationSaveDto dto, string currentUserId, bool isAdmin)
    {
        var petExists = await _context.Pets
            .AnyAsync(p => !p.IsDeleted && p.Id == dto.PetId);

        if (!petExists)
        {
            return ServiceResult<int>.Fail("Evcil hayvan bulunamadı.");
        }

        var dateError = ValidateDates(dto);
        if (dateError is not null)
        {
            return ServiceResult<int>.Fail(dateError);
        }

        int? vetId = dto.VeterinarianId;
        if (!isAdmin && !vetId.HasValue)
        {
            vetId = await _context.Veterinarians
                .Where(v => !v.IsDeleted && v.UserId == currentUserId)
                .Select(v => (int?)v.Id)
                .FirstOrDefaultAsync();
        }

        if (vetId.HasValue)
        {
            var vetExists = await _context.Veterinarians
                .AnyAsync(v => !v.IsDeleted && v.Id == vetId.Value);

            if (!vetExists)
            {
                return ServiceResult<int>.Fail("Seçilen veteriner hekim bulunamadı.");
            }
        }

        var record = new VaccinationRecord
        {
            PetId = dto.PetId,
            VeterinarianId = vetId,
            VaccineName = dto.VaccineName.Trim(),
            AdministeredDate = dto.AdministeredDate,
            NextDoseDate = dto.NextDoseDate,
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
        };

        _context.VaccinationRecords.Add(record);
        await _context.SaveChangesAsync();

        return ServiceResult<int>.Ok(record.Id);
    }

    public async Task<ServiceResult> UpdateAsync(VaccinationSaveDto dto)
    {
        var record = await _context.VaccinationRecords
            .FirstOrDefaultAsync(v => !v.IsDeleted && v.Id == dto.Id);

        if (record is null)
        {
            return ServiceResult.Fail("Aşı kaydı bulunamadı.");
        }

        var petExists = await _context.Pets
            .AnyAsync(p => !p.IsDeleted && p.Id == dto.PetId);

        if (!petExists)
        {
            return ServiceResult.Fail("Evcil hayvan bulunamadı.");
        }

        var dateError = ValidateDates(dto);
        if (dateError is not null)
        {
            return ServiceResult.Fail(dateError);
        }

        if (dto.VeterinarianId.HasValue)
        {
            var vetExists = await _context.Veterinarians
                .AnyAsync(v => !v.IsDeleted && v.Id == dto.VeterinarianId.Value);

            if (!vetExists)
            {
                return ServiceResult.Fail("Seçilen veteriner hekim bulunamadı.");
            }
        }

        record.PetId = dto.PetId;
        record.VeterinarianId = dto.VeterinarianId;
        record.VaccineName = dto.VaccineName.Trim();
        record.AdministeredDate = dto.AdministeredDate;
        record.NextDoseDate = dto.NextDoseDate;
        record.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var record = await _context.VaccinationRecords
            .FirstOrDefaultAsync(v => !v.IsDeleted && v.Id == id);

        if (record is null)
        {
            return ServiceResult.Fail("Aşı kaydı bulunamadı.");
        }

        record.IsDeleted = true;
        record.DeletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private static string? ValidateDates(VaccinationSaveDto dto)
    {
        if (dto.AdministeredDate > DateOnly.FromDateTime(DateTime.Today))
        {
            return "Yapıldığı tarih bugünden ileri olamaz.";
        }

        if (dto.NextDoseDate.HasValue && dto.NextDoseDate.Value < dto.AdministeredDate)
        {
            return "Bir sonraki doz tarihi yapıldığı tarihten önce olamaz.";
        }

        return null;
    }
}
