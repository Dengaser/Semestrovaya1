using System.Text.RegularExpressions; // Регулярные выражения для поиска конструкций

namespace MiniTemplateEngine.Internal; // Внутренние типы движка

/// <summary>
/// Разбивает текст шаблона на последовательность лексем.
/// </summary>
internal static class Tokenizer // Статический класс: состояния не хранит
{
    /// <summary>
    /// Регулярное выражение, находящее все управляющие конструкции шаблона.
    /// Именованные группы показывают, какая именно конструкция найдена.
    /// </summary>
    private static readonly Regex TokenRegex = new Regex( // Создаём регулярку один раз на весь процесс
        @"\$if\((?<if>.*?)\)" + // $if(условие) — условие до первой закрывающей скобки
        @"|\$foreach\(\s*(?<var>\w+)\s+in\s+(?<col>[^)]+?)\s*\)" + // $foreach(имя in коллекция)
        @"|\$(?<else>else)" + // $else
        @"|\$(?<endif>endif)" + // $endif
        @"|\$(?<endfor>endfor)" + // $endfor
        @"|\$raw\{(?<raw>[^}]+)\}" + // $raw{выражение} — вывод без HTML-кодирования
        @"|\$\{(?<expr>[^}]+)\}", // ${выражение}
        RegexOptions.Singleline | RegexOptions.Compiled); // Singleline: точка совпадает и с \n; Compiled: быстрее

    /// <summary>
    /// Превращает шаблон в список лексем.
    /// </summary>
    /// <param name="template">Исходный текст шаблона.</param>
    /// <returns>Лексемы в порядке следования в шаблоне.</returns>
    public static List<Token> Tokenize(string template) // Основной метод токенизатора
    {
        var tokens = new List<Token>(); // Сюда складываем результат
        int lastIndex = 0; // Позиция, до которой шаблон уже обработан

        foreach (Match match in TokenRegex.Matches(template)) // Идём по всем найденным конструкциям
        {
            if (match.Index > lastIndex) // Если перед конструкцией есть обычный текст
            {
                string text = template.Substring(lastIndex, match.Index - lastIndex); // Вырезаем этот текст
                tokens.Add(new Token(TokenType.Text, text)); // Добавляем его как текстовую лексему
            }

            if (match.Groups["if"].Success) // Нашли $if(...)
            {
                tokens.Add(new Token(TokenType.If, match.Groups["if"].Value.Trim())); // Сохраняем условие
            }
            else if (match.Groups["var"].Success) // Нашли $foreach(... in ...)
            {
                string variable = match.Groups["var"].Value; // Имя переменной цикла
                string collection = match.Groups["col"].Value.Trim(); // Путь к коллекции
                tokens.Add(new Token(TokenType.Foreach, collection, variable)); // Сохраняем обе части
            }
            else if (match.Groups["else"].Success) // Нашли $else
            {
                tokens.Add(new Token(TokenType.Else)); // Лексема без данных
            }
            else if (match.Groups["endif"].Success) // Нашли $endif
            {
                tokens.Add(new Token(TokenType.EndIf)); // Лексема без данных
            }
            else if (match.Groups["endfor"].Success) // Нашли $endfor
            {
                tokens.Add(new Token(TokenType.EndFor)); // Лексема без данных
            }
            else if (match.Groups["raw"].Success) // Нашли $raw{...}
            {
                tokens.Add(new Token(TokenType.RawVariable, match.Groups["raw"].Value.Trim())); // Сохраняем выражение
            }
            else // Остался единственный вариант — ${выражение}
            {
                tokens.Add(new Token(TokenType.Variable, match.Groups["expr"].Value.Trim())); // Сохраняем выражение
            }

            lastIndex = match.Index + match.Length; // Сдвигаем позицию за найденную конструкцию
        }

        if (lastIndex < template.Length) // Если после последней конструкции остался текст
        {
            tokens.Add(new Token(TokenType.Text, template.Substring(lastIndex))); // Добавляем «хвост»
        }

        return tokens; // Возвращаем все лексемы
    }
}
