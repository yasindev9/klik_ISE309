using System.ComponentModel;
using System.Globalization;
using Klik.Entities.Constants;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Klik.Web.Extensions;
using ModelContextProtocol.Server;

namespace Klik.Web.McpTools;

[McpServerToolType]
public class KlikVetTools
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IServiceCatalogService _serviceCatalogService;
    private readonly IPetService _petService;
    private readonly IReportService _reportService;
    private readonly IAppointmentService _appointmentService;

    public KlikVetTools(
        IHttpContextAccessor httpContextAccessor,
        IServiceCatalogService serviceCatalogService,
        IPetService petService,
        IReportService reportService,
        IAppointmentService appointmentService)
    {
        _httpContextAccessor = httpContextAccessor;
        _serviceCatalogService = serviceCatalogService;
        _petService = petService;
        _reportService = reportService;
        _appointmentService = appointmentService;
    }

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Aktif klinikleri ve sundukları veteriner hizmetlerini (hizmetId, süre, ücret) listeler.")]
    public async Task<object> HizmetleriListele(
        [Description("İsteğe bağlı klinik ID filtresi.")] int? klinikId = null)
    {
        EnsureAuthenticated();
        var services = await _serviceCatalogService.GetAllAsync(klinikId, onlyActive: true);
        return new
        {
            count = services.Count,
            services
        };
    }

    [McpServerTool(Name = "hayvanlarim")]
    [Description("Giriş yapmış kullanıcının kayıtlı evcil hayvanlarını (petId, ad, tür, ırk) listeler.")]
    public async Task<object> Hayvanlarim()
    {
        var (userId, isAdmin, _) = GetCurrentUserContext();
        var pets = await _petService.GetAllAsync(userId, isAdmin);
        return new
        {
            count = pets.Count,
            pets
        };
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet ve tarih için o gün boş olan veteriner hekimleri ve müsait saat dilimlerini listeler.")]
    public async Task<object> UygunSaatler(
        [Description("Hizmet ID (hizmetleri_listele aracından alınabilir)")] int hizmetId,
        [Description("Tarih (YYYY-AA-GG formatında, örn: 2026-12-15)")] string tarih)
    {
        EnsureAuthenticated();

        if (!TryParseDate(tarih, out var parsedDate))
        {
            return new { success = false, error = "Geçersiz tarih formatı. Örnek: 2026-12-15" };
        }

        var result = await _reportService.GetAvailableVetsForServiceAsync(hizmetId, parsedDate);
        if (!result.Success)
        {
            return new { success = false, error = result.ErrorMessage };
        }

        return new
        {
            success = true,
            date = parsedDate.ToString("yyyy-MM-dd"),
            availableVets = result.Data
        };
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Yalnızca giriş yapmış kullanıcının sahip olduğu belirtilen evcil hayvanın geçmiş ve yaklaşan aşılarını döner.")]
    public async Task<object> AsiTakvimi(
        [Description("Evcil hayvanın adı (örn: Pamuk)")] string hayvanAdi)
    {
        var (userId, isAdmin, isVet) = GetCurrentUserContext();

        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return new { success = false, error = "Evcil hayvan adı boş olamaz." };
        }

        var accessiblePets = await _petService.GetAllAsync(userId, isAdmin);
        var trimmedName = hayvanAdi.Trim();

        var matchedPet = accessiblePets.FirstOrDefault(p => p.Name.Equals(trimmedName, StringComparison.OrdinalIgnoreCase))
            ?? accessiblePets.FirstOrDefault(p => p.Name.Contains(trimmedName, StringComparison.OrdinalIgnoreCase));

        if (matchedPet is null)
        {
            return new
            {
                success = false,
                error = $"Size ait '{trimmedName}' adında bir evcil hayvan bulunamadı."
            };
        }

        var summary = await _reportService.GetPetVaccinationSummaryAsync(matchedPet.Id, userId, isAdmin || isVet);
        return summary is null
            ? new { success = false, error = "Aşı bilgilerine erişilemedi." }
            : new { success = true, summary };
    }

    [McpServerTool(Name = "randevularim")]
    [Description("Giriş yapmış kullanıcının (veya veterinerin/adminin) mevcut randevularını ve durumlarını listeler.")]
    public async Task<object> Randevularim()
    {
        var (userId, isAdmin, isVet) = GetCurrentUserContext();
        var appointments = await _appointmentService.GetAllAsync(userId, isAdmin, isVet);
        return new
        {
            count = appointments.Count,
            appointments
        };
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Belirtilen evcil hayvan, hizmet, veteriner hekim ve tarih-saat için 'Bekliyor' durumunda randevu oluşturur. Çakışma varsa nedenini açıklar.")]
    public async Task<object> RandevuOlustur(
        [Description("Evcil hayvan ID (hayvanlarim aracından alınabilir)")] int petId,
        [Description("Hizmet ID (hizmetleri_listele aracından alınabilir)")] int hizmetId,
        [Description("Veteriner hekim ID (uygun_saatler aracından alınabilir)")] int veterinerId,
        [Description("Randevu tarih ve saati (YYYY-AA-GG HH:mm formatında, örn: 2026-12-15 10:30)")] string tarihSaat,
        [Description("İsteğe bağlı şikayet veya ön not")] string? not = null)
    {
        var (userId, isAdmin, _) = GetCurrentUserContext();

        if (!TryParseDateTime(tarihSaat, out var appointmentDateTime))
        {
            return new { success = false, error = "Geçersiz tarih/saat formatı. Örnek: 2026-12-15 10:30" };
        }

        var result = await _appointmentService.CreateAsync(new AppointmentCreateDto
        {
            PetId = petId,
            ServiceId = hizmetId,
            VeterinarianId = veterinerId,
            AppointmentDateTime = appointmentDateTime,
            OwnerNote = not
        }, userId, isAdmin);

        if (!result.Success)
        {
            return new { success = false, error = result.ErrorMessage };
        }

        return new
        {
            success = true,
            appointmentId = result.Data,
            status = "Bekliyor",
            message = "Randevunuz 'Bekliyor' durumunda oluşturuldu."
        };
    }

    private (string UserId, bool IsAdmin, bool IsVet) GetCurrentUserContext()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            throw new UnauthorizedAccessException("Bu aracı çağırmak için kimlik doğrulaması gereklidir.");
        }

        var userId = user.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            throw new UnauthorizedAccessException("Kullanıcı kimliği bulunamadı.");
        }

        return (userId, user.IsInRole(AppRoles.Admin), user.IsInRole(AppRoles.Veterinarian));
    }

    private void EnsureAuthenticated()
    {
        _ = GetCurrentUserContext();
    }

    private static bool TryParseDate(string input, out DateOnly date)
    {
        string[] formats = ["yyyy-MM-dd", "dd.MM.yyyy", "dd/MM/yyyy"];
        return DateOnly.TryParseExact(
                   input.Trim(),
                   formats,
                   CultureInfo.InvariantCulture,
                   DateTimeStyles.None,
                   out date)
               || DateOnly.TryParse(input.Trim(), CultureInfo.GetCultureInfo("tr-TR"), DateTimeStyles.None, out date);
    }

    private static bool TryParseDateTime(string input, out DateTime dateTime)
    {
        string[] formats =
        [
            "yyyy-MM-dd HH:mm",
            "yyyy-MM-ddTHH:mm",
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-ddTHH:mm:ss",
            "dd.MM.yyyy HH:mm"
        ];
        return DateTime.TryParseExact(
                   input.Trim(),
                   formats,
                   CultureInfo.InvariantCulture,
                   DateTimeStyles.None,
                   out dateTime)
               || DateTime.TryParse(input.Trim(), CultureInfo.GetCultureInfo("tr-TR"), DateTimeStyles.None, out dateTime);
    }
}
