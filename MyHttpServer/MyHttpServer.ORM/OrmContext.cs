using System.Data.Common;
using System.Reflection;

namespace MyHttpServer.ORM;

/// <summary>
/// Мини-ORM поверх ADO.NET. Работает с любой СУБД: соединение создаёт переданная фабрика
/// (например, <c>() =&gt; new NpgsqlConnection(cs)</c>). На каждую операцию открывается своё соединение.
/// </summary>
public sealed class OrmContext : IOrmContext
{
    private readonly Func<DbConnection> _connectionFactory;

    public OrmContext(Func<DbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    public async Task<IReadOnlyList<T>> GetAllAsync<T>(string tableName, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        var definition = SqlCommandBuilder.BuildSelectAll(tableName);
        return await QueryAsync<T>(definition, cancellationToken);
    }

    public async Task<T?> GetByIdAsync<T>(string tableName, int id, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        var definition = SqlCommandBuilder.BuildSelectById(tableName, id);
        var rows = await QueryAsync<T>(definition, cancellationToken);
        return rows.Count > 0 ? rows[0] : null;
    }

    public async Task<int> InsertAsync<T>(string tableName, T entity, CancellationToken cancellationToken = default)
        where T : class
    {
        var definition = SqlCommandBuilder.BuildInsert(tableName, entity);
        return await ExecuteAsync(definition, cancellationToken);
    }

    public async Task<int> UpdateAsync<T>(string tableName, int id, T entity, CancellationToken cancellationToken = default)
        where T : class
    {
        var definition = SqlCommandBuilder.BuildUpdate(tableName, id, entity);
        return await ExecuteAsync(definition, cancellationToken);
    }

    public async Task<int> DeleteAsync(string tableName, int id, CancellationToken cancellationToken = default)
    {
        var definition = SqlCommandBuilder.BuildDelete(tableName, id);
        return await ExecuteAsync(definition, cancellationToken);
    }

    private async Task<int> ExecuteAsync(SqlCommandDefinition definition, CancellationToken cancellationToken)
    {
        await using DbConnection connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using DbCommand command = CreateCommand(connection, definition);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<List<T>> QueryAsync<T>(SqlCommandDefinition definition, CancellationToken cancellationToken)
        where T : class, new()
    {
        await using DbConnection connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using DbCommand command = CreateCommand(connection, definition);
        await using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        // Карту «столбец → свойство» строим один раз на весь результат
        var columnNames = new string[reader.FieldCount];
        for (int i = 0; i < columnNames.Length; i++) columnNames[i] = reader.GetName(i);
        PropertyInfo?[] map = EntityMapper.CreateColumnMap(columnNames, typeof(T));

        var result = new List<T>();
        while (await reader.ReadAsync(cancellationToken))
            result.Add(EntityMapper.MapRecord<T>(reader, map));

        return result;
    }

    private static DbCommand CreateCommand(DbConnection connection, SqlCommandDefinition definition)
    {
        DbCommand command = connection.CreateCommand();
        command.CommandText = definition.Text;

        foreach (SqlParameterValue parameter in definition.Parameters)
        {
            DbParameter dbParameter = command.CreateParameter();
            dbParameter.ParameterName = parameter.Name;
            dbParameter.Value = parameter.Value ?? DBNull.Value;
            command.Parameters.Add(dbParameter);
        }

        return command;
    }
}
