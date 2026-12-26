using System.ComponentModel.DataAnnotations;

namespace RepairService.Models;

/// <summary>Клиент сервис-центра.</summary>
public class Client
{
    public int Id { get; set; }

    [Required(ErrorMessage = "ФИО обязательно")]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Телефон обязателен")]
    [RegularExpression(@"^\+?\d{7,15}$", ErrorMessage = "Телефон: 7–15 цифр, допускается ведущий «+»")]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Некорректный e-mail")]
    [StringLength(100)]
    public string? Email { get; set; }

    public List<RepairRequest> Requests { get; set; } = new();
}
