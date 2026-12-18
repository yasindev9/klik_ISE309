using System.ComponentModel.DataAnnotations;

namespace Klik.Web.ViewModels.Clinics;

public class ClinicFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(150, ErrorMessage = "Klinik adı en fazla 150 karakter olabilir.")]
    [Display(Name = "Klinik Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(300, ErrorMessage = "Adres en fazla 300 karakter olabilir.")]
    [Display(Name = "Adres")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(150, ErrorMessage = "E-posta en fazla 150 karakter olabilir.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    public List<ClinicInitialServiceItemViewModel> InitialServices { get; set; } = [];

    public static List<ClinicInitialServiceItemViewModel> CreateDefaultTemplates() =>
    [
        new() { IsSelected = true, Name = "Genel Muayene", Description = "Kapsamlı fiziksel muayene ve sağlık kontrolü", DurationMinutes = 30, Price = 700 },
        new() { IsSelected = true, Name = "Karma Aşı", Description = "Yıllık koruyucu karma aşı uygulaması", DurationMinutes = 15, Price = 550 },
        new() { IsSelected = true, Name = "Kuduz Aşısı", Description = "Zorunlu yıllık kuduz aşısı", DurationMinutes = 15, Price = 450 },
        new() { IsSelected = false, Name = "Diş Taşı Temizliği", Description = "Ultrasonik diş taşı temizliği ve ağız bakımı", DurationMinutes = 45, Price = 1500 },
        new() { IsSelected = false, Name = "Kısırlaştırma Danışmanlığı", Description = "Operasyon öncesi tam değerlendirme", DurationMinutes = 30, Price = 650 },
        new() { IsSelected = false, Name = "Cerrahi Ön Muayene", Description = "Operasyon öncesi kan ve anestezi değerlendirmesi", DurationMinutes = 30, Price = 900 },
        new() { IsSelected = false, Name = "Dermatoloji Muayenesi", Description = "Deri ve alerji hastalıkları muayenesi", DurationMinutes = 30, Price = 1000 },
        new() { IsSelected = false, Name = "Ortopedi Muayenesi", Description = "Eklem, kırık ve hareket sistemi incelemesi", DurationMinutes = 45, Price = 1500 },
        new() { IsSelected = false, Name = "Kardiyoloji Kontrolü", Description = "EKG ve kalp ultrasonografi değerlendirmesi", DurationMinutes = 45, Price = 1750 },
        new() { IsSelected = false, Name = "Egzotik Hayvan Muayenesi", Description = "Kuş, tavşan ve sürüngen özel muayenesi", DurationMinutes = 30, Price = 1100 },
        new() { IsSelected = false, Name = "Tıraş ve Bakım", Description = "Hijyenik tüy kesimi, banyo ve tırnak bakımı", DurationMinutes = 60, Price = 850 }
    ];
}

public class ClinicInitialServiceItemViewModel
{
    public bool IsSelected { get; set; }

    [StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(5, 480, ErrorMessage = "Süre 5-480 dk olmalıdır.")]
    public int DurationMinutes { get; set; } = 30;

    [Range(0, 100000, ErrorMessage = "Ücret 0 veya daha büyük olmalıdır.")]
    public decimal Price { get; set; } = 500;
}
