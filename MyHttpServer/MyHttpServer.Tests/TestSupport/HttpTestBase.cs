using System.Net;
using MyHttpServer.Framework.Handlers;
using MyHttpServer.Framework.HttpResponses;
using MyHttpServer.Framework.Results;

namespace MyHttpServer.Tests.TestSupport;

/// <summary>
/// База для тестов: временная рабочая папка (она же текущая — от неё код ищет static, Views,
/// settings.json), чистый Settings.Current и живой HttpListener.
/// </summary>
public abstract class HttpTestBase
{
    private string _originalDir = "";
    private Settings _originalSettings = new();

    internal TestHttpListener Http { get; private set; } = null!;
    protected string WorkDir { get; private set; } = "";

    [TestInitialize]
    public void BaseInitialize()
    {
        _originalDir = Directory.GetCurrentDirectory();
        _originalSettings = Settings.Current;

        WorkDir = Path.Combine(Path.GetTempPath(), "MyHttpServerTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(WorkDir);
        Directory.SetCurrentDirectory(WorkDir);

        Settings.Current = new Settings();
        Http = new TestHttpListener();
    }

    [TestCleanup]
    public void BaseCleanup()
    {
        Http.Dispose();
        Directory.SetCurrentDirectory(_originalDir);
        Settings.Current = _originalSettings;

        try { Directory.Delete(WorkDir, recursive: true); } catch { /* временная папка — не критично */ }
    }

    /// <summary>Создаёт файл внутри рабочей папки (подпапки создаются автоматически).</summary>
    protected string WriteFile(string relativePath, string content)
    {
        string full = Path.Combine(WorkDir, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
        return full;
    }

    /// <summary>Прогоняет один запрос через цепочку обработчиков.</summary>
    protected Task<HttpResponseMessage> RunHandlerAsync(
        Handler handler, string method, string url, HttpContent? content = null, string? cookie = null) =>
        Http.HandleOneAsync(method, url, ctx => handler.HandleRequestAsync(ctx), content, cookie);

    /// <summary>Выполняет IResponseResult так же, как это делает ControllerHandler.</summary>
    protected Task<HttpResponseMessage> RunResultAsync(IResponseResult result) =>
        Http.HandleOneAsync("GET", "/x", async ctx =>
        {
            await result.ExecuteAsync(ctx);
            ctx.Response.Close();
        });

    /// <summary>Выполняет IHttpResponseTypeResult так же, как это делает ControllerHandler.</summary>
    protected Task<HttpResponseMessage> RunTypeResultAsync(IHttpResponseTypeResult result) =>
        Http.HandleOneAsync("GET", "/x", ctx =>
        {
            byte[] bytes = result.Execute(ctx);
            ctx.Response.StatusCode = (int)HttpStatusCode.OK;
            ctx.Response.ContentLength64 = bytes.Length;
            ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
            ctx.Response.Close();
            return Task.CompletedTask;
        });
}
