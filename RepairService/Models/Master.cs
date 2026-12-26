using System.ComponentModel.DataAnnotations;

namespace RepairService.Models;

/// <summary>Мастер (сотрудник сервис-центра).</summary>
public class Master
{
    public int Id { get; set; }

    [Required(ErrorMessage = "ФИО мастера обязательно")]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Специальность обязательна")]
    [StringLength(100)]
    public string Specialty { get; set; } = string.Empty;

    [StringLength(20)]
    public string? Phone { get; set; }

    /// <summary>Неактивный мастер не может брать новые заявки (проверяется в БД).</summary>
    public bool IsActive { get; set; } = true;
}
