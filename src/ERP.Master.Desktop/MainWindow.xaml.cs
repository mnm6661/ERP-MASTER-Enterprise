using ERP.Master.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace ERP.Master.Desktop;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private DatabaseManager? _database;

    public MainWindow()
    {
        InitializeComponent();
        DateText.Text = DateTime.Now.ToString("dddd، yyyy/MM/dd");
        TransactionsGrid.ItemsSource = Array.Empty<TransactionRow>();
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var dataDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ERP-MASTER");
            _database = new DatabaseManager(Path.Combine(dataDirectory, "erp-master.db"));
            await _database.InitializeAsync();
            var customers = await _database.GetCustomersAsync(1);
            CustomerCount.Text = customers.Count.ToString("N0");
            DatabaseStatus.Text = "قاعدة البيانات: متصلة";
        }
        catch (Exception exception)
        {
            DatabaseStatus.Text = "قاعدة البيانات: خطأ في الاتصال";
            MessageBox.Show(exception.Message, "خطأ في تهيئة قاعدة البيانات",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Navigation_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button)
            return;

        if (button.Content?.ToString() == "لوحة التحكم")
            return;

        if (button.Content?.ToString() == "العملاء")
        {
            if (_database is null)
            {
                MessageBox.Show("قاعدة البيانات غير متاحة. أعد تشغيل التطبيق بعد حل مشكلة الاتصال.",
                    "تعذر فتح العملاء", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            new CustomersWindow(_database) { Owner = this }.ShowDialog();
            return;
        }

        MessageBox.Show($"وحدة «{button.Content}» لم تُنفذ بعد، لذلك لا يمكن تنفيذ عملياتها في هذه النسخة.",
            "الوحدة غير متاحة", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void QuickAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button)
            MessageBox.Show($"إجراء «{button.Content}» غير منفذ بعد. لا توجد عملية محفوظة أو بيانات تجريبية.",
                "الإجراء غير متاح", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}

public sealed record TransactionRow(string Date, string Description, string Amount, string Status);