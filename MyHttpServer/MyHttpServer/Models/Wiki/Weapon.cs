using System.ComponentModel.DataAnnotations.Schema;
using MyHttpServer.Framework.Validation;
using MyHttpServer.Repositories;

namespace MyHttpServer.Models.Wiki
{
    /// <summary>Орудие убийства.</summary>
    public class Weapon : ISluggable
    {
        public int Id { get; set; }

        [Field("Название", Required = true, MaxLength = 60, InList = true)]
        public string Name { get; set; } = "";

        [Field("Адрес страницы (slug)", Required = true, MaxLength = 60, Pattern = Article.SlugPattern, PatternMessage = Article.SlugMessage, InList = true)]
        public string Slug { get; set; } = "";

        [Field("Значок (эмодзи)", Required = true, MaxLength = 8)]
        public string Icon { get; set; } = "🔪";

        [Field("Тип", Type = FieldType.Select, Required = true, Options = "Холодное оружие|Огнестрельное оружие|Тупой предмет|Удушение", InList = true)]
        public string Kind { get; set; } = "";

        [Field("Описание", Type = FieldType.TextArea, Required = true, MaxLength = 2000)]
        public string Description { get; set; } = "";

        [Column("image_url")]
        [Field("Изображение", Type = FieldType.Image, MaxLength = ImageRules.MaxLength,
            Pattern = ImageRules.Pattern, PatternMessage = ImageRules.Message, Hint = ImageRules.Hint)]
        public string ImageUrl { get; set; } = "";
    }
}
