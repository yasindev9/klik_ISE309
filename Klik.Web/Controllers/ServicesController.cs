using Klik.Entities.Constants;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Klik.Web.ViewModels.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Klik.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class ServicesController : Controller
{
    private readonly IServiceCatalogService _serviceCatalogService;
    private readonly IClinicService _clinicService;

    public ServicesController(
        IServiceCatalogService serviceCatalogService,
        IClinicService clinicService)
    {
        _serviceCatalogService = serviceCatalogService;
        _clinicService = clinicService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? clinicId = null)
    {
        var services = await _serviceCatalogService.GetAllAsync(clinicId);
        ViewBag.Clinics = await BuildClinicSelectListAsync(clinicId);
        ViewBag.SelectedClinicId = clinicId;
        return View(services);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? clinicId = null)
    {
        var model = new ServiceFormViewModel
        {
            ClinicId = clinicId ?? 0,
            Clinics = await BuildClinicSelectListAsync(clinicId)
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Clinics = await BuildClinicSelectListAsync(model.ClinicId);
            return View(model);
        }

        var result = await _serviceCatalogService.CreateAsync(MapToDto(model));
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Hizmet oluşturulamadı.");
            model.Clinics = await BuildClinicSelectListAsync(model.ClinicId);
            return View(model);
        }

        TempData["SuccessMessage"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _serviceCatalogService.GetByIdAsync(id);
        if (service is null)
        {
            return NotFound();
        }

        var model = new ServiceFormViewModel
        {
            Id = service.Id,
            ClinicId = service.ClinicId,
            Name = service.Name,
            Description = service.Description,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            IsActive = service.IsActive,
            Clinics = await BuildClinicSelectListAsync(service.ClinicId)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            model.Clinics = await BuildClinicSelectListAsync(model.ClinicId);
            return View(model);
        }

        var result = await _serviceCatalogService.UpdateAsync(MapToDto(model));
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Hizmet güncellenemedi.");
            model.Clinics = await BuildClinicSelectListAsync(model.ClinicId);
            return View(model);
        }

        TempData["SuccessMessage"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _serviceCatalogService.DeleteAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Hizmet silinemedi.";
        }
        else
        {
            TempData["SuccessMessage"] = "Hizmet silindi.";
        }

        return RedirectToAction(nameof(Index));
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

    private static ServiceSaveDto MapToDto(ServiceFormViewModel model) => new()
    {
        Id = model.Id,
        ClinicId = model.ClinicId,
        Name = model.Name,
        Description = model.Description,
        DurationMinutes = model.DurationMinutes,
        Price = model.Price,
        IsActive = model.IsActive
    };
}
