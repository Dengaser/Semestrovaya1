using System.ComponentModel.DataAnnotations.Schema;
using MyHttpServer.Framework.Validation;
using MyHttpServer.Repositories;

namespace MyHttpServer.Models.Wiki
{
    /// <summary>Комната особняка.</summary>
    public class Room : ISluggable
    {
        public int Id { get; set; }

        [Field("Название", Required = true, MaxLength = 60, InList = true)]
        public string Name { get; set; } = "";

        [Field("Адрес страницы (slug)", Required = true, MaxLength = 60, Pattern = Article.SlugPattern, PatternMessage = Article.SlugMessage, InList = true)]
        public string Slug { get; set; } = "";

        [Field("Значок (эмодзи)", Required = true, MaxLength = 8)]
        public string Icon { get; set; } = "🚪";

        [Field("Описание", Type = FieldType.TextArea, Required = true, MaxLength = 2000)]
        public string Description { get; set; } = "";

        [Column("image_url")]
        [Field("Изображение", Type = FieldType.Image, MaxLength = ImageRules.MaxLength,
            Pattern = ImageRules.Pattern, PatternMessage = ImageRules.Message, Hint = ImageRules.Hint)]
        public string ImageUrl { get; set; } = "";

        // Связь «комната → комната»: тайный ход ведёт в другую комнату (может не быть)
        [Column("passage_room_id")]
        [Field("Тайный ход ведёт в", Type = FieldType.Select, OptionsSource = "rooms", Hint = "Оставьте пустым, если тайного хода нет.")]
        public int? PassageRoomId { get; set; }
    }
}
