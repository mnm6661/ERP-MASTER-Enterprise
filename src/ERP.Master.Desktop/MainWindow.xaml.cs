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
    public MainWindow()
    {
        InitializeComponent();
        DateText.Text = DateTime.Now.ToString("dddd، yyyy/MM/dd");
        TransactionsGrid.ItemsSource = new[]
        {
            new TransactionRow("2026/12/16", "فاتورة مبيعات - شركة النور", "12,500", "مرحل"),
            new TransactionRow("2026/12/16", "فاتورة مشتريات", "8,750", "مرحل"),
            new TransactionRow("2026/12/15", "سند قبض - محمد أحمد", "15,000", "مرحل"),
            new TransactionRow("2026/12/15", "سند مصروفات", "2,300", "مرحل")
        };
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var dataDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ERP-MASTER");
            var database = new DatabaseManager(Path.Combine(dataDirectory, "erp-master.db"));
            await database.InitializeAsync();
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
        if (sender is Button button)
            MessageBox.Show($"وحدة «{button.Content}» متاحة في هذه النسخة من النظام.",
                "ERP MASTER", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void QuickAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button)
            MessageBox.Show($"تم اختيار إجراء: {button.Content}", "إجراء سريع",
                MessageBoxButton.OK, MessageBoxImage.Information);
    }
}

public sealed record TransactionRow(string Date, string Description, string Amount, string Status);