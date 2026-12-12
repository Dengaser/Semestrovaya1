using System.Net;
using MyHttpServer.Framework.Handlers;
using MyHttpServer.Tests.TestSupport;

namespace MyHttpServer.Tests;

[TestClass]
public class StaticFileHandlerTests : HttpTestBase
{
    // Последователь, который запоминает, что его вызвали
    private sealed class RecordingHandler : Handler
    {
        public bool Called { get; private set; }

        public override Task HandleRequestAsync(HttpListenerContext context)
        {
            Called = true;
            context.Response.StatusCode = 418;
            context.Response.Close();
            return Task.CompletedTask;
        }
    }

    [TestMethod]
    public async Task HandleRequestAsync_ExistingFile_ReturnsContent()
    {
        WriteFile("static/hello.html", "<h2>Hello</h2>");

        var response = await RunHandlerAsync(new StaticFileHandler(), "GET", "/hello.html");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("<h2>Hello</h2>", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    [DataRow("a.html", "text/html")]
    [DataRow("a.css", "text/css")]
    [DataRow("a.js", "application/javascript")]
    [DataRow("a.png", "image/png")]
    [DataRow("a.jpg", "image/jpeg")]
    [DataRow("a.jpeg", "image/jpeg")]
    [DataRow("a.gif", "image/gif")]
    [DataRow("a.svg", "image/svg+xml")]
    [DataRow("a.webp", "image/webp")]
    [DataRow("a.ico", "image/x-icon")]
    [DataRow("a.woff", "font/woff")]
    [DataRow("a.woff2", "font/woff2")]
    [DataRow("a.ttf", "font/ttf")]
    [DataRow("a.xyz", "application/octet-stream")]
    public async Task HandleRequestAsync_SetsContentTypeByExtension(string fileName, string expectedMediaType)
    {
        WriteFile("static/" + fileName, "x");

        var response = await RunHandlerAsync(new StaticFileHandler(), "GET", "/" + fileName);

        Assert.AreEqual(expectedMediaType, response.Content.Headers.ContentType?.MediaType);
    }

    [TestMethod]
    public async Task HandleRequestAsync_UppercaseExtension_IsRecognized()
    {
        WriteFile("static/STYLE.CSS", "x");

        var response = await RunHandlerAsync(new StaticFileHandler(), "GET", "/STYLE.CSS");

        Assert.AreEqual("text/css", response.Content.Headers.ContentType?.MediaType);
    }

    [TestMethod]
    public async Task HandleRequestAsync_PathWithoutExtension_AppendsHtml()
    {
        WriteFile("static/page.html", "page");

        var response = await RunHandlerAsync(new StaticFileHandler(), "GET", "/page");

        Assert.AreEqual("page", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task HandleRequestAsync_Root_ServesSteamLoginPage()
    {
        WriteFile("static/SteamLogin/Steam.html", "steam");

        var response = await RunHandlerAsync(new StaticFileHandler(), "GET", "/");

        Assert.AreEqual("steam", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task Constructor_BasePathWithTrailingSlash_IsStrippedFromRequestPath()
    {
        WriteFile("static/hello.html", "hello");

        var response = await RunHandlerAsync(new StaticFileHandler("/connection/"), "GET", "/connection/hello.html");

        Assert.AreEqual("hello", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task HandleRequestAsync_UrlEncodedSpaces_AreDecoded()
    {
        WriteFile("static/Login Form/login.html", "form");

        var response = await RunHandlerAsync(new StaticFileHandler(), "GET", "/Login%20Form/login.html");

        Assert.AreEqual("form", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task HandleRequestAsync_FileFoundByPathTail_InNestedFolder()
    {
        WriteFile("static/css/deep/main.css", "deep");

        var response = await RunHandlerAsync(new StaticFileHandler(), "GET", "/deep/main.css");

        Assert.AreEqual("deep", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task HandleRequestAsync_FileFoundByNameOnly_WhenFolderDiffers()
    {
        WriteFile("static/img/logo.png", "png");

        var response = await RunHandlerAsync(new StaticFileHandler(), "GET", "/other/logo.png");

        Assert.AreEqual("png", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task HandleRequestAsync_FileNotFound_CallsSuccessor()
    {
        Directory.CreateDirectory(Path.Combine(WorkDir, "static"));
        var successor = new RecordingHandler();
        var handler = new StaticFileHandler { Successor = successor };

        var response = await RunHandlerAsync(handler, "GET", "/nope.html");

        Assert.IsTrue(successor.Called);
        Assert.AreEqual(418, (int)response.StatusCode);
    }

    [TestMethod]
    public async Task HandleRequestAsync_FileNotFound_WithoutSuccessor_Returns404()
    {
        Directory.CreateDirectory(Path.Combine(WorkDir, "static"));

        var response = await RunHandlerAsync(new StaticFileHandler(), "GET", "/nope.html");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task HandleRequestAsync_StaticFolderMissing_Returns404()
    {
        var response = await RunHandlerAsync(new StaticFileHandler(), "GET", "/anything.html");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public void Successor_ByDefaultIsNull_AndCanBeAssigned()
    {
        var handler = new StaticFileHandler();
        Assert.IsNull(handler.Successor);

        var next = new RecordingHandler();
        handler.Successor = next;

        Assert.AreSame(next, handler.Successor);
    }
}
