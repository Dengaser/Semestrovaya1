using System.Net;
using MyHttpServer.Framework;
using MyHttpServer.Framework.Authentication;
using MyHttpServer.Framework.Results;
using MyHttpServer.Models.Views;
using MyHttpServer.Models.Wiki;
using MyHttpServer.Repositories;
using MyHttpServer.Services.Authentication;

namespace MyHttpServer.Controllers.Wiki
{
    /// <summary>
    /// Общая основа контроллеров вики: доступ к данным, текущий пользователь,
    /// сборка страниц в общем макете, редиректы.
    /// </summary>
    public abstract class SiteControllerBase : ControllerBase
    {
        protected const string SessionCookieName = "cluedo_session";

        // Отдельное хранилище сеансов вики. Сеансы учебной авторизации (/auth/login) живут в сервисе сервера
        // и идентифицируют «пользователя 1», поэтому их нельзя смешивать с настоящими пользователями вики из БД.
        private static readonly IUserSessionService WikiSessions = new UserSessionService();

        protected WikiData Data { get; }

        private SiteUser? _currentUser;
        private bool _currentUserLoaded;

        protected SiteControllerBase(WikiData data)
        {
            Data = data;
        }

        /// <summary>Префикс ссылок сайта из настроек сервера: «/connection» или пустая строка.</summary>
        protected static string BasePath
        {
            get
            {
                string path = "/" + (Settings.Current.Server.Path ?? "").Trim('/');
                return path == "/" ? "" : path;
            }
        }

        protected bool IsAjax =>
            string.Equals(Context.Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

        /// <summary>Текущее время без признака часового пояса — так его принимает колонка timestamp.</summary>
        protected static DateTime Now() => DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

        // ---------- пользователь ----------

        protected async Task<SiteUser?> CurrentUserAsync()
        {
            if (_currentUserLoaded)
            {
                return _currentUser;
            }

            _currentUserLoaded = true;

            string? sessionId = Context.Request.Cookies[SessionCookieName]?.Value;
            int? userId = WikiSessions.GetUserId(sessionId);

            if (userId is > 0)
            {
                _currentUser = await Data.Users.GetByIdAsync(userId.Value);
            }

            return _currentUser;
        }

        protected void SignIn(SiteUser user)
        {
            string sessionId = WikiSessions.CreateSession(user.Id);

            var cookie = new Cookie(SessionCookieName, sessionId, "/")
            {
                HttpOnly = true,
                Secure = Context.Request.IsSecureConnection,
                Expires = DateTime.UtcNow.AddMinutes(30)
            };

            Context.Response.SetCookie(cookie);
        }

        protected void SignOut()
        {
            WikiSessions.RemoveSession(Context.Request.Cookies[SessionCookieName]?.Value);

            var cookie = new Cookie(SessionCookieName, string.Empty, "/")
            {
                HttpOnly = true,
                Secure = Context.Request.IsSecureConnection,
                Expires = DateTime.UtcNow.AddDays(-1)
            };

            Context.Response.SetCookie(cookie);
        }

        // ---------- страницы ----------

        /// <summary>Заполняет общие поля модели (заголовок, пользователь, префикс ссылок).</summary>
        protected async Task<T> PrepareAsync<T>(T model, string title, string active = "") where T : PageModel
        {
            SiteUser? user = await CurrentUserAsync();

            model.Title = title;
            model.Active = active;
            model.BasePath = BasePath;
            model.IsLoggedIn = user != null;
            model.UserName = user?.DisplayName ?? "";
            model.IsStaff = user != null && (user.Role == Roles.Editor || user.Role == Roles.Admin);
            model.IsAdmin = user?.Role == Roles.Admin;

            return model;
        }

        protected async Task<IResponseResult> RenderAsync<T>(string view, T model, string title, string active = "", int status = 200)
            where T : PageModel
        {
            await PrepareAsync(model, title, active);
            return new LayoutResult(view, model, status);
        }

        protected Task<IResponseResult> MessageAsync(string heading, string text, bool isError = false, int status = 200,
            string linkText = "На главную", string? linkHref = null)
        {
            var model = new MessageModel
            {
                Heading = heading,
                Text = text,
                IsError = isError,
                LinkText = linkText,
                LinkHref = linkHref ?? BasePath + "/"
            };

            return RenderAsync("Wiki/Message.html", model, heading, status: status);
        }

        protected Task<IResponseResult> NotFoundAsync(string what = "Такой страницы нет") =>
            RenderAsync("Wiki/NotFound.html",
                new NotFoundModel { Text = what + ". Проверьте адрес или воспользуйтесь поиском." },
                "Страница не найдена", status: 404);

        protected static RedirectResult Redirect(string path) => new(BasePath + path);

        // Преобразует ключи словаря ошибок в camelCase, как ожидает клиентский JS (AuthorName → authorName)
        protected static Dictionary<string, string> CamelKeys(Dictionary<string, string> source) =>
            source.ToDictionary(
                pair => pair.Key.Length == 0 ? pair.Key : char.ToLowerInvariant(pair.Key[0]) + pair.Key.Substring(1),
                pair => pair.Value);

        protected static string Url(string path, string key, string value) =>
            $"{path}?{key}={Uri.EscapeDataString(value)}";
    }
}
