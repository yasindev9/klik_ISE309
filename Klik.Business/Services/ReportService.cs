using Klik.DataAccess.Context;
using Klik.Entities;
using Klik.Entities.Common;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Klik.Business.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;
    private readonly IAppointmentService _appointmentService;

    public ReportService(ApplicationDbContext context, IAppointmentService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    public async Task<List<VetListDto>> GetVeterinariansAsync(
        int? clinicId = null, int? specialtyId = null, bool onlyActive = true)
    {
        var query = _context.Veterinarians
            .AsNoTracking()
            .Where(v => !v.IsDeleted && !v.Clinic.IsDeleted);

        if (onlyActive)
        {
            query = query.Where(v => v.IsActive && v.Clinic.IsActive);
        }

        if (clinicId.HasValue)
        {
            query = query.Where(v => v.ClinicId == clinicId.Value);
        }

        if (specialtyId.HasValue)
        {
            query = query.Where(v => v.VeterinarianSpecialties.Any(
                vs => vs.SpecialtyId == specialtyId.Value && !vs.Specialty.IsDeleted));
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

    public async Task<ServiceResult<List<VetAvailabilitySearchResultDto>>> GetAvailableVetsForServiceAsync(
        int serviceId, DateOnly date)
    {
        if (date < DateOnly.FromDateTime(DateTime.Today))
        {
            return ServiceResult<List<VetAvailabilitySearchResultDto>>.Fail("Geçmiş bir tarih için uygunluk sorgulanamaz.");
        }

        var service = await _context.Services
            .AsNoTracking()
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => !s.IsDeleted && s.IsActive && !s.Clinic.IsDeleted && s.Clinic.IsActive && s.Id == serviceId);

        if (service is null)
        {
            return ServiceResult<List<VetAvailabilitySearchResultDto>>.Fail("Seçilen hizmet bulunamadı veya aktif değil.");
        }

        var candidateVets = await _context.Veterinarians
            .AsNoTracking()
            .Where(v => !v.IsDeleted
                && v.IsActive
                && v.ClinicId == service.ClinicId
                && v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
            .OrderBy(v => v.FullName)
            .Select(v => new { v.Id, v.FullName, v.Title })
            .ToListAsync();

        var results = new List<VetAvailabilitySearchResultDto>();

        foreach (var vet in candidateVets)
        {
            var slotResult = await _appointmentService.GetAvailableSlotsAsync(serviceId, vet.Id, date);
            if (slotResult.IsAvailable && slotResult.Slots.Count > 0)
            {
                results.Add(new VetAvailabilitySearchResultDto
                {
                    VeterinarianId = vet.Id,
                    FullName = vet.FullName,
                    Title = vet.Title,
                    ClinicName = service.Clinic.Name,
                    AvailableSlots = slotResult.Slots
                });
            }
        }

        return ServiceResult<List<VetAvailabilitySearchResultDto>>.Ok(results);
    }

    public async Task<PetVaccinationSummaryDto?> GetPetVaccinationSummaryAsync(
        int petId, string currentUserId, bool isAdminOrVet)
    {
        var petQuery = _context.Pets
            .AsNoTracking()
            .Where(p => !p.IsDeleted && p.Id == petId);

        if (!isAdminOrVet)
        {
            petQuery = petQuery.Where(p => p.OwnerId == currentUserId);
        }

        var pet = await petQuery
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Species,
                p.Breed,
                OwnerName = p.Owner.FullName
            })
            .FirstOrDefaultAsync();

        if (pet is null)
        {
            return null;
        }

        var today = DateOnly.FromDateTime(DateTime.Today);

        var allRecords = await _context.VaccinationRecords
            .AsNoTracking()
            .Where(v => !v.IsDeleted && v.PetId == petId)
            .OrderByDescending(v => v.AdministeredDate)
            .Select(v => new VaccinationListDto
            {
                Id = v.Id,
                PetId = v.PetId,
                PetName = pet.Name,
                OwnerName = pet.OwnerName,
                VeterinarianId = v.VeterinarianId,
                VeterinarianName = v.Veterinarian != null ? v.Veterinarian.FullName : null,
                VaccineName = v.VaccineName,
                AdministeredDate = v.AdministeredDate,
                NextDoseDate = v.NextDoseDate,
                Notes = v.Notes
            })
            .ToListAsync();

        return new PetVaccinationSummaryDto
        {
            PetId = pet.Id,
            PetName = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            OwnerName = pet.OwnerName,
            PastVaccinations = allRecords,
            UpcomingVaccinations = allRecords
                .Where(v => v.NextDoseDate.HasValue && v.NextDoseDate.Value >= today)
                .OrderBy(v => v.NextDoseDate)
                .ToList()
        };
    }

    public async Task<List<ServiceRevenueReportDto>> GetServiceRevenueReportAsync(
        int? clinicId = null, DateOnly? startDate = null, DateOnly? endDate = null)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Where(a => !a.IsDeleted && !a.Service.IsDeleted && !a.Service.Clinic.IsDeleted);

        if (clinicId.HasValue)
        {
            query = query.Where(a => a.Service.ClinicId == clinicId.Value);
        }

        if (startDate.HasValue)
        {
            var startDt = startDate.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.AppointmentDateTime >= startDt);
        }

        if (endDate.HasValue)
        {
            var endDt = endDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.AppointmentDateTime < endDt);
        }

        return await query
            .GroupBy(a => new
            {
                a.ServiceId,
                ServiceName = a.Service.Name,
                ClinicId = a.Service.ClinicId,
                ClinicName = a.Service.Clinic.Name
            })
            .Select(g => new ServiceRevenueReportDto
            {
                ClinicId = g.Key.ClinicId,
                ClinicName = g.Key.ClinicName,
                ServiceId = g.Key.ServiceId,
                ServiceName = g.Key.ServiceName,
                TotalAppointments = g.Count(),
                PendingCount = g.Sum(x => x.Status == AppointmentStatus.Pending ? 1 : 0),
                ApprovedCount = g.Sum(x => x.Status == AppointmentStatus.Approved ? 1 : 0),
                CompletedCount = g.Sum(x => x.Status == AppointmentStatus.Completed ? 1 : 0),
                CompletedRevenue = g.Sum(x => x.Status == AppointmentStatus.Completed ? x.Price : 0m),
                ProjectedRevenue = g.Sum(x =>
                    x.Status == AppointmentStatus.Completed || x.Status == AppointmentStatus.Approved
                        ? x.Price
                        : 0m)
            })
            .OrderByDescending(r => r.CompletedRevenue)
            .ThenByDescending(r => r.TotalAppointments)
            .ToListAsync();
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync()
    {
        return new DashboardSummaryDto
        {
            TotalClinics = await _context.Clinics.CountAsync(c => !c.IsDeleted && c.IsActive),
            TotalVeterinarians = await _context.Veterinarians.CountAsync(v => !v.IsDeleted && v.IsActive),
            TotalPets = await _context.Pets.CountAsync(p => !p.IsDeleted),
            PendingAppointments = await _context.Appointments.CountAsync(
                a => !a.IsDeleted && a.Status == AppointmentStatus.Pending),
            TotalCompletedRevenue = await _context.Appointments
                .Where(a => !a.IsDeleted && a.Status == AppointmentStatus.Completed)
                .SumAsync(a => (decimal?)a.Price) ?? 0m
        };
    }
}
