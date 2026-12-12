using System.Net;
using System.Net.Sockets;

namespace MyHttpServer.Tests.TestSupport;

/// <summary>
/// Настоящий HttpListener на свободном порту: позволяет получить живой HttpListenerContext
/// (его нельзя создать вручную) и проверить ответ глазами HTTP-клиента.
/// </summary>
internal sealed class TestHttpListener : IDisposable
{
    private readonly HttpListener _listener = new();

    // UseCookies = false: Cookie-заголовок в тестах задаётся вручную, клиент ничего не запоминает сам
    public HttpClient Client { get; } = new(new HttpClientHandler { UseCookies = false }) { Timeout = TimeSpan.FromSeconds(15) };
    public string BaseUrl { get; }

    public TestHttpListener()
    {
        BaseUrl = $"http://127.0.0.1:{GetFreePort()}";
        _listener.Prefixes.Add(BaseUrl + "/");
        _listener.Start();
    }

    public static int GetFreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        int port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

    /// <summary>
    /// Отправляет один запрос клиентом, передаёт контекст в <paramref name="handler"/>
    /// и возвращает ответ, который увидел клиент.
    /// </summary>
    public async Task<HttpResponseMessage> HandleOneAsync(
        string method, string relativeUrl, Func<HttpListenerContext, Task> handler, HttpContent? content = null,
        string? cookie = null)
    {
        Task<HttpListenerContext> contextTask = _listener.GetContextAsync();
        var request = new HttpRequestMessage(new HttpMethod(method), BaseUrl + relativeUrl) { Content = content };
        if (cookie != null) request.Headers.Add("Cookie", cookie);
        Task<HttpResponseMessage> responseTask = Client.SendAsync(request);

        HttpListenerContext context = await contextTask;
        try
        {
            await handler(context);
        }
        catch
        {
            context.Response.Abort();
            throw;
        }

        return await responseTask;
    }

    public void Dispose()
    {
        Client.Dispose();
        _listener.Close();
    }
}
