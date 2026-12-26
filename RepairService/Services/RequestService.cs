using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RepairService.Models;

namespace RepairService.Services;

/// <summary>
/// Сервис работы с заявками. Бизнес-правила (допустимость смены статуса,
/// наличие цены перед завершением, целостность) проверяются хранимыми процедурами,
/// а не кодом клиента — ошибки БД перехватываются и переводятся в понятные сообщения.
/// Перед вызовом процедур в сессию SQL Server записывается идентификатор
/// пользователя — триггер аудита читает его из SESSION_CONTEXT.
/// </summary>
public class RequestService
{
    private readonly Db _db;
    public RequestService(Db db) => _db = db;

    // ---------- Создание заявки ----------

    /// <summary>Создаёт заявку вызовом dbo.sp_CreateRequest. Возвращает Id новой заявки.</summary>
    public int CreateRequest(int clientId, int deviceTypeId, string model,
                             string? problem, DateTime dueDate)
    {
        var conn = (SqlConnection)_db.Database.GetDbConnection();
        conn.Open();
        try
        {
            var newId = new SqlParameter("@NewId", SqlDbType.Int) { Direction = ParameterDirection.Output };
            _db.Database.ExecuteSqlRaw(
                "EXEC dbo.sp_CreateRequest @ClientId, @DeviceTypeId, @DeviceModel, @ProblemDescription, @DueDate, @NewId OUTPUT",
                new SqlParameter("@ClientId", clientId),
                new SqlParameter("@DeviceTypeId", deviceTypeId),
                new SqlParameter("@DeviceModel", model),
                new SqlParameter("@ProblemDescription", (object?)problem ?? DBNull.Value),
                new SqlParameter("@DueDate", dueDate.Date),
                newId);
            return (int)newId.Value;
        }
        catch (SqlException ex) when (ex.Number >= 50000)
        {
            throw new InvalidOperationException(ex.Message);
        }
        finally { conn.Close(); }
    }

    // ---------- Назначение мастера ----------

    public void AssignMaster(int requestId, int masterId, int userId)
    {
        RunWithUser(userId, () => _db.Database.ExecuteSqlRaw(
            "EXEC dbo.sp_AssignMaster @RequestId, @MasterId",
            new SqlParameter("@RequestId", requestId),
            new SqlParameter("@MasterId", masterId)));
    }

    // ---------- Смена статуса ----------

    public void ChangeStatus(int requestId, string newStatus, int userId)
    {
        RunWithUser(userId, () => _db.Database.ExecuteSqlRaw(
            "EXEC dbo.sp_ChangeRequestStatus @RequestId, @NewStatus, @UserId",
            new SqlParameter("@RequestId", requestId),
            new SqlParameter("@NewStatus", newStatus),
            new SqlParameter("@UserId", userId)));
    }

    // ---------- Цена ----------

    public void SetPrice(int requestId, decimal price, int userId)
    {
        RunWithUser(userId, () => _db.Database.ExecuteSqlRaw(
            "EXEC dbo.sp_SetRequestPrice @RequestId, @Price, @UserId",
            new SqlParameter("@RequestId", requestId),
            new SqlParameter("@Price", price),
            new SqlParameter("@UserId", userId)));
    }

    /// <summary>Комментарий не затрагивает бизнес-правил — обновляется напрямую через EF.</summary>
    public void SaveComment(int requestId, string? comment)
    {
        var request = _db.RepairRequests.Find(requestId)
            ?? throw new InvalidOperationException("Заявка не найдена.");
        request.Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        _db.SaveChanges();
    }

    // ---------- Вспомогательные методы ----------

    /// <summary>
    /// Открывает соединение, записывает UserId в SESSION_CONTEXT (его читает триггер аудита),
    /// выполняет действие и перехватывает ошибки бизнес-правил (THROW в БД).
    /// </summary>
    private void RunWithUser(int userId, Action action)
    {
        var conn = (SqlConnection)_db.Database.GetDbConnection();
        conn.Open();
        try
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "EXEC sp_set_session_context @key = N'UserId', @value = @uid, @read_only = 1";
                var pKey = cmd.CreateParameter();
                pKey.ParameterName = "@key";
                pKey.Value = "UserId";
                var pUid = cmd.CreateParameter();
                pUid.ParameterName = "@uid";
                pUid.Value = userId;
                cmd.Parameters.Add(pKey);
                cmd.Parameters.Add(pUid);
                cmd.ExecuteNonQuery();
            }
            action();
        }
        catch (SqlException ex) when (ex.Number >= 50000)
        {
            // Наш THROW из хранимых процедур — понятное сообщение пользователю
            throw new InvalidOperationException(ex.Message);
        }
        finally { conn.Close(); }
    }
}
