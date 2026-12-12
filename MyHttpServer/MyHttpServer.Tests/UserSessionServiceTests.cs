using MyHttpServer.Services.Authentication;
using MyHttpServer.Tests.TestSupport;

namespace MyHttpServer.Tests;

[TestClass]
public class UserSessionServiceTests
{
    private readonly ManualTimeProvider _time = new();

    private UserSessionService Create() => new(_time);

    [TestMethod]
    public void CreateSession_ReturnsNonEmptySessionId()
    {
        string sessionId = Create().CreateSession(1);

        Assert.IsFalse(string.IsNullOrWhiteSpace(sessionId));
    }

    [TestMethod]
    public void GetUserId_ActiveSession_ReturnsUserId()
    {
        var service = Create();
        string sessionId = service.CreateSession(42);

        Assert.AreEqual(42, service.GetUserId(sessionId));
    }

    [TestMethod]
    public void GetUserId_SessionJustBeforeExpiration_IsStillValid()
    {
        var service = Create();
        string sessionId = service.CreateSession(7);

        _time.Advance(TimeSpan.FromMinutes(29));

        Assert.AreEqual(7, service.GetUserId(sessionId));
    }

    [TestMethod]
    [DataRow((string?)null)]
    [DataRow("")]
    [DataRow("   ")]
    public void GetUserId_MissingSessionId_ReturnsNull(string? sessionId)
    {
        var service = Create();
        service.CreateSession(1);

        Assert.IsNull(service.GetUserId(sessionId));
    }

    [TestMethod]
    public void GetUserId_UnknownSessionId_ReturnsNull()
    {
        var service = Create();
        service.CreateSession(1);

        Assert.IsNull(service.GetUserId("unknown-session"));
    }

    [TestMethod]
    public void GetUserId_ExpiredSession_ReturnsNull()
    {
        var service = Create();
        string sessionId = service.CreateSession(1);

        _time.Advance(TimeSpan.FromMinutes(31));

        Assert.IsNull(service.GetUserId(sessionId));
    }

    [TestMethod]
    public void GetUserId_ExpiredSession_IsRemovedAndStaysInvalid()
    {
        var service = Create();
        string sessionId = service.CreateSession(1);
        _time.Advance(TimeSpan.FromMinutes(31));
        service.GetUserId(sessionId);   // здесь просроченный сеанс удаляется

        // Даже если часы «вернуть» назад, удалённый сеанс не оживает
        _time.Advance(TimeSpan.FromMinutes(-31));

        Assert.IsNull(service.GetUserId(sessionId));
    }

    [TestMethod]
    public void RemoveSession_ActiveSession_MakesItInvalid()
    {
        var service = Create();
        string sessionId = service.CreateSession(1);

        service.RemoveSession(sessionId);

        Assert.IsNull(service.GetUserId(sessionId));
    }

    [TestMethod]
    public void RemoveSession_DoesNotAffectOtherSessions()
    {
        var service = Create();
        string first = service.CreateSession(1);
        string second = service.CreateSession(2);

        service.RemoveSession(first);

        Assert.IsNull(service.GetUserId(first));
        Assert.AreEqual(2, service.GetUserId(second));
    }

    [TestMethod]
    [DataRow((string?)null)]
    [DataRow("")]
    [DataRow("no-such-session")]
    public void RemoveSession_MissingOrUnknownId_DoesNotThrow(string? sessionId)
    {
        Create().RemoveSession(sessionId);
    }

    [TestMethod]
    public void CreateSession_ManyCalls_ReturnsUniqueIds()
    {
        var service = Create();

        var ids = Enumerable.Range(0, 1000).Select(_ => service.CreateSession(1)).ToList();

        Assert.AreEqual(ids.Count, ids.Distinct().Count());
    }

    [TestMethod]
    public void CreateSession_ForDifferentUsers_KeepsSessionsSeparate()
    {
        var service = Create();

        string a = service.CreateSession(1);
        string b = service.CreateSession(2);

        Assert.AreEqual(1, service.GetUserId(a));
        Assert.AreEqual(2, service.GetUserId(b));
    }

    [TestMethod]
    public void Constructor_NullTimeProvider_Throws()
    {
        Assert.ThrowsException<ArgumentNullException>(() => new UserSessionService(null!));
    }
}
