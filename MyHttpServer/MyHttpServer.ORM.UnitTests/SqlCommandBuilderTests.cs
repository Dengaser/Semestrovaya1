using MyHttpServer.ORM.UnitTests.Models;

namespace MyHttpServer.ORM.UnitTests;

[TestClass]
public class SqlCommandBuilderTests
{
    private static object? Param(SqlCommandDefinition cmd, string name) =>
        cmd.Parameters.Single(p => p.Name == name).Value;

    // ---------- SELECT ----------

    [TestMethod]
    public void BuildSelectAll_ProducesSelectStar()
    {
        var cmd = SqlCommandBuilder.BuildSelectAll("Users");

        Assert.AreEqual("SELECT * FROM Users", cmd.Text);
        Assert.AreEqual(0, cmd.Parameters.Count);
    }

    [TestMethod]
    public void BuildSelectById_UsesParameter()
    {
        var cmd = SqlCommandBuilder.BuildSelectById("Users", 3);

        Assert.AreEqual("SELECT * FROM Users WHERE Id = @id", cmd.Text);
        Assert.AreEqual(3, Param(cmd, "@id"));
    }

    // ---------- INSERT ----------

    [TestMethod]
    public void BuildInsert_User_ExcludesIdAndUsesParameters()
    {
        var user = new User { Id = 99, Name = "Oleg", Email = "oleg@example.com", Age = 22 };

        var cmd = SqlCommandBuilder.BuildInsert("Users", user);

        Assert.AreEqual("INSERT INTO Users (Name, Email, Age) VALUES (@p_Name, @p_Email, @p_Age)", cmd.Text);
        Assert.AreEqual(3, cmd.Parameters.Count);
        Assert.AreEqual("Oleg", Param(cmd, "@p_Name"));
        Assert.AreEqual("oleg@example.com", Param(cmd, "@p_Email"));
        Assert.AreEqual(22, Param(cmd, "@p_Age"));
        Assert.IsFalse(cmd.Parameters.Any(p => p.Name == "@p_Id"));
    }

    [TestMethod]
    public void BuildInsert_ValuesNeverAppearInSqlText()
    {
        var user = new User { Name = "x'); DROP TABLE Users;--", Email = "e", Age = 1 };

        var cmd = SqlCommandBuilder.BuildInsert("Users", user);

        Assert.IsFalse(cmd.Text.Contains("DROP"));
        Assert.AreEqual("x'); DROP TABLE Users;--", Param(cmd, "@p_Name"));
    }

    [TestMethod]
    public void BuildInsert_Product_WorksWithAnotherModel()
    {
        var product = new Product { Name = "Mouse", Price = 19.99m, Stock = 5 };

        var cmd = SqlCommandBuilder.BuildInsert("Products", product);

        Assert.AreEqual("INSERT INTO Products (Name, Price, Stock) VALUES (@p_Name, @p_Price, @p_Stock)", cmd.Text);
        Assert.AreEqual(19.99m, Param(cmd, "@p_Price"));
    }

    [TestMethod]
    public void BuildInsert_UsesColumnAttributeAndSkipsNotMapped()
    {
        var model = new SpecialModel { FullName = "Ivan", Role = Role.Admin, Secret = "s" };

        var cmd = SqlCommandBuilder.BuildInsert("Specials", model);

        StringAssert.Contains(cmd.Text, "full_name");
        Assert.IsFalse(cmd.Text.Contains("Secret"));
        Assert.AreEqual(1, Param(cmd, "@p_Role")); // enum → число
        Assert.IsNull(Param(cmd, "@p_CreatedAt"));
    }

    [TestMethod]
    public void BuildInsert_InvalidTable_Throws()
    {
        var user = new User();
        Assert.ThrowsException<ArgumentException>(() => SqlCommandBuilder.BuildInsert("Users; DROP TABLE Users", user));
        Assert.ThrowsException<ArgumentException>(() => SqlCommandBuilder.BuildInsert("", user));
        Assert.ThrowsException<ArgumentException>(() => SqlCommandBuilder.BuildInsert(null!, user));
    }

