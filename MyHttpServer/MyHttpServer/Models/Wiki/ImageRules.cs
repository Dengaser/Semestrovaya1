namespace MyHttpServer.Models.Wiki
{
    /// <summary>
    /// Правила для изображений карточек (персонажи, оружие, комнаты).
    /// В поле хранится либо ссылка http(s), либо «data URL» — картинка, загруженная в админке
    /// и заранее сжатая в браузере (так она лежит в БД и не пропадает при пересборке Docker-образа).
    /// SVG намеренно запрещён: через него можно внедрить скрипт.
    /// </summary>
    public static class ImageRules
    {
        /// <summary>Максимальная длина значения поля (около 450 КБ картинки в base64).</summary>
        public const int MaxLength = 600000;

        public const string Pattern =
            @"^(?:https?://[^\s""'<>]{1,500}|data:image/(?:png|jpeg|webp|gif);base64,[A-Za-z0-9+/=]+)$";

        public const string Message =
            "Укажите ссылку, начинающуюся с http:// или https://, либо загрузите файл PNG, JPEG, WebP или GIF.";

        public const string Hint =
            "Загрузите файл (он автоматически сожмётся) или вставьте ссылку на картинку. Поле можно оставить пустым.";

        private static readonly string[] AllowedTypes = { "image/png", "image/jpeg", "image/webp", "image/gif" };

        /// <summary>Значение — загруженная картинка (data URL).</summary>
        public static bool IsDataUrl(string? value) =>
            !string.IsNullOrEmpty(value) && value.StartsWith("data:image/", StringComparison.Ordinal);

        /// <summary>Значение — внешняя ссылка http(s).</summary>
        public static bool IsExternalUrl(string? value) =>
            !string.IsNullOrEmpty(value)
            && (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase));

        /// <summary>Разбирает data URL: возвращает байты картинки и её тип (image/png, image/jpeg…).</summary>
        public static bool TryDecode(string? value, out byte[] bytes, out string contentType)
        {
            bytes = Array.Empty<byte>();
            contentType = "";

            if (value == null || !IsDataUrl(value))
            {
                return false;
            }

            int semicolon = value.IndexOf(';');
            int comma = value.IndexOf(',');

            if (semicolon < 0 || comma < semicolon)
            {
                return false;
            }

            string mime = value.Substring(5, semicolon - 5);
            string encoding = value.Substring(semicolon + 1, comma - semicolon - 1);

            if (!AllowedTypes.Contains(mime) || encoding != "base64")
            {
                return false;
            }

            try
            {
                bytes = Convert.FromBase64String(value.Substring(comma + 1));
            }
            catch (FormatException)
            {
                bytes = Array.Empty<byte>();
                return false;
            }

            contentType = mime;
            return bytes.Length > 0;
        }
    }
}
