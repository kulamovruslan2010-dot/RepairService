namespace RepairService.Models;

/// <summary>Плоская модель для представления dbo.v_RequestFull (без ключа).</summary>
public class RequestFullView
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public int DeviceTypeId { get; set; }
    public string DeviceTypeName { get; set; } = string.Empty;
    public string DeviceModel { get; set; } = string.Empty;
    public string? ProblemDescription { get; set; }
    public int? MasterId { get; set; }
    public string? MasterName { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal? Price { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? CompletedDate { get; set; }

    public bool IsOverdue =>
        Status is not (RequestStatus.Issued or RequestStatus.Rejected) &&
        DueDate.Date < DateTime.Today;
}

/// <summary>dbo.v_OverdueRequests — просроченные заявки.</summary>
public class OverdueView
{
    public int Id { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string DeviceTypeName { get; set; } = string.Empty;
    public string DeviceModel { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? MasterName { get; set; }
    public DateTime DueDate { get; set; }
    public int DaysOverdue { get; set; }
}

/// <summary>dbo.v_MastersWorkload — загрузка мастеров.</summary>
public class MasterWorkloadView
{
    public int MasterId { get; set; }
    public string MasterName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public int ActiveRequests { get; set; }
    public int InRepair { get; set; }
    public int ReadyForIssue { get; set; }
}

/// <summary>dbo.v_ClientsSummary — сводка по клиентам.</summary>
public class ClientSummaryView
{
    public int ClientId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public int TotalRequests { get; set; }
    public int ActiveRequests { get; set; }
    public int CompletedRequests { get; set; }
    public decimal AvgPrice { get; set; }
    public decimal TotalPrice { get; set; }
}

/// <summary>dbo.v_StatusDynamics — динамика приёма/завершения заявок по месяцам.</summary>
public class StatusDynamicsView
{
    public string Month { get; set; } = string.Empty;
    public int Created { get; set; }
    public int Completed { get; set; }
}

/// <summary>Плоская строка аудита для отчёта (с логином пользователя).</summary>
public class AuditEntryView
{
    public int Id { get; set; }
    public int RequestId { get; set; }
    public string? OldStatus { get; set; }
    public string? NewStatus { get; set; }
    public decimal? OldPrice { get; set; }
    public decimal? NewPrice { get; set; }
    public string? ChangedBy { get; set; }
    public DateTime ChangedAt { get; set; }
}
