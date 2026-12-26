using System.ComponentModel.DataAnnotations;

namespace RepairService.Models;

/// <summary>
/// Учётная запись пользователя. Роли: Admin, Master, Client.
/// Учетная запись мастера/клиента связана с соответствующей сущностью.
/// </summary>
public class User
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Логин обязателен")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Логин: от 3 до 50 символов")]
    public string Login { get; set; } = string.Empty;

    /// <summary>SHA-256 хеш пароля (не хранится в открытом виде).</summary>
    [Required]
    [StringLength(64)]
    public string PasswordHash { get; set; } = string.Empty;

    [Required(ErrorMessage = "Роль обязательна")]
    [RegularExpression("Admin|Master|Client", ErrorMessage = "Недопустимая роль")]
    public string Role { get; set; } = string.Empty;

    public int? ClientId { get; set; }
    public Client? Client { get; set; }

    public int? MasterId { get; set; }
    public Master? Master { get; set; }
}
