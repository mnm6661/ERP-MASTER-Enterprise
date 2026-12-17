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
