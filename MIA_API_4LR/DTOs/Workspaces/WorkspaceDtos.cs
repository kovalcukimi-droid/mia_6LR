using System.ComponentModel.DataAnnotations;
using MIA_API_4LR.Models;

namespace MIA_API_4LR.DTOs.Workspaces;

public class CreateWorkspaceDto
{
    [Required(ErrorMessage = "Назва обов'язкова.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Назва має містити від 3 до 50 символів.")]
    public string Name { get; set; } = string.Empty;

    [EnumDataType(typeof(WorkspaceType), ErrorMessage = "Некоректний тип робочої зони.")]
    public WorkspaceType Type { get; set; }

    [Range(1, 50, ErrorMessage = "Місткість має бути від 1 до 50 осіб.")]
    public int MaxCapacity { get; set; }

    [Range(10, 5000, ErrorMessage = "Погодинний тариф має бути від 10 до 5000 грн.")]
    public decimal HourlyRate { get; set; }

    public bool IsActive { get; set; } = true;
}

public class UpdateWorkspaceDto : CreateWorkspaceDto
{
}

public class WorkspaceResponseDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public WorkspaceType Type { get; set; }
    public int MaxCapacity { get; set; }
    public decimal HourlyRate { get; set; }
    public bool IsActive { get; set; }
}
