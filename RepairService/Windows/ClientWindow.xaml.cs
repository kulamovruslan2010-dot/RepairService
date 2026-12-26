using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using RepairService.Models;
using RepairService.Services;

namespace RepairService.Windows;

/// <summary>
/// Личный кабинет клиента: только свои заявки и только просмотр.
/// Просроченные заявки подсвечены красным. Изменять данные клиент не может.
/// </summary>
public partial class ClientWindow : Window
{
    private readonly User _user;
    private readonly Db _db;
    private readonly RequestService _requests;

    public ClientWindow(User user)
    {
        InitializeComponent();
        _user = user;
        _db = new Db();
        _requests = new RequestService(_db);
        Title = $"Сервис-центр — {_user.Client?.FullName ?? _user.Login}";
        LoadRequests();
    }

    private void LoadRequests()
    {
        var clientId = _user.ClientId!.Value;

        RequestsGrid.ItemsSource = _db.RequestFullViews
            .Where(r => r.ClientId == clientId)
            .OrderBy(r => r.DueDate)
            .ToList();

        // Краткая сводка: средняя и общая стоимость, просрочки
        var items = _db.RequestFullViews
            .Where(r => r.ClientId == clientId)
            .ToList();

        var overdue = items.Count(i => i.IsOverdue);
        var avg = items.Where(i => i.Price.HasValue).Select(i => i.Price!.Value)
            .DefaultIfEmpty(0m).Average();
        var total = items.Sum(i => i.Price ?? 0m);

        SummaryText.Text =
            $"Заявок всего: {items.Count}. Средняя стоимость: {avg:N2} руб. Общая: {total:N2} руб. Просрочено: {overdue}.";
    }

    private void RequestsGrid_LoadingRow(object sender, DataGridRowEventArgs e)
    {
        if (e.Row.Item is RequestFullView { IsOverdue: true })
            e.Row.Background = new SolidColorBrush(Colors.MistyRose);
    }

    private void NewRequest_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new NewRequestWindow(_user.Client!, _requests) { Owner = this };
        if (dialog.ShowDialog() == true) LoadRequests();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => LoadRequests();
}
