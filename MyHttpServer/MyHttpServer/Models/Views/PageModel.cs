using MyHttpServer.Framework.Results;
using MyHttpServer.Framework.Validation;

namespace MyHttpServer.Models.Views
{
    /// <summary>
    /// Общие данные любой страницы (для макета Shared/Layout.html): заголовок, пользователь, префикс ссылок.
    /// Модели конкретных страниц наследуются от неё, поэтому макет и страница читают одну и ту же модель.
    /// </summary>
    public class PageModel : ILayoutModel
    {
        /// <summary>Готовый HTML страницы — подставляется в макет.</summary>
        public string Body { get; set; } = "";

        public string Title { get; set; } = "";

        /// <summary>Префикс всех ссылок сайта (например, /connection). Пустой, если сайт в корне.</summary>
        public string BasePath { get; set; } = "";

        /// <summary>Какой пункт меню подсвечивать.</summary>
        public string Active { get; set; } = "";

        public bool IsLoggedIn { get; set; }
        public bool IsStaff { get; set; }
        public bool IsAdmin { get; set; }
        public string UserName { get; set; } = "";

        public int Year => DateTime.Now.Year;

        // Правила проверки полей для клиентской валидации (те же, что применяет сервер)
        public string NamePattern => MyHttpServer.Models.Wiki.Comment.NamePattern;
        public string NameMessage => MyHttpServer.Models.Wiki.Comment.NameMessage;
        public string EmailPattern => MyHttpServer.Models.Wiki.FeedbackMessage.EmailPattern;
        public string EmailMessage => MyHttpServer.Models.Wiki.FeedbackMessage.EmailMessage;
        public string LoginPattern => MyHttpServer.Models.Wiki.SiteUser.LoginPattern;
        public string LoginMessage => MyHttpServer.Models.Wiki.SiteUser.LoginMessage;
        public string PasswordPattern => MyHttpServer.Models.Wiki.SiteUser.PasswordPattern;
        public string PasswordMessage => MyHttpServer.Models.Wiki.SiteUser.PasswordMessage;
    }

    /// <summary>Карточка в списке: человек, оружие, комната, статья.</summary>
    public class CardItem
    {
        public string Title { get; set; } = "";
        public string Subtitle { get; set; } = "";
        public string Text { get; set; } = "";
        public string Icon { get; set; } = "";
        public string Color { get; set; } = "";
        public string Href { get; set; } = "";

        /// <summary>Адрес картинки карточки; пустой, если изображение не задано (тогда показывается значок).</summary>
        public string ImageUrl { get; set; } = "";
    }

    /// <summary>Строка инфобокса (врезки справа на странице статьи).</summary>
    public class InfoRow
    {
        public string Label { get; set; } = "";
        public string Value { get; set; } = "";
        public string Href { get; set; } = "";
        public string Color { get; set; } = "";
    }

    public class CommentItem
    {
        public string AuthorName { get; set; } = "";
        public string Text { get; set; } = "";
        public string Date { get; set; } = "";
    }

    public class HomeModel : PageModel
    {
        public string FeaturedTitle { get; set; } = "";
        public string FeaturedSummary { get; set; } = "";
        public string FeaturedHref { get; set; } = "";
        public List<CardItem> Recent { get; set; } = new();
        public List<CardItem> Suspects { get; set; } = new();
        public List<CardItem> Weapons { get; set; } = new();
        public List<CardItem> Rooms { get; set; } = new();
        public int ArticleCount { get; set; }
        public int CharacterCount { get; set; }
        public int WeaponCount { get; set; }
        public int RoomCount { get; set; }
    }

    public class ListModel : PageModel
    {
        public string Heading { get; set; } = "";
        public string Intro { get; set; } = "";
        public string Query { get; set; } = "";
        public bool IsSearch { get; set; }
        public List<CardItem> Items { get; set; } = new();
    }

    /// <summary>Страница статьи, персонажа, оружия или комнаты.</summary>
    public class ArticleModel : PageModel
    {
        public string Heading { get; set; } = "";
        public string Kind { get; set; } = "";
        public string KindHref { get; set; } = "";
        public string Summary { get; set; } = "";
        public string BodyHtml { get; set; } = "";
        public string EditHref { get; set; } = "";

        /// <summary>Картинка в верхней части врезки (персонаж, оружие, комната); пустая — врезка без картинки.</summary>
        public string ImageUrl { get; set; } = "";
        public List<InfoRow> Infobox { get; set; } = new();
        public List<CardItem> Related { get; set; } = new();

        // Комментарии есть только у статей
        public bool AllowComments { get; set; }
        public string Slug { get; set; } = "";
        public List<CommentItem> Comments { get; set; } = new();
        public List<string> Errors { get; set; } = new();
        public string AuthorNameValue { get; set; } = "";
        public string TextValue { get; set; } = "";
    }

    public class MessageModel : PageModel
    {
        public string Heading { get; set; } = "";
        public string Text { get; set; } = "";
        public bool IsError { get; set; }
        public string LinkText { get; set; } = "На главную";
        public string LinkHref { get; set; } = "";
    }

    /// <summary>Страница 404: текст, объясняющий, что именно не нашлось.</summary>
    public class NotFoundModel : PageModel
    {
        public string Text { get; set; } = "";
    }

    public class LoginModel : PageModel
    {
        public string Login { get; set; } = "";
        public List<string> Errors { get; set; } = new();
    }

    public class RegisterModel : PageModel
    {
        public string Login { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public string Email { get; set; } = "";
        public List<string> Errors { get; set; } = new();
    }

    public class FeedbackModel : PageModel
    {
        public string Name { get; set; } = "";
        public string Email { get; set; } = "";
        public string Message { get; set; } = "";
        public List<OptionItem> Topics { get; set; } = new();
        public List<string> Errors { get; set; } = new();
    }
}
