using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Results;
using MyHttpServer.Framework.Validation;
using MyHttpServer.Models.Views;
using MyHttpServer.Models.Wiki;
using MyHttpServer.Repositories;
using MyHttpServer.Services.Admin;
using MyHttpServer.Services.Content;

namespace MyHttpServer.Controllers.Wiki
{
    /// <summary>
    /// Админ-панель управления контентом. Доступ только для ролей «редактор» и «администратор»;
    /// разделы пользователей и обратной связи — только администратору.
    ///   GET  /admin                       — панель
    ///   GET  /admin/list?entity=…         — таблица записей раздела
    ///   GET  /admin/edit?entity=…[&id=…]  — форма создания / редактирования
    ///   POST /admin/save                  — сохранение
    ///   POST /admin/delete                — удаление
    /// </summary>
    [HttpController("admin")]
    public class AdminController : SiteControllerBase
    {
        private readonly List<IAdminEntity> _entities;

        public AdminController() : this(WikiData.Create())
        {
        }

        public AdminController(WikiData data) : base(data)
        {
            _entities = BuildEntities();
        }

        // Каждый раздел — это одна строка: вся форма, таблица и проверка строятся из атрибутов модели
        private List<IAdminEntity> BuildEntities()
        {
            var roomOptions = new Dictionary<string, Func<Task<List<OptionItem>>>>
            {
                ["rooms"] = async () => (await Data.Rooms.GetAllAsync())
                    .Select(r => new OptionItem { Value = r.Id.ToString(), Label = r.Name })
                    .ToList()
            };

            return new List<IAdminEntity>
            {
                new AdminEntity<Article>("articles", "Статьи", "статью", Data.Articles, beforeSave: (article, actor, isNew) =>
                {
                    DateTime now = Now();
                    article.Slug = article.Slug.ToLowerInvariant();
                    article.UpdatedAt = now;

                    if (isNew)
                    {
                        article.AuthorId = actor.Id;
                        article.CreatedAt = now;
                    }
                }),
                new AdminEntity<Character>("characters", "Персонажи", "персонажа", Data.Characters, beforeSave: (c, _, _) => c.Slug = c.Slug.ToLowerInvariant()),
                new AdminEntity<Weapon>("weapons", "Оружие", "оружие", Data.Weapons, beforeSave: (w, _, _) => w.Slug = w.Slug.ToLowerInvariant()),
                new AdminEntity<Room>("rooms", "Комнаты", "комнату", Data.Rooms, roomOptions, (r, _, _) => r.Slug = r.Slug.ToLowerInvariant()),
                new AdminEntity<Edition>("editions", "Издания", "издание", Data.Editions),
                new AdminEntity<Comment>("comments", "Комментарии", "комментарий", Data.Comments) { CanCreate = false },
                new AdminEntity<FeedbackMessage>("feedback", "Обратная связь", "сообщение", Data.Feedback)
                    { CanCreate = false, CanEdit = false, AdminOnly = true },
                new AdminEntity<SiteUser>("users", "Пользователи", "пользователя", Data.Users)
                    { CanCreate = false, CanDelete = false, AdminOnly = true }
            };
        }

        // ---------- панель ----------

        [Get("")]
        public async Task<IResponseResult> Dashboard()
        {
            (SiteUser? user, IResponseResult? denied) = await RequireStaffAsync();
            if (denied != null) return denied;

            var model = new AdminDashboardModel();

            foreach (IAdminEntity entity in _entities.Where(e => CanOpen(user!, e)))
            {
                model.Sections.Add(new AdminSectionItem
                {
                    Key = entity.Key,
                    Title = entity.Title,
                    Count = await entity.CountAsync(),
                    Href = $"{BasePath}/admin/list?entity={entity.Key}"
                });
            }

            return await RenderAsync("Admin/Dashboard.html", model, "Админ-панель", "admin");
        }

        // ---------- таблица ----------

        [Get("list")]
        public async Task<IResponseResult> Table(string entity, string notice)
        {
            (SiteUser? user, IResponseResult? denied) = await RequireStaffAsync();
            if (denied != null) return denied;

            IAdminEntity? section = FindSection(entity);
            if (section == null || !CanOpen(user!, section))
            {
                return await ForbiddenOrMissingAsync(section);
            }

            var model = new AdminListModel
            {
                Key = section.Key,
                Heading = section.Title,
                CanCreate = section.CanCreate,
                CanEdit = section.CanEdit,
                CanDelete = section.CanDelete,
                Columns = section.ColumnTitles(),
                Rows = await section.ListAsync(),
                Notice = notice ?? ""
            };

            return await RenderAsync("Admin/List.html", model, section.Title, "admin");
        }

        // ---------- форма ----------

