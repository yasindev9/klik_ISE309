using Klik.DataAccess.Context;
using Klik.Entities;
using Klik.Entities.Common;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Klik.Business.Services;

public class SpecialtyService : ISpecialtyService
{
    private readonly ApplicationDbContext _context;

    public SpecialtyService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<SpecialtyListDto>> GetAllAsync()
    {
        return await _context.Specialties
            .AsNoTracking()
            .Where(s => !s.IsDeleted)
            .OrderBy(s => s.Name)
            .Select(s => new SpecialtyListDto
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                VeterinarianCount = s.VeterinarianSpecialties.Count(vs => !vs.Veterinarian.IsDeleted)
            })
            .ToListAsync();
    }

    public async Task<SpecialtySaveDto?> GetByIdAsync(int id)
    {
        return await _context.Specialties
            .AsNoTracking()
            .Where(s => !s.IsDeleted && s.Id == id)
            .Select(s => new SpecialtySaveDto
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description
            })
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult<int>> CreateAsync(SpecialtySaveDto dto)
    {
        var name = dto.Name.Trim();
        var normalized = name.ToLower();

        var existing = await _context.Specialties
            .FirstOrDefaultAsync(s => s.Name.ToLower() == normalized);

        if (existing is not null)
        {
            if (!existing.IsDeleted)
            {
                return ServiceResult<int>.Fail("Bu uzmanlık alanı zaten mevcut.");
            }

            existing.IsDeleted = false;
            existing.DeletedAt = null;
            existing.Name = name;
            existing.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
            await _context.SaveChangesAsync();
            return ServiceResult<int>.Ok(existing.Id);
        }

        var specialty = new Specialty
        {
            Name = name,
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim()
        };

        _context.Specialties.Add(specialty);
        await _context.SaveChangesAsync();

        return ServiceResult<int>.Ok(specialty.Id);
    }

    public async Task<ServiceResult> UpdateAsync(SpecialtySaveDto dto)
    {
        var specialty = await _context.Specialties
            .FirstOrDefaultAsync(s => !s.IsDeleted && s.Id == dto.Id);

        if (specialty is null)
        {
            return ServiceResult.Fail("Uzmanlık alanı bulunamadı.");
        }

        var name = dto.Name.Trim();
        var normalized = name.ToLower();

        var duplicateExists = await _context.Specialties
            .AnyAsync(s => s.Id != dto.Id && s.Name.ToLower() == normalized);

        if (duplicateExists)
        {
            return ServiceResult.Fail("Bu isimde başka bir uzmanlık alanı zaten mevcut.");
        }

        specialty.Name = name;
        specialty.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var specialty = await _context.Specialties
            .FirstOrDefaultAsync(s => !s.IsDeleted && s.Id == id);

        if (specialty is null)
        {
            return ServiceResult.Fail("Uzmanlık alanı bulunamadı.");
        }

        var assignedToActiveVet = await _context.VeterinarianSpecialties
            .AnyAsync(vs => vs.SpecialtyId == id && !vs.Veterinarian.IsDeleted);

        if (assignedToActiveVet)
        {
            return ServiceResult.Fail("Aktif veteriner hekimlere atanmış uzmanlık alanı silinemez.");
        }

        specialty.IsDeleted = true;
        specialty.DeletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
