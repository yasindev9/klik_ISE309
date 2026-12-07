using Klik.Entities.Constants;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Klik.Web.ViewModels.Specialties;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Klik.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class SpecialtiesController : Controller
{
    private readonly ISpecialtyService _specialtyService;

    public SpecialtiesController(ISpecialtyService specialtyService)
    {
        _specialtyService = specialtyService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var specialties = await _specialtyService.GetAllAsync();
        return View(specialties);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new SpecialtyFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SpecialtyFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _specialtyService.CreateAsync(new SpecialtySaveDto
        {
            Name = model.Name,
            Description = model.Description
        });

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Uzmanlık alanı oluşturulamadı.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Uzmanlık alanı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _specialtyService.GetByIdAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        return View(new SpecialtyFormViewModel
        {
            Id = item.Id,
            Name = item.Name,
            Description = item.Description
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SpecialtyFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _specialtyService.UpdateAsync(new SpecialtySaveDto
        {
            Id = model.Id,
            Name = model.Name,
            Description = model.Description
        });

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Uzmanlık alanı güncellenemedi.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Uzmanlık alanı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _specialtyService.DeleteAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Uzmanlık alanı silinemedi.";
        }
        else
        {
            TempData["SuccessMessage"] = "Uzmanlık alanı silindi.";
        }

        return RedirectToAction(nameof(Index));
    }
}
