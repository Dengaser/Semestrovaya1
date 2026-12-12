using System.Data.Common;
using Microsoft.Data.Sqlite;
using MyHttpServer.ORM.UnitTests.Models;

namespace MyHttpServer.ORM.UnitTests;

/// <summary>
/// Интеграционные тесты: настоящие CRUD-операции OrmContext на временной SQLite-базе
/// (PostgreSQL для тестов не нужен: ORM работает через DbConnection).
/// </summary>
[TestClass]
public class OrmContextIntegrationTests
{
    private string _dbFile = "";
    private Func<DbConnection> _factory = null!;
    private IOrmContext _orm = null!;

    [TestInitialize]
    public void Init()
    {
        _dbFile = Path.Combine(Path.GetTempPath(), $"orm_tests_{Guid.NewGuid():N}.db");
        string connectionString = $"Data Source={_dbFile};Pooling=False";
        _factory = () => new SqliteConnection(connectionString);

        Execute("""
            CREATE TABLE Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Email TEXT NOT NULL,
                Age INTEGER NOT NULL);
            CREATE TABLE Products (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Price REAL NOT NULL,
                Stock INTEGER NOT NULL);
            """);

        _orm = new OrmContext(_factory);
    }

    [TestCleanup]
    public void Cleanup()
    {
        try { File.Delete(_dbFile); } catch { /* временный файл — не критично */ }
    }

