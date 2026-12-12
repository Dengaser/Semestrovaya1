using System.Net;
using MyHttpServer.Controllers.Wiki;
using MyHttpServer.Framework.Authentication;
using MyHttpServer.Framework.Results;

namespace MyHttpServer.Framework.Handlers
{
    /// <summary>
    /// Последнее звено цепочки: сюда попадают запросы, которые не обработали ни контроллеры, ни статические файлы.
    /// Для страниц отвечает оформленной страницей 404, для файлов (картинки, скрипты, стили) — пустым ответом 404.
    /// </summary>
    public class NotFoundHandler : Handler
    {
        private readonly IUserSessionService _sessionService;

        public NotFoundHandler(IUserSessionService sessionService)
        {
            _sessionService = sessionService;
        }

        public override async Task HandleRequestAsync(HttpListenerContext context)
        {
            var response = context.Response;
            string path = context.Request.Url?.LocalPath ?? "";

            if (WantsPage(path))
            {
                try
                {
                    var controller = new NotFoundController();
                    controller.Initialize(context, _sessionService);

                    IResponseResult page = await controller.ShowAsync(path);
                    await page.ExecuteAsync(context);
                    response.Close();
                    return;
                }
                catch (Exception ex)
                {
                    // Нет шаблонов или БД недоступна — отвечаем простым 404, сервер не падает
                    Console.WriteLine($"Не удалось показать страницу 404: {ex.Message}");
                }
            }

            response.StatusCode = (int)HttpStatusCode.NotFound;
            response.Close();
        }

        /// <summary>Браузер ждёт страницу (адрес без расширения или .html), а не файл.</summary>
        private static bool WantsPage(string path)
        {
            string extension = Path.GetExtension(path);

            return extension.Length == 0
                   || extension.Equals(".html", StringComparison.OrdinalIgnoreCase)
                   || extension.Equals(".htm", StringComparison.OrdinalIgnoreCase);
        }
    }
}
