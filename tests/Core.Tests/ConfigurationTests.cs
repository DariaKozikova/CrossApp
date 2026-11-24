namespace Core.Tests;

using System.Text.Json;
using Core.Configuration;
using Core.Domain;
using Core.Storage;
using Xunit;

public sealed class ConfigurationTests
{
    [Fact]
    public void StorageOptions_Defaults_AreConfigured()
    {
        var options = new StorageOptions();

        Assert.Equal("data", options.DataPath);
        Assert.Equal("orders.json", options.FileName);
    }

    [Fact]
    public void StorageOptions_ResolveFullPath_CombinesWithBaseDir()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"crossapp_cfg_{Guid.NewGuid():N}");
        try
        {
            var options = new StorageOptions { DataPath = "custom_data", FileName = "custom_orders.json" };
            var fullPath = options.ResolveFullPath(tempDir);

            Assert.Equal(Path.GetFullPath(Path.Combine(tempDir, "custom_data", "custom_orders.json")), fullPath);
            Assert.True(Directory.Exists(Path.Combine(tempDir, "custom_data")));
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void StorageOptions_ResolveFullPath_WhenPathIsRooted_PreservesRootedPath()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"crossapp_rooted_{Guid.NewGuid():N}");
        try
        {
            var options = new StorageOptions { DataPath = tempDir, FileName = "test.json" };
            var fullPath = options.ResolveFullPath(AppContext.BaseDirectory);

            Assert.Equal(Path.Combine(tempDir, "test.json"), fullPath);
            Assert.True(Directory.Exists(tempDir));
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void FileOrderStore_WritesAtomicJson_AndPreservesCyrillic()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"crossapp_store_{Guid.NewGuid():N}");
        var filePath = Path.Combine(tempDir, "orders.json");

        try
        {
            var store = new FileOrderStore(filePath);
            var order = Order.Create("ORD-CYR-1", "CUST-01");
            order.AddLine("P-1", "Кабель та конектор", 150m, 2);
            store.Add(order);

            Assert.True(File.Exists(filePath));
            Assert.False(File.Exists(filePath + ".tmp"));

            var jsonContent = File.ReadAllText(filePath);
            Assert.Contains("Кабель та конектор", jsonContent);
            Assert.DoesNotContain(@"\u04", jsonContent);

            var readStore = new FileOrderStore(filePath);
            var loaded = readStore.GetById("ORD-CYR-1");
            Assert.NotNull(loaded);
            Assert.Equal("Кабель та конектор", loaded.Lines[0].Name);
            Assert.Equal(order.CreatedAt, loaded.CreatedAt);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }
}
