using System.Data;
using MyHttpServer.ORM.UnitTests.Models;

namespace MyHttpServer.ORM.UnitTests;

[TestClass]
public class EntityMapperTests
{
    // ---------- какие свойства отображаются ----------

    [TestMethod]
    public void GetMappedProperties_PlainModel_ReturnsAllPublicProperties()
    {
        var names = EntityMapper.GetMappedProperties(typeof(User)).Select(p => p.Name).ToArray();

        CollectionAssert.AreEqual(new[] { "Id", "Name", "Email", "Age" }, names);
    }

    [TestMethod]
    public void GetMappedProperties_SkipsNotMappedReadOnlyAndUnsupportedTypes()
    {
        var names = EntityMapper.GetMappedProperties(typeof(SpecialModel)).Select(p => p.Name).ToList();

        CollectionAssert.DoesNotContain(names, "Secret");   // [NotMapped]
        CollectionAssert.DoesNotContain(names, "ReadOnly"); // нет set
        CollectionAssert.DoesNotContain(names, "Tags");     // List<string>
        CollectionAssert.Contains(names, "FullName");
    }

    [TestMethod]
    public void GetMappedProperties_NullType_Throws() =>
        Assert.ThrowsException<ArgumentNullException>(() => EntityMapper.GetMappedProperties(null!));

    [TestMethod]
    public void GetColumnName_UsesColumnAttributeOrPropertyName()
    {
        var props = EntityMapper.GetMappedProperties(typeof(SpecialModel));

        Assert.AreEqual("full_name", EntityMapper.GetColumnName(props.Single(p => p.Name == "FullName")));
        Assert.AreEqual("CreatedAt", EntityMapper.GetColumnName(props.Single(p => p.Name == "CreatedAt")));
    }

    [TestMethod]
    public void IsPrimaryKey_OnlyIdProperty()
    {
        var props = EntityMapper.GetMappedProperties(typeof(User));

        Assert.IsTrue(EntityMapper.IsPrimaryKey(props.Single(p => p.Name == "Id")));
        Assert.IsFalse(EntityMapper.IsPrimaryKey(props.Single(p => p.Name == "Name")));
    }

    // ---------- столбцы ↔ свойства ----------

    [TestMethod]
    public void CreateColumnMap_IgnoresCaseAndUnderscores()
    {
        var map = EntityMapper.CreateColumnMap(new[] { "id", "full_name", "created_at", "is_active", "unknown" }, typeof(SpecialModel));

        Assert.AreEqual("Id", map[0]!.Name);
        Assert.AreEqual("FullName", map[1]!.Name);   // через [Column("full_name")]
        Assert.AreEqual("CreatedAt", map[2]!.Name);  // created_at ↔ CreatedAt
        Assert.AreEqual("IsActive", map[3]!.Name);
        Assert.IsNull(map[4]);                       // лишний столбец
    }

    [TestMethod]
    public void CreateColumnMap_WorksForDifferentModels()
    {
        var userMap = EntityMapper.CreateColumnMap(new[] { "id", "name", "email", "age" }, typeof(User));
        var productMap = EntityMapper.CreateColumnMap(new[] { "id", "name", "price", "stock" }, typeof(Product));

        Assert.AreEqual(typeof(User), userMap[1]!.DeclaringType);
        Assert.AreEqual(typeof(decimal), productMap[2]!.PropertyType);
    }

    [TestMethod]
    public void CreateColumnMap_NullColumns_Throws() =>
        Assert.ThrowsException<ArgumentNullException>(() => EntityMapper.CreateColumnMap(null!, typeof(User)));

