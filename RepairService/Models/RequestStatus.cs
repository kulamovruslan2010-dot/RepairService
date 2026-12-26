namespace RepairService.Models;

/// <summary>
/// Строковые константы статусов заявки.
/// Хранятся в БД как NVARCHAR, значения проверяются CHECK-ограничением.
/// </summary>
public static class RequestStatus
{
    public const string New          = "Новая";
    public const string Diagnostics  = "В диагностике";
    public const string InRepair     = "В ремонте";
    public const string Ready        = "Готова";
    public const string Issued       = "Выдана";
    public const string Rejected     = "Отклонена";

    /// <summary>Все допустимые статусы — для выпадающих списков.</summary>
    public static readonly string[] All =
        { New, Diagnostics, InRepair, Ready, Issued, Rejected };
}

/// <summary>Роли пользователей системы.</summary>
public static class Roles
{
    public const string Admin  = "Admin";
    public const string Master = "Master";
    public const string Client = "Client";

    public static readonly string[] All = { Admin, Master, Client };

    /// <summary>Русское имя роли для интерфейса.</summary>
    public static string DisplayName(string role) => role switch
    {
        Admin  => "Администратор",
        Master => "Мастер",
        Client => "Клиент",
        _      => role
    };
}
