using MyHttpServer.Controllers.Wiki;
using MyHttpServer.Framework.Validation;
using MyHttpServer.Models.Wiki;

namespace MyHttpServer.Tests;

[TestClass]
public class ImageRulesTests
{
    // Заголовок PNG (8 байт) в base64 — самая короткая «картинка» для проверки разбора
    private const string TinyPng = "data:image/png;base64,iVBORw0KGgo=";

    // ---------- шаблон значения ----------

    [TestMethod]
    public void Pattern_AcceptsHttpsLink()
    {
        Assert.IsTrue(FieldValidator.IsMatch("https://example.com/miss-scarlett.png", ImageRules.Pattern));
    }

    [TestMethod]
    public void Pattern_AcceptsUploadedImage()
    {
        Assert.IsTrue(FieldValidator.IsMatch(TinyPng, ImageRules.Pattern));
    }

    [TestMethod]
    [DataRow("javascript:alert(1)")]
    [DataRow("data:image/svg+xml;base64,PHN2Zz48L3N2Zz4=")]
    [DataRow("data:text/html;base64,PHNjcmlwdD4=")]
    [DataRow("ftp://example.com/a.png")]
    [DataRow("https://example.com/a\" onerror=\"alert(1)")]
    [DataRow("картинка.png")]
    public void Pattern_RejectsDangerousOrWrongValues(string value)
    {
        Assert.IsFalse(FieldValidator.IsMatch(value, ImageRules.Pattern));
    }

    // ---------- разбор data URL ----------

    [TestMethod]
    public void TryDecode_ValidPng_ReturnsBytesAndType()
    {
        bool ok = ImageRules.TryDecode(TinyPng, out byte[] bytes, out string contentType);

        Assert.IsTrue(ok);
        Assert.AreEqual("image/png", contentType);
        Assert.AreEqual(8, bytes.Length);
    }

    [TestMethod]
    public void TryDecode_BrokenBase64_ReturnsFalse()
    {
        Assert.IsFalse(ImageRules.TryDecode("data:image/png;base64,@@@", out _, out _));
    }

    [TestMethod]
    public void TryDecode_Svg_ReturnsFalse()
    {
        Assert.IsFalse(ImageRules.TryDecode("data:image/svg+xml;base64,PHN2Zz48L3N2Zz4=", out _, out _));
    }

    [TestMethod]
    public void TryDecode_ExternalLinkOrEmpty_ReturnsFalse()
    {
        Assert.IsFalse(ImageRules.TryDecode("https://example.com/a.png", out _, out _));
        Assert.IsFalse(ImageRules.TryDecode("", out _, out _));
        Assert.IsFalse(ImageRules.TryDecode(null, out _, out _));
    }

    // ---------- адрес картинки на странице ----------

    [TestMethod]
    public void CardsImage_Empty_ReturnsEmptyString()
    {
        Assert.AreEqual("", Cards.Image("characters", "miss-scarlett", "", "/connection"));
    }

    [TestMethod]
    public void CardsImage_ExternalLink_IsKeptAsIs()
    {
        string url = "https://example.com/a.png";

        Assert.AreEqual(url, Cards.Image("weapons", "rope", url, "/connection"));
    }

    [TestMethod]
    public void CardsImage_UploadedImage_PointsToImageEndpoint()
    {
        string result = Cards.Image("rooms", "kitchen", TinyPng, "/connection");

        StringAssert.StartsWith(result, "/connection/wiki/image?entity=rooms&slug=kitchen&v=");
    }

    [TestMethod]
    public void CardsImage_VersionChangesWithImage()
    {
        string first = Cards.Image("rooms", "kitchen", TinyPng, "");
        string second = Cards.Image("rooms", "kitchen", "data:image/png;base64,iVBORw0KGgoAAAA=", "");

        Assert.AreNotEqual(first, second);
    }

    // ---------- поле в моделях ----------

    [TestMethod]
    public void Models_HaveImageField()
    {
        foreach (Type type in new[] { typeof(Character), typeof(Weapon), typeof(Room) })
        {
            Assert.IsTrue(FieldMeta.For(type).Any(f => f.Type == FieldType.Image), type.Name);
        }
    }

    [TestMethod]
    public void Validator_ImageField_IsOptionalButChecked()
    {
        FieldMeta field = FieldMeta.For(typeof(Character)).Single(f => f.Name == nameof(Character.ImageUrl));

        Assert.AreEqual(0, FieldValidator.Validate(new[] { field }, _ => "").Count);
        Assert.AreEqual(0, FieldValidator.Validate(new[] { field }, _ => TinyPng).Count);
        Assert.IsTrue(FieldValidator.Validate(new[] { field }, _ => "javascript:alert(1)").ContainsKey(nameof(Character.ImageUrl)));
    }
}