    [TestMethod]
    public void MapRecord_FillsPropertiesAndSkipsUnknownColumns()
    {
        var table = new DataTable();
        table.Columns.Add("id", typeof(long));
        table.Columns.Add("name", typeof(string));
        table.Columns.Add("email", typeof(string));
        table.Columns.Add("age", typeof(long));
        table.Columns.Add("extra", typeof(string));
        table.Rows.Add(7L, "Oleg", "oleg@example.com", 22L, "ignored");

        using var reader = table.CreateDataReader();
        reader.Read();
        var map = EntityMapper.CreateColumnMap(new[] { "id", "name", "email", "age", "extra" }, typeof(User));

        var user = EntityMapper.MapRecord<User>(reader, map);

        Assert.AreEqual(7, user.Id);
        Assert.AreEqual("Oleg", user.Name);
        Assert.AreEqual("oleg@example.com", user.Email);
        Assert.AreEqual(22, user.Age);
    }

    [TestMethod]
    public void MapRecord_DbNullIntoNullableProperty_GivesNull()
    {
        var table = new DataTable();
        table.Columns.Add("created_at", typeof(DateTime));
        table.Rows.Add(DBNull.Value);

        using var reader = table.CreateDataReader();
        reader.Read();
        var map = EntityMapper.CreateColumnMap(new[] { "created_at" }, typeof(SpecialModel));

        Assert.IsNull(EntityMapper.MapRecord<SpecialModel>(reader, map).CreatedAt);
    }

    // ---------- преобразование значений SQL → C# ----------

    [TestMethod]
    public void ConvertValue_Int64ToInt32() =>
        Assert.AreEqual(5, EntityMapper.ConvertValue(5L, typeof(int)));

    [TestMethod]
    public void ConvertValue_Int64ToBool() =>
        Assert.AreEqual(true, EntityMapper.ConvertValue(1L, typeof(bool)));

    [TestMethod]
    public void ConvertValue_DoubleToDecimal() =>
        Assert.AreEqual(19.99m, EntityMapper.ConvertValue(19.99d, typeof(decimal)));

    [TestMethod]
    public void ConvertValue_SameType_ReturnsAsIs()
    {
        var value = "text";
        Assert.AreSame(value, EntityMapper.ConvertValue(value, typeof(string)));
    }

    [TestMethod]
    public void ConvertValue_StringToGuid()
    {
        var guid = Guid.NewGuid();
        Assert.AreEqual(guid, EntityMapper.ConvertValue(guid.ToString(), typeof(Guid)));
    }

    [TestMethod]
    public void ConvertValue_NumberAndStringToEnum()
    {
        Assert.AreEqual(Role.Admin, EntityMapper.ConvertValue(1L, typeof(Role)));
        Assert.AreEqual(Role.Admin, EntityMapper.ConvertValue("admin", typeof(Role)));
    }

    [TestMethod]
    public void ConvertValue_DateTimeToNullableDateTimeOffset()
    {
        var dt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var result = EntityMapper.ConvertValue(dt, typeof(DateTimeOffset?));

        Assert.AreEqual(new DateTimeOffset(dt), result);
    }

    [TestMethod]
    public void ConvertValue_NullIntoNullableOrReference_ReturnsNull()
    {
        Assert.IsNull(EntityMapper.ConvertValue(DBNull.Value, typeof(int?)));
        Assert.IsNull(EntityMapper.ConvertValue(null, typeof(string)));
    }

    [TestMethod]
    public void ConvertValue_NullIntoNonNullableValueType_Throws() =>
        Assert.ThrowsException<InvalidCastException>(() => EntityMapper.ConvertValue(DBNull.Value, typeof(int)));

    [TestMethod]
    public void ConvertValue_GarbageString_ThrowsInvalidCast() =>
        Assert.ThrowsException<InvalidCastException>(() => EntityMapper.ConvertValue("abc", typeof(int)));

    [TestMethod]
    public void ConvertValue_Overflow_ThrowsInvalidCast() =>
        Assert.ThrowsException<InvalidCastException>(() => EntityMapper.ConvertValue(long.MaxValue, typeof(int)));

    [TestMethod]
    public void ToDbValue_EnumBecomesNumber_OtherValuesUnchanged()
    {
        Assert.AreEqual(1, EntityMapper.ToDbValue(Role.Admin));
        Assert.AreEqual("x", EntityMapper.ToDbValue("x"));
        Assert.IsNull(EntityMapper.ToDbValue(null));
    }
}
