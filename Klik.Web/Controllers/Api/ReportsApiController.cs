using Klik.Entities.Constants;
using Klik.Entities.Interfaces;
using Klik.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Klik.Web.Controllers.Api;

[ApiController]
[Route("api/reports")]
public class ReportsApiController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsApiController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("veterinarians")]
    [AllowAnonymous]
    public async Task<IActionResult> GetVeterinarians(
        [FromQuery] int? clinicId = null,
        [FromQuery] int? specialtyId = null)
    {
        var vets = await _reportService.GetVeterinariansAsync(clinicId, specialtyId);
        return Ok(vets);
    }

    [HttpGet("available-vets")]
    [AllowAnonymous]
    public async Task<IActionResult> GetAvailableVets(
        [FromQuery] int serviceId,
        [FromQuery] DateOnly? date = null)
    {
        if (serviceId <= 0)
        {
            return BadRequest(new { error = "Geçerli bir serviceId parametresi gereklidir." });
        }

        var targetDate = date ?? DateOnly.FromDateTime(DateTime.Today);
        var result = await _reportService.GetAvailableVetsForServiceAsync(serviceId, targetDate);

        if (!result.Success)
        {
            var isNotFound = result.ErrorMessage?.Contains("bulunamadı", StringComparison.OrdinalIgnoreCase) == true;
            return isNotFound
                ? NotFound(new { error = result.ErrorMessage })
                : BadRequest(new { error = result.ErrorMessage });
        }

        return Ok(result.Data);
    }

    [HttpGet("pets/{petId:int}/vaccinations")]
    [Authorize]
    public async Task<IActionResult> GetPetVaccinations(int petId)
    {
        if (petId <= 0)
        {
            return BadRequest(new { error = "Geçerli bir petId giriniz." });
        }

        var isAdminOrVet = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Veterinarian);
        var summary = await _reportService.GetPetVaccinationSummaryAsync(petId, User.GetUserId(), isAdminOrVet);

        if (summary is null)
        {
            return NotFound(new { error = "Evcil hayvan bulunamadı veya bu kaydı görme yetkiniz yok." });
        }

        return Ok(summary);
    }

    [HttpGet("revenue")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetServiceRevenueReport(
        [FromQuery] int? clinicId = null,
        [FromQuery] DateOnly? startDate = null,
        [FromQuery] DateOnly? endDate = null)
    {
        if (startDate.HasValue && endDate.HasValue && startDate.Value > endDate.Value)
        {
            return BadRequest(new { error = "Başlangıç tarihi bitiş tarihinden büyük olamaz." });
        }

        var report = await _reportService.GetServiceRevenueReportAsync(clinicId, startDate, endDate);
        return Ok(report);
    }

    [HttpGet("summary")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetDashboardSummary()
    {
        var summary = await _reportService.GetDashboardSummaryAsync();
        return Ok(summary);
    }
}
