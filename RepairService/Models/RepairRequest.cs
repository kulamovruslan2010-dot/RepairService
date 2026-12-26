using System.ComponentModel.DataAnnotations;

namespace RepairService.Models;

/// <summary>Заявка на ремонт устройства.</summary>
public class RepairRequest
{
    public int Id { get; set; }

    [Required]
    public int ClientId { get; set; }
    public Client? Client { get; set; }

    [Required]
    public int DeviceTypeId { get; set; }
    public DeviceType? DeviceType { get; set; }

    [Required(ErrorMessage = "Модель устройства обязательна")]
    [StringLength(100)]
    public string DeviceModel { get; set; } = string.Empty;

    [StringLength(500)]
    public string? ProblemDescription { get; set; }

    public int? MasterId { get; set; }
    public Master? Master { get; set; }

    [Required]
    [StringLength(20)]
    public string Status { get; set; } = RequestStatus.New;

    public DateTime CreatedDate { get; set; }

    /// <summary>День, к которому обещано выполнить ремонт.</summary>
    public DateTime DueDate { get; set; }

    public DateTime? CompletedDate { get; set; }

    [Range(0, 99999999, ErrorMessage = "Цена должна быть неотрицательной")]
    public decimal? Price { get; set; }

    [StringLength(300)]
    public string? Comment { get; set; }

    /// <summary>Просрочена ли заявка (для подсветки в интерфейсе).</summary>
    public bool IsOverdue =>
        Status is not (RequestStatus.Issued or RequestStatus.Rejected) &&
        DueDate.Date < DateTime.Today;
}
