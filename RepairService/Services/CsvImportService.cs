using System.Data;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace RepairService.Services;

/// <summary>Результат массового импорта клиентов.</summary>
public class ImportResult
{
    public int Inserted { get; set; }
    public int Skipped { get; set; }
    public List<string> Errors { get; } = new();

    public string Summary =>
        $"Добавлено: {Inserted}. Пропущено (дубликаты): {Skipped}. Ошибок: {Errors.Count}." +
        (Errors.Count > 0 ? "\n\n" + string.Join("\n", Errors.Take(25)) : "");
}

/// <summary>
/// Массовый импорт клиентов из CSV. Формат строки: Телефон;ФИО;Email(необязательно).
/// Заголовок в первой строке распознаётся автоматически. Строки с ошибками
/// пропускаются, дубликаты телефонов отсекаются на стороне БД —
/// хранимой процедурой dbo.sp_ImportClients с табличным параметром.
/// </summary>
public class CsvImportService
{
    private readonly Db _db;
    public CsvImportService(Db db) => _db = db;

    public ImportResult Import(string path)
    {
        var result = new ImportResult();
        var table = new DataTable();
        // Порядок колонок обязан совпадать с порядком в типе dbo.ClientTableType
        table.Columns.Add("Phone", typeof(string));
        table.Columns.Add("FullName", typeof(string));
        table.Columns.Add("Email", typeof(string));

        var lines = File.ReadAllLines(path, Encoding.UTF8);
        bool headerChecked = false;

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.Length == 0) continue;

            // Заголовок пропускаем, если он есть
            if (!headerChecked)
            {
                headerChecked = true;
                if (line.Contains("Телефон", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("phone", StringComparison.OrdinalIgnoreCase))
                    continue;
            }

            var parts = line.Split(';');
            if (parts.Length < 2)
            {
                result.Errors.Add($"Строка {i + 1}: ожидалось «Телефон;ФИО;Email».");
                continue;
            }

            var phone = parts[0].Trim();
            var fullName = parts[1].Trim();
            var email = parts.Length > 2 && parts[2].Trim().Length > 0 ? parts[2].Trim() : null;

            if (phone.Length == 0 || fullName.Length == 0)
            {
                result.Errors.Add($"Строка {i + 1}: телефон и ФИО обязательны.");
                continue;
            }
            if (!Regex.IsMatch(phone, @"^\+?\d{7,15}$"))
            {
                result.Errors.Add($"Строка {i + 1}: некорректный телефон «{phone}».");
                continue;
            }
            if (table.AsEnumerable().Any(r => (string)r["Phone"] == phone))
            {
                result.Skipped++; // дубликат внутри самого файла
                continue;
            }

            table.Rows.Add(phone, fullName, email);
        }

        // Пакетная вставка через табличный параметр — одна операция, а не N запросов
        if (table.Rows.Count > 0)
        {
            var tvp = new SqlParameter("@Clients", SqlDbType.Structured)
            {
                TypeName = "dbo.ClientTableType",
                Value = table
            };
            var inserted = new SqlParameter("@Inserted", SqlDbType.Int) { Direction = ParameterDirection.Output };
            var skipped = new SqlParameter("@Skipped", SqlDbType.Int) { Direction = ParameterDirection.Output };

            _db.Database.ExecuteSqlRaw(
                "EXEC dbo.sp_ImportClients @Clients, @Inserted OUTPUT, @Skipped OUTPUT",
                tvp, inserted, skipped);

            result.Inserted = (int)inserted.Value;
            result.Skipped += (int)skipped.Value;
        }

        return result;
    }
}
