namespace Klik.Entities.DTOs;

public class VaccinationListDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public int? VeterinarianId { get; set; }
    public string? VeterinarianName { get; set; }
    public string VaccineName { get; set; } = string.Empty;
    public DateOnly AdministeredDate { get; set; }
    public DateOnly? NextDoseDate { get; set; }
    public string? Notes { get; set; }
}

public class VaccinationSaveDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public int? VeterinarianId { get; set; }
    public string VaccineName { get; set; } = string.Empty;
    public DateOnly AdministeredDate { get; set; }
    public DateOnly? NextDoseDate { get; set; }
    public string? Notes { get; set; }
}