        [Get("edit")]
        public async Task<IResponseResult> Edit(string entity, string id)
        {
            (SiteUser? user, IResponseResult? denied) = await RequireStaffAsync();
            if (denied != null) return denied;

            IAdminEntity? section = FindSection(entity);
            if (section == null || !CanOpen(user!, section))
            {
                return await ForbiddenOrMissingAsync(section);
            }

            int? recordId = ParseId(id);
            bool isNew = recordId == null;

            if ((isNew && !section.CanCreate) || (!isNew && !section.CanEdit))
            {
                return await MessageAsync("Действие недоступно", "Эту запись нельзя изменять.", isError: true, status: 403,
                    linkText: "К списку", linkHref: $"{BasePath}/admin/list?entity={section.Key}");
            }

            var model = new AdminFormModel
            {
                Key = section.Key,
                Heading = (isNew ? "Новая запись: " : "Редактирование: ") + section.SingularTitle,
                Id = recordId ?? 0,
                IsNew = isNew,
                Fields = await section.BuildFormAsync(recordId, null, null)
            };

            return await RenderAsync("Admin/Form.html", model, model.Heading, "admin");
        }

        // ---------- сохранение ----------

        [Post("save")]
        public async Task<IResponseResult> Save(string entity, string id)
        {
            (SiteUser? user, IResponseResult? denied) = await RequireStaffAsync();
            if (denied != null) return denied;

            IAdminEntity? section = FindSection(entity);
            if (section == null || !CanOpen(user!, section))
            {
                return await ForbiddenOrMissingAsync(section);
            }

            int? recordId = ParseId(id);
            bool isNew = recordId == null;

            if ((isNew && !section.CanCreate) || (!isNew && !section.CanEdit))
            {
                return await MessageAsync("Действие недоступно", "Эту запись нельзя изменять.", isError: true, status: 403);
            }

            // Значения полей берём из тела запроса: набор полей зависит от раздела
            Func<string, string?> getValue = name => Form[name];

            Dictionary<string, string> errors = await section.SaveAsync(recordId, getValue, user!);

            if (errors.Count > 0)
            {
                var model = new AdminFormModel
                {
                    Key = section.Key,
                    Heading = (isNew ? "Новая запись: " : "Редактирование: ") + section.SingularTitle,
                    Id = recordId ?? 0,
                    IsNew = isNew,
                    Fields = await section.BuildFormAsync(recordId, getValue, errors),
                    Errors = errors.Values.ToList()
                };

                return await RenderAsync("Admin/Form.html", model, model.Heading, "admin", status: 400);
            }

            return Redirect($"/admin/list?entity={section.Key}&notice={Uri.EscapeDataString("Запись сохранена.")}");
        }

        // ---------- удаление ----------

        [Post("delete")]
        public async Task<IResponseResult> Delete(string entity, string id)
        {
            (SiteUser? user, IResponseResult? denied) = await RequireStaffAsync();
            if (denied != null) return denied;

            IAdminEntity? section = FindSection(entity);
            if (section == null || !CanOpen(user!, section))
            {
                return await ForbiddenOrMissingAsync(section);
            }

            int? recordId = ParseId(id);
            if (recordId == null || !section.CanDelete)
            {
                return await MessageAsync("Действие недоступно", "Эту запись нельзя удалить.", isError: true, status: 403);
            }

            await section.DeleteAsync(recordId.Value);

            return Redirect($"/admin/list?entity={section.Key}&notice={Uri.EscapeDataString("Запись удалена.")}");
        }

        // ---------- доступ ----------

        /// <summary>Пускает только вошедших редакторов и администраторов; остальных отправляет на вход или показывает отказ.</summary>
        private async Task<(SiteUser? User, IResponseResult? Denied)> RequireStaffAsync()
        {
            SiteUser? user = await CurrentUserAsync();

            if (user == null)
            {
                return (null, Redirect("/account/login"));
            }

            if (user.Role != Roles.Editor && user.Role != Roles.Admin)
            {
                IResponseResult page = await MessageAsync("Недостаточно прав",
                    "Админ-панель доступна только редакторам и администраторам.", isError: true, status: 403);
                return (user, page);
            }

            return (user, null);
        }

        private static bool CanOpen(SiteUser user, IAdminEntity entity) =>
            !entity.AdminOnly || user.Role == Roles.Admin;

        private IAdminEntity? FindSection(string? key) =>
            _entities.FirstOrDefault(e => string.Equals(e.Key, key, StringComparison.OrdinalIgnoreCase));

        private Task<IResponseResult> ForbiddenOrMissingAsync(IAdminEntity? section) =>
            section == null
                ? NotFoundAsync("Такого раздела нет")
                : MessageAsync("Недостаточно прав", "Этот раздел доступен только администратору.", isError: true, status: 403);

        private static int? ParseId(string? text) =>
            int.TryParse(text, out int id) && id > 0 ? id : null;
    }
}
