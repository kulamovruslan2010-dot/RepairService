using System.ComponentModel.DataAnnotations;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using RepairService.Models;
using RepairService.Services;

namespace RepairService.Windows;

/// <summary>
/// Рабочее место администратора: справочники, пользователи,
/// массовый импорт клиентов и отчёты (все без ограничений).
/// </summary>
public partial class AdminWindow : Window
{
    private readonly User _user;
    private readonly Db _db;
    private readonly CsvImportService _csv;
    private readonly ReportsService _reports;

    public AdminWindow(User user)
    {
        InitializeComponent();
        _user = user;
        _db = new Db();
        _csv = new CsvImportService(_db);
        _reports = new ReportsService(_db);
        Title = $"Сервис-центр — администратор {_user.Login}";
        LoadAll();
    }

    private void LoadAll()
    {
        LoadDevices();
        LoadClients();
        LoadMasters();
        LoadRequests();
        LoadUsers();
        LoadCombos();
        RefreshReport();
    }

    private void Save()
    {
        try
        {
            _db.SaveChanges();
            LoadAll();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Ошибка сохранения: " + RootMessage(ex), "Сервис-центр",
                MessageBoxButton.OK, MessageBoxImage.Error);
            // Откатываем контекст к состоянию базы, чтобы можно было править дальше
            foreach (var entry in _db.ChangeTracker.Entries()
                         .Where(x => x.State != EntityState.Unchanged))
                entry.Reload();
            LoadAll();
        }
    }

    /// <summary>Валидация модели через DataAnnotations; возвращает текст ошибок или null.</summary>
    private static string? Validate(object obj)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(obj, new ValidationContext(obj), results, validateAllProperties: true);
        return results.Count == 0 ? null : string.Join("\n", results.Select(r => r.ErrorMessage));
    }

    private static string RootMessage(Exception ex)
    {
        while (ex.InnerException != null) ex = ex.InnerException;
        return ex.Message;
    }

    // ------------------- Виды техники -------------------

    private void LoadDevices() =>
        DeviceGrid.ItemsSource = _db.DeviceTypes.OrderBy(d => d.Name).ToList();

    private DeviceType? SelectedDevice => DeviceGrid.SelectedItem as DeviceType;

    private void DeviceGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (SelectedDevice is not { } device) return;
        DeviceNameBox.Text = device.Name;
        DeviceDescBox.Text = device.Description ?? string.Empty;
    }

    private void AddDevice_Click(object sender, RoutedEventArgs e)
    {
        var device = new DeviceType { Name = DeviceNameBox.Text.Trim(), Description = DeviceDescBox.Text.Trim() };
        if (Validate(device) is { } error) { MessageBox.Show(error); return; }
        _db.DeviceTypes.Add(device);
        Save();
    }

    private void UpdateDevice_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedDevice is not { } device) { MessageBox.Show("Выберите вид техники в таблице."); return; }
        device.Name = DeviceNameBox.Text.Trim();
        device.Description = DeviceDescBox.Text.Trim();
        if (Validate(device) is { } error) { MessageBox.Show(error); return; }
        Save();
    }

    private void DeleteDevice_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedDevice is not { } device) { MessageBox.Show("Выберите вид техники в таблице."); return; }
        if (_db.RepairRequests.Any(r => r.DeviceTypeId == device.Id))
        {
            MessageBox.Show("Нельзя удалить вид техники: по нему есть заявки.", "Ограничение");
            return;
        }
        _db.DeviceTypes.Remove(device);
        Save();
    }

    // ------------------- Клиенты -------------------

    private void LoadClients() =>
        ClientGrid.ItemsSource = _db.Clients.OrderBy(c => c.FullName).ToList();

    private Client? SelectedClient => ClientGrid.SelectedItem as Client;

    private void ClientGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (SelectedClient is not { } client) return;
        ClientNameBox.Text = client.FullName;
        ClientPhoneBox.Text = client.Phone;
        ClientEmailBox.Text = client.Email ?? string.Empty;
    }

    private void AddClient_Click(object sender, RoutedEventArgs e)
    {
        var client = new Client
        {
            FullName = ClientNameBox.Text.Trim(),
            Phone = ClientPhoneBox.Text.Trim(),
            Email = string.IsNullOrWhiteSpace(ClientEmailBox.Text) ? null : ClientEmailBox.Text.Trim()
        };
        if (Validate(client) is { } error) { MessageBox.Show(error); return; }
        _db.Clients.Add(client);
        Save();
    }

    private void UpdateClient_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedClient is not { } client) { MessageBox.Show("Выберите клиента в таблице."); return; }
        client.FullName = ClientNameBox.Text.Trim();
        client.Phone = ClientPhoneBox.Text.Trim();
        client.Email = string.IsNullOrWhiteSpace(ClientEmailBox.Text) ? null : ClientEmailBox.Text.Trim();
        if (Validate(client) is { } error) { MessageBox.Show(error); return; }
        Save();
    }

    private void DeleteClient_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedClient is not { } client) { MessageBox.Show("Выберите клиента в таблице."); return; }
        if (_db.RepairRequests.Any(r => r.ClientId == client.Id))
        {
            MessageBox.Show("Нельзя удалить клиента: у него есть заявки.", "Ограничение");
            return;
        }
        _db.Clients.Remove(client);
        Save();
    }

    private void ImportCsv_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "CSV файлы (*.csv)|*.csv|Все файлы (*.*)|*.*",
            Title = "Импорт клиентов из CSV"
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            var result = _csv.Import(dialog.FileName);
            ImportResultsText.Text = result.Summary;
            LoadClients();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Импорт не выполнен: " + ex.Message, "Сервис-центр",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ------------------- Мастера -------------------

    private void LoadMasters() =>
        MasterGrid.ItemsSource = _db.Masters.OrderBy(m => m.FullName).ToList();

    private Master? SelectedMaster => MasterGrid.SelectedItem as Master;

    private void MasterGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (SelectedMaster is not { } master) return;
        MasterNameBox.Text = master.FullName;
        MasterSpecBox.Text = master.Specialty;
        MasterPhoneBox.Text = master.Phone ?? string.Empty;
        MasterActiveBox.IsChecked = master.IsActive;
    }

    private void AddMaster_Click(object sender, RoutedEventArgs e)
    {
        var master = new Master
        {
            FullName = MasterNameBox.Text.Trim(),
            Specialty = MasterSpecBox.Text.Trim(),
            Phone = string.IsNullOrWhiteSpace(MasterPhoneBox.Text) ? null : MasterPhoneBox.Text.Trim(),
            IsActive = MasterActiveBox.IsChecked == true
        };
        if (Validate(master) is { } error) { MessageBox.Show(error); return; }
        _db.Masters.Add(master);
        Save();
    }

    private void UpdateMaster_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedMaster is not { } master) { MessageBox.Show("Выберите мастера в таблице."); return; }
        master.FullName = MasterNameBox.Text.Trim();
        master.Specialty = MasterSpecBox.Text.Trim();
        master.Phone = string.IsNullOrWhiteSpace(MasterPhoneBox.Text) ? null : MasterPhoneBox.Text.Trim();
        master.IsActive = MasterActiveBox.IsChecked == true;
        if (Validate(master) is { } error) { MessageBox.Show(error); return; }
        Save();
    }

    private void DeleteMaster_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedMaster is not { } master) { MessageBox.Show("Выберите мастера в таблице."); return; }
        if (_db.RepairRequests.Any(r => r.MasterId == master.Id))
        {
            MessageBox.Show("Нельзя удалить мастера: за ним закреплены заявки.", "Ограничение");
            return;
        }
        _db.Masters.Remove(master);
        Save();
    }

    // ------------------- Заявки (просмотр) -------------------

    private void LoadRequests() =>
        RequestsGrid.ItemsSource = _db.RequestFullViews.OrderBy(r => r.Id).ToList();

    private void RefreshRequests_Click(object sender, RoutedEventArgs e) => LoadRequests();

    // ------------------- Пользователи -------------------

    private void LoadUsers() =>
        UserGrid.ItemsSource = _db.Users
            .Include(u => u.Client)
            .Include(u => u.Master)
            .OrderBy(u => u.Login)
            .ToList();

    private void LoadCombos()
    {
        UserClientBox.ItemsSource = _db.Clients.OrderBy(c => c.FullName).ToList();
        UserMasterBox.ItemsSource = _db.Masters.OrderBy(m => m.FullName).ToList();
    }

    private User? SelectedUser => UserGrid.SelectedItem as User;

    private void UserGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (SelectedUser is not { } user) return;
        UserLoginBox.Text = user.Login;
        UserPasswordBox.Clear();
        UserRoleBox.SelectedItem = user.Role switch
        {
            Roles.Admin => UserRoleBox.Items[0],
            Roles.Master => UserRoleBox.Items[1],
            _ => UserRoleBox.Items[2]
        };
        UserClientBox.SelectedValue = user.ClientId;
        UserMasterBox.SelectedValue = user.MasterId;
    }

    private (string role, int? clientId, int? masterId) ReadUserRole()
    {
        var role = (UserRoleBox.SelectedItem as ComboBoxItem)?.Content as string ?? Roles.Admin;
        int? clientId = role == Roles.Client ? (int?)UserClientBox.SelectedValue : null;
        int? masterId = role == Roles.Master ? (int?)UserMasterBox.SelectedValue : null;
        return (role, clientId, masterId);
    }

    private void AddUser_Click(object sender, RoutedEventArgs e)
    {
        var password = UserPasswordBox.Password;
        if (password.Length < 4)
        {
            MessageBox.Show("Пароль должен быть не короче 4 символов.");
            return;
        }
        var (role, clientId, masterId) = ReadUserRole();
        var user = new User
        {
            Login = UserLoginBox.Text.Trim(),
            PasswordHash = AuthService.Hash(password),
            Role = role,
            ClientId = clientId,
            MasterId = masterId
        };
        if (Validate(user) is { } error) { MessageBox.Show(error); return; }
        _db.Users.Add(user);
        Save();
    }

    private void UpdateUser_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedUser is not { } user) { MessageBox.Show("Выберите пользователя в таблице."); return; }
        user.Login = UserLoginBox.Text.Trim();
        // Пустой пароль = оставить прежний
        if (UserPasswordBox.Password.Length > 0)
            user.PasswordHash = AuthService.Hash(UserPasswordBox.Password);
        var (role, clientId, masterId) = ReadUserRole();
        user.Role = role;
        user.ClientId = clientId;
        user.MasterId = masterId;
        if (Validate(user) is { } error) { MessageBox.Show(error); return; }
        Save();
    }

    private void DeleteUser_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedUser is not { } user) { MessageBox.Show("Выберите пользователя в таблице."); return; }
        if (user.Id == _user.Id)
        {
            MessageBox.Show("Нельзя удалить свою собственную учётную запись.", "Ограничение");
            return;
        }
        _db.Users.Remove(user);
        Save();
    }

    // ------------------- Отчёты -------------------

    private void ReportBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        // Во время разбора XAML сервис ещё не создан — просто выходим
        if (_reports == null) return;
        RefreshReport();
    }

    private void RefreshReport_Click(object sender, RoutedEventArgs e) => RefreshReport();

    private void RefreshReport()
    {
        try
        {
            ReportGrid.ItemsSource = _reports.GetReport(ReportBox.SelectedIndex);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось построить отчёт: " + RootMessage(ex));
        }
    }
}
