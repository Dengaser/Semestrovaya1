using System.Text.Json;

namespace MyHttpServer.Tests;

[TestClass]
public class SettingsTests
{
    private Settings _original = new();

    [TestInitialize]
    public void Init() => _original = Settings.Current;

    [TestCleanup]
    public void Cleanup() => Settings.Current = _original;

    [TestMethod]
    public void Settings_Defaults_AreFilled()
    {
        var s = new Settings();

        Assert.AreEqual("8888", s.Server.Port);
        Assert.AreEqual("127.0.0.1", s.Server.Host);
        Assert.AreEqual("", s.Server.Path);
        Assert.AreEqual("smtp.yandex.ru", s.Smtp.Host);
        Assert.AreEqual(465, s.Smtp.Port);
        Assert.IsTrue(s.Smtp.EnableSsl);
        Assert.AreEqual("", s.Homework.Group);
        Assert.AreEqual("", s.Homework.FullName);
        Assert.AreEqual("", s.Homework.ProjectPath);
    }

    [TestMethod]
    public void Current_IsNeverNull_AndCanBeReplaced()
    {
        Assert.IsNotNull(Settings.Current);

        var replacement = new Settings();
        Settings.Current = replacement;

        Assert.AreSame(replacement, Settings.Current);
    }

    [TestMethod]
    public void Settings_DeserializeFromSettingsJsonFormat()
    {
        const string json = """
        {
          "Server":   { "Port": "9999", "Host": "127.0.0.1", "Path": "connection/" },
          "Smtp":     { "Host": "smtp.test", "Port": 465, "EnableSsl": false, "User": "u", "Password": "p", "From": "f@t.ru" },
          "Homework": { "Group": "11-541", "FullName": "Иванов", "ProjectPath": "proj" }
        }
        """;

        var s = JsonSerializer.Deserialize<Settings>(json)!;

        Assert.AreEqual("9999", s.Server.Port);
        Assert.AreEqual("connection/", s.Server.Path);
        Assert.AreEqual("smtp.test", s.Smtp.Host);
        Assert.IsFalse(s.Smtp.EnableSsl);
        Assert.AreEqual("f@t.ru", s.Smtp.From);
        Assert.AreEqual("11-541", s.Homework.Group);
        Assert.AreEqual("proj", s.Homework.ProjectPath);
    }

    [TestMethod]
    public void Settings_MissingSections_KeepDefaults()
    {
        var s = JsonSerializer.Deserialize<Settings>("{}")!;

        Assert.AreEqual("8888", s.Server.Port);
        Assert.AreEqual(465, s.Smtp.Port);
    }
}
