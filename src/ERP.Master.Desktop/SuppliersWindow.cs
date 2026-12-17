using ERP.Master.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace ERP.Master.Desktop;

public sealed class SuppliersWindow : Window
{
    private readonly DatabaseManager _database;
    private readonly DataGrid _grid = new();

    public SuppliersWindow(DatabaseManager database)
    {
        _database = database;
        Title = "إدارة الموردين";
        Width = 760;
        Height = 520;
        FlowDirection = FlowDirection.RightToLeft;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var root = new DockPanel { Margin = new Thickness(20) };
        var add = new Button { Content = "إضافة مورد", Padding = new Thickness(18, 8, 18, 8) };
        add.Click += AddSupplier_Click;
        DockPanel.SetDock(add, Dock.Top);
        root.Children.Add(add);

        _grid.AutoGenerateColumns = false;
        _grid.IsReadOnly = true;
        _grid.Columns.Add(new DataGridTextColumn
            { Header = "اسم المورد", Binding = new Binding(nameof(SupplierRecord.Name)), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
        _grid.Columns.Add(new DataGridTextColumn
            { Header = "رقم الهاتف", Binding = new Binding(nameof(SupplierRecord.Phone)), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        root.Children.Add(_grid);
        Content = root;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try { _grid.ItemsSource = await _database.GetSuppliersAsync(1); }
        catch (Exception exception) { MessageBox.Show(exception.Message, "تعذر تحميل الموردين"); }
    }

    private async void AddSupplier_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AddSupplierDialog { Owner = this };
        if (dialog.ShowDialog() != true) return;
        try
        {
            await _database.AddSupplierAsync(1, dialog.SupplierName, dialog.Phone);
            await LoadAsync();
        }
        catch (Exception exception) { MessageBox.Show(exception.Message, "تعذر حفظ المورد"); }
    }
}

internal sealed class AddSupplierDialog : Window
{
    private readonly TextBox _name = new();
    private readonly TextBox _phone = new();
    public string SupplierName => _name.Text;
    public string Phone => _phone.Text;

    public AddSupplierDialog()
    {
        Title = "إضافة مورد";
        Width = 420;
        Height = 300;
        ResizeMode = ResizeMode.NoResize;
        FlowDirection = FlowDirection.RightToLeft;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var form = new StackPanel { Margin = new Thickness(22) };
        form.Children.Add(new TextBlock { Text = "اسم المورد *" });
        form.Children.Add(_name);
        form.Children.Add(new TextBlock { Text = "رقم الهاتف", Margin = new Thickness(0, 12, 0, 0) });
        form.Children.Add(_phone);
        var save = new Button { Content = "حفظ", Width = 100, Margin = new Thickness(0, 18, 0, 0), IsDefault = true };
        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(SupplierName))
            {
                MessageBox.Show("اسم المورد مطلوب.", "بيانات مطلوبة");
                return;
            }
            DialogResult = true;
        };
        form.Children.Add(save);
        Content = form;
    }
}
