using System.Net;

namespace MyHttpServer.Framework.Results
{
    /// <summary>Перенаправление (302) — используется после POST, чтобы F5 не повторял отправку формы.</summary>
    public class RedirectResult : IResponseResult
    {
        private readonly string _location;

        /// <param name="location">Адрес перехода; может быть относительным (например, "list").</param>
        public RedirectResult(string location)
        {
            _location = location;
        }

        public Task ExecuteAsync(HttpListenerContext context)
        {
            context.Response.StatusCode = (int)HttpStatusCode.Redirect;
            context.Response.RedirectLocation = _location;
            return Task.CompletedTask;
        }
    }
}
