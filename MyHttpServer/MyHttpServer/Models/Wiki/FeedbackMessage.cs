using System.ComponentModel.DataAnnotations.Schema;
using MyHttpServer.Framework.Validation;

namespace MyHttpServer.Models.Wiki
{
    /// <summary>Сообщение из формы обратной связи («Предложить правку»).</summary>
    public class FeedbackMessage
    {
        public const string EmailPattern = @"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$";
        public const string EmailMessage = "Введите корректный email, например name@example.com.";

        public int Id { get; set; }

        [Field("Имя", Required = true, Pattern = Comment.NamePattern, PatternMessage = Comment.NameMessage, InList = true)]
        public string Name { get; set; } = "";

        [Field("Email", Required = true, MaxLength = 120, Pattern = EmailPattern, PatternMessage = EmailMessage, InList = true)]
        public string Email { get; set; } = "";

        [Field("Тема", Type = FieldType.Select, Required = true, Options = "Ошибка на странице|Предложение правки|Вопрос|Другое", InList = true)]
        public string Topic { get; set; } = "";

        [Field("Сообщение", Type = FieldType.TextArea, Required = true, MinLength = 10, MaxLength = 1000)]
        public string Message { get; set; } = "";

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }
    }
}
