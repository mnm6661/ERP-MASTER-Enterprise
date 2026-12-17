using ERP.Master.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace ERP.Master.Desktop;

public sealed class ProductsWindow : Window
{
    private readonly DatabaseManager _database;
    private readonly DataGrid _grid = new();

    public ProductsWindow(DatabaseManager database)
    {
        _database = database;
        Title = "الأصناف والمخزون";
        Width = 900;
        Height = 580;
        MinWidth = 680;
        MinHeight = 420;
        FlowDirection = FlowDirection.RightToLeft;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var root = new DockPanel { Margin = new Thickness(20) };
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
        var addButton = new Button { Content = "إضافة صنف", Padding = new Thickness(18, 8, 18, 8) };
        addButton.Click += AddProduct_Click;
        DockPanel.SetDock(addButton, Dock.Left);
        header.Children.Add(addButton);
        header.Children.Add(new TextBlock
        {
            Text = "الأصناف وأرصدة المخزون",
            FontSize = 20,
            FontWeight = FontWeights.Bold,
            VerticalAlignment = VerticalAlignment.Center
        });
        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);

        _grid.AutoGenerateColumns = false;
        _grid.IsReadOnly = true;
        _grid.CanUserAddRows = false;
        _grid.Columns.Add(new DataGridTextColumn { Header = "الرمز", Binding = new Binding(nameof(ProductRecord.Sku)), Width = 120 });
        _grid.Columns.Add(new DataGridTextColumn { Header = "اسم الصنف", Binding = new Binding(nameof(ProductRecord.Name)), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
        _grid.Columns.Add(new DataGridTextColumn { Header = "سعر البيع", Binding = new Binding(nameof(ProductRecord.UnitPrice)) { StringFormat = "N2" }, Width = 120 });
        _grid.Columns.Add(new DataGridTextColumn { Header = "التكلفة", Binding = new Binding(nameof(ProductRecord.Cost)) { StringFormat = "N2" }, Width = 120 });
        _grid.Columns.Add(new DataGridTextColumn { Header = "المتاح", Binding = new Binding(nameof(ProductRecord.Stock)) { StringFormat = "N2" }, Width = 120 });
        root.Children.Add(_grid);
        Content = root;
        Loaded += async (_, _) => await LoadProductsAsync();
    }

    private async Task LoadProductsAsync()
    {
        try { _grid.ItemsSource = await _database.GetProductsAsync(1); }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "تعذر تحميل الأصناف", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void AddProduct_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AddProductWindow { Owner = this };
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            await _database.AddProductAsync(1, 1, dialog.Sku, dialog.NameValue,
                dialog.UnitPrice, dialog.Cost, dialog.OpeningQuantity);
            await LoadProductsAsync();
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "تعذر حفظ الصنف", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}

internal sealed class AddProductWindow : Window
{
    private readonly TextBox _sku = new();
    private readonly TextBox _name = new();
    private readonly TextBox _price = new() { Text = "0" };
    private readonly TextBox _cost = new() { Text = "0" };
    private readonly TextBox _quantity = new() { Text = "0" };

    public string Sku => _sku.Text;
    public string NameValue => _name.Text;
    public decimal UnitPrice { get; private set; }
    public decimal Cost { get; private set; }
    public decimal OpeningQuantity { get; private set; }

    public AddProductWindow()
    {
        Title = "إضافة صنف";
        Width = 460;
        Height = 510;
        ResizeMode = ResizeMode.NoResize;
        FlowDirection = FlowDirection.RightToLeft;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var form = new StackPanel { Margin = new Thickness(22) };
        AddField(form, "رمز الصنف *", _sku);
        AddField(form, "اسم الصنف *", _name);
        AddField(form, "سعر البيع (ر.س)", _price);
        AddField(form, "تكلفة الوحدة (ر.س)", _cost);
        AddField(form, "رصيد افتتاحي", _quantity);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
        var save = new Button { Content = "حفظ الصنف", Padding = new Thickness(14, 7, 14, 7), IsDefault = true };
        save.Click += Save_Click;
        var cancel = new Button { Content = "إلغاء", Padding = new Thickness(14, 7, 14, 7), Margin = new Thickness(8, 0, 0, 0), IsCancel = true };
        actions.Children.Add(save);
        actions.Children.Add(cancel);
        form.Children.Add(actions);
        Content = form;
    }

    private static void AddField(Panel form, string label, TextBox input)
    {
        form.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 5, 0, 3) });
        input.Height = 30;
        input.Padding = new Thickness(6);
        form.Children.Add(input);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Sku) || string.IsNullOrWhiteSpace(NameValue))
        {
            MessageBox.Show("رمز الصنف واسمه مطلوبان.", "بيانات مطلوبة", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (!TryDecimal(_price, out var price) || !TryDecimal(_cost, out var cost) || !TryDecimal(_quantity, out var quantity)
            || price < 0 || cost < 0 || quantity < 0)
        {
            MessageBox.Show("أدخل أسعارًا وكميات موجبة أو صفرًا.", "قيمة غير صحيحة", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        UnitPrice = price;
        Cost = cost;
        OpeningQuantity = quantity;
        DialogResult = true;
    }

    private static bool TryDecimal(TextBox box, out decimal value) =>
        decimal.TryParse(box.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out value)
        || decimal.TryParse(box.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
}
