using ERP.Master.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace ERP.Master.Desktop;

public sealed class CustomersWindow : Window
{
    private readonly DatabaseManager _database;
    private readonly DataGrid _grid = new();

    public CustomersWindow(DatabaseManager database)
    {
        _database = database;
        Title = "إدارة العملاء";
        Width = 820;
        Height = 560;
        MinWidth = 640;
        MinHeight = 420;
        FlowDirection = FlowDirection.RightToLeft;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var root = new DockPanel { Margin = new Thickness(20) };
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
        var addButton = new Button { Content = "إضافة عميل", Padding = new Thickness(18, 8, 18, 8) };
        addButton.Click += AddCustomer_Click;
        DockPanel.SetDock(addButton, Dock.Left);
        header.Children.Add(addButton);
        header.Children.Add(new TextBlock
        {
            Text = "العملاء المسجلون",
            FontSize = 20,
            FontWeight = FontWeights.Bold,
            VerticalAlignment = VerticalAlignment.Center
        });
        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);

        _grid.AutoGenerateColumns = false;
        _grid.IsReadOnly = true;
        _grid.CanUserAddRows = false;
        _grid.Columns.Add(new DataGridTextColumn
            { Header = "الاسم", Binding = new Binding(nameof(CustomerRecord.Name)), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
        _grid.Columns.Add(new DataGridTextColumn
            { Header = "رقم الهاتف", Binding = new Binding(nameof(CustomerRecord.Phone)), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        _grid.Columns.Add(new DataGridTextColumn
            { Header = "حد الائتمان (ر.س)", Binding = new Binding(nameof(CustomerRecord.CreditLimit)) { StringFormat = "N2" }, Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        root.Children.Add(_grid);
        Content = root;
        Loaded += async (_, _) => await LoadCustomersAsync();
    }

    private async Task LoadCustomersAsync()
    {
        try
        {
            _grid.ItemsSource = await _database.GetCustomersAsync(1);
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "تعذر تحميل العملاء", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void AddCustomer_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AddCustomerWindow { Owner = this };
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            await _database.AddCustomerAsync(1, dialog.CustomerName, dialog.Phone, dialog.CreditLimit);
            await LoadCustomersAsync();
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "تعذر حفظ العميل", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}

internal sealed class AddCustomerWindow : Window
{
    private readonly TextBox _name = new();
    private readonly TextBox _phone = new();
    private readonly TextBox _creditLimit = new() { Text = "0" };

    public string CustomerName => _name.Text;
    public string Phone => _phone.Text;
    public decimal CreditLimit { get; private set; }

    public AddCustomerWindow()
    {
        Title = "إضافة عميل";
        Width = 430;
        Height = 350;
        ResizeMode = ResizeMode.NoResize;
        FlowDirection = FlowDirection.RightToLeft;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var form = new StackPanel { Margin = new Thickness(22) };
        AddField(form, "اسم العميل *", _name);
        AddField(form, "رقم الهاتف", _phone);
        AddField(form, "حد الائتمان (ر.س)", _creditLimit);
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 18, 0, 0)
        };
        var save = new Button { Content = "حفظ", MinWidth = 95, Padding = new Thickness(12, 7, 12, 7), IsDefault = true };
        save.Click += Save_Click;
        var cancel = new Button { Content = "إلغاء", MinWidth = 95, Padding = new Thickness(12, 7, 12, 7), Margin = new Thickness(8, 0, 0, 0), IsCancel = true };
        buttons.Children.Add(save);
        buttons.Children.Add(cancel);
        form.Children.Add(buttons);
        Content = form;
    }

    private static void AddField(Panel panel, string label, TextBox input)
    {
        panel.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 7, 0, 4) });
        input.Height = 32;
        input.Padding = new Thickness(6);
        panel.Children.Add(input);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(CustomerName))
        {
            MessageBox.Show("يرجى إدخال اسم العميل.", "بيانات مطلوبة", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!decimal.TryParse(_creditLimit.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var creditLimit)
            && !decimal.TryParse(_creditLimit.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out creditLimit))
        {
            MessageBox.Show("أدخل حد ائتمان رقميًا صحيحًا.", "قيمة غير صحيحة", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (creditLimit < 0)
        {
            MessageBox.Show("حد الائتمان لا يمكن أن يكون سالبًا.", "قيمة غير صحيحة", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        CreditLimit = creditLimit;
        DialogResult = true;
    }
}
