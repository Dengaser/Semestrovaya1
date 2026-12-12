using System.Net;
using CustomHttpServer.Framework.HttpResponses;
using MyHttpServer.Framework.HttpResponses;
using MyHttpServer.Framework.Results;
using MyHttpServer.Tests.TestSupport;

namespace MyHttpServer.Tests;

[TestClass]
public class ResultTests : HttpTestBase
{
    // ---------- TextResult ----------

    [TestMethod]
    public async Task TextResult_ExecuteAsync_WritesTextWithDefaultStatus200()
    {
        var response = await RunResultAsync(new TextResult("Привет"));

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.AreEqual("Привет", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task TextResult_ExecuteAsync_UsesGivenStatusCode()
    {
        var response = await RunResultAsync(new TextResult("bad", 400));

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.AreEqual("bad", await response.Content.ReadAsStringAsync());
    }

    // ---------- FileResult ----------

    [TestMethod]
    public async Task FileResult_ExecuteAsync_ExistingFile_ReturnsContentWithDefaultHtmlType()
    {
        WriteFile("static/page.html", "<p>hi</p>");

        var response = await RunResultAsync(new FileResult("page.html"));

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.AreEqual("<p>hi</p>", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task FileResult_ExecuteAsync_UsesGivenContentType()
    {
        WriteFile("static/data.txt", "abc");

        var response = await RunResultAsync(new FileResult("data.txt", "text/plain"));

        Assert.AreEqual("text/plain", response.Content.Headers.ContentType?.MediaType);
    }

    [TestMethod]
    public async Task FileResult_ExecuteAsync_FileInSubfolder_IsFound()
    {
        WriteFile("static/Login Form/login.html", "form");

        var response = await RunResultAsync(new FileResult("Login Form/login.html"));

        Assert.AreEqual("form", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task FileResult_ExecuteAsync_MissingFile_Returns404()
    {
        var response = await RunResultAsync(new FileResult("nope.html"));

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- HtmlResult ----------

    [TestMethod]
    public async Task HtmlResult_Execute_ReturnsUtf8BytesAndHtmlContentType()
    {
        var response = await RunTypeResultAsync(new HtmlResult("<h1>Привет</h1>"));

        Assert.AreEqual("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.AreEqual("utf-8", response.Content.Headers.ContentType?.CharSet);
        Assert.AreEqual("<h1>Привет</h1>", await response.Content.ReadAsStringAsync());
    }

    // ---------- JsonResult ----------

    [TestMethod]
    public async Task JsonResult_Execute_SerializesObjectAndSetsJsonContentType()
    {
        var response = await RunTypeResultAsync(new JsonResult(new { Name = "x", Age = 3 }));

        Assert.AreEqual("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.AreEqual("{\"Name\":\"x\",\"Age\":3}", await response.Content.ReadAsStringAsync());
    }

    // ---------- TemplateResult ----------

    [TestMethod]
    public async Task TemplateResult_Execute_RendersTemplateFromViews()
    {
        WriteFile("Views/t.html", "<p>${m.Name}</p>$if(m.Age >= 18)adult$else minor$endif");

        var response = await RunTypeResultAsync(new TemplateResult("t.html", new { Name = "Ваня", Age = 20 }));

        Assert.AreEqual("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.AreEqual("<p>Ваня</p>adult", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task TemplateResult_Execute_TemplateInSubfolder_IsRendered()
    {
        WriteFile("Views/admin/page.html", "${m.Name}");

        var response = await RunTypeResultAsync(new TemplateResult("admin/page.html", new { Name = "ok" }));

        Assert.AreEqual("ok", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task TemplateResult_Execute_MissingTemplate_ThrowsFileNotFound()
    {
        await Assert.ThrowsExceptionAsync<FileNotFoundException>(() =>
            RunTypeResultAsync(new TemplateResult("missing.html", new object())));
    }

    [TestMethod]
    public async Task TemplateResult_Execute_PathOutsideViews_ThrowsInvalidOperation()
    {
        WriteFile("secret.html", "secret");

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            RunTypeResultAsync(new TemplateResult("../secret.html", new object())));
    }
}
