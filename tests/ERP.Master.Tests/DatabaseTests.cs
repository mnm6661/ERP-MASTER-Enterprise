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
            if (File.Exists(tempPath)) File.Delete(tempPath);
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
        Directory.Delete(dir, true);
    }
}
