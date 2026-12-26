using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using RepairService.Models;
using RepairService.Services;

namespace RepairService.Windows;

/// <summary>
/// Рабочее место мастера: свои заявки, смена статусов, цены и комментариев.
/// Просроченные заявки подсвечиваются красным. Правила смены статусов
/// проверяются в БД — ошибки приходят текстом из THROW.
/// </summary>
public partial class MasterWindow : Window
{
    private readonly User _user;
    private readonly Db _db;
    private readonly RequestService _requests;

    public MasterWindow(User user)
    {
        InitializeComponent();
        _user = user;
        _db = new Db();
        _requests = new RequestService(_db);
        Title = $"Сервис-центр — мастер {_user.Master?.FullName ?? _user.Login}";
        LoadRequests();
    }

    private string? StatusFilter =>
        (StatusFilterBox.SelectedItem as ComboBoxItem)?.Content as string;

    private void LoadRequests()
    {
        // Запрос к представлению: только заявки этого мастера
        var query = _db.RequestFullViews
            .Where(r => r.MasterId == _user.MasterId);

        var status = StatusFilter;
        if (status is not (null or "Все"))
            query = query.Where(r => r.Status == status);

        MasterGrid.ItemsSource = query
            .OrderBy(r => r.DueDate)
            .ToList();
    }

    private RequestFullView? Selected =>
        MasterGrid.SelectedItem as RequestFullView;

    private void Refresh_Click(object sender, RoutedEventArgs e) => LoadRequests();

    private void StatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Во время разбора XAML (InitializeComponent) контекст ещё не создан
        if (_db == null) return;
        LoadRequests();
    }

    private void MasterGrid_LoadingRow(object sender, DataGridRowEventArgs e)
    {
        // Просроченная и ещё не закрытая заявка — красная подсветка
        if (e.Row.Item is RequestFullView { IsOverdue: true })
            e.Row.Background = new SolidColorBrush(Colors.MistyRose);
    }

    private void Take_Click(object sender, RoutedEventArgs e) =>
        Run(() => _requests.AssignMaster(Selected!.Id, _user.MasterId!.Value, _user.Id));

    private void ToDiagnostics_Click(object sender, RoutedEventArgs e) =>
        Run(() => _requests.ChangeStatus(Selected!.Id, RequestStatus.Diagnostics, _user.Id));

    private void ToRepair_Click(object sender, RoutedEventArgs e) =>
        Run(() => _requests.ChangeStatus(Selected!.Id, RequestStatus.InRepair, _user.Id));

    private void Done_Click(object sender, RoutedEventArgs e) =>
        Run(() => _requests.ChangeStatus(Selected!.Id, RequestStatus.Ready, _user.Id));

    private void Issue_Click(object sender, RoutedEventArgs e) =>
        Run(() => _requests.ChangeStatus(Selected!.Id, RequestStatus.Issued, _user.Id));

    private void Reject_Click(object sender, RoutedEventArgs e) =>
        Run(() => _requests.ChangeStatus(Selected!.Id, RequestStatus.Rejected, _user.Id));

    private void SavePrice_Click(object sender, RoutedEventArgs e)
    {
        var request = Selected;
        if (request == null) return;

        // Цена: либо пусто (только комментарий), либо неотрицательное число
        decimal? price = null;
        var text = PriceBox.Text.Trim().Replace(',', '.');
        if (text.Length > 0)
        {
            if (!decimal.TryParse(text, out var parsed) || parsed < 0)
            {
                MessageBox.Show("Цена должна быть неотрицательным числом.", "Проверка");
                return;
            }
            price = parsed;
        }

        Run(() =>
        {
            if (price.HasValue)
                _requests.SetPrice(request.Id, price.Value, _user.Id);
            _requests.SaveComment(request.Id, CommentBox.Text);
        });
    }

    private void Run(Action action)
    {
        var request = Selected;
        if (request == null)
        {
            MessageBox.Show("Выберите заявку в таблице.", "Сервис-центр");
            return;
        }

        try
        {
            action();
            LoadRequests();
        }
        catch (InvalidOperationException ex)
        {
            // Сообщение бизнес-правила из хранимой процедуры
            MessageBox.Show(ex.Message, "Операция отклонена",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Ошибка: " + ex.Message, "Сервис-центр",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
