using System.Net;
using System.Text;
using System.Text.Json;

namespace MyHttpServer.Framework.Results
{
    /// <summary>
    /// JSON-ответ с произвольным HTTP-статусом (для AJAX-запросов).
    /// </summary>
    public class ApiResult : IResponseResult
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly object _data;
        private readonly int _statusCode;

        public ApiResult(object data, int statusCode = 200)
        {
            _data = data;
            _statusCode = statusCode;
        }

        public async Task ExecuteAsync(HttpListenerContext context)
        {
            byte[] buffer = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(_data, Options));
            var response = context.Response;
            response.ContentType = "application/json; charset=utf-8";
            response.StatusCode = _statusCode;
            response.ContentLength64 = buffer.Length;

            using Stream output = response.OutputStream;
            await output.WriteAsync(buffer, 0, buffer.Length);
            await output.FlushAsync();
        }
    }
}
