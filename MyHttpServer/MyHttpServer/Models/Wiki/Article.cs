using System.ComponentModel.DataAnnotations.Schema;
using MyHttpServer.Framework.Validation;
using MyHttpServer.Repositories;

namespace MyHttpServer.Models.Wiki
{
    /// <summary>Статья вики (правила, история, стратегия и т. д.).</summary>
    public class Article : ISluggable
    {
        public const string SlugPattern = @"^[a-z0-9]+(-[a-z0-9]+)*$";
        public const string SlugMessage = "Только латинские буквы в нижнем регистре, цифры и дефис, например secret-passages.";

        public int Id { get; set; }

        [Field("Заголовок", Required = true, MaxLength = 120, InList = true)]
        public string Title { get; set; } = "";

        [Field("Адрес страницы (slug)", Required = true, MaxLength = 60, Pattern = SlugPattern, PatternMessage = SlugMessage,
            Hint = "Часть ссылки на страницу, например rules.", InList = true)]
        public string Slug { get; set; } = "";

        [Field("Категория", Type = FieldType.Select, Required = true, Options = "Правила|История|Стратегия|Кино|Персонажи", InList = true)]
        public string Category { get; set; } = "";

        [Field("Краткое описание", Type = FieldType.TextArea, Required = true, MaxLength = 300,
            Hint = "Показывается в списках и в результатах поиска.")]
        public string Summary { get; set; } = "";

        [Field("Текст статьи", Type = FieldType.Html, Required = true, MaxLength = 20000)]
        public string Content { get; set; } = "";

        [Column("author_id")]
        public int AuthorId { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }

        [Column("updated_at")]
        public DateTime UpdatedAt { get; set; }
    }
}
