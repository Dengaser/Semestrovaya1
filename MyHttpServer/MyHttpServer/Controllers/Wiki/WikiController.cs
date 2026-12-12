using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Results;
using MyHttpServer.Framework.Validation;
using MyHttpServer.Models.Views;
using MyHttpServer.Models.Wiki;
using MyHttpServer.Repositories;
using MyHttpServer.Services.Content;

namespace MyHttpServer.Controllers.Wiki
{
    /// <summary>
    /// Страницы вики:
    ///   GET  /wiki/page?slug=…        — статья (с комментариями)
    ///   GET  /wiki/character?slug=…   — персонаж,  /wiki/characters — список
    ///   GET  /wiki/weapon?slug=…      — оружие,    /wiki/weapons    — список
    ///   GET  /wiki/room?slug=…        — комната,   /wiki/rooms      — список
    ///   GET  /wiki/image?entity=…&slug=… — картинка карточки (персонаж, оружие, комната)
    ///   GET  /wiki/editions           — издания игры
    ///   GET  /wiki/category?name=…    — статьи категории
    ///   GET  /wiki/recent             — недавние правки
    ///   GET  /wiki/search?q=…         — поиск
    ///   POST /wiki/comment            — добавить комментарий
    /// </summary>
    [HttpController("wiki")]
    public class WikiController : SiteControllerBase
    {
        public WikiController() : this(WikiData.Create())
        {
        }

        public WikiController(WikiData data) : base(data)
        {
        }

        // ---------- статья ----------

        [Get("page")]
        public async Task<IResponseResult> ShowArticle(string slug)
        {
            Article? article = await Data.Articles.GetBySlugAsync(slug);
            if (article == null)
            {
                return await NotFoundAsync("Такой статьи нет");
            }

            ArticleModel model = await BuildArticleModelAsync(article);
            return await RenderAsync("Wiki/Page.html", model, article.Title, "articles");
        }

        private async Task<ArticleModel> BuildArticleModelAsync(Article article)
        {
            var comments = (await Data.Comments.FindAsync(c => c.ArticleId == article.Id)).OrderBy(c => c.CreatedAt).ToList();
            SiteUser? author = article.AuthorId > 0 ? await Data.Users.GetByIdAsync(article.AuthorId) : null;
            var sameCategory = await Data.Articles.FindAsync(a => a.Category == article.Category && a.Id != article.Id);

            var model = new ArticleModel
            {
                Heading = article.Title,
                Kind = article.Category,
                KindHref = $"{BasePath}/wiki/category?name={Uri.EscapeDataString(article.Category)}",
                Summary = article.Summary,
                BodyHtml = HtmlSanitizer.Sanitize(article.Content), // очищаем и при выводе: защита, даже если в БД попал «грязный» HTML
                AllowComments = true,
                Slug = article.Slug,
                Comments = comments.Select(c => new CommentItem { AuthorName = c.AuthorName, Text = c.Text, Date = Cards.Date(c.CreatedAt) }).ToList(),
                Related = sameCategory.Take(4).Select(a => Cards.Of(a, BasePath)).ToList(),
                Infobox = new List<InfoRow>
                {
                    new() { Label = "Категория", Value = article.Category, Href = $"{BasePath}/wiki/category?name={Uri.EscapeDataString(article.Category)}" },
                    new() { Label = "Автор", Value = author?.DisplayName ?? "—" },
                    new() { Label = "Создана", Value = Cards.Date(article.CreatedAt) },
                    new() { Label = "Изменена", Value = Cards.Date(article.UpdatedAt) }
                }
            };

            SiteUser? user = await CurrentUserAsync();
            if (user != null && (user.Role == Roles.Editor || user.Role == Roles.Admin))
            {
                model.EditHref = $"{BasePath}/admin/edit?entity=articles&id={article.Id}";
            }

            return model;
        }

        // ---------- персонажи ----------

        [Get("characters")]
        public async Task<IResponseResult> Characters()
        {
            var items = (await Data.Characters.GetAllAsync()).Select(c => Cards.Of(c, BasePath)).ToList();
            var model = new ListModel
            {
                Heading = "Персонажи",
                Intro = "Шесть подозреваемых, каждый из которых мог оказаться убийцей.",
                Items = items
            };

            return await RenderAsync("Wiki/List.html", model, "Персонажи", "characters");
        }

