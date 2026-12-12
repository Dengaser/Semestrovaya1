using System;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Web;
using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Authentication;
using MyHttpServer.Services.Authentication;
using MyHttpServer.Framework.Results;

namespace MyHttpServer.Framework.Handlers
{
    public class ControllerHandler : Handler
    {
        private readonly string _basePath;
        private readonly IUserSessionService _sessionService;

        /// <param name="basePath">Префикс, который убирается из пути запроса (например, /connection).</param>
        /// <param name="sessionService">
        /// Общий сервис сеансов. Если не передан, обработчик создаёт собственный экземпляр.
        /// </param>
        public ControllerHandler(string basePath = "", IUserSessionService? sessionService = null)
        {
            _basePath = basePath.TrimEnd('/');
            _sessionService = sessionService ?? new UserSessionService();
        }

        public override async Task HandleRequestAsync(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;

            string path = request.Url.LocalPath;

            // Убираем _basePath (например, /connection) из пути запроса
            if (!string.IsNullOrEmpty(_basePath) && path.StartsWith(_basePath, StringComparison.OrdinalIgnoreCase))
            {
                path = path.Substring(_basePath.Length);
            }

            path = path.TrimEnd('/');
            if (string.IsNullOrEmpty(path)) path = "/";
            string httpMethod = request.HttpMethod;

            // Контроллеры лежат в этой же сборке; так их находят и при запуске из тестов (там EntryAssembly — testhost)
            var assembly = typeof(ControllerHandler).Assembly;

            // Важно: ищем как public, так и internal контроллеры
            var controllerTypes = assembly.GetTypes()
                .Where(t => t.GetCustomAttribute<HttpControllerAttribute>() != null);

            foreach (var type in controllerTypes)
            {
                var controllerAttr = type.GetCustomAttribute<HttpControllerAttribute>();
                string controllerRoute = ("/" + controllerAttr.Route.Trim('/')).TrimEnd('/');

                var methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                foreach (var method in methods)
                {
                    string methodRoute = "";
                    bool isMatch = false;

                    if (httpMethod.Equals("GET", StringComparison.OrdinalIgnoreCase))
                    {
                        var getAttr = method.GetCustomAttribute<GetAttribute>();
                        if (getAttr != null)
                        {
                            methodRoute = "/" + getAttr.Route.Trim('/');
                            isMatch = true;
                        }
                    }
                    else if (httpMethod.Equals("POST", StringComparison.OrdinalIgnoreCase))
                    {
                        var postAttr = method.GetCustomAttribute<PostAttribute>();
                        if (postAttr != null)
                        {
                            methodRoute = "/" + postAttr.Route.Trim('/');
                            isMatch = true;
                        }
                    }

                    if (!isMatch) continue;

                    string fullRoute = (controllerRoute + methodRoute).TrimEnd('/');
                    if (string.IsNullOrEmpty(fullRoute)) fullRoute = "/";

                    if (fullRoute.Equals(path, StringComparison.OrdinalIgnoreCase))
                    {
                        // Проверка доступа выполняется до создания контроллера и вызова метода
                        if (!IsAuthorized(context, type, method))
                        {
                            WriteErrorPage(response, HttpStatusCode.Unauthorized,
                                "Нужно войти", "Эта страница доступна только авторизованным пользователям.");
                            return;
                        }

                        try
                        {
                            object instance = Activator.CreateInstance(type);
                            if (instance is MyHttpServer.Framework.ControllerBase cb) cb.Initialize(context, _sessionService);

                            NameValueCollection queryParams = HttpUtility.ParseQueryString(request.Url.Query);
                            NameValueCollection formParams = new NameValueCollection();

                            if (request.HasEntityBody)
                            {
                                using var reader = new StreamReader(request.InputStream, request.ContentEncoding);
                                string bodyStr = await reader.ReadToEndAsync();
                                formParams = HttpUtility.ParseQueryString(bodyStr);
                            }

                            if (instance is MyHttpServer.Framework.ControllerBase requestAware) requestAware.SetRequestData(queryParams, formParams);

                            var methodParams = method.GetParameters();
                            object[] args = new object[methodParams.Length];

                            for (int i = 0; i < methodParams.Length; i++)
                            {
                                string paramName = methodParams[i].Name;
                                // Проверяем значение по имени параметра, или по логину/email
                                string value = formParams[paramName] ?? queryParams[paramName];

                                if (value == null && paramName.Equals("login", StringComparison.OrdinalIgnoreCase))
                                {
                                    value = formParams["email"] ?? queryParams["email"];
                                }

                                args[i] = value != null
                                    ? Convert.ChangeType(value, methodParams[i].ParameterType)
                                    : null;
                            }

                            object result = method.Invoke(instance, args);

                            // Если метод async (Task<IResponseResult>) — дожидаемся и достаём результат
                            if (result is Task task)
                            {
                                await task;
                                result = task.GetType().GetProperty("Result")?.GetValue(task);
                            }

                            if (result is IResponseResult responseResult)
                            {
                                await responseResult.ExecuteAsync(context);
                                response.Close();
                                return;
                            }

                            if (result is MyHttpServer.Framework.HttpResponses.IHttpResponseTypeResult typeResult)
                            {
                                byte[] bytes = typeResult.Execute(context);
                                response.StatusCode = typeResult is MyHttpServer.Framework.HttpResponses.IStatusCodeResult withStatus
                                    ? withStatus.StatusCode
                                    : (int)HttpStatusCode.OK;
                                response.ContentLength64 = bytes.Length;
                                await response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
                                response.Close();
                                return;
                            }

                            response.StatusCode = (int)HttpStatusCode.OK;
                            response.Close();
                            return;
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Ошибка в контроллере: {ex.Message}");
                            // Сервер не падает: пользователь получает страницу со ссылкой на главную
                            WriteErrorPage(response, HttpStatusCode.InternalServerError,
                                "Что-то пошло не так", "Не удалось обработать запрос. Попробуйте ещё раз позже.");
                            return;
                        }
                    }
                }
            }

            if (Successor != null)
            {
                await Successor.HandleRequestAsync(context);
            }
        }

