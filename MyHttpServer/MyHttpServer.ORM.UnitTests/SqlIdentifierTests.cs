namespace MyHttpServer.ORM.UnitTests;

[TestClass]
public class SqlIdentifierTests
{
    [DataTestMethod]
    [DataRow("Users")]
    [DataRow("products")]
    [DataRow("_temp")]
    [DataRow("user_accounts2")]
    public void IsValid_AllowedNames_ReturnsTrue(string name) =>
        Assert.IsTrue(SqlIdentifier.IsValid(name));

    [DataTestMethod]
    [DataRow("Users; DROP TABLE Users")]
    [DataRow("Users--")]
    [DataRow("us ers")]
    [DataRow("1users")]
    [DataRow("users'")]
    [DataRow("public.users")]
    [DataRow("\"Users\"")]
    [DataRow("Пользователи")]
    public void IsValid_DangerousOrMalformedNames_ReturnsFalse(string name) =>
        Assert.IsFalse(SqlIdentifier.IsValid(name));

    [TestMethod]
    public void IsValid_TooLongName_ReturnsFalse() =>
        Assert.IsFalse(SqlIdentifier.IsValid(new string('a', SqlIdentifier.MaxLength + 1)));

    [TestMethod]
    public void IsValid_NullOrEmpty_ReturnsFalse()
    {
        Assert.IsFalse(SqlIdentifier.IsValid(null));
        Assert.IsFalse(SqlIdentifier.IsValid(""));
    }

    [TestMethod]
    public void Validate_ValidName_ReturnsSameName() =>
        Assert.AreEqual("Users", SqlIdentifier.Validate("Users"));

    [DataTestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("Users; DROP TABLE Users")]
    public void Validate_InvalidName_ThrowsArgumentException(string? name) =>
        Assert.ThrowsException<ArgumentException>(() => SqlIdentifier.Validate(name));
}