        [Get("character")]
        public async Task<IResponseResult> ShowCharacter(string slug)
        {
            Character? character = await Data.Characters.GetBySlugAsync(slug);
            if (character == null)
            {
                return await NotFoundAsync("Такого персонажа нет");
            }

            var others = await Data.Characters.FindAsync(c => c.Id != character.Id);

            var model = new ArticleModel
            {
                Heading = character.Name,
                Kind = "Персонажи",
                KindHref = $"{BasePath}/wiki/characters",
                Summary = character.Occupation,
                ImageUrl = Cards.Image("characters", character.Slug, character.ImageUrl, BasePath),
                BodyHtml = TextFormat.ToParagraphs(character.Description),
                Related = others.Select(c => Cards.Of(c, BasePath)).ToList(),
                Infobox = new List<InfoRow>
                {
                    new() { Label = "Род занятий", Value = character.Occupation },
                    new() { Label = "Цвет фишки", Value = character.Color, Color = character.Color }
                }
            };

            await AddEditLinkAsync(model, "characters", character.Id);
            return await RenderAsync("Wiki/Page.html", model, character.Name, "characters");
        }

        // ---------- оружие ----------

        [Get("weapons")]
        public async Task<IResponseResult> Weapons()
        {
            var items = (await Data.Weapons.GetAllAsync()).Select(w => Cards.Of(w, BasePath)).ToList();
            var model = new ListModel
            {
                Heading = "Оружие",
                Intro = "Шесть орудий, одно из которых лежит в конверте с разгадкой.",
                Items = items
            };

            return await RenderAsync("Wiki/List.html", model, "Оружие", "weapons");
        }

        [Get("weapon")]
        public async Task<IResponseResult> ShowWeapon(string slug)
        {
            Weapon? weapon = await Data.Weapons.GetBySlugAsync(slug);
            if (weapon == null)
            {
                return await NotFoundAsync("Такого оружия нет");
            }

            var others = await Data.Weapons.FindAsync(w => w.Id != weapon.Id);

            var model = new ArticleModel
            {
                Heading = weapon.Name,
                Kind = "Оружие",
                KindHref = $"{BasePath}/wiki/weapons",
                Summary = weapon.Kind,
                ImageUrl = Cards.Image("weapons", weapon.Slug, weapon.ImageUrl, BasePath),
                BodyHtml = TextFormat.ToParagraphs(weapon.Description),
                Related = others.Select(w => Cards.Of(w, BasePath)).ToList(),
                Infobox = new List<InfoRow>
                {
                    new() { Label = "Значок", Value = weapon.Icon },
                    new() { Label = "Тип", Value = weapon.Kind }
                }
            };

            await AddEditLinkAsync(model, "weapons", weapon.Id);
            return await RenderAsync("Wiki/Page.html", model, weapon.Name, "weapons");
        }

        // ---------- комнаты ----------

        [Get("rooms")]
        public async Task<IResponseResult> Rooms()
        {
            var rooms = await Data.Rooms.GetAllAsync();
            var byId = rooms.ToDictionary(r => r.Id);

            var items = rooms.Select(r =>
                Cards.Of(r, r.PassageRoomId is int target && byId.TryGetValue(target, out Room? to) ? "Тайный ход → " + to.Name : "Девять комнат особняка", BasePath)).ToList();

            var model = new ListModel
            {
                Heading = "Комнаты",
                Intro = "Девять комнат особняка. В каждой из них можно делать предположения.",
                Items = items
            };

            return await RenderAsync("Wiki/List.html", model, "Комнаты", "rooms");
        }

