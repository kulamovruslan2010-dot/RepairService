using System.ComponentModel.DataAnnotations;

namespace RepairService.Models;

/// <summary>
/// Запись журнала аудита. Строки создаёт триггер dbo.trg_RequestAudit
/// при изменении статуса, цены или мастера заявки.
/// </summary>
public class RequestAuditLog
{
    public int Id { get; set; }

    public int RequestId { get; set; }
    public RepairRequest? Request { get; set; }

    [StringLength(20)]
    public string? OldStatus { get; set; }

    [StringLength(20)]
    public string? NewStatus { get; set; }

    public decimal? OldPrice { get; set; }
    public decimal? NewPrice { get; set; }

    public int? OldMasterId { get; set; }
    public int? NewMasterId { get; set; }

    /// <summary>Пользователь приложения, выполнивший изменение
    /// (передаётся из клиента через SESSION_CONTEXT).</summary>
    public int? ChangedByUserId { get; set; }
    public User? ChangedBy { get; set; }

    public DateTime ChangedAt { get; set; }
}
