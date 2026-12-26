using System.Windows;
using RepairService.Services;

namespace RepairService;

/// <summary>
/// Точка входа приложения. При старте инициализируется база данных:
/// выполняется идемпотентный T-SQL-скрипт (схема, процедуры, триггер, представления)
/// и при необходимости засеиваются демо-данные.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            DbInitializer.Initialize();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Не удалось инициализировать базу данных:\n" + ex.Message +
                "\n\nПроверьте, что SQL Server (LocalDB) установлен и запущен.",
                "RepairService", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
