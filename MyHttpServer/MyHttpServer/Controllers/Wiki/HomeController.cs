using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Results;
using MyHttpServer.Models.Views;
using MyHttpServer.Repositories;

namespace MyHttpServer.Controllers.Wiki
{
    /// <summary>Главная страница вики: GET /</summary>
    [HttpController("")]
    public class HomeController : SiteControllerBase
    {
        public HomeController() : this(WikiData.Create())
        {
        }

        public HomeController(WikiData data) : base(data)
        {
        }

        [Get("")]
        public async Task<IResponseResult> Index()
        {
            var articles = (await Data.Articles.GetAllAsync()).OrderByDescending(a => a.UpdatedAt).ToList();
            var characters = await Data.Characters.GetAllAsync();
            var weapons = await Data.Weapons.GetAllAsync();
            var rooms = await Data.Rooms.GetAllAsync();

            // Главная статья — «Cluedo», а если её удалили — самая свежая
            var featured = articles.FirstOrDefault(a => a.Slug == "cluedo") ?? articles.FirstOrDefault();

            var model = new HomeModel
            {
                FeaturedTitle = featured?.Title ?? "",
                FeaturedSummary = featured?.Summary ?? "",
                FeaturedHref = featured == null ? "" : Cards.Of(featured, BasePath).Href,
                Recent = articles.Take(5).Select(a => Cards.Of(a, BasePath)).ToList(),
                Suspects = characters.Select(c => Cards.Of(c, BasePath)).ToList(),
                Weapons = weapons.Select(w => Cards.Of(w, BasePath)).ToList(),
                Rooms = rooms.Select(r => Cards.Of(r, r.Icon, BasePath)).ToList(),
                ArticleCount = articles.Count,
                CharacterCount = characters.Count,
                WeaponCount = weapons.Count,
                RoomCount = rooms.Count
            };

            return await RenderAsync("Wiki/Home.html", model, "Главная", "home");
        }
    }
}
