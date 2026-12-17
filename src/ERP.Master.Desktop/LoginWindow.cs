using ERP.Master.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace ERP.Master.Desktop;

public sealed class LoginWindow : Window
{
    private readonly DatabaseManager _database;
    private readonly TextBox _username = new() { Text = "admin", Height = 34, Padding = new Thickness(7) };
    private readonly PasswordBox _password = new() { Height = 34, Padding = new Thickness(7) };
    public string AuthenticatedUser { get; private set; } = "";
    public string AuthenticatedRole { get; private set; } = "";

    public LoginWindow(DatabaseManager database)
    {
        _database = database;
        Title = "ERP MASTER - تسجيل الدخول";
        Width = 430;
        Height = 360;
        ResizeMode = ResizeMode.NoResize;
        FlowDirection = FlowDirection.RightToLeft;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(243, 246, 249));

        var root = new StackPanel { Margin = new Thickness(34) };
        root.Children.Add(new TextBlock
        {
            Text = "ERP MASTER",
            FontSize = 24,
            FontWeight = FontWeights.Bold,
            Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(23, 58, 100)),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 4)
        });
        root.Children.Add(new TextBlock
        {
            Text = "ENTERPRISE EDITION",
            FontSize = 11,
            Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(104, 120, 138)),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 24)
        });
        root.Children.Add(new TextBlock { Text = "اسم المستخدم", Margin = new Thickness(0, 0, 0, 5) });
        root.Children.Add(_username);
        root.Children.Add(new TextBlock { Text = "كلمة المرور", Margin = new Thickness(0, 12, 0, 5) });
        root.Children.Add(_password);

        var login = new Button
        {
            Content = "تسجيل الدخول",
            Height = 40,
            Margin = new Thickness(0, 22, 0, 0),
            IsDefault = true
        };
        login.Click += async (_, _) => await LoginAsync();
        root.Children.Add(login);
        Content = root;
    }

    private async Task LoginAsync()
    {
        var authentication = await _database.AuthenticateAsync(_username.Text, _password.Password);
        if (authentication.Valid)
        {
            AuthenticatedUser = _username.Text.Trim();
            AuthenticatedRole = authentication.Role;
            DialogResult = true;
            return;
        }

        MessageBox.Show("اسم المستخدم أو كلمة المرور غير صحيحة.", "فشل تسجيل الدخول",
            MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
