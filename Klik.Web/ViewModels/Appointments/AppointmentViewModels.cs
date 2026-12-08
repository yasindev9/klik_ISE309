using System.ComponentModel.DataAnnotations;
using Klik.Entities.DTOs;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Klik.Web.ViewModels.Appointments;

public class AppointmentCreateViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Veteriner hekim seçiniz.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Tarih seçimi zorunludur.")]
    [Display(Name = "Randevu Tarihi")]
    public DateOnly AppointmentDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Required(ErrorMessage = "Saat seçimi zorunludur.")]
    [Display(Name = "Müsait Saat")]
    public TimeOnly? SelectedTime { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    [Display(Name = "Şikayet / Ön Not (Opsiyonel)")]
    public string? OwnerNote { get; set; }

    public List<SelectListItem> Pets { get; set; } = [];
    public List<SelectListItem> Clinics { get; set; } = [];
}

public class AppointmentDetailsViewModel
{
    public AppointmentListDto Appointment { get; set; } = null!;

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string ExaminationNote { get; set; } = string.Empty;
}
