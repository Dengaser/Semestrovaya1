using System.Globalization;
using System.Reflection;
using MyHttpServer.Framework.Validation;
using MyHttpServer.Models.Views;
using MyHttpServer.Models.Wiki;
using MyHttpServer.Repositories;
using MyHttpServer.Services.Content;

namespace MyHttpServer.Services.Admin
{
    /// <summary>
    /// Универсальный CRUD для любой сущности, поля которой описаны атрибутами <see cref="FieldAttribute"/>:
    /// из них строятся форма, таблица и серверная проверка. Так одна реализация обслуживает все разделы админки.
    /// </summary>
    public sealed class AdminEntity<T> : IAdminEntity where T : class, new()
    {
        private readonly IRepository<T> _repository;
        private readonly List<FieldMeta> _fields = FieldMeta.For(typeof(T));
        private readonly PropertyInfo? _idProperty = typeof(T).GetProperty("Id");
        private readonly IReadOnlyDictionary<string, Func<Task<List<OptionItem>>>> _optionSources;
        private readonly Action<T, SiteUser, bool>? _beforeSave;

        public string Key { get; }
        public string Title { get; }
        public string SingularTitle { get; }
        public bool CanCreate { get; init; } = true;
        public bool CanEdit { get; init; } = true;
        public bool CanDelete { get; init; } = true;
        public bool AdminOnly { get; init; }

        public AdminEntity(
            string key,
            string title,
            string singularTitle,
            IRepository<T> repository,
            IReadOnlyDictionary<string, Func<Task<List<OptionItem>>>>? optionSources = null,
            Action<T, SiteUser, bool>? beforeSave = null)
        {
            Key = key;
            Title = title;
            SingularTitle = singularTitle;
            _repository = repository;
            _optionSources = optionSources ?? new Dictionary<string, Func<Task<List<OptionItem>>>>();
            _beforeSave = beforeSave;
        }

        public List<string> ColumnTitles() =>
            _fields.Where(f => f.Attribute.InList).Select(f => f.Label).ToList();

        public async Task<int> CountAsync() => (await _repository.GetAllAsync()).Count;

        public async Task<List<AdminRow>> ListAsync()
        {
            var all = await _repository.GetAllAsync();
            var columns = _fields.Where(f => f.Attribute.InList).ToList();

            return all.Select(entity => new AdminRow
            {
                Id = GetId(entity),
                Cells = columns.Select(c => Shorten(ToText(c.Property.GetValue(entity)), 80)).ToList()
            }).ToList();
        }

        public async Task<List<FormField>> BuildFormAsync(int? id, Func<string, string?>? enteredValues, IReadOnlyDictionary<string, string>? errors)
        {
            // Для новой записи берём значения по умолчанию из самой модели (например, цвет или значок)
            T entity = id.HasValue ? (await _repository.GetByIdAsync(id.Value) ?? new T()) : new T();
            bool isEdit = id.HasValue;
            var result = new List<FormField>();

            foreach (FieldMeta meta in _fields)
            {
                FieldAttribute rule = meta.Attribute;
                string value = enteredValues != null
                    ? (enteredValues(meta.Name) ?? "")
                    : ToText(meta.Property.GetValue(entity));

                var field = new FormField
                {
                    Name = meta.Name,
                    Label = meta.Label,
                    Value = value,
                    Hint = rule.Hint ?? "",
                    Error = errors != null && errors.TryGetValue(meta.Name, out var error) ? error : "",
                    Required = rule.Required,
                    MaxLength = rule.MaxLength,
                    MinLength = rule.MinLength,
                    Pattern = rule.Pattern ?? "",
                    PatternMessage = rule.PatternMessage ?? "",
                    ReadOnly = isEdit && rule.ReadOnlyOnEdit,
                    IsText = meta.Type == FieldType.Text,
                    IsTextArea = meta.Type == FieldType.TextArea,
                    IsHtml = meta.Type == FieldType.Html,
                    IsNumber = meta.Type == FieldType.Number,
                    IsCheckbox = meta.Type == FieldType.Checkbox,
                    IsSelect = meta.Type == FieldType.Select,
                    IsImage = meta.Type == FieldType.Image,
                    Checked = meta.Type == FieldType.Checkbox && IsTrue(value),
                    Min = rule.Min.ToString(CultureInfo.InvariantCulture),
                    Max = rule.Max == int.MaxValue ? "" : rule.Max.ToString(CultureInfo.InvariantCulture)
                };

                if (meta.Type == FieldType.Select)
                {
                    List<OptionItem> options = await GetOptionsAsync(meta);
                    // Пустой вариант нужен и для необязательных полей (связи), и чтобы не выбирать значение молча
                    options.Insert(0, new OptionItem { Value = "", Label = rule.Required ? "— выберите —" : "— нет —" });
                    foreach (OptionItem option in options)
                    {
                        option.Selected = option.Value == value;
                    }

                    field.Options = options;
                }

                result.Add(field);
            }

            return result;
        }