    private void Execute(string sql)
    {
        using var connection = _factory();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    // ---------- User ----------

    [TestMethod]
    public async Task GetAll_EmptyTable_ReturnsEmptyList()
    {
        var users = await _orm.GetAllAsync<User>("Users");

        Assert.AreEqual(0, users.Count);
    }

    [TestMethod]
    public async Task User_Insert_ReturnsOneAndDatabaseAssignsId()
    {
        int affected = await _orm.InsertAsync("Users", new User { Name = "Oleg", Email = "oleg@example.com", Age = 22 });

        Assert.AreEqual(1, affected);
        var users = await _orm.GetAllAsync<User>("Users");
        Assert.AreEqual(1, users.Count);
        Assert.IsTrue(users[0].Id > 0);
        Assert.AreEqual("Oleg", users[0].Name);
        Assert.AreEqual("oleg@example.com", users[0].Email);
        Assert.AreEqual(22, users[0].Age);
    }

    [TestMethod]
    public async Task User_Insert_IgnoresIdFromModel()
    {
        await _orm.InsertAsync("Users", new User { Id = 777, Name = "A", Email = "a@a", Age = 1 });

        var users = await _orm.GetAllAsync<User>("Users");
        Assert.AreEqual(1, users[0].Id); // Id выдала БД, а не модель
    }

    [TestMethod]
    public async Task User_Update_ChangesFieldsAndKeepsId()
    {
        await _orm.InsertAsync("Users", new User { Name = "Oleg", Email = "oleg@example.com", Age = 22 });
        int id = (await _orm.GetAllAsync<User>("Users"))[0].Id;

        int affected = await _orm.UpdateAsync("Users", id, new User { Id = 999, Name = "Oleg", Email = "newoleg@example.com", Age = 23 });

        Assert.AreEqual(1, affected);
        var updated = await _orm.GetByIdAsync<User>("Users", id);
        Assert.IsNotNull(updated);
        Assert.AreEqual(id, updated.Id);                 // первичный ключ не изменился
        Assert.AreEqual("newoleg@example.com", updated.Email);
        Assert.AreEqual(23, updated.Age);
        Assert.IsNull(await _orm.GetByIdAsync<User>("Users", 999));
    }

    [TestMethod]
    public async Task User_Update_MissingRecord_ReturnsZero()
    {
        int affected = await _orm.UpdateAsync("Users", 12345, new User { Name = "x", Email = "x", Age = 1 });

        Assert.AreEqual(0, affected);
    }

    [TestMethod]
    public async Task User_Delete_RemovesRecord()
    {
        await _orm.InsertAsync("Users", new User { Name = "A", Email = "a@a", Age = 1 });
        await _orm.InsertAsync("Users", new User { Name = "B", Email = "b@b", Age = 2 });
        int id = (await _orm.GetAllAsync<User>("Users"))[0].Id;

        int affected = await _orm.DeleteAsync("Users", id);

        Assert.AreEqual(1, affected);
        var rest = await _orm.GetAllAsync<User>("Users");
        Assert.AreEqual(1, rest.Count);
        Assert.AreEqual("B", rest[0].Name);
        Assert.IsNull(await _orm.GetByIdAsync<User>("Users", id));
    }

    [TestMethod]
    public async Task User_Delete_MissingRecord_ReturnsZeroWithoutError()
    {
        int affected = await _orm.DeleteAsync("Users", 12345);

        Assert.AreEqual(0, affected);
    }

    [TestMethod]
    public async Task GetById_ExistingAndMissing()
    {
        await _orm.InsertAsync("Users", new User { Name = "Oleg", Email = "o@o", Age = 5 });
        int id = (await _orm.GetAllAsync<User>("Users"))[0].Id;

        var found = await _orm.GetByIdAsync<User>("Users", id);
        var missing = await _orm.GetByIdAsync<User>("Users", id + 100);

        Assert.AreEqual("Oleg", found?.Name);
        Assert.IsNull(missing);
    }

    // ---------- Product: те же методы, другая модель ----------

    [TestMethod]
    public async Task Product_FullCrudCycle_WorksWithoutChangingOrm()
    {
        // Create
        Assert.AreEqual(1, await _orm.InsertAsync("Products", new Product { Name = "Mouse", Price = 19.99m, Stock = 10 }));
        var all = await _orm.GetAllAsync<Product>("Products");
        Assert.AreEqual(1, all.Count);
        Assert.AreEqual("Mouse", all[0].Name);
        Assert.AreEqual(19.99m, all[0].Price);
        Assert.AreEqual(10, all[0].Stock);
        int id = all[0].Id;

        // Update
        Assert.AreEqual(1, await _orm.UpdateAsync("Products", id, new Product { Name = "Mouse Pro", Price = 29.5m, Stock = 7 }));
        var updated = await _orm.GetByIdAsync<Product>("Products", id);
        Assert.AreEqual("Mouse Pro", updated?.Name);
        Assert.AreEqual(29.5m, updated?.Price);

        // Delete
        Assert.AreEqual(1, await _orm.DeleteAsync("Products", id));
        Assert.AreEqual(0, (await _orm.GetAllAsync<Product>("Products")).Count);
    }

    [TestMethod]
    public async Task TwoModels_UseSeparateTables()
    {
        await _orm.InsertAsync("Users", new User { Name = "U", Email = "u@u", Age = 1 });
        await _orm.InsertAsync("Products", new Product { Name = "P", Price = 1m, Stock = 1 });

        Assert.AreEqual(1, (await _orm.GetAllAsync<User>("Users")).Count);
        Assert.AreEqual(1, (await _orm.GetAllAsync<Product>("Products")).Count);
    }

    // ---------- безопасность и некорректные данные ----------

    [TestMethod]
    public async Task Insert_ValueWithQuotesAndSql_IsStoredAsPlainText()
    {
        const string evil = "O'Brien\"; DROP TABLE Users;--";

        await _orm.InsertAsync("Users", new User { Name = evil, Email = "e@e", Age = 1 });

        var users = await _orm.GetAllAsync<User>("Users"); // таблица жива
        Assert.AreEqual(evil, users[0].Name);
    }

    [TestMethod]
    public async Task InvalidTableName_ThrowsBeforeTouchingDatabase()
    {
        await Assert.ThrowsExceptionAsync<ArgumentException>(() => _orm.GetAllAsync<User>("Users; DROP TABLE Users"));
        await Assert.ThrowsExceptionAsync<ArgumentException>(() => _orm.InsertAsync("", new User()));
        await Assert.ThrowsExceptionAsync<ArgumentException>(() => _orm.DeleteAsync("bad name", 1));

        Assert.AreEqual(0, (await _orm.GetAllAsync<User>("Users")).Count); // таблица на месте
    }

    [TestMethod]
    public async Task NullEntityAndBadId_Throw()
    {
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => _orm.InsertAsync<User>("Users", null!));
        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => _orm.DeleteAsync("Users", 0));
        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => _orm.GetByIdAsync<User>("Users", -1));
    }

    [TestMethod]
    public void Constructor_NullFactory_Throws() =>
        Assert.ThrowsException<ArgumentNullException>(() => new OrmContext(null!));
}
