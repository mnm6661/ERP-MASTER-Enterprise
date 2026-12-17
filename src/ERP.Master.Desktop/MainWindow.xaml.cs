using ERP.Master.Data;
using Microsoft.Win32;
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
    private readonly string _authenticatedUser;
    private readonly string _authenticatedRole;
    private bool IsAdmin => string.Equals(_authenticatedRole, "Admin", StringComparison.OrdinalIgnoreCase);

    public MainWindow(string authenticatedUser = "admin", string authenticatedRole = "Admin")
    {
        _authenticatedUser = authenticatedUser;
        _authenticatedRole = authenticatedRole;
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
            await RefreshDashboardAsync();
            DatabaseStatus.Text = "قاعدة البيانات: متصلة";
        }
        catch (Exception exception)
        {
            DatabaseStatus.Text = "قاعدة البيانات: خطأ في الاتصال";
            MessageBox.Show(exception.Message, "خطأ في تهيئة قاعدة البيانات",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void Navigation_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button)
            return;

        if (button.Content?.ToString() == "لوحة التحكم")
            return;

        if (button.Content?.ToString() == "المبيعات")
        {
            if (_database is not null)
            {
                new SalesInvoiceWindow(_database) { Owner = this }.ShowDialog();
                await RefreshDashboardAsync();
            }
            return;
        }

        if (button.Content?.ToString() == "المخزون")
        {
            if (_database is not null)
            {
                new ProductsWindow(_database) { Owner = this }.ShowDialog();
                await RefreshDashboardAsync();
            }
            return;
        }

        if (button.Content?.ToString() == "العملاء")
        {
            if (_database is null)
            {
                MessageBox.Show("قاعدة البيانات غير متاحة. أعد تشغيل التطبيق بعد حل مشكلة الاتصال.",
                    "تعذر فتح العملاء", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            new CustomersWindow(_database) { Owner = this }.ShowDialog();
            await RefreshDashboardAsync();
            return;
        }

        if (button.Content?.ToString() == "المشتريات")
        {
            if (_database is not null)
            {
                new PurchaseInvoiceWindow(_database) { Owner = this }.ShowDialog();
                await RefreshDashboardAsync();
            }
            return;
        }

        if (button.Content?.ToString() == "الموردون")
        {
            if (_database is not null)
            {
                new SuppliersWindow(_database) { Owner = this }.ShowDialog();
                await RefreshDashboardAsync();
            }
            return;
        }

        if (button.Content?.ToString() == "المحاسبة")
        {
            if (!IsAdmin)
            {
                MessageBox.Show("يتطلب عرض المحاسبة صلاحية مدير.", "صلاحية غير كافية",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (_database is not null)
            {
                new AccountingWindow(_database) { Owner = this }.ShowDialog();
            }
            return;
        }

        MessageBox.Show($"وحدة «{button.Content}» لم تُنفذ بعد، لذلك لا يمكن تنفيذ عملياتها في هذه النسخة.",
            "الوحدة غير متاحة", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private async void QuickAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button)
            return;

        if (button.Content?.ToString() == "فاتورة مبيعات")
        {
            if (_database is not null)
            {
                new SalesInvoiceWindow(_database) { Owner = this }.ShowDialog();
                await RefreshDashboardAsync();
            }
            return;
        }

        if (button.Content?.ToString() == "فاتورة مشتريات")
        {
            if (_database is not null)
            {
                new PurchaseInvoiceWindow(_database) { Owner = this }.ShowDialog();
                await RefreshDashboardAsync();
            }
            return;
        }

        if (button.Content?.ToString() == "نسخة احتياطية")
        {
            if (_database is null) return;
            var saveDialog = new SaveFileDialog
            {
                Title = "حفظ نسخة احتياطية",
                Filter = "ERP MASTER database backup (*.db)|*.db",
                FileName = $"ERP-MASTER-{DateTime.Now:yyyyMMdd-HHmmss}.db",
                AddExtension = true
            };
            if (saveDialog.ShowDialog(this) != true) return;
            try
            {
                await _database.CreateBackupAsync(saveDialog.FileName);
                MessageBox.Show($"تم إنشاء النسخة الاحتياطية:\n{saveDialog.FileName}",
                    "اكتمل النسخ الاحتياطي", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception exception)
            {
                MessageBox.Show(exception.Message, "فشل النسخ الاحتياطي", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            return;
        }

        if (button.Content?.ToString() == "استعادة نسخة")
        {
            if (!IsAdmin)
            {
                MessageBox.Show("استعادة النسخة الاحتياطية متاحة للمديرين فقط.", "صلاحية غير كافية",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (_database is null) return;
            var openDialog = new OpenFileDialog
            {
                Title = "اختيار نسخة ERP MASTER للاستعادة",
                Filter = "ERP MASTER database backup (*.db)|*.db",
                CheckFileExists = true
            };
            if (openDialog.ShowDialog(this) != true) return;
            if (MessageBox.Show("ستحل النسخة المختارة محل بيانات الشركة الحالية. هل تريد المتابعة؟",
                    "تأكيد استعادة البيانات", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            try
            {
                var dataDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ERP-MASTER");
                var safetyBackup = Path.Combine(dataDirectory, $"قبل-الاستعادة-{DateTime.Now:yyyyMMdd-HHmmss}.db");
                await _database.CreateBackupAsync(safetyBackup);
                await _database.RestoreBackupAsync(openDialog.FileName);
                await RefreshDashboardAsync();
                MessageBox.Show($"تمت الاستعادة. حُفظت نسخة أمان سابقة في:\n{safetyBackup}",
                    "اكتملت الاستعادة", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception exception)
            {
                MessageBox.Show(exception.Message, "فشلت استعادة البيانات", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            return;
        }

        MessageBox.Show($"إجراء «{button.Content}» لم يُنفذ بعد.",
            "الإجراء غير متاح", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private async Task RefreshDashboardAsync()
    {
        if (_database is null) return;
        var customers = await _database.GetCustomersAsync(1);
        CustomerCount.Text = customers.Count.ToString("N0");
        SalesTotal.Text = (await _database.GetSalesTotalAsync(1)).ToString("N2");
        InventoryValue.Text = (await _database.GetInventoryValueAsync(1)).ToString("N2");
    }
}

public sealed record TransactionRow(string Date, string Description, string Amount, string Status);