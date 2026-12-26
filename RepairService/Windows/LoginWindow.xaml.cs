using System.Windows;
using RepairService.Models;
using RepairService.Services;

namespace RepairService.Windows;

/// <summary>Окно авторизации. После входа открывается окно по роли пользователя.</summary>
public partial class LoginWindow : Window
{
    private readonly AuthService _auth = new();

    public LoginWindow()
    {
        InitializeComponent();
    }

    private void EnterButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;

        var login = LoginBox.Text.Trim();
        if (login.Length == 0 || PasswordBox.Password.Length == 0)
        {
            ErrorText.Text = "Введите логин и пароль.";
            return;
        }

        var user = _auth.Login(login, PasswordBox.Password);
        if (user == null)
        {
            ErrorText.Text = "Неверный логин или пароль.";
            return;
        }

        // Интерфейс адаптируется под роль: каждому окну передаём пользователя
        Window next = user.Role switch
        {
            Roles.Admin => new AdminWindow(user),
            Roles.Master => new MasterWindow(user),
            _ => new ClientWindow(user)
        };

        next.Show();
        Close();
    }
}
