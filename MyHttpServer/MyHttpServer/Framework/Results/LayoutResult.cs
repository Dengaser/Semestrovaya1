using System.Net;
using System.Text;
using MiniTemplateEngine;

namespace MyHttpServer.Framework.Results
{
    /// <summary>
    /// Модель страницы, которую можно вставить в общий макет: после рендера
    /// самого представления его HTML кладётся в <see cref="Body"/>.
    /// </summary>
    public interface ILayoutModel
    {
        string Body { get; set; }
    }

    /// <summary>
    /// Отрисовывает представление из папки Views и вставляет его в общий макет
    /// (шапка, меню, подвал). В шаблонизаторе нет подключаемых частей, поэтому
    /// макет собирается в два прохода: сначала страница, затем макет с готовым Body.
    /// </summary>
    public class LayoutResult : IResponseResult
    {
        // Шаблонизатор не хранит состояния — одного экземпляра хватает на все запросы
        private static readonly IHtmlTemplateRenderer Renderer = new HtmlTemplateRenderer();

        private readonly string _viewName;
        private readonly string _layoutName;
        private readonly ILayoutModel _model;
        private readonly int _statusCode;

        public LayoutResult(string viewName, ILayoutModel model, int statusCode = 200, string layoutName = "Shared/Layout.html")
        {
            _viewName = viewName;
            _model = model;
            _statusCode = statusCode;
            _layoutName = layoutName;
        }

        public async Task ExecuteAsync(HttpListenerContext context)
        {
            // Первый проход: страница
            _model.Body = Renderer.RenderFromFile(ResolveView(_viewName), _model);
            // Второй проход: макет, в который вставлена страница
            string html = Renderer.RenderFromFile(ResolveView(_layoutName), _model);

            byte[] buffer = Encoding.UTF8.GetBytes(html);
            var response = context.Response;
            response.ContentType = "text/html; charset=utf-8";
            response.StatusCode = _statusCode;
            response.ContentLength64 = buffer.Length;

            using Stream output = response.OutputStream;
            await output.WriteAsync(buffer, 0, buffer.Length);
            await output.FlushAsync();
        }

        // Шаблоны лежат в Views (не в static), путь не должен выходить за пределы этой папки
        private static string ResolveView(string viewName)
        {
            string viewsRoot = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "Views"));
            string fullPath = Path.GetFullPath(Path.Combine(viewsRoot, viewName));

            if (!fullPath.StartsWith(viewsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Недопустимый путь к шаблону: {viewName}");

            if (!File.Exists(fullPath))
                throw new FileNotFoundException($"Шаблон не найден: {viewName}", fullPath);

            return fullPath;
        }
    }
}
