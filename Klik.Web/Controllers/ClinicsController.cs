using Klik.Entities.Constants;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Klik.Web.ViewModels.Clinics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Klik.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class ClinicsController : Controller
{
    private readonly IClinicService _clinicService;

    public ClinicsController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var clinics = await _clinicService.GetAllAsync();
        return View(clinics);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new ClinicFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var dto = MapToSaveDto(model);
        var result = await _clinicService.CreateAsync(dto);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Klinik oluşturulamadı.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Klinik ve varsayılan çalışma saatleri oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        if (clinic is null)
        {
            return NotFound();
        }

        var model = new ClinicFormViewModel
        {
            Id = clinic.Id,
            Name = clinic.Name,
            Address = clinic.Address,
            Phone = clinic.Phone,
            Email = clinic.Email,
            IsActive = clinic.IsActive
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ClinicFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var dto = MapToSaveDto(model);
        var result = await _clinicService.UpdateAsync(dto);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Klinik güncellenemedi.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _clinicService.DeleteAsync(id);

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Klinik silinemedi.";
        }
        else
        {
            TempData["SuccessMessage"] = "Klinik silindi.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> WorkingHours(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        if (clinic is null)
        {
            return NotFound();
        }

        var hours = await _clinicService.GetWorkingHoursAsync(id);

        var model = new ClinicWorkingHoursPageViewModel
        {
            ClinicId = clinic.Id,
            ClinicName = clinic.Name,
            Days = hours.Select(h => new ClinicWorkingHourItemViewModel
            {
                Id = h.Id,
                DayOfWeek = h.DayOfWeek,
                DayName = GetTurkishDayName(h.DayOfWeek),
                OpenTime = h.OpenTime,
                CloseTime = h.CloseTime,
                IsClosed = h.IsClosed
            }).ToList()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WorkingHours(int id, ClinicWorkingHoursPageViewModel model)
    {
        if (id != model.ClinicId)
        {
            return BadRequest();
        }

        var dtos = model.Days.Select(d => new ClinicWorkingHourDto
        {
            Id = d.Id,
            ClinicId = model.ClinicId,
            DayOfWeek = d.DayOfWeek,
            OpenTime = d.OpenTime,
            CloseTime = d.CloseTime,
            IsClosed = d.IsClosed
        }).ToList();

        var result = await _clinicService.SaveWorkingHoursAsync(id, dtos);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Çalışma saatleri kaydedilemedi.");
            foreach (var day in model.Days)
            {
                day.DayName = GetTurkishDayName(day.DayOfWeek);
            }

            return View(model);
        }

        TempData["SuccessMessage"] = "Çalışma saatleri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    private static ClinicSaveDto MapToSaveDto(ClinicFormViewModel model) => new()
    {
        Id = model.Id,
        Name = model.Name,
        Address = model.Address,
        Phone = model.Phone,
        Email = model.Email,
        IsActive = model.IsActive
    };

    private static string GetTurkishDayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => day.ToString()
    };
}
