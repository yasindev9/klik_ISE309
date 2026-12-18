namespace Klik.Entities.DTOs;

public class LookupItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class VetServiceOptionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public List<string> Specialties { get; set; } = [];
}

public class VetListDto
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public List<string> Specialties { get; set; } = [];
    public List<string> Services { get; set; } = [];
    public int AvailabilityCount { get; set; }
}

public class VetCreateDto
{
    public int ClinicId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public List<int> SpecialtyIds { get; set; } = [];
    public List<int> ServiceIds { get; set; } = [];
}

public class VetUpdateDto
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public bool IsActive { get; set; } = true;
    public List<int> SpecialtyIds { get; set; } = [];
    public List<int> ServiceIds { get; set; } = [];
}

public class VetEditDataDto
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public List<int> SpecialtyIds { get; set; } = [];
    public List<int> ServiceIds { get; set; } = [];
}

public class VetAvailabilityDto
{
    public int Id { get; set; }
    public int VeterinarianId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsActive { get; set; } = true;
}
