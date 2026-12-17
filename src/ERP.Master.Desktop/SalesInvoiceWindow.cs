using ERP.Master.Data;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace ERP.Master.Desktop;

public sealed class SalesInvoiceWindow : Window
{
    private readonly DatabaseManager _database;
    private readonly ComboBox _customer = new() { MinWidth = 250, DisplayMemberPath = nameof(CustomerRecord.Name) };
    private readonly ComboBox _product = new() { MinWidth = 250, DisplayMemberPath = nameof(ProductRecord.Name) };
    private readonly TextBox _quantity = new() { Text = "1", Width = 90, Margin = new Thickness(8, 0, 0, 0) };
    private readonly ObservableCollection<InvoiceLineRow> _lines = new();
    private readonly TextBlock _totalText = new() { FontSize = 17, FontWeight = FontWeights.Bold };

    public SalesInvoiceWindow(DatabaseManager database)
    {
        _database = database;
        Title = "فاتورة مبيعات";
        Width = 940;
        Height = 620;
        MinWidth = 760;
        MinHeight = 480;
        FlowDirection = FlowDirection.RightToLeft;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var root = new DockPanel { Margin = new Thickness(20) };
        var header = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
        header.Children.Add(new TextBlock { Text = "إنشاء فاتورة مبيعات", FontSize = 21, FontWeight = FontWeights.Bold });
        var customerRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 8) };
        customerRow.Children.Add(new TextBlock { Text = "العميل:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        customerRow.Children.Add(_customer);
        header.Children.Add(customerRow);

        var productRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        productRow.Children.Add(new TextBlock { Text = "الصنف:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        productRow.Children.Add(_product);
        productRow.Children.Add(new TextBlock { Text = "الكمية:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 8, 0) });
        productRow.Children.Add(_quantity);
        var addLine = new Button { Content = "إضافة للفاتورة", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(8, 0, 0, 0) };
        addLine.Click += AddLine_Click;
        productRow.Children.Add(addLine);
        header.Children.Add(productRow);
        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);

        var footer = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        var post = new Button { Content = "حفظ وترحيل الفاتورة", Padding = new Thickness(18, 9, 18, 9), MinWidth = 160 };
        post.Click += PostInvoice_Click;
        DockPanel.SetDock(post, Dock.Left);
        footer.Children.Add(post);
        footer.Children.Add(_totalText);
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);

        var grid = new DataGrid { AutoGenerateColumns = false, IsReadOnly = true, CanUserAddRows = false, ItemsSource = _lines };
        grid.Columns.Add(new DataGridTextColumn { Header = "الصنف", Binding = new Binding(nameof(InvoiceLineRow.Name)), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
        grid.Columns.Add(new DataGridTextColumn { Header = "الكمية", Binding = new Binding(nameof(InvoiceLineRow.Quantity)), Width = 100 });
        grid.Columns.Add(new DataGridTextColumn { Header = "السعر", Binding = new Binding(nameof(InvoiceLineRow.UnitPrice)) { StringFormat = "N2" }, Width = 130 });
        grid.Columns.Add(new DataGridTextColumn { Header = "الضريبة", Binding = new Binding(nameof(InvoiceLineRow.Vat)) { StringFormat = "N2" }, Width = 130 });
        grid.Columns.Add(new DataGridTextColumn { Header = "الإجمالي", Binding = new Binding(nameof(InvoiceLineRow.Total)) { StringFormat = "N2" }, Width = 140 });
        root.Children.Add(grid);

        Content = root;
        Loaded += async (_, _) => await LoadOptionsAsync();
        UpdateTotal();
    }

    private async Task LoadOptionsAsync()
    {
        try
        {
            _customer.ItemsSource = await _database.GetCustomersAsync(1);
            _product.ItemsSource = await _database.GetProductsAsync(1);
            if (_customer.Items.Count > 0) _customer.SelectedIndex = 0;
            if (_product.Items.Count > 0) _product.SelectedIndex = 0;
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "تعذر تحميل بيانات الفاتورة", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void AddLine_Click(object sender, RoutedEventArgs e)
    {
        if (_product.SelectedItem is not ProductRecord product)
        {
            MessageBox.Show("أضف صنفًا ورصيدًا افتتاحيًا من شاشة المخزون أولًا.",
                "لا توجد أصناف", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (!decimal.TryParse(_quantity.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var quantity)
            && !decimal.TryParse(_quantity.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out quantity))
        {
            MessageBox.Show("أدخل كمية رقمية صحيحة.", "كمية غير صحيحة", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (quantity <= 0)
        {
            MessageBox.Show("يجب أن تكون الكمية أكبر من صفر.", "كمية غير صحيحة", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _lines.Add(new InvoiceLineRow(product.Id, product.Name, quantity, product.UnitPrice,
            decimal.Round(quantity * product.UnitPrice * VatCalculatorRate, 2)));
        UpdateTotal();
    }

    private async void PostInvoice_Click(object sender, RoutedEventArgs e)
    {
        if (_customer.SelectedItem is not CustomerRecord customer)
        {
            MessageBox.Show("أضف عميلًا واختره قبل حفظ الفاتورة.", "لا يوجد عميل", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (_lines.Count == 0)
        {
            MessageBox.Show("أضف صنفًا واحدًا على الأقل إلى الفاتورة.", "الفاتورة فارغة", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var button = (Button)sender;
        button.IsEnabled = false;
        try
        {
            var result = await _database.PostSalesInvoiceAsync(1, 1, customer.Id,
                _lines.Select(line => new SalesInvoiceLineRequest(line.ProductId, line.Quantity, line.UnitPrice, VatCalculatorRate)).ToArray());
            MessageBox.Show($"تم حفظ وترحيل الفاتورة {result.Number}\nالإجمالي شامل الضريبة: {result.Total:N2} ر.س",
                "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "تعذر ترحيل الفاتورة", MessageBoxButton.OK, MessageBoxImage.Error);
            button.IsEnabled = true;
        }
    }

    private void UpdateTotal()
    {
        var net = _lines.Sum(line => decimal.Round(line.Quantity * line.UnitPrice, 2));
        var vat = _lines.Sum(line => line.Vat);
        _totalText.Text = $"الصافي: {net:N2}   الضريبة 15%: {vat:N2}   الإجمالي: {net + vat:N2} ر.س";
    }

    private const decimal VatCalculatorRate = 0.15m;
}

public sealed record InvoiceLineRow(long ProductId, string Name, decimal Quantity, decimal UnitPrice, decimal Vat)
{
    public decimal Total => decimal.Round(Quantity * UnitPrice, 2) + Vat;
}
