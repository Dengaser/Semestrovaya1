using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Results;
using MyHttpServer.Models.Wiki;
using MyHttpServer.Repositories;
using System.Text.RegularExpressions;

namespace MyHttpServer.Controllers.Wiki
{
    /// <summary>
    /// JSON-методы для AJAX:
    ///   GET /api/search?q=…           — подсказки в строке поиска
    ///   GET /api/check-login?login=…  — свободен ли логин (форма регистрации)
    /// </summary>
    [HttpController("api")]
    public class ApiController : SiteControllerBase
    {
        public ApiController() : this(WikiData.Create())
        {
        }

        public ApiController(WikiData data) : base(data)
        {
        }

        [Get("search")]
        public async Task<IResponseResult> Search(string q)
        {
            string query = (q ?? "").Trim();

            if (query.Length < 2 || query.Length > 60)
            {
                return new ApiResult(Array.Empty<object>());
            }

            // Поиск общий с обычной страницей поиска — чтобы подсказки и результаты совпадали
            var cards = await new WikiController(Data).SearchCardsAsync(query);

            var suggestions = cards.Take(8).Select(c => new { title = c.Title, kind = c.Subtitle, href = c.Href }).ToList();
            return new ApiResult(suggestions);
        }

        [Get("check-login")]
        public async Task<IResponseResult> CheckLogin(string login)
        {
            string value = (login ?? "").Trim();

            if (!Regex.IsMatch(value, SiteUser.LoginPattern))
            {
                return new ApiResult(new { valid = false, available = false, message = SiteUser.LoginMessage });
            }

            var taken = await Data.Users.FindAsync(u => string.Equals(u.Login, value, StringComparison.OrdinalIgnoreCase));
            bool available = taken.Count == 0;

            return new ApiResult(new
            {
                valid = true,
                available,
                message = available ? "Логин свободен." : "Этот логин уже занят."
            });
        }
    }
}
