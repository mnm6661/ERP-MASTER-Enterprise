using ERP.Master.Data;

namespace ERP.Master.Tests;

public class DatabaseTests
{
    [Fact]
    public async Task Database_InitializesAndPersistsCompany()
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"erp-master-{Guid.NewGuid():N}.db");
        try
        {
            var database = new DatabaseManager(tempPath);
            await database.InitializeAsync();
            var count = await database.ExecuteScalarAsync("SELECT COUNT(*) FROM Companies");
            Assert.True(count >= 1);
        }
        finally
        {
            SQLiteCleanup(tempPath);
        }
    }

    [Fact]
    public async Task Database_CreatesUpgradeSafeDataDirectory()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"erp-master-{Guid.NewGuid():N}");
        var path = Path.Combine(dir, "erp.db");
        var database = new DatabaseManager(path);
        await database.InitializeAsync();
        Assert.True(File.Exists(path));
        SQLiteCleanup(path);
        Directory.Delete(dir, true);
    }

    [Fact]
    public async Task Customer_CanBeSavedAndLoadedFromCompanyDatabase()
    {
        var path = Path.Combine(Path.GetTempPath(), $"erp-master-{Guid.NewGuid():N}", "erp.db");
        var database = new DatabaseManager(path);
        await database.InitializeAsync();
        await database.AddCustomerAsync(1, "عميل اختبار", "0500000000", 500m);

        var customers = await database.GetCustomersAsync(1);
        var saved = Assert.Single(customers);
        Assert.Equal("عميل اختبار", saved.Name);
        Assert.Equal("0500000000", saved.Phone);
        Assert.Equal(500m, saved.CreditLimit);

        SQLiteCleanup(path);
        Directory.Delete(Path.GetDirectoryName(path)!, true);
    }

    [Fact]
    public async Task SalesInvoice_PostsVatBalancedJournalAndStockMovement()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"erp-master-{Guid.NewGuid():N}");
        var database = new DatabaseManager(Path.Combine(dir, "erp.db"));
        await database.InitializeAsync();
        await database.AddCustomerAsync(1, "عميل", "", 0m);
        await database.AddProductAsync(1, 1, "SKU-1", "صنف", 100m, 40m, 2.5m);
        var customer = Assert.Single(await database.GetCustomersAsync(1));
        var product = Assert.Single(await database.GetProductsAsync(1));

        var invoice = await database.PostSalesInvoiceAsync(1, 1, customer.Id,
            new[] { new SalesInvoiceLineRequest(product.Id, 1.25m, 100m, 0.15m) });

        Assert.Equal(125m, invoice.Net);
        Assert.Equal(18.75m, invoice.Vat);
        Assert.Equal(143.75m, invoice.Total);
        Assert.Equal(1, await database.ExecuteScalarAsync("SELECT COUNT(*) FROM SalesInvoices WHERE Posted=1"));
        Assert.Equal(7, await database.ExecuteScalarAsync("SELECT COUNT(*) FROM JournalLines"));
        Assert.Equal(0, await database.ExecuteScalarAsync("""
            SELECT COUNT(*) FROM (
                SELECT JournalEntryId, SUM(CAST(Debit AS REAL)) AS DebitTotal,
                       SUM(CAST(Credit AS REAL)) AS CreditTotal
                FROM JournalLines GROUP BY JournalEntryId
                HAVING ABS(DebitTotal - CreditTotal) > 0.001
            );
            """));
        var remaining = Assert.Single(await database.GetProductsAsync(1));
        Assert.Equal(1.25m, remaining.Stock);
        Assert.Equal(143.75m, await database.GetSalesTotalAsync(1));
        Assert.Equal(50m, await database.GetInventoryValueAsync(1));

        SQLiteCleanup(Path.Combine(dir, "erp.db"));
        Directory.Delete(dir, true);
    }

    [Fact]
    public async Task SalesInvoice_RejectsSaleAboveAvailableStock()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"erp-master-{Guid.NewGuid():N}");
        var database = new DatabaseManager(Path.Combine(dir, "erp.db"));
        await database.InitializeAsync();
        await database.AddCustomerAsync(1, "عميل", "", 0m);
        await database.AddProductAsync(1, 1, "SKU-1", "صنف", 100m, 40m, 1m);
        var customer = Assert.Single(await database.GetCustomersAsync(1));
        var product = Assert.Single(await database.GetProductsAsync(1));

        await Assert.ThrowsAsync<InvalidOperationException>(() => database.PostSalesInvoiceAsync(1, 1, customer.Id,
            new[] { new SalesInvoiceLineRequest(product.Id, 2m, 100m, 0.15m) }));

        Assert.Equal(0, await database.ExecuteScalarAsync("SELECT COUNT(*) FROM SalesInvoices"));
        SQLiteCleanup(Path.Combine(dir, "erp.db"));
        Directory.Delete(dir, true);
    }

    [Fact]
    public async Task PurchaseInvoice_PostsPayableVatAndInventory()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"erp-master-{Guid.NewGuid():N}");
        var database = new DatabaseManager(Path.Combine(dir, "erp.db"));
        await database.InitializeAsync();
        await database.AddSupplierAsync(1, "مورد اختبار", "0501111111");
        await database.AddProductAsync(1, 1, "SKU-P", "مشتريات", 150m, 50m, 0m);
        var supplier = Assert.Single(await database.GetSuppliersAsync(1));
        var product = Assert.Single(await database.GetProductsAsync(1));

        var invoice = await database.PostPurchaseInvoiceAsync(1, 1, supplier.Id,
            new[] { new PurchaseInvoiceLineRequest(product.Id, 10m, 50m, 0.15m) });

        Assert.Equal(500m, invoice.Net);
        Assert.Equal(75m, invoice.Vat);
        Assert.Equal(575m, invoice.Total);
        Assert.Equal(10m, Assert.Single(await database.GetProductsAsync(1)).Stock);
        Assert.Equal(0, await database.ExecuteScalarAsync("""
            SELECT COUNT(*) FROM (
                SELECT JournalEntryId,
                       SUM(CAST(Debit AS REAL)) AS DebitTotal,
                       SUM(CAST(Credit AS REAL)) AS CreditTotal
                FROM JournalLines
                GROUP BY JournalEntryId
                HAVING ABS(DebitTotal - CreditTotal) > 0.001
            );
            """));

        SQLiteCleanup(Path.Combine(dir, "erp.db"));
        Directory.Delete(dir, true);
    }

    [Fact]
    public async Task TrialBalance_IncludesBalancedPostedEntries()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"erp-master-{Guid.NewGuid():N}");
        var database = new DatabaseManager(Path.Combine(dir, "erp.db"));
        await database.InitializeAsync();
        await database.AddCustomerAsync(1, "عميل تقرير", "", 0m);
        await database.AddProductAsync(1, 1, "SKU-R", "تقرير", 100m, 40m, 2m);
        var customer = Assert.Single(await database.GetCustomersAsync(1));
        var product = Assert.Single(await database.GetProductsAsync(1));
        await database.PostSalesInvoiceAsync(1, 1, customer.Id,
            new[] { new SalesInvoiceLineRequest(product.Id, 1m, 100m, 0.15m) });

        var balance = await database.GetTrialBalanceAsync(1);
        Assert.NotEmpty(balance);
        Assert.True(balance.Sum(x => x.Debit) > 0m);
        Assert.True(Math.Abs(balance.Sum(x => x.Debit) - balance.Sum(x => x.Credit)) < 0.01m);

        SQLiteCleanup(Path.Combine(dir, "erp.db"));
        Directory.Delete(dir, true);
    }

    [Fact]
    public async Task InitialAdministratorsAndRepresentatives_CanAuthenticate()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"erp-master-{Guid.NewGuid():N}");
        var database = new DatabaseManager(Path.Combine(dir, "erp.db"));
        await database.InitializeAsync();

        Assert.True(await database.VerifyPasswordAsync("admin", "Admin@123"));
        Assert.True(await database.VerifyPasswordAsync("sales5", "Sales@123"));
        Assert.False(await database.VerifyPasswordAsync("admin", "wrong"));

        SQLiteCleanup(Path.Combine(dir, "erp.db"));
        Directory.Delete(dir, true);
    }

    [Fact]
    public async Task Backup_RestoresPersistentCompanyData()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"erp-master-{Guid.NewGuid():N}");
        var sourcePath = Path.Combine(dir, "source.db");
        var backupPath = Path.Combine(dir, "backup.db");
        var restoredPath = Path.Combine(dir, "restored.db");
        var source = new DatabaseManager(sourcePath);
        await source.InitializeAsync();
        await source.AddCustomerAsync(1, "نسخة محفوظة", "", 0m);
        await source.CreateBackupAsync(backupPath);

        var restored = new DatabaseManager(restoredPath);
        await restored.InitializeAsync();
        await restored.RestoreBackupAsync(backupPath);

        var customer = Assert.Single(await restored.GetCustomersAsync(1));
        Assert.Equal("نسخة محفوظة", customer.Name);
        foreach (var path in new[] { sourcePath, backupPath, restoredPath })
            SQLiteCleanup(path);
        Directory.Delete(dir, true);
    }

    private static void SQLiteCleanup(string path)
    {
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            var file = path + suffix;
            if (File.Exists(file))
            {
                try { File.Delete(file); }
                catch (IOException) { /* The host may keep a SQLite sidecar briefly locked. */ }
            }
        }
    }
}
