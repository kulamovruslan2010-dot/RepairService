using System.ComponentModel.DataAnnotations;

namespace RepairService.Models;

/// <summary>Справочник видов техники (Ноутбук, Смартфон, Принтер и т.д.).</summary>
public class DeviceType
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Название вида техники обязательно")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }
}
