using MyHttpServer.Framework.HttpResponses;
using System.Net;
using System.Text;

namespace CustomHttpServer.Framework.HttpResponses
{
    public class HtmlResult : IHttpResponseTypeResult
    {
        private readonly string _html;

        public HtmlResult(string html)
        {
            _html = html;
        }

        public byte[] Execute(HttpListenerContext context)
        {
            // Раньше тут была лишняя JsonSerializer.Serialize — она ломала HTML кавычками и экранированием
            context.Response.ContentType = "text/html; charset=utf-8";
            return Encoding.UTF8.GetBytes(_html);
        }
    }
}
