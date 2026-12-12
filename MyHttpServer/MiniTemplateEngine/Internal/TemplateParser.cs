namespace MiniTemplateEngine.Internal; // Внутренние типы движка

/// <summary>
/// Строит дерево узлов из списка лексем. Рекурсия обеспечивает любую вложенность
/// конструкций ($if внутри $foreach и наоборот).
/// </summary>
internal sealed class TemplateParser // Рекурсивный парсер
{
    private readonly List<Token> _tokens; // Все лексемы шаблона
    private int _position; // Индекс следующей необработанной лексемы

    /// <summary>
    /// Создаёт парсер.
    /// </summary>
    /// <param name="tokens">Лексемы, полученные от <see cref="Tokenizer"/>.</param>
    public TemplateParser(List<Token> tokens) // Конструктор
    {
        _tokens = tokens; // Запоминаем лексемы
        _position = 0; // Начинаем с первой
    }

    /// <summary>
    /// Разбирает весь шаблон.
    /// </summary>
    /// <returns>Список узлов верхнего уровня.</returns>
    /// <exception cref="FormatException">Если встретилась «закрывающая» конструкция без «открывающей».</exception>
    public List<Node> Parse() // Точка входа парсера
    {
        List<Node> nodes = ParseBlock(out Token? terminator); // Разбираем всё до конца или до стоп-лексемы
        if (terminator != null) // Стоп-лексема на верхнем уровне означает ошибку
        {
            throw new FormatException($"Неожиданная конструкция {terminator.Type}: нет соответствующей открывающей конструкции."); // Сообщаем об ошибке
        }

        return nodes; // Возвращаем дерево
    }

    /// <summary>
    /// Разбирает лексемы до <c>$else</c>, <c>$endif</c>, <c>$endfor</c> или до конца шаблона.
    /// </summary>
    /// <param name="terminator">Лексема, остановившая разбор, либо <c>null</c>, если шаблон закончился.</param>
    /// <returns>Узлы разобранного блока.</returns>
    private List<Node> ParseBlock(out Token? terminator) // Разбор одного блока
    {
        var nodes = new List<Node>(); // Результат разбора блока
        terminator = null; // По умолчанию блок закончился концом шаблона

        while (_position < _tokens.Count) // Пока есть необработанные лексемы
        {
            Token token = _tokens[_position]; // Берём текущую лексему
            _position++; // Сразу переходим к следующей

            switch (token.Type) // Смотрим, что за лексема
            {
                case TokenType.Text: // Обычный текст
                    nodes.Add(new TextNode(token.Value)); // Создаём текстовый узел
                    break; // Идём дальше

                case TokenType.Variable: // ${...}
                    nodes.Add(new VariableNode(token.Value)); // Создаём узел переменной
                    break; // Идём дальше

                case TokenType.RawVariable: // $raw{...}
                    nodes.Add(new RawVariableNode(token.Value)); // Создаём узел переменной без экранирования
                    break; // Идём дальше

                case TokenType.If: // $if(...)
                    nodes.Add(ParseIf(token)); // Разбираем условие целиком (рекурсивно)
                    break; // Идём дальше

                case TokenType.Foreach: // $foreach(...)
                    nodes.Add(ParseForeach(token)); // Разбираем цикл целиком (рекурсивно)
                    break; // Идём дальше

                default: // Else, EndIf, EndFor — они закрывают текущий блок
                    terminator = token; // Сообщаем вызывающему, чем закончился блок
                    return nodes; // Выходим из блока
            }
        }

        return nodes; // Шаблон закончился — возвращаем накопленные узлы
    }

    /// <summary>
    /// Разбирает условие после того, как прочитана лексема <c>$if</c>.
    /// </summary>
    /// <param name="ifToken">Лексема <c>$if</c>.</param>
    /// <returns>Готовый узел условия.</returns>
    /// <exception cref="FormatException">Если не найден <c>$endif</c>.</exception>
    private IfNode ParseIf(Token ifToken) // Разбор $if ... $endif
    {
        var node = new IfNode(ifToken.Value); // Создаём узел с текстом условия
        node.ThenBranch = ParseBlock(out Token? terminator); // Разбираем ветку «то»

        if (terminator?.Type == TokenType.Else) // Если встретили $else
        {
            node.ElseBranch = ParseBlock(out terminator); // Разбираем ветку «иначе»
        }

        if (terminator?.Type != TokenType.EndIf) // Условие обязано закрываться $endif
        {
            throw new FormatException($"Для $if({ifToken.Value}) не найден $endif."); // Ошибка структуры
        }

        return node; // Возвращаем готовый узел
    }

    /// <summary>
    /// Разбирает цикл после того, как прочитана лексема <c>$foreach</c>.
    /// </summary>
    /// <param name="foreachToken">Лексема <c>$foreach</c>.</param>
    /// <returns>Готовый узел цикла.</returns>
    /// <exception cref="FormatException">Если не найден <c>$endfor</c>.</exception>
    private ForeachNode ParseForeach(Token foreachToken) // Разбор $foreach ... $endfor
    {
        var node = new ForeachNode(foreachToken.Extra, foreachToken.Value); // Узел: имя переменной и коллекция
        node.Body = ParseBlock(out Token? terminator); // Разбираем тело цикла

        if (terminator?.Type != TokenType.EndFor) // Цикл обязан закрываться $endfor
        {
            throw new FormatException($"Для $foreach({foreachToken.Extra} in {foreachToken.Value}) не найден $endfor."); // Ошибка структуры
        }

        return node; // Возвращаем готовый узел
    }
}