    [TestMethod]
    public void BuildInsert_NullEntity_Throws() =>
        Assert.ThrowsException<ArgumentNullException>(() => SqlCommandBuilder.BuildInsert<User>("Users", null!));

    [TestMethod]
    public void BuildInsert_ModelWithOnlyId_Throws() =>
        Assert.ThrowsException<InvalidOperationException>(() => SqlCommandBuilder.BuildInsert("OnlyIds", new OnlyId()));

    // ---------- UPDATE ----------

    [TestMethod]
    public void BuildUpdate_User_SetsAllColumnsExceptIdAndFiltersById()
    {
        var user = new User { Id = 500, Name = "Oleg", Email = "new@example.com", Age = 23 };

        var cmd = SqlCommandBuilder.BuildUpdate("Users", 1, user);

        Assert.AreEqual("UPDATE Users SET Name = @p_Name, Email = @p_Email, Age = @p_Age WHERE Id = @id", cmd.Text);
        Assert.AreEqual(1, Param(cmd, "@id"));
        Assert.AreEqual("new@example.com", Param(cmd, "@p_Email"));
    }

    [TestMethod]
    public void BuildUpdate_NeverChangesPrimaryKey()
    {
        // В модели Id = 500, но обновляется запись 1: Id в SET быть не должно
        var cmd = SqlCommandBuilder.BuildUpdate("Users", 1, new User { Id = 500, Name = "n", Email = "e", Age = 1 });

        string setPart = cmd.Text.Substring(0, cmd.Text.IndexOf(" WHERE", StringComparison.Ordinal));
        Assert.IsFalse(setPart.Contains("Id ="));
        Assert.IsFalse(cmd.Parameters.Any(p => p.Name == "@p_Id"));
        Assert.IsFalse(cmd.Parameters.Any(p => Equals(p.Value, 500)));
    }

    [TestMethod]
    public void BuildUpdate_Product_WorksWithAnotherModel()
    {
        var cmd = SqlCommandBuilder.BuildUpdate("Products", 2, new Product { Name = "Mouse", Price = 25m, Stock = 1 });

        Assert.AreEqual("UPDATE Products SET Name = @p_Name, Price = @p_Price, Stock = @p_Stock WHERE Id = @id", cmd.Text);
    }

    [DataTestMethod]
    [DataRow(0)]
    [DataRow(-5)]
    public void BuildUpdate_NonPositiveId_Throws(int id) =>
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => SqlCommandBuilder.BuildUpdate("Users", id, new User()));

    [TestMethod]
    public void BuildUpdate_InvalidInput_Throws()
    {
        Assert.ThrowsException<ArgumentException>(() => SqlCommandBuilder.BuildUpdate("bad name", 1, new User()));
        Assert.ThrowsException<ArgumentNullException>(() => SqlCommandBuilder.BuildUpdate<User>("Users", 1, null!));
        Assert.ThrowsException<InvalidOperationException>(() => SqlCommandBuilder.BuildUpdate("OnlyIds", 1, new OnlyId()));
    }

    // ---------- DELETE ----------

    [TestMethod]
    public void BuildDelete_UsesParameterizedWhereById()
    {
        var cmd = SqlCommandBuilder.BuildDelete("Users", 4);

        Assert.AreEqual("DELETE FROM Users WHERE Id = @id", cmd.Text);
        Assert.AreEqual(4, Param(cmd, "@id"));
        Assert.AreEqual(1, cmd.Parameters.Count);
    }

    [TestMethod]
    public void BuildDelete_InvalidInput_Throws()
    {
        Assert.ThrowsException<ArgumentException>(() => SqlCommandBuilder.BuildDelete("Users; --", 1));
        Assert.ThrowsException<ArgumentException>(() => SqlCommandBuilder.BuildDelete("", 1));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => SqlCommandBuilder.BuildDelete("Users", 0));
    }
}
