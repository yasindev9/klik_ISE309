using Klik.Entities.Constants;
using Klik.Entities.DTOs;
using Klik.Entities.Interfaces;
using Klik.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Klik.Web.Controllers.Api;

[ApiController]
[Route("api/appointments")]
[Authorize]
public class AppointmentsApiController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentsApiController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var items = await _appointmentService.GetAllAsync(
            User.GetUserId(),
            User.IsInRole(AppRoles.Admin),
            User.IsInRole(AppRoles.Veterinarian));

        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _appointmentService.GetByIdAsync(
            id,
            User.GetUserId(),
            User.IsInRole(AppRoles.Admin),
            User.IsInRole(AppRoles.Veterinarian));

        if (item is null)
        {
            return NotFound(new { error = "Randevu bulunamadı veya erişim yetkiniz yok." });
        }

        return Ok(item);
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Member}")]
    public async Task<IActionResult> Create([FromBody] AppointmentCreateDto dto)
    {
        if (dto.PetId <= 0 || dto.ServiceId <= 0 || dto.VeterinarianId <= 0)
        {
            return BadRequest(new { error = "PetId, ServiceId ve VeterinarianId pozitif olmalıdır." });
        }

        var userId = User.GetUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);

        var result = await _appointmentService.CreateAsync(dto, userId, isAdmin);
        if (!result.Success)
        {
            return BadRequest(new { error = result.ErrorMessage });
        }

        var created = await _appointmentService.GetByIdAsync(
            result.Data,
            userId,
            isAdmin,
            User.IsInRole(AppRoles.Veterinarian));

        return CreatedAtAction(nameof(GetById), new { id = result.Data }, created);
    }
}
