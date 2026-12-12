using System.Security.Cryptography;
using System.Text;
using MyHttpServer.Models.Views;
using MyHttpServer.Models.Wiki;

namespace MyHttpServer.Controllers.Wiki
{
    /// <summary>Превращает сущности в карточки для списков (чтобы контроллеры не дублировали этот код).</summary>
    internal static class Cards
    {
        public static CardItem Of(Article a, string basePath) => new()
        {
            Title = a.Title,
            Subtitle = a.Category,
            Text = a.Summary,
            Icon = "📄",
            Href = $"{basePath}/wiki/page?slug={Uri.EscapeDataString(a.Slug)}"
        };

        public static CardItem Of(Character c, string basePath) => new()
        {
            Title = c.Name,
            Subtitle = c.Occupation,
            Icon = c.Name.Length > 0 ? c.Name.Substring(0, 1) : "?",
            Color = c.Color,
            ImageUrl = Image("characters", c.Slug, c.ImageUrl, basePath),
            Href = $"{basePath}/wiki/character?slug={Uri.EscapeDataString(c.Slug)}"
        };

        public static CardItem Of(Weapon w, string basePath) => new()
        {
            Title = w.Name,
            Subtitle = w.Kind,
            Icon = w.Icon,
            ImageUrl = Image("weapons", w.Slug, w.ImageUrl, basePath),
            Href = $"{basePath}/wiki/weapon?slug={Uri.EscapeDataString(w.Slug)}"
        };

        public static CardItem Of(Room r, string subtitle, string basePath) => new()
        {
            Title = r.Name,
            Subtitle = subtitle,
            Icon = r.Icon,
            ImageUrl = Image("rooms", r.Slug, r.ImageUrl, basePath),
            Href = $"{basePath}/wiki/room?slug={Uri.EscapeDataString(r.Slug)}"
        };

        /// <summary>
        /// Адрес картинки для страницы: внешняя ссылка остаётся как есть, а загруженный файл (он лежит в БД)
        /// отдаётся через /wiki/image. Параметр v меняется вместе с картинкой, поэтому браузер может кэшировать её надолго.
        /// Пустая строка — картинки нет.
        /// </summary>
        public static string Image(string entity, string slug, string? stored, string basePath)
        {
            if (ImageRules.IsExternalUrl(stored))
            {
                return stored!;
            }

            if (!ImageRules.IsDataUrl(stored))
            {
                return "";
            }

            string version = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(stored!))).Substring(0, 8);
            return $"{basePath}/wiki/image?entity={entity}&slug={Uri.EscapeDataString(slug)}&v={version}";
        }

        public static string Date(DateTime value) => value.ToString("dd.MM.yyyy HH:mm");
    }
}
