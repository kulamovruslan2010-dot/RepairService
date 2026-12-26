using System.Text;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RepairService.Models;

namespace RepairService.Services;

/// <summary>
/// Инициализация БД: выполняет встроенный T-SQL-скрипт (схема, процедуры,
/// триггер, представления) и при первом запуске засеивает демо-данные.
/// </summary>
public static class DbInitializer
{
    public static void Initialize()
    {
        ExecuteScript(LoadScript());
        Seed();
    }

    private static string LoadScript()
    {
        var asm = typeof(DbInitializer).Assembly;
        using var stream = asm.GetManifestResourceStream("RepairService.Database.schema.sql")
            ?? throw new InvalidOperationException("Встроенный ресурс Database/schema.sql не найден.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <summary>Разбивает скрипт на пакеты по строкам GO и выполняет каждый отдельно.</summary>
    private static void ExecuteScript(string script)
    {
        // Подключение к master: база может ещё не существовать
        var cs = new SqlConnectionStringBuilder(Db.ConnectionStringPublic)
        {
            InitialCatalog = "master"
        };

        using var connection = new SqlConnection(cs.ConnectionString);
        connection.Open();

        foreach (var batch in SplitBatches(script))
        {
            using var command = new SqlCommand(batch, connection) { CommandTimeout = 120 };
            command.ExecuteNonQuery();
        }
    }

    private static IEnumerable<string> SplitBatches(string script)
    {
        var sb = new StringBuilder();
        foreach (var line in script.Replace("\r\n", "\n").Split('\n'))
        {
            if (line.Trim().Equals("GO", StringComparison.OrdinalIgnoreCase))
            {
                if (sb.Length > 0)
                {
                    yield return sb.ToString();
                    sb.Clear();
                }
            }
            else
            {
                sb.Append(line).Append('\n');
            }
        }
        if (sb.Length > 0) yield return sb.ToString();
    }

    /// <summary>Демо-данные добавляются только в пустую базу.</summary>
    private static void Seed()
    {
        using var db = new Db();
        if (db.Users.Any()) return;

        var deviceTypes = new[]
        {
            new DeviceType { Name = "Ноутбук",  Description = "Переносные компьютеры" },
            new DeviceType { Name = "ПК",       Description = "Стационарные компьютеры и моноблоки" },
            new DeviceType { Name = "Смартфон", Description = "Мобильные устройства" },
            new DeviceType { Name = "Принтер",  Description = "Печатающие устройства" }
        };
        db.DeviceTypes.AddRange(deviceTypes);

        var masters = new[]
        {
            new Master { FullName = "Иванов Сергей Петрович",   Specialty = "Компьютерная техника", Phone = "+79011112222" },
            new Master { FullName = "Фёдорова Мария Андреевна", Specialty = "Мобильные устройства",  Phone = "+79022223333" }
        };
        db.Masters.AddRange(masters);

        var clients = new[]
        {
            new Client { FullName = "Смирнова Ольга Викторовна", Phone = "+79131234567", Email = "smirnova@mail.ru" },
            new Client { FullName = "Гареев Тимур Ринатович",    Phone = "+79179876543", Email = "gareev@mail.ru" },
            new Client { FullName = "Лебедев Данил Игоревич",    Phone = "+79225550011" }
        };
        db.Clients.AddRange(clients);
        db.SaveChanges();

        var (laptop, pc, phone, printer) = (deviceTypes[0], deviceTypes[1], deviceTypes[2], deviceTypes[3]);
        var today = DateTime.Today;

        var requests = new[]
        {
            new RepairRequest { ClientId = clients[0].Id, DeviceTypeId = laptop.Id,  DeviceModel = "Asus VivoBook 15",
                ProblemDescription = "Не включается", MasterId = masters[0].Id, Status = RequestStatus.InRepair,
                CreatedDate = today.AddDays(-6), DueDate = today.AddDays(3) },

            new RepairRequest { ClientId = clients[0].Id, DeviceTypeId = phone.Id, DeviceModel = "Samsung Galaxy A54",
                ProblemDescription = "Разбит экран", MasterId = masters[1].Id, Status = RequestStatus.Ready,
                CreatedDate = today.AddDays(-12), DueDate = today.AddDays(-2), CompletedDate = DateTime.Today,
                Price = 4500m, Comment = "Заменён дисплейный модуль" },

            new RepairRequest { ClientId = clients[1].Id, DeviceTypeId = pc.Id, DeviceModel = "DNS Home 5010",
                ProblemDescription = "Перегревается под нагрузкой", MasterId = masters[0].Id, Status = RequestStatus.Diagnostics,
                CreatedDate = today.AddDays(-3), DueDate = today.AddDays(5) },

            new RepairRequest { ClientId = clients[1].Id, DeviceTypeId = printer.Id, DeviceModel = "HP LaserJet 1102",
                ProblemDescription = "Замятие бумаги", Status = RequestStatus.New,
                CreatedDate = today.AddDays(-1), DueDate = today.AddDays(7) },

            new RepairRequest { ClientId = clients[2].Id, DeviceTypeId = laptop.Id, DeviceModel = "Lenovo IdeaPad 3",
                ProblemDescription = "Не заряжается", MasterId = masters[1].Id, Status = RequestStatus.Ready,
                CreatedDate = today.AddDays(-10), DueDate = today.AddDays(-2), CompletedDate = DateTime.Today,
                Price = 1800m },

            new RepairRequest { ClientId = clients[2].Id, DeviceTypeId = phone.Id, DeviceModel = "Xiaomi Redmi 9",
                ProblemDescription = "Не работает микрофон", Status = RequestStatus.Rejected,
                CreatedDate = today.AddDays(-4), DueDate = today.AddDays(10),
                Comment = "Ремонт нецелесообразен: дешевле заменить устройство" }
        };
        db.RepairRequests.AddRange(requests);

        db.Users.AddRange(
            new User { Login = "admin",  PasswordHash = AuthService.Hash("admin123"),   Role = Roles.Admin },
            new User { Login = "master", PasswordHash = AuthService.Hash("master123"),  Role = Roles.Master, MasterId = masters[0].Id },
            new User { Login = "client", PasswordHash = AuthService.Hash("client123"),  Role = Roles.Client, ClientId = clients[0].Id });

        db.SaveChanges();
    }
}
