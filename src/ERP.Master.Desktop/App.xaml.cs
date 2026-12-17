using ERP.Master.Data;
using System.IO;
using System.Windows;

namespace ERP.Master.Desktop;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var dataDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ERP-MASTER");
            var database = new DatabaseManager(Path.Combine(dataDirectory, "erp-master.db"));
            await database.InitializeAsync();

            var login = new LoginWindow(database);
            if (login.ShowDialog() != true)
            {
                Shutdown();
                return;
            }

            MainWindow = new MainWindow(login.AuthenticatedUser, login.AuthenticatedRole);
            MainWindow.Show();
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "خطأ في بدء التطبيق",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }
}