        /// <summary>
        /// Отвечает простой страницей с кодом ошибки и ссылкой на главную (вместо пустого ответа).
        /// </summary>
        private void WriteErrorPage(HttpListenerResponse response, HttpStatusCode status, string title, string message)
        {
            try
            {
                string home = string.IsNullOrEmpty(_basePath) ? "/" : _basePath + "/";
                string html = "<!DOCTYPE html><html lang=\"ru\"><head><meta charset=\"utf-8\"><title>" + title + "</title></head>"
                              + "<body style=\"font-family:sans-serif;max-width:560px;margin:15vh auto;padding:0 16px\">"
                              + "<h1>" + (int)status + ". " + title + "</h1><p>" + message + "</p>"
                              + "<p><a href=\"" + home + "\">На главную</a></p></body></html>";
                byte[] bytes = System.Text.Encoding.UTF8.GetBytes(html);
                response.StatusCode = (int)status;
                response.ContentType = "text/html; charset=utf-8";
                response.ContentLength64 = bytes.Length;
                response.OutputStream.Write(bytes, 0, bytes.Length);
            }
            catch (Exception)
            {
                // Клиент мог уже отключиться — это не повод падать
            }
            finally
            {
                response.Close();
            }
        }

        /// <summary>
        /// Определяет, разрешён ли доступ к действию контроллера.
        /// </summary>
        /// <param name="context">Контекст HTTP-запроса.</param>
        /// <param name="controllerType">Тип вызываемого контроллера.</param>
        /// <param name="method">Вызываемый метод контроллера.</param>
        /// <returns>True, если доступ разрешён; иначе false.</returns>
        internal bool IsAuthorized(HttpListenerContext context, Type controllerType, MethodInfo method)
        {
            bool requiresAuthorization =
                controllerType.IsDefined(typeof(AuthorizeAttribute), true)
                || method.IsDefined(typeof(AuthorizeAttribute), true);

            if (!requiresAuthorization)
            {
                return true;
            }

            string? sessionId = context.Request.Cookies["sessionId"]?.Value;

            int? userId = _sessionService.GetUserId(sessionId);

            return userId.HasValue;
        }
    }
}