using System.ComponentModel.DataAnnotations.Schema;
using MyHttpServer.Framework.Validation;

namespace MyHttpServer.Models.Wiki
{
    /// <summary>Роли пользователей сайта.</summary>
    public static class Roles
    {
        public const string Reader = "reader";
        public const string Editor = "editor";
        public const string Admin = "admin";
    }

    /// <summary>Зарегистрированный пользователь вики.</summary>
    public class SiteUser
    {
        public const string LoginPattern = @"^[A-Za-z0-9_]{3,20}$";
        public const string LoginMessage = "Логин: 3–20 символов, только латинские буквы, цифры и подчёркивание.";

        // Минимум 8 символов, хотя бы одна буква и одна цифра
        public const string PasswordPattern = @"^(?=.*\p{L})(?=.*\d).{8,64}$";
        public const string PasswordMessage = "Пароль: от 8 до 64 символов, минимум одна буква и одна цифра.";

        public int Id { get; set; }

        [Field("Логин", Required = true, Pattern = LoginPattern, PatternMessage = LoginMessage, ReadOnlyOnEdit = true, InList = true)]
        public string Login { get; set; } = "";

        [Field("Отображаемое имя", Required = true, Pattern = Comment.NamePattern, PatternMessage = Comment.NameMessage, InList = true)]
        [Column("display_name")]
        public string DisplayName { get; set; } = "";

        [Field("Email", Required = true, MaxLength = 120, Pattern = FeedbackMessage.EmailPattern, PatternMessage = FeedbackMessage.EmailMessage, InList = true)]
        public string Email { get; set; } = "";

        [Field("Роль", Type = FieldType.Select, Required = true, Options = "reader|editor|admin", InList = true)]
        public string Role { get; set; } = Roles.Reader;

        // Хеш пароля никогда не попадает в формы и шаблоны
        [Column("password_hash")]
        public string PasswordHash { get; set; } = "";

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }
    }
}
