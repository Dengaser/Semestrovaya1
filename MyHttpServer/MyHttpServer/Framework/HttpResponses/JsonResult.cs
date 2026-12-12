using MyHttpServer.Framework.HttpResponses;
using System.Net;
using System.Text;
using System.Text.Json;

namespace CustomHttpServer.Framework.HttpResponses
{
    public class JsonResult : IHttpResponseTypeResult, IStatusCodeResult
    {
        private readonly object _data;

        public int StatusCode { get; }

        public JsonResult(object data, int statusCode = 200)
        {
            _data = data;
            StatusCode = statusCode;
        }

        public byte[] Execute(HttpListenerContext context)
        {
            var json = JsonSerializer.Serialize(_data);

            context.Response.ContentType = "application/json";

            byte[] buffer = Encoding.UTF8.GetBytes(json);

            return buffer;
        }
    }
}
