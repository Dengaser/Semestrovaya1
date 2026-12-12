using MyHttpServer.Framework.Validation;
using MyHttpServer.Models.Wiki;
using MyHttpServer.Services.Content;
using MyHttpServer.Services.Security;

namespace MyHttpServer.Tests;

[TestClass]
public class WikiSupportTests
{
    // ---------- HtmlSanitizer ----------

    [TestMethod]
    public void Sanitizer_AllowedTags_AreKept()
    {
        string result = HtmlSanitizer.Sanitize("<h2>Заголовок</h2><p>Текст <b>жирный</b> и <i>курсив</i></p><ul><li>раз</li></ul>");

        Assert.AreEqual("<h2>Заголовок</h2><p>Текст <b>жирный</b> и <i>курсив</i></p><ul><li>раз</li></ul>", result);
    }

    [TestMethod]
    public void Sanitizer_ScriptBlock_IsRemovedWithContent()
    {
        string result = HtmlSanitizer.Sanitize("<p>Привет</p><script>alert('xss')</script>");

        Assert.AreEqual("<p>Привет</p>", result);
    }

    [TestMethod]
    public void Sanitizer_EventHandlerAttributes_AreStripped()
    {
        string result = HtmlSanitizer.Sanitize("<p onclick=\"steal()\" style=\"color:red\">Текст</p>");

        Assert.AreEqual("<p>Текст</p>", result);
    }

    [TestMethod]
    public void Sanitizer_UnknownTags_AreRemovedButTextStays()
    {
        string result = HtmlSanitizer.Sanitize("<img src=x onerror=alert(1)><div>Текст</div>");

        Assert.AreEqual("Текст", result);
    }

    [TestMethod]
    public void Sanitizer_JavascriptLink_IsNeutralised()
    {
        string result = HtmlSanitizer.Sanitize("<a href=\"javascript:alert(1)\">ссылка</a>");

        Assert.AreEqual("<a>ссылка</a>", result);
    }

    [TestMethod]
    public void Sanitizer_HttpsLink_IsKept()
    {
        string result = HtmlSanitizer.Sanitize("<a href=\"https://example.com/a?b=1\" onclick=\"x()\">сайт</a>");

        StringAssert.Contains(result, "href=\"https://example.com/a?b=1\"");
        Assert.IsFalse(result.Contains("onclick"));
    }

    [TestMethod]
    public void Sanitizer_StrayLessThan_IsEscaped()
    {
        string result = HtmlSanitizer.Sanitize("<p>2 < 3</p>");

        Assert.AreEqual("<p>2 &lt; 3</p>", result);
    }

    [TestMethod]
    public void Sanitizer_EmptyInput_ReturnsEmpty()
    {
        Assert.AreEqual("", HtmlSanitizer.Sanitize(null));
        Assert.AreEqual("", HtmlSanitizer.Sanitize("   "));
    }

    [TestMethod]
    public void ToParagraphs_EncodesHtmlAndSplitsParagraphs()
    {
        string result = TextFormat.ToParagraphs("Первый <абзац>\n\nВторой");

        Assert.AreEqual("<p>Первый &lt;абзац&gt;</p><p>Второй</p>", result);
    }

    // ---------- PasswordHasher ----------

    [TestMethod]
    public void PasswordHasher_CorrectPassword_Verifies()
    {
        string hash = PasswordHasher.Hash("Secret123");

        Assert.IsTrue(PasswordHasher.Verify("Secret123", hash));
    }

    [TestMethod]
    public void PasswordHasher_WrongPassword_Fails()
    {
        string hash = PasswordHasher.Hash("Secret123");

        Assert.IsFalse(PasswordHasher.Verify("secret123", hash));
    }

    [TestMethod]
    public void PasswordHasher_SamePasswordTwice_GivesDifferentHashes()
    {
        Assert.AreNotEqual(PasswordHasher.Hash("Secret123"), PasswordHasher.Hash("Secret123"));
    }

    [TestMethod]
    [DataRow((string?)null)]
    [DataRow("")]
    [DataRow("not-a-hash")]
    [DataRow("###:###")]
    public void PasswordHasher_MalformedStoredValue_DoesNotThrowAndFails(string? stored)
    {
        Assert.IsFalse(PasswordHasher.Verify("whatever", stored));
    }

