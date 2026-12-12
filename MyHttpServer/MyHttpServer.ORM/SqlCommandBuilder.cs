using System.Reflection;

namespace MyHttpServer.ORM;

/// <summary>
/// Строит параметризованные SQL-команды. Ничего не выполняет и не обращается к БД.
/// В текст SQL попадают только проверенные идентификаторы, все значения идут параметрами.
/// </summary>
public static class SqlCommandBuilder
{
    public static SqlCommandDefinition BuildSelectAll(string tableName)
    {
        SqlIdentifier.Validate(tableName, nameof(tableName));
        return new SqlCommandDefinition($"SELECT * FROM {tableName}", Array.Empty<SqlParameterValue>());
    }

    public static SqlCommandDefinition BuildSelectById(string tableName, int id)
    {
        SqlIdentifier.Validate(tableName, nameof(tableName));
        ValidateId(id);
        return new SqlCommandDefinition(
            $"SELECT * FROM {tableName} WHERE {EntityMapper.PrimaryKeyColumn} = @id",
            new[] { new SqlParameterValue("@id", id) });
    }

    /// <summary>INSERT всех свойств модели, кроме Id (его выдаёт БД).</summary>
    public static SqlCommandDefinition BuildInsert<T>(string tableName, T entity) where T : class
    {
        SqlIdentifier.Validate(tableName, nameof(tableName));
        ArgumentNullException.ThrowIfNull(entity);

        var columns = GetWritableColumns(entity);
        string columnList = string.Join(", ", columns.Select(c => c.Column));
        string valueList = string.Join(", ", columns.Select(c => c.Parameter.Name));

        return new SqlCommandDefinition(
            $"INSERT INTO {tableName} ({columnList}) VALUES ({valueList})",
            columns.Select(c => c.Parameter).ToArray());
    }

    /// <summary>UPDATE всех свойств, кроме Id, по условию WHERE Id = @id.</summary>
    public static SqlCommandDefinition BuildUpdate<T>(string tableName, int id, T entity) where T : class
    {
        SqlIdentifier.Validate(tableName, nameof(tableName));
        ValidateId(id);
        ArgumentNullException.ThrowIfNull(entity);

        var columns = GetWritableColumns(entity);
        string setList = string.Join(", ", columns.Select(c => $"{c.Column} = {c.Parameter.Name}"));

        var parameters = columns.Select(c => c.Parameter).ToList();
        parameters.Add(new SqlParameterValue("@id", id));

        return new SqlCommandDefinition(
            $"UPDATE {tableName} SET {setList} WHERE {EntityMapper.PrimaryKeyColumn} = @id",
            parameters);
    }

    public static SqlCommandDefinition BuildDelete(string tableName, int id)
    {
        SqlIdentifier.Validate(tableName, nameof(tableName));
        ValidateId(id);
        return new SqlCommandDefinition(
            $"DELETE FROM {tableName} WHERE {EntityMapper.PrimaryKeyColumn} = @id",
            new[] { new SqlParameterValue("@id", id) });
    }

    private static void ValidateId(int id)
    {
        if (id <= 0)
            throw new ArgumentOutOfRangeException(nameof(id), id, "Id должен быть положительным числом.");
    }

    /// <summary>Столбцы для записи: все отображаемые свойства без первичного ключа.</summary>
    private static List<(string Column, SqlParameterValue Parameter)> GetWritableColumns(object entity)
    {
        var result = new List<(string, SqlParameterValue)>();

        foreach (PropertyInfo property in EntityMapper.GetMappedProperties(entity.GetType()))
        {
            if (EntityMapper.IsPrimaryKey(property)) continue;

            string column = SqlIdentifier.Validate(EntityMapper.GetColumnName(property), property.Name);
            object? value = EntityMapper.ToDbValue(property.GetValue(entity));
            result.Add((column, new SqlParameterValue("@p_" + column, value)));
        }

        if (result.Count == 0)
            throw new InvalidOperationException($"У типа {entity.GetType().Name} нет свойств для записи (кроме Id).");

        return result;
    }
}
