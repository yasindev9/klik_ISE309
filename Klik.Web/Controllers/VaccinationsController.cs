using Klik.Entities.Constants;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Klik.Web.Extensions;
using Klik.Web.ViewModels.Vaccinations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Klik.Web.Controllers;

[Authorize]
public class VaccinationsController : Controller
{
    private readonly IVaccinationService _vaccinationService;
    private readonly IPetService _petService;
    private readonly IVetService _vetService;

    public VaccinationsController(
        IVaccinationService vaccinationService,
        IPetService petService,
        IVetService vetService)
    {
        _vaccinationService = vaccinationService;
        _petService = petService;
        _vetService = vetService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? petId = null)
    {
        var userId = User.GetUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isVet = User.IsInRole(AppRoles.Veterinarian);

        if (petId.HasValue)
        {
            var result = await _vaccinationService.GetByPetIdAsync(petId.Value, userId, isAdmin || isVet);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = result.ErrorMessage;
                return RedirectToAction(nameof(Index));
            }

            ViewBag.FilteredPetId = petId.Value;
            return View(result.Data ?? []);
        }

        var list = await _vaccinationService.GetAllAsync(userId, isAdmin, isVet);
        return View(list);
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veterinarian}")]
    public async Task<IActionResult> Create(int? petId = null)
    {
        var model = new VaccinationFormViewModel
        {
            PetId = petId ?? 0
        };

        await PopulateLookupsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veterinarian}")]
    public async Task<IActionResult> Create(VaccinationFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(model);
            return View(model);
        }

        var result = await _vaccinationService.CreateAsync(
            MapToDto(model),
            User.GetUserId(),
            User.IsInRole(AppRoles.Admin));

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Aşı kaydı eklenemedi.");
            await PopulateLookupsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Index), new { petId = model.PetId });
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veterinarian}")]
    public async Task<IActionResult> Edit(int id)
    {
        var record = await _vaccinationService.GetByIdAsync(id);
        if (record is null)
        {
            return NotFound();
        }

        var model = new VaccinationFormViewModel
        {
            Id = record.Id,
            PetId = record.PetId,
            VeterinarianId = record.VeterinarianId,
            VaccineName = record.VaccineName,
            AdministeredDate = record.AdministeredDate,
            NextDoseDate = record.NextDoseDate,
            Notes = record.Notes
        };

        await PopulateLookupsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veterinarian}")]
    public async Task<IActionResult> Edit(int id, VaccinationFormViewModel model)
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

        var result = await _vaccinationService.UpdateAsync(MapToDto(model));
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Aşı kaydı güncellenemedi.");
            await PopulateLookupsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index), new { petId = model.PetId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veterinarian}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _vaccinationService.DeleteAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Aşı kaydı silinemedi.";
        }
        else
        {
            TempData["SuccessMessage"] = "Aşı kaydı silindi.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateLookupsAsync(VaccinationFormViewModel model)
    {
        var pets = await _petService.GetAllAsync(User.GetUserId(), isAdmin: true);
        model.Pets = pets.Select(p => new SelectListItem
        {
            Value = p.Id.ToString(),
            Text = $"{p.Name} ({p.Species} - Sahibi: {p.OwnerName})",
            Selected = p.Id == model.PetId
        }).ToList();

        var vets = await _vetService.GetAllAsync(onlyActive: true);
        model.Veterinarians = vets.Select(v => new SelectListItem
        {
            Value = v.Id.ToString(),
            Text = $"{v.Title} {v.FullName} ({v.ClinicName})",
            Selected = model.VeterinarianId.HasValue && v.Id == model.VeterinarianId.Value
        }).ToList();
    }

    private static VaccinationSaveDto MapToDto(VaccinationFormViewModel model) => new()
    {
        Id = model.Id,
        PetId = model.PetId,
        VeterinarianId = model.VeterinarianId,
        VaccineName = model.VaccineName,
        AdministeredDate = model.AdministeredDate,
        NextDoseDate = model.NextDoseDate,
        Notes = model.Notes
    };
}
