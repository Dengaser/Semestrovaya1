namespace MyHttpServer.ORM;

/// <summary>Значение одного SQL-параметра (имя вместе с «@»).</summary>
public sealed record SqlParameterValue(string Name, object? Value);

/// <summary>Готовая параметризованная команда: текст SQL и параметры. Не зависит от БД, поэтому легко тестируется.</summary>
public sealed record SqlCommandDefinition(string Text, IReadOnlyList<SqlParameterValue> Parameters);
