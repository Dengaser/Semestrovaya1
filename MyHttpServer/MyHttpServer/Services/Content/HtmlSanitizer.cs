using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace MyHttpServer.Services.Content
{
    /// <summary>
    /// Очистка HTML из визуального редактора: разрешён небольшой набор тегов без атрибутов
    /// (у ссылок — только безопасный href). Всё остальное вырезается, чтобы в статью
    /// нельзя было вставить скрипт.
    /// </summary>
    public static class HtmlSanitizer
    {
        private static readonly HashSet<string> AllowedTags = new(StringComparer.OrdinalIgnoreCase)
        {
            "p", "br", "b", "strong", "i", "em", "u", "h2", "h3", "h4",
            "ul", "ol", "li", "blockquote", "a", "hr"
        };

        // Пустые (одиночные) теги, у которых нет закрывающей пары
        private static readonly HashSet<string> VoidTags = new(StringComparer.OrdinalIgnoreCase) { "br", "hr" };

        // Содержимое этих тегов удаляется целиком, а не только сам тег
        private static readonly Regex DangerousBlocks = new(
            @"<(script|style|iframe|object|embed|noscript)\b[^>]*>.*?</\1\s*>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

        private static readonly Regex Comments = new(@"<!--.*?-->", RegexOptions.Singleline | RegexOptions.Compiled);

        private static readonly Regex TagRegex = new(@"<(/?)([a-zA-Z][a-zA-Z0-9]*)([^>]*)>", RegexOptions.Compiled);

        private static readonly Regex HrefRegex = new(
            @"\bhref\s*=\s*(?:""([^""]*)""|'([^']*)')", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string Sanitize(string? html)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return string.Empty;
            }

            html = Comments.Replace(html, "");
            html = DangerousBlocks.Replace(html, "");

            var result = new StringBuilder();
            int last = 0;

            foreach (Match match in TagRegex.Matches(html))
            {
                result.Append(EscapeText(html.Substring(last, match.Index - last)));
                result.Append(RebuildTag(match));
                last = match.Index + match.Length;
            }

            result.Append(EscapeText(html.Substring(last)));

            return result.ToString().Trim();
        }

        // Одинокий «<» в тексте превращаем в сущность, чтобы браузер не принял его за начало тега
        private static string EscapeText(string text) => text.Replace("<", "&lt;");

        private static string RebuildTag(Match match)
        {
            bool closing = match.Groups[1].Value == "/";
            string name = match.Groups[2].Value.ToLowerInvariant();

            if (!AllowedTags.Contains(name))
            {
                return string.Empty;
            }

            if (closing)
            {
                return VoidTags.Contains(name) ? string.Empty : $"</{name}>";
            }

            if (name == "a")
            {
                Match href = HrefRegex.Match(match.Groups[3].Value);
                string url = href.Success ? (href.Groups[1].Success ? href.Groups[1].Value : href.Groups[2].Value) : "";
                url = WebUtility.HtmlDecode(url).Trim();

                if (!IsSafeUrl(url))
                {
                    return "<a>";
                }

                return $"<a href=\"{WebUtility.HtmlEncode(url)}\" rel=\"noopener noreferrer\">";
            }

            return $"<{name}>";
        }

        private static bool IsSafeUrl(string url) =>
            url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)
            || url.StartsWith("/", StringComparison.Ordinal)
            || url.StartsWith("#", StringComparison.Ordinal);
    }

    /// <summary>Преобразования обычного текста в безопасную разметку.</summary>
    public static class TextFormat
    {
        /// <summary>Экранирует текст и превращает пустые строки в абзацы.</summary>
        public static string ToParagraphs(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            var paragraphs = text.Replace("\r\n", "\n")
                .Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(p => "<p>" + WebUtility.HtmlEncode(p).Replace("\n", "<br>") + "</p>");

            return string.Concat(paragraphs);
        }
    }
}
