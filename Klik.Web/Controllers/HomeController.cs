using System.Diagnostics;
using Klik.Entities;
using Klik.Entities.Constants;
using Klik.Entities.Interfaces;
using Klik.Web.Extensions;
using Klik.Web.Models;
using Klik.Web.ViewModels.Home;
using Microsoft.AspNetCore.Mvc;

namespace Klik.Web.Controllers;

public class HomeController : Controller
{
    private readonly IClinicService _clinicService;
    private readonly IServiceCatalogService _serviceCatalogService;
    private readonly IPetService _petService;
    private readonly IAppointmentService _appointmentService;
    private readonly IReportService _reportService;

    public HomeController(
        IClinicService clinicService,
        IServiceCatalogService serviceCatalogService,
        IPetService petService,
        IAppointmentService appointmentService,
        IReportService reportService)
    {
        _clinicService = clinicService;
        _serviceCatalogService = serviceCatalogService;
        _petService = petService;
        _appointmentService = appointmentService;
        _reportService = reportService;
    }

    public async Task<IActionResult> Index()
    {
        var isAuth = User.Identity?.IsAuthenticated == true;
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isVet = User.IsInRole(AppRoles.Veterinarian);
        var isMember = User.IsInRole(AppRoles.Member);

        var model = new HomeDashboardViewModel
        {
            IsAuthenticated = isAuth,
            IsAdmin = isAdmin,
            IsVeterinarian = isVet,
            IsMember = isMember,
            UserEmail = User.Identity?.Name ?? string.Empty,
            ActiveClinics = (await _clinicService.GetAllAsync()).Where(c => c.IsActive).ToList(),
            ActiveServices = await _serviceCatalogService.GetAllAsync(onlyActive: true)
        };

        if (isAuth)
        {
            var userId = User.GetUserId();
            var appointments = await _appointmentService.GetAllAsync(userId, isAdmin, isVet);
            model.PendingAppointmentCount = appointments.Count(a => a.Status == AppointmentStatus.Pending);
            model.RecentAppointments = appointments.Take(6).ToList();

            if (isAdmin)
            {
                model.AdminSummary = await _reportService.GetDashboardSummaryAsync();
            }

            if (isMember)
            {
                model.MemberPets = await _petService.GetAllAsync(userId, isAdmin: false);
            }
        }

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
