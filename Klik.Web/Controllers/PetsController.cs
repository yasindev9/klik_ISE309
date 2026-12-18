using Klik.Entities.Constants;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Klik.Web.Extensions;
using Klik.Web.ViewModels.Pets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Klik.Web.Controllers;

[Authorize]
public class PetsController : Controller
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxPhotoBytes = 5 * 1024 * 1024;

    private readonly IPetService _petService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IWebHostEnvironment _environment;

    public PetsController(
        IPetService petService,
        IVaccinationService vaccinationService,
        IWebHostEnvironment environment)
    {
        _petService = petService;
        _vaccinationService = vaccinationService;
        _environment = environment;
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Member}")]
    public async Task<IActionResult> Index()
    {
        var pets = await _petService.GetAllAsync(User.GetUserId(), User.IsInRole(AppRoles.Admin));
        return View(pets);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = User.GetUserId();
        var isAdminOrVet = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Veterinarian);

        var pet = await _petService.GetDetailsAsync(id, userId, isAdminOrVet);
        if (pet is null)
        {
            return NotFound();
        }

        var vaccinationsResult = await _vaccinationService.GetByPetIdAsync(id, userId, isAdminOrVet);
        var model = new PetDetailsViewModel
        {
            Pet = pet,
            Vaccinations = vaccinationsResult.Data ?? []
        };

        return View(model);
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Member}")]
    public IActionResult Create()
    {
        return View(new PetFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Member}")]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (photoPath, photoError) = await SavePhotoIfPresentAsync(model.PhotoFile);
        if (photoError is not null)
        {
            ModelState.AddModelError(nameof(model.PhotoFile), photoError);
            return View(model);
        }

        var dto = new PetSaveDto
        {
            OwnerId = User.GetUserId(),
            Name = model.Name,
            Species = model.Species,
            Breed = model.Breed,
            BirthDate = model.BirthDate,
            WeightKg = model.WeightKg,
            PhotoPath = photoPath
        };

        var result = await _petService.CreateAsync(dto);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Evcil hayvan kaydedilemedi.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Evcil hayvanınız kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Member}")]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _petService.GetByIdForEditAsync(id, User.GetUserId(), User.IsInRole(AppRoles.Admin));
        if (pet is null)
        {
            return NotFound();
        }

        return View(new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            ExistingPhotoPath = pet.PhotoPath
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Member}")]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (photoPath, photoError) = await SavePhotoIfPresentAsync(model.PhotoFile);
        if (photoError is not null)
        {
            ModelState.AddModelError(nameof(model.PhotoFile), photoError);
            return View(model);
        }

        var dto = new PetSaveDto
        {
            Id = model.Id,
            Name = model.Name,
            Species = model.Species,
            Breed = model.Breed,
            BirthDate = model.BirthDate,
            WeightKg = model.WeightKg,
            PhotoPath = photoPath
        };

        var result = await _petService.UpdateAsync(dto, User.GetUserId(), User.IsInRole(AppRoles.Admin));
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Evcil hayvan güncellenemedi.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Evcil hayvan bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Member}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _petService.DeleteAsync(id, User.GetUserId(), User.IsInRole(AppRoles.Admin));
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Evcil hayvan silinemedi.";
        }
        else
        {
            TempData["SuccessMessage"] = "Evcil hayvan silindi.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<(string? RelativePath, string? ErrorMessage)> SavePhotoIfPresentAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0)
        {
            return (null, null);
        }

        if (file.Length > MaxPhotoBytes)
        {
            return (null, "Fotoğraf boyutu en fazla 5 MB olabilir.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return (null, "Yalnızca .jpg, .jpeg, .png veya .webp dosyaları yüklenebilir.");
        }

        var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadsFolder);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(uploadsFolder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return ($"/uploads/pets/{fileName}", null);
    }
}
