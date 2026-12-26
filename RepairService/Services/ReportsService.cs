using Microsoft.EntityFrameworkCore;
using RepairService.Models;

namespace RepairService.Services;

/// <summary>Формирование отчётов на основе представлений БД.</summary>
public class ReportsService
{
    private readonly Db _db;
    public ReportsService(Db db) => _db = db;

    /// <summary>
    /// Возвращает данные одного из отчётов:
    /// 0 — сводка по клиентам, 1 — просроченные заявки, 2 — загрузка мастеров,
    /// 3 — динамика приёма/завершения по месяцам, 4 — аудит изменений.
    /// </summary>
    public object GetReport(int index) => index switch
    {
        0 => _db.ClientsSummaryViews
                .OrderBy(v => v.FullName)
                .ToList(),
        1 => _db.OverdueViews
                .OrderBy(v => v.DueDate)
                .ToList(),
        2 => _db.MastersWorkloadViews
                .OrderByDescending(v => v.ActiveRequests)
                .ToList(),
        3 => _db.StatusDynamicsViews
                .OrderBy(v => v.Month)
                .ToList(),
        4 => AuditReport(),
        _ => throw new InvalidOperationException("Неизвестный тип отчёта")
    };

    /// <summary>Аудит: записи журнала вместе с логином автора изменения.</summary>
    private List<AuditEntryView> AuditReport()
    {
        return (from a in _db.RequestAuditLogs
                join u in _db.Users on a.ChangedByUserId equals u.Id into gu
                from user in gu.DefaultIfEmpty()
                join r in _db.RepairRequests on a.RequestId equals r.Id
                select new AuditEntryView
                {
                    Id = a.Id,
                    RequestId = a.RequestId,
                    OldStatus = a.OldStatus,
                    NewStatus = a.NewStatus,
                    OldPrice = a.OldPrice,
                    NewPrice = a.NewPrice,
                    ChangedBy = user.Login,
                    ChangedAt = a.ChangedAt
                })
               .OrderByDescending(a => a.ChangedAt)
               .Take(300)
               .ToList();
    }
}
