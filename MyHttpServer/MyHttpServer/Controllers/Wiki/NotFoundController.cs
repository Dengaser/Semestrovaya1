using MyHttpServer.Framework.Results;
using MyHttpServer.Repositories;

namespace MyHttpServer.Controllers.Wiki
{
    /// <summary>
    /// Страница 404 для адресов, которых нет на сайте. Без атрибута [HttpController]: маршрута у неё нет,
    /// её вызывает <see cref="MyHttpServer.Framework.Handlers.NotFoundHandler"/> в самом конце цепочки обработчиков.
    /// Наследуется от основы контроллеров вики, поэтому страница рисуется в общем макете и знает, кто вошёл на сайт.
    /// </summary>
    public class NotFoundController : SiteControllerBase
    {
        private const int MaxPathLength = 80;

        public NotFoundController() : this(WikiData.Create())
        {
        }

        public NotFoundController(WikiData data) : base(data)
        {
        }

        public Task<IResponseResult> ShowAsync(string path)
        {
            string shown = (path ?? "").Trim();

            if (shown.Length > MaxPathLength)
            {
                shown = shown.Substring(0, MaxPathLength) + "…";
            }

            return NotFoundAsync(shown.Length == 0 ? "Такой страницы нет" : $"Страницы «{shown}» нет");
        }
    }
}
