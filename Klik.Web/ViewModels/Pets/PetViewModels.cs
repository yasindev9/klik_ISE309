using System.ComponentModel.DataAnnotations;
using Klik.Entities.DTOs;
using Microsoft.AspNetCore.Http;

namespace Klik.Web.ViewModels.Pets;

public class PetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür (Kedi, Köpek vb.)")]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Irk")]
    public string Breed { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly BirthDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-1));

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.1, 500, ErrorMessage = "Kilo 0.1 ile 500 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal WeightKg { get; set; } = 4.0m;

    public string? ExistingPhotoPath { get; set; }

    [Display(Name = "Fotoğraf (Opsiyonel)")]
    public IFormFile? PhotoFile { get; set; }
}

public class PetDetailsViewModel
{
    public PetDetailDto Pet { get; set; } = null!;
    public List<VaccinationListDto> Vaccinations { get; set; } = [];
}
