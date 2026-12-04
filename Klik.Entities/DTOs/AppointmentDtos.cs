namespace Klik.Entities.DTOs;

public class AppointmentListDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public DateTime AppointmentDateTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public AppointmentStatus Status { get; set; }
    public string? OwnerNote { get; set; }
    public string? ExaminationNote { get; set; }
}

public class AppointmentCreateDto
{
    public int PetId { get; set; }
    public int VeterinarianId { get; set; }
    public int ServiceId { get; set; }
    public DateTime AppointmentDateTime { get; set; }
    public string? OwnerNote { get; set; }
}

public class AvailableSlotDto
{
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string DisplayText { get; set; } = string.Empty;
}

public class AppointmentSlotsResultDto
{
    public bool IsAvailable { get; set; }
    public string? Message { get; set; }
    public List<AvailableSlotDto> Slots { get; set; } = [];
}
