using Klik.Entities.Constants;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Klik.Web.Extensions;
using Klik.Web.ViewModels.Appointments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Klik.Web.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IClinicService _clinicService;
    private readonly IServiceCatalogService _serviceCatalogService;
    private readonly IVetService _vetService;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IPetService petService,
        IClinicService clinicService,
        IServiceCatalogService serviceCatalogService,
        IVetService vetService)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _clinicService = clinicService;
        _serviceCatalogService = serviceCatalogService;
        _vetService = vetService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var list = await _appointmentService.GetAllAsync(
            User.GetUserId(),
            User.IsInRole(AppRoles.Admin),
            User.IsInRole(AppRoles.Veterinarian));

        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var item = await _appointmentService.GetByIdAsync(
            id,
            User.GetUserId(),
            User.IsInRole(AppRoles.Admin),
            User.IsInRole(AppRoles.Veterinarian));

        if (item is null)
        {
            return NotFound();
        }

        return View(new AppointmentDetailsViewModel
        {
            Appointment = item,
            ExaminationNote = item.ExaminationNote ?? string.Empty
        });
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Member}")]
    public async Task<IActionResult> Create(int? petId = null)
    {
        var model = new AppointmentCreateViewModel
        {
            PetId = petId ?? 0
        };

        await PopulateCreateLookupsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Member}")]
    public async Task<IActionResult> Create(AppointmentCreateViewModel model)
    {
        if (!ModelState.IsValid || !model.SelectedTime.HasValue)
        {
            await PopulateCreateLookupsAsync(model);
            return View(model);
        }

        var appointmentDateTime = model.AppointmentDate.ToDateTime(model.SelectedTime.Value);

        var result = await _appointmentService.CreateAsync(new AppointmentCreateDto
        {
            PetId = model.PetId,
            ServiceId = model.ServiceId,
            VeterinarianId = model.VeterinarianId,
            AppointmentDateTime = appointmentDateTime,
            OwnerNote = model.OwnerNote
        }, User.GetUserId(), User.IsInRole(AppRoles.Admin));

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu oluşturulamadı.");
            await PopulateCreateLookupsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Randevunuz 'Bekliyor' durumunda oluşturuldu. Veteriner hekim onayı sonrası kesinleşecektir.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veterinarian}")]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await _appointmentService.ApproveAsync(id, User.GetUserId(), User.IsInRole(AppRoles.Admin));
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] =
            result.Success ? "Randevu onaylandı." : (result.ErrorMessage ?? "İşlem başarısız.");

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veterinarian}")]
    public async Task<IActionResult> Reject(int id)
    {
        var result = await _appointmentService.RejectAsync(id, User.GetUserId(), User.IsInRole(AppRoles.Admin));
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] =
            result.Success ? "Randevu reddedildi." : (result.ErrorMessage ?? "İşlem başarısız.");

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Member}")]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _appointmentService.CancelAsync(id, User.GetUserId(), User.IsInRole(AppRoles.Admin));
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] =
            result.Success ? "Randevu iptal edildi." : (result.ErrorMessage ?? "İşlem başarısız.");

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veterinarian}")]
    public async Task<IActionResult> Complete(int id, string examinationNote)
    {
        var result = await _appointmentService.CompleteWithNoteAsync(
            id, examinationNote, User.GetUserId(), User.IsInRole(AppRoles.Admin));

        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] =
            result.Success ? "Muayene notu kaydedildi ve randevu tamamlandı." : (result.ErrorMessage ?? "İşlem başarısız.");

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> GetServicesByClinic(int clinicId)
    {
        var services = await _serviceCatalogService.GetAllAsync(clinicId, onlyActive: true);
        var items = services.Select(s => new
        {
            id = s.Id,
            name = $"{s.Name} ({s.DurationMinutes} dk - {s.Price:N0} ₺)"
        });
        return Json(items);
    }

    [HttpGet]
    public async Task<IActionResult> GetVetsByService(int serviceId)
    {
        var vets = await _vetService.GetVetOptionsForServiceAsync(serviceId);
        return Json(vets.Select(v => new
        {
            id = v.Id,
            name = v.Name,
            bio = v.Bio,
            specialties = v.Specialties
        }));
    }

    [HttpGet]
    public async Task<IActionResult> GetAvailableSlots(int serviceId, int veterinarianId, DateOnly date)
    {
        var result = await _appointmentService.GetAvailableSlotsAsync(serviceId, veterinarianId, date);
        return Json(new
        {
            isAvailable = result.IsAvailable,
            message = result.Message,
            slots = result.Slots.Select(s => new
            {
                value = s.StartTime.ToString("HH:mm"),
                text = s.DisplayText
            })
        });
    }

    private async Task PopulateCreateLookupsAsync(AppointmentCreateViewModel model)
    {
        var pets = await _petService.GetAllAsync(User.GetUserId(), User.IsInRole(AppRoles.Admin));
        model.Pets = pets.Select(p => new SelectListItem
        {
            Value = p.Id.ToString(),
            Text = $"{p.Name} ({p.Species} - {p.Breed})",
            Selected = p.Id == model.PetId
        }).ToList();

        var clinics = await _clinicService.GetAllAsync();
        model.Clinics = clinics
            .Where(c => c.IsActive)
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name,
                Selected = c.Id == model.ClinicId
            }).ToList();
    }
}
