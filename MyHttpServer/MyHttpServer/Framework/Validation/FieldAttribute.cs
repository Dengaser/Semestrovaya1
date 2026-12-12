namespace MyHttpServer.Framework.Validation
{
    /// <summary>Вид поля формы.</summary>
    public enum FieldType
    {
        Text,
        TextArea,
        /// <summary>Текст с оформлением (визуальный редактор). Хранится как очищенный HTML.</summary>
        Html,
        Number,
        Checkbox,
        Select,
        /// <summary>Изображение: ссылка http(s) или загруженный файл (хранится как data URL).</summary>
        Image
    }

    /// <summary>
    /// Описывает поле сущности: подпись, тип и правила проверки.
    /// Одни и те же правила используются и на сервере (FieldValidator),
    /// и на клиенте (атрибуты required/maxlength/pattern в форме + validate.js).
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class FieldAttribute : Attribute
    {
        public string Label { get; }
        public FieldType Type { get; init; } = FieldType.Text;
        public bool Required { get; init; }
        public int MaxLength { get; init; }
        public int MinLength { get; init; }
        /// <summary>Регулярное выражение, которому должно соответствовать значение.</summary>
        public string? Pattern { get; init; }
        /// <summary>Сообщение, если значение не подходит под <see cref="Pattern"/>.</summary>
        public string? PatternMessage { get; init; }
        /// <summary>Подсказка под полем.</summary>
        public string? Hint { get; init; }
        /// <summary>Допустимые значения для Select через «|» (например, «Правила|История»).</summary>
        public string? Options { get; init; }
        /// <summary>Ключ источника вариантов для Select, значения которого берутся из БД (например, «rooms»).</summary>
        public string? OptionsSource { get; init; }
        /// <summary>При редактировании существующей записи поле только для чтения (например, логин).</summary>
        public bool ReadOnlyOnEdit { get; init; }
        public int Min { get; init; }
        public int Max { get; init; } = int.MaxValue;
        /// <summary>Показывать ли значение в таблице админки.</summary>
        public bool InList { get; init; }

        public FieldAttribute(string label)
        {
            Label = label;
        }
    }
}
