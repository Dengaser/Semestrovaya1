namespace MiniTemplateEngine.Internal; // Внутренние (не публичные) типы движка

/// <summary>
/// Тип лексемы, которую можно встретить в шаблоне.
/// </summary>
internal enum TokenType // Перечисление возможных видов лексем
{
    /// <summary>Обычный текст (HTML), который выводится как есть.</summary>
    Text, // Простой текст
    /// <summary>Подстановка значения: <c>${путь}</c>.</summary>
    Variable, // Переменная
    /// <summary>Подстановка значения без HTML-кодирования: <c>$raw{путь}</c>.</summary>
    RawVariable, // Переменная без экранирования (для готовой, заранее очищенной разметки)
    /// <summary>Начало условия: <c>$if(условие)</c>.</summary>
    If, // Открытие условия
    /// <summary>Ветка «иначе»: <c>$else</c>.</summary>
    Else, // Ветка else
    /// <summary>Конец условия: <c>$endif</c>.</summary>
    EndIf, // Закрытие условия
    /// <summary>Начало цикла: <c>$foreach(x in коллекция)</c>.</summary>
    Foreach, // Открытие цикла
    /// <summary>Конец цикла: <c>$endfor</c>.</summary>
    EndFor // Закрытие цикла
}

/// <summary>
/// Лексема шаблона: вид + связанные с ней строки.
/// </summary>
internal sealed class Token // Неизменяемый «кусочек» шаблона после токенизации
{
    /// <summary>Вид лексемы.</summary>
    public TokenType Type { get; } // Только чтение: задаётся в конструкторе

    /// <summary>Основное значение: текст, выражение, условие или имя коллекции.</summary>
    public string Value { get; } // Содержимое лексемы

    /// <summary>Дополнительное значение: имя переменной цикла для <see cref="TokenType.Foreach"/>.</summary>
    public string Extra { get; } // Нужно только для foreach

    /// <summary>
    /// Создаёт лексему.
    /// </summary>
    /// <param name="type">Вид лексемы.</param>
    /// <param name="value">Основное значение.</param>
    /// <param name="extra">Дополнительное значение.</param>
    public Token(TokenType type, string value = "", string extra = "") // Значения по умолчанию — пустые строки
    {
        Type = type; // Запоминаем вид
        Value = value; // Запоминаем значение
        Extra = extra; // Запоминаем дополнительное значение
    }
}
