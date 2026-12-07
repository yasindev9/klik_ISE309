using Klik.Entities.Constants;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Klik.Web.Helpers;
using Klik.Web.ViewModels.Vets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Klik.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class VeterinariansController : Controller
{
    private readonly IVetService _vetService;
    private readonly IClinicService _clinicService;
    private readonly ISpecialtyService _specialtyService;
    private readonly IServiceCatalogService _serviceCatalogService;

    public VeterinariansController(
        IVetService vetService,
        IClinicService clinicService,
        ISpecialtyService specialtyService,
        IServiceCatalogService serviceCatalogService)
    {
        _vetService = vetService;
        _clinicService = clinicService;
        _specialtyService = specialtyService;
        _serviceCatalogService = serviceCatalogService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? clinicId = null)
    {
        var vets = await _vetService.GetAllAsync(clinicId);
        ViewBag.Clinics = await BuildClinicSelectListAsync(clinicId);
        ViewBag.SelectedClinicId = clinicId;
        return View(vets);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var clinics = await _clinicService.GetAllAsync();
        var defaultClinicId = clinics.FirstOrDefault()?.Id ?? 0;

        var model = new VetCreateViewModel
        {
            ClinicId = defaultClinicId
        };

        await PopulateLookupsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VetCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(model);
            return View(model);
        }

        var result = await _vetService.CreateAsync(new VetCreateDto
        {
            ClinicId = model.ClinicId,
            FullName = model.FullName,
            Title = model.Title,
            Bio = model.Bio,
            Email = model.Email,
            Password = model.Password,
            IsActive = model.IsActive,
            SpecialtyIds = model.SelectedSpecialtyIds,
            ServiceIds = model.SelectedServiceIds
        });

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Veteriner hekim oluşturulamadı.");
            await PopulateLookupsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Veteriner hekim ve kullanıcı hesabı oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        if (vet is null)
        {
            return NotFound();
        }

        var model = new VetEditViewModel
        {
            Id = vet.Id,
            ClinicId = vet.ClinicId,
            FullName = vet.FullName,
            Title = vet.Title,
            Bio = vet.Bio,
            Email = vet.Email,
            IsActive = vet.IsActive,
            SelectedSpecialtyIds = vet.SpecialtyIds,
            SelectedServiceIds = vet.ServiceIds
        };

        await PopulateLookupsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VetEditViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(model);
            return View(model);
        }

        var result = await _vetService.UpdateAsync(new VetUpdateDto
        {
            Id = model.Id,
            ClinicId = model.ClinicId,
            FullName = model.FullName,
            Title = model.Title,
            Bio = model.Bio,
            IsActive = model.IsActive,
            SpecialtyIds = model.SelectedSpecialtyIds,
            ServiceIds = model.SelectedServiceIds
        });

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Veteriner hekim güncellenemedi.");
            await PopulateLookupsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Veteriner hekim bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _vetService.DeleteAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Veteriner hekim silinemedi.";
        }
        else
        {
            TempData["SuccessMessage"] = "Veteriner hekim silindi.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Availabilities(int id)
    {
        var model = await BuildAvailabilityPageModelAsync(id);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(VetAvailabilityAddViewModel newAvailability)
    {
        if (!ModelState.IsValid)
        {
            var pageModel = await BuildAvailabilityPageModelAsync(newAvailability.VeterinarianId, newAvailability);
            return pageModel is null ? NotFound() : View("Availabilities", pageModel);
        }

        var result = await _vetService.AddAvailabilityAsync(new VetAvailabilityDto
        {
            VeterinarianId = newAvailability.VeterinarianId,
            DayOfWeek = newAvailability.DayOfWeek,
            StartTime = newAvailability.StartTime,
            EndTime = newAvailability.EndTime,
            IsActive = true
        });

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Müsaitlik eklenemedi.");
            var pageModel = await BuildAvailabilityPageModelAsync(newAvailability.VeterinarianId, newAvailability);
            return pageModel is null ? NotFound() : View("Availabilities", pageModel);
        }

        TempData["SuccessMessage"] = "Müsaitlik saati eklendi.";
        return RedirectToAction(nameof(Availabilities), new { id = newAvailability.VeterinarianId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int availabilityId, int veterinarianId)
    {
        var result = await _vetService.DeleteAvailabilityAsync(availabilityId, veterinarianId);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Müsaitlik kaydı silinemedi.";
        }
        else
        {
            TempData["SuccessMessage"] = "Müsaitlik kaydı kaldırıldı.";
        }

        return RedirectToAction(nameof(Availabilities), new { id = veterinarianId });
    }

    [HttpGet]
    public async Task<IActionResult> GetServicesByClinic(int clinicId)
    {
        var services = await _serviceCatalogService.GetAllAsync(clinicId);
        var items = services.Select(s => new { id = s.Id, name = $"{s.Name} ({s.DurationMinutes} dk - {s.Price:N0} ₺)" });
        return Json(items);
    }

    private async Task<VetAvailabilityPageViewModel?> BuildAvailabilityPageModelAsync(
        int vetId, VetAvailabilityAddViewModel? addModel = null)
    {
        var vetList = await _vetService.GetAllAsync();
        var vet = vetList.FirstOrDefault(v => v.Id == vetId);
        if (vet is null)
        {
            return null;
        }

        var items = await _vetService.GetAvailabilitiesAsync(vetId);
        ViewBag.DayOptions = BuildDaySelectList();

        return new VetAvailabilityPageViewModel
        {
            VeterinarianId = vet.Id,
            VeterinarianName = $"{vet.Title} {vet.FullName}".Trim(),
            ClinicName = vet.ClinicName,
            ExistingAvailabilities = items.Select(a => new VetAvailabilityItemViewModel
            {
                Id = a.Id,
                DayOfWeek = a.DayOfWeek,
                DayName = DisplayHelper.GetTurkishDayName(a.DayOfWeek),
                StartTime = a.StartTime,
                EndTime = a.EndTime
            }).ToList(),
            NewAvailability = addModel ?? new VetAvailabilityAddViewModel { VeterinarianId = vetId }
        };
    }

    private async Task PopulateLookupsAsync(VetCreateViewModel model)
    {
        model.Clinics = await BuildClinicSelectListAsync(model.ClinicId);
        model.Specialties = (await _specialtyService.GetAllAsync())
            .Select(s => new LookupItemDto { Id = s.Id, Name = s.Name }).ToList();
        model.ClinicServices = model.ClinicId > 0
            ? (await _serviceCatalogService.GetAllAsync(model.ClinicId))
                .Select(s => new LookupItemDto { Id = s.Id, Name = $"{s.Name} ({s.DurationMinutes} dk - {s.Price:N0} ₺)" }).ToList()
            : [];
    }

    private async Task PopulateLookupsAsync(VetEditViewModel model)
    {
        model.Clinics = await BuildClinicSelectListAsync(model.ClinicId);
        model.Specialties = (await _specialtyService.GetAllAsync())
            .Select(s => new LookupItemDto { Id = s.Id, Name = s.Name }).ToList();
        model.ClinicServices = model.ClinicId > 0
            ? (await _serviceCatalogService.GetAllAsync(model.ClinicId))
                .Select(s => new LookupItemDto { Id = s.Id, Name = $"{s.Name} ({s.DurationMinutes} dk - {s.Price:N0} ₺)" }).ToList()
            : [];
    }

    private async Task<List<SelectListItem>> BuildClinicSelectListAsync(int? selectedId)
    {
        var clinics = await _clinicService.GetAllAsync();
        return clinics.Select(c => new SelectListItem
        {
            Value = c.Id.ToString(),
            Text = c.Name,
            Selected = selectedId.HasValue && c.Id == selectedId.Value
        }).ToList();
    }

    private static List<SelectListItem> BuildDaySelectList()
    {
        DayOfWeek[] orderedDays =
        [
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        ];

        return orderedDays.Select(d => new SelectListItem
        {
            Value = ((int)d).ToString(),
            Text = DisplayHelper.GetTurkishDayName(d)
        }).ToList();
    }
}
