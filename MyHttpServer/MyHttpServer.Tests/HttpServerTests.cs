using System.Net;
using MyHttpServer.Framework.Core;
using MyHttpServer.Tests.TestSupport;

namespace MyHttpServer.Tests;

[TestClass]
public class HttpServerTests : HttpTestBase
{
    private string WriteSettings(int port) => WriteFile("settings.json",
        "{ \"Server\": { \"Port\": \"" + port + "\", \"Host\": \"127.0.0.1\", \"Path\": \"connection/\" } }");

    private static string Url(int port, string path) => $"http://127.0.0.1:{port}/connection/{path}";

    [TestMethod]
    public void Start_WithoutSettingsFile_DoesNotThrow()
    {
        var server = new HttpServer();

        server.Start();   // печатает ошибку в консоль и выходит
        server.Stop();    // сервер не запущен — тоже не должен падать
    }

    [TestMethod]
    public void Stop_WhenNeverStarted_DoesNothing()
    {
        new HttpServer().Stop();
    }

    [TestMethod]
    public void Start_LoadsSettingsIntoSettingsCurrent()
    {
        int port = TestHttpListener.GetFreePort();
        WriteSettings(port);
        var server = new HttpServer();

        try
        {
            server.Start();

            Assert.AreEqual(port.ToString(), Settings.Current.Server.Port);
            Assert.AreEqual("connection/", Settings.Current.Server.Path);
        }
        finally { server.Stop(); }
    }

    [TestMethod]
    public async Task Start_ServesStaticFilesUnderBasePath()
    {
        int port = TestHttpListener.GetFreePort();
        WriteSettings(port);
        WriteFile("static/hello.html", "<h2>Hello</h2>");
        var server = new HttpServer();

        try
        {
            server.Start();

            var response = await Http.Client.GetAsync(Url(port, "hello.html"));

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.AreEqual("<h2>Hello</h2>", await response.Content.ReadAsStringAsync());
        }
        finally { server.Stop(); }
    }

    [TestMethod]
    public async Task Start_ServesControllersBeforeStaticFiles()
    {
        int port = TestHttpListener.GetFreePort();
        WriteSettings(port);
        var server = new HttpServer();

        try
        {
            server.Start();

            var response = await Http.Client.GetAsync(Url(port, "auth/json"));

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.AreEqual("application/json", response.Content.Headers.ContentType?.MediaType);
        }
        finally { server.Stop(); }
    }

    [TestMethod]
    public async Task Start_UnknownPath_Returns404()
    {
        int port = TestHttpListener.GetFreePort();
        WriteSettings(port);
        Directory.CreateDirectory(Path.Combine(WorkDir, "static"));
        var server = new HttpServer();

        try
        {
            server.Start();

            var response = await Http.Client.GetAsync(Url(port, "nothing-here"));

            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        }
        finally { server.Stop(); }
    }

    [TestMethod]
    public async Task Stop_StopsAcceptingConnections()
    {
        int port = TestHttpListener.GetFreePort();
        WriteSettings(port);
        var server = new HttpServer();
        server.Start();

        server.Stop();

        await Assert.ThrowsExceptionAsync<HttpRequestException>(() => Http.Client.GetAsync(Url(port, "auth/json")));
    }
}
