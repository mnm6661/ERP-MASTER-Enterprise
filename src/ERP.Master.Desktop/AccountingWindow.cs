using ERP.Master.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace ERP.Master.Desktop;

public sealed class AccountingWindow : Window
{
    private readonly DatabaseManager _database;
    private readonly DataGrid _grid = new();

    public AccountingWindow(DatabaseManager database)
    {
        _database = database;
        Title = "المحاسبة - ميزان المراجعة";
        Width = 900;
        Height = 600;
        FlowDirection = FlowDirection.RightToLeft;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var root = new DockPanel { Margin = new Thickness(20) };
        root.Children.Add(new TextBlock
        {
            Text = "ميزان المراجعة",
            FontSize = 21,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 12)
        });
        _grid.AutoGenerateColumns = false;
        _grid.IsReadOnly = true;
        _grid.Columns.Add(new DataGridTextColumn { Header = "رمز الحساب", Binding = new Binding(nameof(TrialBalanceRecord.Code)), Width = 120 });
        _grid.Columns.Add(new DataGridTextColumn { Header = "الحساب", Binding = new Binding(nameof(TrialBalanceRecord.Name)), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
        _grid.Columns.Add(new DataGridTextColumn { Header = "مدين", Binding = new Binding(nameof(TrialBalanceRecord.Debit)) { StringFormat = "N2" }, Width = 150 });
        _grid.Columns.Add(new DataGridTextColumn { Header = "دائن", Binding = new Binding(nameof(TrialBalanceRecord.Credit)) { StringFormat = "N2" }, Width = 150 });
        root.Children.Add(_grid);
        Content = root;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try { _grid.ItemsSource = await _database.GetTrialBalanceAsync(1); }
        catch (Exception exception) { MessageBox.Show(exception.Message, "تعذر تحميل ميزان المراجعة"); }
    }
}
