using System.ComponentModel.DataAnnotations.Schema;
using MyHttpServer.Framework.Validation;

namespace MyHttpServer.Models.Wiki
{
    /// <summary>Комментарий читателя под статьёй.</summary>
    public class Comment
    {
        public const string NamePattern = @"^[\p{L}][\p{L} .'-]{1,39}$";
        public const string NameMessage = "Имя: от 2 до 40 символов, только буквы, пробел, точка, апостроф и дефис.";

        public int Id { get; set; }

        [Column("article_id")]
        public int ArticleId { get; set; }

        [Field("Имя", Required = true, Pattern = NamePattern, PatternMessage = NameMessage, InList = true)]
        [Column("author_name")]
        public string AuthorName { get; set; } = "";

        [Field("Комментарий", Type = FieldType.TextArea, Required = true, MinLength = 3, MaxLength = 500, InList = true)]
        public string Text { get; set; } = "";

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }
    }
}