        public async Task<Dictionary<string, string>> SaveAsync(int? id, Func<string, string?> getValue, SiteUser actor)
        {
            bool isEdit = id.HasValue;
            T? entity = isEdit ? await _repository.GetByIdAsync(id!.Value) : new T();

            if (entity == null)
            {
                return new Dictionary<string, string> { [""] = "Запись не найдена: возможно, её уже удалили." };
            }

            // Поля «только для чтения» при редактировании не проверяем и не меняем
            var editable = _fields.Where(f => !(isEdit && f.Attribute.ReadOnlyOnEdit)).ToList();

            var dynamicOptions = new Dictionary<string, List<OptionItem>>();
            foreach (FieldMeta meta in editable.Where(f => f.Attribute.OptionsSource != null))
            {
                dynamicOptions[meta.Attribute.OptionsSource!] = await GetOptionsAsync(meta);
            }

            Dictionary<string, string> errors = FieldValidator.Validate(editable, getValue, dynamicOptions);

            // Адрес страницы должен быть уникальным в пределах таблицы
            if (entity is ISluggable && !errors.ContainsKey("Slug"))
            {
                string slug = (getValue("Slug") ?? "").Trim().ToLowerInvariant();
                int currentId = id ?? 0;
                var clash = await _repository.FindAsync(e =>
                    e is ISluggable s
                    && string.Equals(s.Slug, slug, StringComparison.OrdinalIgnoreCase)
                    && GetId(e) != currentId);

                if (clash.Count > 0)
                {
                    errors["Slug"] = "Такой адрес уже занят, выберите другой.";
                }
            }

            if (errors.Count > 0)
            {
                return errors;
            }

            foreach (FieldMeta meta in editable)
            {
                Assign(entity, meta, getValue(meta.Name));
            }

            _beforeSave?.Invoke(entity, actor, !isEdit);

            if (isEdit)
            {
                await _repository.UpdateAsync(id!.Value, entity);
            }
            else
            {
                await _repository.AddAsync(entity);
            }

            return errors;
        }

        public Task DeleteAsync(int id) => _repository.DeleteAsync(id);

        // ---------- вспомогательные методы ----------

        private async Task<List<OptionItem>> GetOptionsAsync(FieldMeta meta)
        {
            string? source = meta.Attribute.OptionsSource;

            if (source != null && _optionSources.TryGetValue(source, out var provider))
            {
                return await provider();
            }

            return meta.StaticOptions();
        }

        private int GetId(T entity) => _idProperty?.GetValue(entity) is int value ? value : 0;

        private static void Assign(T entity, FieldMeta meta, string? raw)
        {
            string text = (raw ?? "").Trim();
            Type type = meta.Property.PropertyType;
            Type target = Nullable.GetUnderlyingType(type) ?? type;
            object? value;

            if (target == typeof(string))
            {
                value = meta.Type == FieldType.Html ? HtmlSanitizer.Sanitize(text) : text;
            }
            else if (target == typeof(int))
            {
                value = text.Length == 0 ? null : int.Parse(text, CultureInfo.InvariantCulture);
            }
            else if (target == typeof(bool))
            {
                value = IsTrue(text);
            }
            else
            {
                throw new NotSupportedException($"Тип поля {meta.Name} не поддерживается формой.");
            }

            // Для int (не nullable) пустое значение невозможно: Required проверен выше
            if (value == null && Nullable.GetUnderlyingType(type) == null && type.IsValueType)
            {
                value = Activator.CreateInstance(type);
            }

            meta.Property.SetValue(entity, value);
        }

        private static bool IsTrue(string? text) =>
            text != null && (text.Equals("true", StringComparison.OrdinalIgnoreCase)
                             || text.Equals("on", StringComparison.OrdinalIgnoreCase)
                             || text == "1");

        private static string ToText(object? value) => value switch
        {
            null => "",
            bool flag => flag ? "true" : "",
            DateTime date => date.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? ""
        };

        private static string Shorten(string text, int max) =>
            text.Length <= max ? text : text.Substring(0, max - 1) + "…";
    }
}
