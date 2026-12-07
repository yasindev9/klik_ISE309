using System.ComponentModel.DataAnnotations;
using Klik.Entities.DTOs;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Klik.Web.ViewModels.Vets;

public class VetCreateViewModel
{
    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ünvan zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Ünvan")]
    public string Title { get; set; } = "Veteriner Hekim";

    [StringLength(1000)]
    [Display(Name = "Hakkında")]
    public string? Bio { get; set; }

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "Giriş E-postası")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [MinLength(3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Giriş Şifresi")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    public List<int> SelectedSpecialtyIds { get; set; } = [];
    public List<int> SelectedServiceIds { get; set; } = [];

    public List<SelectListItem> Clinics { get; set; } = [];
    public List<LookupItemDto> Specialties { get; set; } = [];
    public List<LookupItemDto> ClinicServices { get; set; } = [];
}

public class VetEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ünvan zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Ünvan")]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Hakkında")]
    public string? Bio { get; set; }

    [Display(Name = "Giriş E-postası")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    public List<int> SelectedSpecialtyIds { get; set; } = [];
    public List<int> SelectedServiceIds { get; set; } = [];

    public List<SelectListItem> Clinics { get; set; } = [];
    public List<LookupItemDto> Specialties { get; set; } = [];
    public List<LookupItemDto> ClinicServices { get; set; } = [];
}

public class VetAvailabilityPageViewModel
{
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
    public List<VetAvailabilityItemViewModel> ExistingAvailabilities { get; set; } = [];
    public VetAvailabilityAddViewModel NewAvailability { get; set; } = new();
}

public class VetAvailabilityItemViewModel
{
    public int Id { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}

public class VetAvailabilityAddViewModel
{
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Gün seçiniz.")]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç")]
    public TimeOnly StartTime { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş")]
    public TimeOnly EndTime { get; set; } = new(17, 0);
}
