using System.Net;
using System.Text;
using MiniTemplateEngine;

namespace MyHttpServer.Framework.HttpResponses
{
    /// <summary>
    /// Результат контроллера: берёт HTML-шаблон из папки Views, подставляет в него модель
    /// через MiniTemplateEngine и отдаёт готовую страницу.
    /// </summary>
    public class TemplateResult : IHttpResponseTypeResult
    {
        // Шаблонизатор не хранит состояния, поэтому одного экземпляра хватает на все запросы
        private static readonly IHtmlTemplateRenderer Renderer = new HtmlTemplateRenderer();

        private readonly string _viewName;
        private readonly object _model;

        /// <param name="viewName">Имя файла шаблона внутри папки Views, например "students.html".</param>
        /// <param name="model">Объект с данными для шаблона.</param>
        public TemplateResult(string viewName, object model)
        {
            _viewName = viewName;
            _model = model;
        }

        public byte[] Execute(HttpListenerContext context)
        {
            // Шаблоны лежат в Views (не в static), чтобы их нельзя было скачать как обычные файлы
            string viewsRoot = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "Views"));
            string fullPath = Path.GetFullPath(Path.Combine(viewsRoot, _viewName));

            // Защита от выхода за пределы Views (../../settings.json)
            if (!fullPath.StartsWith(viewsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Недопустимый путь к шаблону: {_viewName}");

            if (!File.Exists(fullPath))
                throw new FileNotFoundException($"Шаблон не найден: {_viewName}", fullPath);

            string html = Renderer.RenderFromFile(fullPath, _model);

            context.Response.ContentType = "text/html; charset=utf-8";
            return Encoding.UTF8.GetBytes(html);
        }
    }
}
