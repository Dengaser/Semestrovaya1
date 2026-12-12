using System.ComponentModel.DataAnnotations.Schema;
using MyHttpServer.Framework.Validation;
using MyHttpServer.Repositories;

namespace MyHttpServer.Models.Wiki
{
    /// <summary>Подозреваемый (персонаж игры).</summary>
    public class Character : ISluggable
    {
        public int Id { get; set; }

        [Field("Имя", Required = true, MaxLength = 60, InList = true)]
        public string Name { get; set; } = "";

        [Field("Адрес страницы (slug)", Required = true, MaxLength = 60, Pattern = Article.SlugPattern, PatternMessage = Article.SlugMessage, InList = true)]
        public string Slug { get; set; } = "";

        [Field("Цвет фишки", Required = true, Pattern = @"^#[0-9a-fA-F]{6}$", PatternMessage = "Цвет в формате #RRGGBB, например #b3202a.",
            Hint = "Формат #RRGGBB.", InList = true)]
        public string Color { get; set; } = "#888888";

        [Field("Род занятий", Required = true, MaxLength = 80)]
        public string Occupation { get; set; } = "";

        [Field("Описание", Type = FieldType.TextArea, Required = true, MaxLength = 2000)]
        public string Description { get; set; } = "";

        [Column("image_url")]
        [Field("Изображение", Type = FieldType.Image, MaxLength = ImageRules.MaxLength,
            Pattern = ImageRules.Pattern, PatternMessage = ImageRules.Message, Hint = ImageRules.Hint)]
        public string ImageUrl { get; set; } = "";
    }
}
