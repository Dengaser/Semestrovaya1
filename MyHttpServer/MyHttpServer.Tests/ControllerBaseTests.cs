using System.Net;
using CustomHttpServer.Framework.HttpResponses;
using MyHttpServer.Framework;
using MyHttpServer.Framework.HttpResponses;
using MyHttpServer.Tests.TestSupport;

namespace MyHttpServer.Tests;

[TestClass]
public class ControllerBaseTests : HttpTestBase
{
    // Наследник, который открывает protected-члены базового класса
    private sealed class TestController : ControllerBase
    {
        public HttpListenerContext? ExposedContext => Context;
        public JsonResult CallJson(object o) => Json(o);
        public HtmlResult CallHtml(string html) => Html(html);
        public TemplateResult CallView(string view, object model) => View(view, model);
    }

    [TestMethod]
    public async Task SetContext_StoresContextAvailableToController()
    {
        var controller = new TestController();
        HttpListenerContext? seen = null;

        await Http.HandleOneAsync("GET", "/x", ctx =>
        {
            controller.SetContext(ctx);
            seen = ctx;
            ctx.Response.Close();
            return Task.CompletedTask;
        });

        Assert.IsNotNull(seen);
        Assert.AreSame(seen, controller.ExposedContext);
    }

    [TestMethod]
    public void Context_BeforeSetContext_IsNull()
    {
        Assert.IsNull(new TestController().ExposedContext);
    }

    [TestMethod]
    public async Task Json_ReturnsJsonResultThatSerializesObject()
    {
        var result = new TestController().CallJson(new { A = 1 });

        var response = await RunTypeResultAsync(result);

        Assert.AreEqual("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.AreEqual("{\"A\":1}", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task Html_ReturnsHtmlResultWithGivenMarkup()
    {
        var result = new TestController().CallHtml("<b>hi</b>");

        var response = await RunTypeResultAsync(result);

        Assert.AreEqual("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.AreEqual("<b>hi</b>", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task View_ReturnsTemplateResultThatRendersView()
    {
        WriteFile("Views/v.html", "Hi ${m.Name}");
        var result = new TestController().CallView("v.html", new { Name = "Ваня" });

        var response = await RunTypeResultAsync(result);

        Assert.AreEqual("Hi Ваня", await response.Content.ReadAsStringAsync());
    }
}
