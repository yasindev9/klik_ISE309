namespace Klik.Entities.DTOs;

public class SpecialtyListDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int VeterinarianCount { get; set; }
}

public class SpecialtySaveDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
