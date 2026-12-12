using System.Text.RegularExpressions;

namespace MyHttpServer.ORM;

/// <summary>
/// Проверка имён таблиц и столбцов. Имена нельзя передать SQL-параметром,
/// поэтому в текст запроса попадают только проверенные идентификаторы
/// (буквы, цифры и «_», первый символ — не цифра). Так закрывается SQL-инъекция через имя таблицы.
/// </summary>
public static class SqlIdentifier
{
    public const int MaxLength = 63; // предел идентификатора в PostgreSQL

    private static readonly Regex Pattern = new("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);

    public static bool IsValid(string? name) =>
        !string.IsNullOrEmpty(name) && name.Length <= MaxLength && Pattern.IsMatch(name);

    /// <summary>Возвращает имя без изменений или бросает <see cref="ArgumentException"/>.</summary>
    public static string Validate(string? name, string paramName = "name")
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Имя SQL-идентификатора не может быть пустым.", paramName);

        if (!IsValid(name))
            throw new ArgumentException($"Недопустимый SQL-идентификатор: '{name}'.", paramName);

        return name;
    }
}
