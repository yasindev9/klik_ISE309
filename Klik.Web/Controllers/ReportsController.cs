using Klik.Entities.Constants;
using Klik.Entities.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Klik.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class ReportsController : Controller
{
    private readonly IClinicService _clinicService;
    private readonly IServiceCatalogService _serviceCatalogService;

    public ReportsController(
        IClinicService clinicService,
        IServiceCatalogService serviceCatalogService)
    {
        _clinicService = clinicService;
        _serviceCatalogService = serviceCatalogService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var clinics = await _clinicService.GetAllAsync();
        ViewBag.Clinics = clinics.Select(c => new SelectListItem
        {
            Value = c.Id.ToString(),
            Text = c.Name
        }).ToList();

        var services = await _serviceCatalogService.GetAllAsync(onlyActive: true);
        ViewBag.Services = services.Select(s => new SelectListItem
        {
            Value = s.Id.ToString(),
            Text = $"{s.ClinicName} — {s.Name} ({s.DurationMinutes} dk)"
        }).ToList();

        return View();
    }
}