        [Get("room")]
        public async Task<IResponseResult> ShowRoom(string slug)
        {
            Room? room = await Data.Rooms.GetBySlugAsync(slug);
            if (room == null)
            {
                return await NotFoundAsync("Такой комнаты нет");
            }

            var all = await Data.Rooms.GetAllAsync();
            Room? passageTo = room.PassageRoomId == null ? null : all.FirstOrDefault(r => r.Id == room.PassageRoomId);
            var passageFrom = all.Where(r => r.PassageRoomId == room.Id && r.Id != room.Id).ToList();

            var infobox = new List<InfoRow> { new() { Label = "Значок", Value = room.Icon } };

            if (passageTo != null)
            {
                infobox.Add(new InfoRow
                {
                    Label = "Тайный ход ведёт в",
                    Value = passageTo.Name,
                    Href = $"{BasePath}/wiki/room?slug={Uri.EscapeDataString(passageTo.Slug)}"
                });
            }

            foreach (Room from in passageFrom.Where(r => passageTo == null || r.Id != passageTo.Id))
            {
                infobox.Add(new InfoRow
                {
                    Label = "Сюда ведёт ход из",
                    Value = from.Name,
                    Href = $"{BasePath}/wiki/room?slug={Uri.EscapeDataString(from.Slug)}"
                });
            }

            var model = new ArticleModel
            {
                Heading = room.Name,
                Kind = "Комнаты",
                KindHref = $"{BasePath}/wiki/rooms",
                Summary = passageTo != null ? "Из этой комнаты есть тайный ход." : "Одна из девяти комнат особняка.",
                ImageUrl = Cards.Image("rooms", room.Slug, room.ImageUrl, BasePath),
                BodyHtml = TextFormat.ToParagraphs(room.Description),
                Related = all.Where(r => r.Id != room.Id).Take(4).Select(r => Cards.Of(r, r.Icon, BasePath)).ToList(),
                Infobox = infobox
            };

            await AddEditLinkAsync(model, "rooms", room.Id);
            return await RenderAsync("Wiki/Page.html", model, room.Name, "rooms");
        }

        // ---------- изображения карточек ----------

        /// <summary>
        /// Отдаёт картинку, загруженную в админке (она хранится в БД как data URL).
        /// Внешние ссылки сюда не попадают: страницы подставляют их в &lt;img&gt; напрямую.
        /// </summary>
        [Get("image")]
        public async Task<IResponseResult> Image(string entity, string slug)
        {
            string stored = (entity ?? "").ToLowerInvariant() switch
            {
                "characters" => (await Data.Characters.GetBySlugAsync(slug))?.ImageUrl ?? "",
                "weapons" => (await Data.Weapons.GetBySlugAsync(slug))?.ImageUrl ?? "",
                "rooms" => (await Data.Rooms.GetBySlugAsync(slug))?.ImageUrl ?? "",
                _ => ""
            };

            if (!ImageRules.TryDecode(stored, out byte[] bytes, out string contentType))
            {
                return await NotFoundAsync("Изображения нет");
            }

            return new BinaryResult(bytes, contentType, "public, max-age=31536000, immutable");
        }

        // ---------- издания, категории, недавние правки ----------

        [Get("editions")]
        public async Task<IResponseResult> Editions()
        {
            var editions = (await Data.Editions.GetAllAsync()).OrderBy(e => e.Year ?? int.MaxValue).ToList();

            var items = editions.Select(e => new CardItem
            {
                Title = e.Title,
                Subtitle = (e.Year?.ToString() ?? "разные годы") + " · " + e.Publisher,
                Text = e.Description,
                Icon = "📦",
                Href = $"{BasePath}/wiki/editions"
            }).ToList();

            var model = new ListModel { Heading = "Издания игры", Intro = "Как игра выходила в разных странах.", Items = items };
            return await RenderAsync("Wiki/List.html", model, "Издания", "editions");
        }

        [Get("category")]
        public async Task<IResponseResult> Category(string name)
        {
            string category = (name ?? "").Trim();
            var articles = await Data.Articles.FindAsync(a => string.Equals(a.Category, category, StringComparison.OrdinalIgnoreCase));

            var model = new ListModel
            {
                Heading = "Категория: " + category,
                Intro = articles.Count == 0 ? "В этой категории пока нет статей." : "",
                Items = articles.Select(a => Cards.Of(a, BasePath)).ToList()
            };

            return await RenderAsync("Wiki/List.html", model, "Категория: " + category, "articles");
        }

        [Get("recent")]
        public async Task<IResponseResult> Recent()
        {
            var articles = (await Data.Articles.GetAllAsync()).OrderByDescending(a => a.UpdatedAt).ToList();

            var items = articles.Select(a =>
            {
                CardItem card = Cards.Of(a, BasePath);
                card.Subtitle = a.Category + " · изменена " + Cards.Date(a.UpdatedAt);
                return card;
            }).ToList();

            var model = new ListModel { Heading = "Недавние правки", Intro = "Все статьи, начиная с самых свежих.", Items = items };
            return await RenderAsync("Wiki/List.html", model, "Недавние правки", "recent");
        }

        // ---------- поиск ----------

