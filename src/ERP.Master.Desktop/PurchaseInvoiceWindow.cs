using ERP.Master.Data;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace ERP.Master.Desktop;

public sealed class PurchaseInvoiceWindow : Window
{
    private readonly DatabaseManager _database;
    private readonly ComboBox _supplier = new() { MinWidth = 260, DisplayMemberPath = nameof(SupplierRecord.Name) };
    private readonly ComboBox _product = new() { MinWidth = 260, DisplayMemberPath = nameof(ProductRecord.Name) };
    private readonly TextBox _quantity = new() { Text = "1", Width = 90, Margin = new Thickness(8, 0, 0, 0) };
    private readonly TextBox _unitCost = new() { Text = "0", Width = 110, Margin = new Thickness(8, 0, 0, 0) };
    private readonly ObservableCollection<PurchaseLineRow> _lines = new();
    private readonly TextBlock _total = new() { FontSize = 16, FontWeight = FontWeights.Bold };

    public PurchaseInvoiceWindow(DatabaseManager database)
    {
        _database = database;
        Title = "فاتورة مشتريات";
        Width = 900;
        Height = 600;
        FlowDirection = FlowDirection.RightToLeft;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var root = new DockPanel { Margin = new Thickness(20) };
        var header = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        header.Children.Add(new TextBlock { Text = "إنشاء فاتورة مشتريات", FontSize = 21, FontWeight = FontWeights.Bold });
        var supplierRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 8) };
        supplierRow.Children.Add(new TextBlock { Text = "المورد:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        supplierRow.Children.Add(_supplier);
        header.Children.Add(supplierRow);
        var productRow = new StackPanel { Orientation = Orientation.Horizontal };
        productRow.Children.Add(new TextBlock { Text = "الصنف:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        productRow.Children.Add(_product);
        productRow.Children.Add(new TextBlock { Text = "الكمية:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 8, 0) });
        productRow.Children.Add(_quantity);
        productRow.Children.Add(new TextBlock { Text = "تكلفة الوحدة:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 8, 0) });
        productRow.Children.Add(_unitCost);
        var add = new Button { Content = "إضافة", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(8, 0, 0, 0) };
        add.Click += AddLine_Click;
        productRow.Children.Add(add);
        header.Children.Add(productRow);
        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);

        var footer = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        var post = new Button { Content = "حفظ وترحيل فاتورة المشتريات", Padding = new Thickness(16, 8, 16, 8) };
        post.Click += Post_Click;
        DockPanel.SetDock(post, Dock.Left);
        footer.Children.Add(post);
        footer.Children.Add(_total);
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);

        var grid = new DataGrid { AutoGenerateColumns = false, IsReadOnly = true, ItemsSource = _lines };
        grid.Columns.Add(new DataGridTextColumn { Header = "الصنف", Binding = new Binding(nameof(PurchaseLineRow.Name)), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
        grid.Columns.Add(new DataGridTextColumn { Header = "الكمية", Binding = new Binding(nameof(PurchaseLineRow.Quantity)), Width = 100 });
        grid.Columns.Add(new DataGridTextColumn { Header = "تكلفة الوحدة", Binding = new Binding(nameof(PurchaseLineRow.UnitCost)) { StringFormat = "N2" }, Width = 130 });
        grid.Columns.Add(new DataGridTextColumn { Header = "الإجمالي", Binding = new Binding(nameof(PurchaseLineRow.Total)) { StringFormat = "N2" }, Width = 140 });
        root.Children.Add(grid);
        Content = root;
        Loaded += async (_, _) => await LoadAsync();
        UpdateTotal();
    }

    private async Task LoadAsync()
    {
        try
        {
            _supplier.ItemsSource = await _database.GetSuppliersAsync(1);
            _product.ItemsSource = await _database.GetProductsAsync(1);
            if (_supplier.Items.Count > 0) _supplier.SelectedIndex = 0;
            if (_product.Items.Count > 0) _product.SelectedIndex = 0;
        }
        catch (Exception exception) { MessageBox.Show(exception.Message, "تعذر تحميل بيانات المشتريات"); }
    }

    private void AddLine_Click(object sender, RoutedEventArgs e)
    {
        if (_product.SelectedItem is not ProductRecord product)
        {
            MessageBox.Show("أضف صنفًا إلى المخزون أولًا.", "لا توجد أصناف");
            return;
        }
        if (!decimal.TryParse(_quantity.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var quantity)
            && !decimal.TryParse(_quantity.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out quantity))
        {
            MessageBox.Show("أدخل كمية صحيحة.", "قيمة غير صحيحة");
            return;
        }
        if (quantity <= 0)
        {
            MessageBox.Show("الكمية يجب أن تكون أكبر من صفر.", "قيمة غير صحيحة");
            return;
        }
        if (!decimal.TryParse(_unitCost.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var unitCost)
            && !decimal.TryParse(_unitCost.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out unitCost))
        {
            MessageBox.Show("أدخل تكلفة وحدة صحيحة.", "قيمة غير صحيحة");
            return;
        }
        if (unitCost < 0)
        {
            MessageBox.Show("تكلفة الوحدة لا يمكن أن تكون سالبة.", "قيمة غير صحيحة");
            return;
        }
        _lines.Add(new PurchaseLineRow(product.Id, product.Name, quantity, unitCost));
        UpdateTotal();
    }

    private async void Post_Click(object sender, RoutedEventArgs e)
    {
        if (_supplier.SelectedItem is not SupplierRecord supplier)
        {
            MessageBox.Show("أضف موردًا واختره قبل الترحيل.", "لا يوجد مورد");
            return;
        }
        if (_lines.Count == 0)
        {
            MessageBox.Show("أضف صنفًا واحدًا على الأقل.", "الفاتورة فارغة");
            return;
        }
        var button = (Button)sender;
        button.IsEnabled = false;
        try
        {
            var result = await _database.PostPurchaseInvoiceAsync(1, 1, supplier.Id,
                _lines.Select(line => new PurchaseInvoiceLineRequest(line.ProductId, line.Quantity, line.UnitCost, 0.15m)).ToArray());
            MessageBox.Show($"تم ترحيل فاتورة المشتريات {result.Number}\nالإجمالي: {result.Total:N2} ر.س",
                "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "تعذر ترحيل فاتورة المشتريات",
                MessageBoxButton.OK, MessageBoxImage.Error);
            button.IsEnabled = true;
        }
    }

    private void UpdateTotal()
    {
        var net = _lines.Sum(line => decimal.Round(line.Quantity * line.UnitCost, 2));
        var vat = decimal.Round(net * 0.15m, 2);
        _total.Text = $"الصافي: {net:N2}   الضريبة: {vat:N2}   الإجمالي: {net + vat:N2} ر.س";
    }
}

public sealed record PurchaseLineRow(long ProductId, string Name, decimal Quantity, decimal UnitCost)
{
    public decimal Net => decimal.Round(Quantity * UnitCost, 2);
    public decimal Vat => decimal.Round(Net * 0.15m, 2);
    public decimal Total => Net + Vat;
}
