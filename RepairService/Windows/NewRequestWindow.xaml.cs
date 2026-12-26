using System.Windows;
using RepairService.Models;
using RepairService.Services;

namespace RepairService.Windows;

/// <summary>Диалог создания заявки от имени клиента.</summary>
public partial class NewRequestWindow : Window
{
    private readonly RequestService _requests;
    private readonly Client _client;

    public NewRequestWindow(Client client, RequestService requests)
    {
        InitializeComponent();
        _client = client;
        _requests = requests;

        using var db = new Db();
        DeviceTypeBox.ItemsSource = db.DeviceTypes.OrderBy(d => d.Name).ToList();
        DeviceTypeBox.SelectedIndex = DeviceTypeBox.Items.Count > 0 ? 0 : -1;
        DueDatePicker.SelectedDate = DateTime.Today.AddDays(7);
    }

    private void Create_Click(object sender, RoutedEventArgs e)
    {
        var model = ModelBox.Text.Trim();
        if (model.Length == 0)
        {
            MessageBox.Show("Укажите модель устройства.", "Проверка");
            return;
        }
        if (DeviceTypeBox.SelectedItem is not DeviceType deviceType)
        {
            MessageBox.Show("Выберите вид техники.", "Проверка");
            return;
        }
        if (DueDatePicker.SelectedDate is not { } due)
        {
            MessageBox.Show("Укажите дату готовности.", "Проверка");
            return;
        }
        if (due.Date < DateTime.Today)
        {
            MessageBox.Show("Дата готовности не может быть в прошлом.", "Проверка");
            return;
        }

        try
        {
            _requests.CreateRequest(_client.Id, deviceType.Id, model,
                string.IsNullOrWhiteSpace(ProblemBox.Text) ? null : ProblemBox.Text.Trim(), due);
            DialogResult = true;
            Close();
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "Операция отклонена", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Ошибка: " + ex.Message, "Сервис-центр", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
