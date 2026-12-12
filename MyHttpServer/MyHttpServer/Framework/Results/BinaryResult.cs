using System.Net;

namespace MyHttpServer.Framework.Results
{
    /// <summary>Ответ с бинарными данными (например, картинка, хранящаяся в базе).</summary>
    public class BinaryResult : IResponseResult
    {
        private readonly byte[] _data;
        private readonly string _contentType;
        private readonly string? _cacheControl;

        public BinaryResult(byte[] data, string contentType, string? cacheControl = null)
        {
            _data = data;
            _contentType = contentType;
            _cacheControl = cacheControl;
        }

        public async Task ExecuteAsync(HttpListenerContext context)
        {
            var response = context.Response;
            response.StatusCode = (int)HttpStatusCode.OK;
            response.ContentType = _contentType;
            response.ContentLength64 = _data.Length;
            response.Headers["X-Content-Type-Options"] = "nosniff";

            if (_cacheControl != null)
            {
                response.Headers["Cache-Control"] = _cacheControl;
            }

            using Stream output = response.OutputStream;
            await output.WriteAsync(_data, 0, _data.Length);
            await output.FlushAsync();
        }
    }
}