        [Get("search")]
        public async Task<IResponseResult> Search(string q)
        {
            string query = (q ?? "").Trim();
            if (query.Length > 60)
            {
                query = query.Substring(0, 60);
            }

            var items = new List<CardItem>();

            if (query.Length >= 2)
            {
                items = await SearchCardsAsync(query);
            }

            var model = new ListModel
            {
                Heading = "Поиск",
                Query = query,
                IsSearch = true,
                Intro = query.Length < 2
                    ? "Введите минимум два символа."
                    : (items.Count == 0 ? "Ничего не найдено. Попробуйте другой запрос." : $"Найдено: {items.Count}."),
                Items = items
            };

            return await RenderAsync("Wiki/List.html", model, "Поиск: " + query, "");
        }

        /// <summary>Поиск по статьям, персонажам, оружию и комнатам. Используется и страницей поиска, и AJAX-подсказками.</summary>
        internal async Task<List<CardItem>> SearchCardsAsync(string query)
        {
            static bool Has(string? text, string q) => text != null && text.Contains(q, StringComparison.OrdinalIgnoreCase);

            var result = new List<CardItem>();

            foreach (Article a in await Data.Articles.FindAsync(x => Has(x.Title, query) || Has(x.Summary, query) || Has(x.Content, query)))
            {
                CardItem card = Cards.Of(a, BasePath);
                card.Subtitle = "Статья · " + a.Category;
                result.Add(card);
            }

            foreach (Character c in await Data.Characters.FindAsync(x => Has(x.Name, query) || Has(x.Occupation, query) || Has(x.Description, query)))
            {
                CardItem card = Cards.Of(c, BasePath);
                card.Subtitle = "Персонаж · " + c.Occupation;
                result.Add(card);
            }

            foreach (Weapon w in await Data.Weapons.FindAsync(x => Has(x.Name, query) || Has(x.Description, query)))
            {
                CardItem card = Cards.Of(w, BasePath);
                card.Subtitle = "Оружие · " + w.Kind;
                result.Add(card);
            }

            foreach (Room r in await Data.Rooms.FindAsync(x => Has(x.Name, query) || Has(x.Description, query)))
            {
                result.Add(Cards.Of(r, "Комната", BasePath));
            }

            return result;
        }

        // ---------- комментарии ----------

        [Post("comment")]
        public async Task<IResponseResult> AddComment(string slug, string authorName, string text)
        {
            Article? article = await Data.Articles.GetBySlugAsync(slug);
            if (article == null)
            {
                return IsAjax
                    ? new ApiResult(new { success = false, errors = new[] { "Статья не найдена." } }, 404)
                    : await NotFoundAsync("Такой статьи нет");
            }

            var comment = new Comment
            {
                ArticleId = article.Id,
                AuthorName = (authorName ?? "").Trim(),
                Text = (text ?? "").Trim(),
                CreatedAt = Now()
            };

            // Те же правила, что описаны атрибутами модели и проверяются в браузере
            Dictionary<string, string> errors = FieldValidator.Validate(
                FieldMeta.For(typeof(Comment)),
                field => field == nameof(Comment.AuthorName) ? comment.AuthorName : field == nameof(Comment.Text) ? comment.Text : null);

            if (errors.Count > 0)
            {
                if (IsAjax)
                {
                    return new ApiResult(new { success = false, errors = errors.Values.ToList(), fields = CamelKeys(errors) }, 400);
                }

                ArticleModel page = await BuildArticleModelAsync(article);
                page.Errors = errors.Values.ToList();
                page.AuthorNameValue = comment.AuthorName;
                page.TextValue = comment.Text;
                return await RenderAsync("Wiki/Page.html", page, article.Title, "articles", status: 400);
            }

            await Data.Comments.AddAsync(comment);

            if (IsAjax)
            {
                return new ApiResult(new
                {
                    success = true,
                    comment = new { authorName = comment.AuthorName, text = comment.Text, date = Cards.Date(comment.CreatedAt) }
                });
            }

            return Redirect($"/wiki/page?slug={Uri.EscapeDataString(article.Slug)}#comments");
        }

        // ---------- вспомогательное ----------

        private async Task AddEditLinkAsync(ArticleModel model, string entity, int id)
        {
            SiteUser? user = await CurrentUserAsync();
            if (user != null && (user.Role == Roles.Editor || user.Role == Roles.Admin))
            {
                model.EditHref = $"{BasePath}/admin/edit?entity={entity}&id={id}";
            }
        }
    }
}
