using System.Text.Json;

namespace MyHttpServer.Tests;

[TestClass]
public class DatabaseSettingsTests
{
    [TestMethod]
    public void Settings_Database_HasDefaultConnectionString()
    {
        var s = new Settings();

        StringAssert.Contains(s.Database.ConnectionString, "Host=");
    }

    [TestMethod]
    public void Settings_DatabaseSection_IsReadFromJson()
    {
        const string json = """{ "Database": { "ConnectionString": "Host=db;Database=x" } }""";

        var s = JsonSerializer.Deserialize<Settings>(json)!;

        Assert.AreEqual("Host=db;Database=x", s.Database.ConnectionString);
    }

    [TestMethod]
    public void Settings_WithoutDatabaseSection_KeepsDefault()
    {
        var s = JsonSerializer.Deserialize<Settings>("{}")!;

        Assert.IsFalse(string.IsNullOrWhiteSpace(s.Database.ConnectionString));
    }
}
