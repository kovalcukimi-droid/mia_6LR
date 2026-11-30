using System.ComponentModel.DataAnnotations;

namespace MIA_API_4LR.DTOs.Residents;

public class CreateResidentDto
{
    [Required(ErrorMessage = "Ім'я обов'язкове.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ім'я має містити від 2 до 100 символів.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Телефон обов'язковий.")]
    [Phone(ErrorMessage = "Некоректний формат телефону.")]
    public string Phone { get; set; } = string.Empty;

    public bool IsPremium { get; set; }
}

public class UpdateResidentDto : CreateResidentDto
{
}

public class ResidentResponseDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public bool IsPremium { get; set; }
}