    [TestMethod]
    public void PasswordHasher_SeededAdminHashFromSqlScript_Matches()
    {
        // Хеш из Database/cluedo.sql: если проверка не проходит, войти под admin / Admin123! не получится
        const string seeded = "AQIDBAUGBwgJCgsMDQ4PEA==:HcXuAK10SjWLJPp2fjPLGDZzYBUHjuLTj/VUPgmfEuE=";

        Assert.IsTrue(PasswordHasher.Verify("Admin123!", seeded));
    }

    // ---------- FieldValidator ----------

    private static Dictionary<string, string> ValidateComment(string name, string text) =>
        FieldValidator.Validate(FieldMeta.For(typeof(Comment)),
            field => field == nameof(Comment.AuthorName) ? name : field == nameof(Comment.Text) ? text : null);

    [TestMethod]
    public void Validator_ValidComment_HasNoErrors()
    {
        Assert.AreEqual(0, ValidateComment("Анна-Мария", "Отличная статья!").Count);
    }

    [TestMethod]
    public void Validator_EmptyRequiredFields_ReportErrors()
    {
        var errors = ValidateComment("", "");

        Assert.IsTrue(errors.ContainsKey(nameof(Comment.AuthorName)));
        Assert.IsTrue(errors.ContainsKey(nameof(Comment.Text)));
    }

    [TestMethod]
    public void Validator_NameWithDigits_FailsPattern()
    {
        var errors = ValidateComment("Anna123", "Нормальный текст");

        Assert.IsTrue(errors.ContainsKey(nameof(Comment.AuthorName)));
        Assert.IsFalse(errors.ContainsKey(nameof(Comment.Text)));
    }

    [TestMethod]
    public void Validator_TooLongText_Fails()
    {
        var errors = ValidateComment("Анна", new string('а', 501));

        Assert.IsTrue(errors.ContainsKey(nameof(Comment.Text)));
    }

    [TestMethod]
    public void Validator_TooShortText_Fails()
    {
        var errors = ValidateComment("Анна", "ок");

        Assert.IsTrue(errors.ContainsKey(nameof(Comment.Text)));
    }

    [TestMethod]
    [DataRow("name@example.com", true)]
    [DataRow("a.b@c.ru", true)]
    [DataRow("no-at-sign.ru", false)]
    [DataRow("a@b", false)]
    [DataRow("a b@c.ru", false)]
    public void Validator_EmailPattern(string email, bool expected)
    {
        Assert.AreEqual(expected, FieldValidator.IsMatch(email, FeedbackMessage.EmailPattern));
    }

    [TestMethod]
    [DataRow("rules", true)]
    [DataRow("secret-passages", true)]
    [DataRow("Rules", false)]
    [DataRow("two--dashes", false)]
    [DataRow("пробел нельзя", false)]
    public void Validator_SlugPattern(string slug, bool expected)
    {
        Assert.AreEqual(expected, FieldValidator.IsMatch(slug, Article.SlugPattern));
    }

    [TestMethod]
    public void Validator_NumberOutOfRange_Fails()
    {
        var fields = FieldMeta.For(typeof(Edition));

        var errors = FieldValidator.Validate(fields, field => field == nameof(Edition.Year) ? "1800" : null);

        Assert.IsTrue(errors.ContainsKey(nameof(Edition.Year)));
    }

    [TestMethod]
    public void Validator_SelectValueNotInList_Fails()
    {
        var fields = FieldMeta.For(typeof(Weapon));

        var errors = FieldValidator.Validate(fields, field => field == nameof(Weapon.Kind) ? "Лазерная пушка" : null);

        Assert.IsTrue(errors.ContainsKey(nameof(Weapon.Kind)));
    }

    [TestMethod]
    public void Validator_EmptyVisualEditorText_CountsAsEmpty()
    {
        var fields = FieldMeta.For(typeof(Article));

        var errors = FieldValidator.Validate(fields, field => field == nameof(Article.Content) ? "<p><br></p>" : null);

        Assert.IsTrue(errors.ContainsKey(nameof(Article.Content)));
    }

    [TestMethod]
    public void FieldMeta_ReadsFieldsFromModelAttributes()
    {
        var names = FieldMeta.For(typeof(Character)).Select(f => f.Name).ToList();

        CollectionAssert.AreEqual(new[] { "Name", "Slug", "Color", "Occupation", "Description" }, names);
    }
}
