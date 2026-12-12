using System.Collections.Specialized;
using System.Net;
using CustomHttpServer.Framework.HttpResponses;
using MyHttpServer.Framework.Authentication;
using MyHttpServer.Framework.HttpResponses;

namespace MyHttpServer.Framework
{
    public class ControllerBase
    {
        protected HttpListenerContext Context { get; private set; }

        // Общий для всего сервера сервис сеансов (создаётся один раз в HttpServer)
        protected IUserSessionService SessionService { get; private set; } = null!;

        // Параметры запроса: нужны, когда набор полей заранее неизвестен (например, универсальные формы админки).
        // Тело запроса читается один раз в ControllerHandler, повторно прочитать его из Context нельзя.
        protected NameValueCollection Query { get; private set; } = new();
        protected NameValueCollection Form { get; private set; } = new();

        internal void SetRequestData(NameValueCollection query, NameValueCollection form)
        {
            Query = query;
            Form = form;
        }

        internal void SetContext(HttpListenerContext context)
        {
            Context = context;
        }

        /// <summary>
        /// Инициализирует контроллер для текущего запроса.
        /// </summary>
        /// <param name="context">Контекст HTTP-запроса.</param>
        /// <param name="sessionService">Сервис пользовательских сеансов.</param>
        public void Initialize(HttpListenerContext context, IUserSessionService sessionService)
        {
            Context = context;
            SessionService = sessionService;
        }

        protected JsonResult Json(object obj) => new JsonResult(obj);

        protected HtmlResult Html(string html) => new HtmlResult(html);

        // Отрисовывает шаблон из папки Views с помощью MiniTemplateEngine
        protected TemplateResult View(string viewName, object model) => new TemplateResult(viewName, model);
    }
}
