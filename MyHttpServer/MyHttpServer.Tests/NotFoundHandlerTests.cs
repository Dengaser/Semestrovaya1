using System.Net;
using MyHttpServer.Framework.Handlers;
using MyHttpServer.Services.Authentication;
using MyHttpServer.Tests.TestSupport;

namespace MyHttpServer.Tests;

[TestClass]
public class NotFoundHandlerTests : HttpTestBase
{
    // Минимальные шаблоны вместо настоящих: проверяем работу обработчика, а не вёрстку
    private void WriteViews()
    {
        WriteFile("Views/Shared/Layout.html", "<html><title>${Title}</title><main>$raw{Body}</main></html>");
        WriteFile("Views/Wiki/NotFound.html", "<h1>Страница не найдена</h1><p>${Text}</p>");
    }

    private static NotFoundHandler CreateHandler() => new(new UserSessionService());

    [TestMethod]
    public async Task UnknownPage_Returns404WithSitePage()
    {
        WriteViews();

        var response = await RunHandlerAsync(CreateHandler(), "GET", "/no-such-page");
        string body = await response.Content.ReadAsStringAsync();

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.IsTrue(body.Contains("Страница не найдена"));
        Assert.IsTrue(body.Contains("no-such-page"));
    }

    [TestMethod]
    public async Task UnknownHtmlPage_Returns404WithSitePage()
    {
        WriteViews();

        var response = await RunHandlerAsync(CreateHandler(), "GET", "/old/page.html");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.IsTrue((await response.Content.ReadAsStringAsync()).Contains("Страница не найдена"));
    }

    [TestMethod]
    public async Task MissingFile_Returns404WithoutPage()
    {
        WriteViews();

        var response = await RunHandlerAsync(CreateHandler(), "GET", "/img/missing.png");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.AreEqual("", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task AddressInPage_IsHtmlEncoded()
    {
        WriteViews();

        var response = await RunHandlerAsync(CreateHandler(), "GET", "/%3Cscript%3Ealert(1)%3C/script%3E");
        string body = await response.Content.ReadAsStringAsync();

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.IsFalse(body.Contains("<script>"));
    }

    [TestMethod]
    public async Task MissingTemplates_StillReturns404()
    {
        // Папки Views нет: страницу нарисовать нельзя, но сервер обязан ответить 404, а не упасть
        var response = await RunHandlerAsync(CreateHandler(), "GET", "/no-such-page");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }
}
