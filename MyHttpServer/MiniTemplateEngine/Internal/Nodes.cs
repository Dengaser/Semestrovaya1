namespace MiniTemplateEngine.Internal; // Внутренние типы движка

/// <summary>
/// Базовый класс узла дерева шаблона (AST).
/// </summary>
internal abstract class Node // Общий предок всех узлов
{
}

/// <summary>
/// Узел с обычным текстом.
/// </summary>
internal sealed class TextNode : Node // Статический кусок HTML
{
    /// <summary>Текст, выводимый без изменений.</summary>
    public string Text { get; } // Содержимое узла

    /// <summary>Создаёт текстовый узел.</summary>
    /// <param name="text">Текст узла.</param>
    public TextNode(string text) // Конструктор
    {
        Text = text; // Сохраняем текст
    }
}

/// <summary>
/// Узел подстановки значения <c>${выражение}</c>.
/// </summary>
internal sealed class VariableNode : Node // Подстановка значения
{
    /// <summary>Путь к значению, например <c>user.Name</c>.</summary>
    public string Expression { get; } // Выражение внутри ${...}

    /// <summary>Создаёт узел переменной.</summary>
    /// <param name="expression">Путь к значению.</param>
    public VariableNode(string expression) // Конструктор
    {
        Expression = expression; // Сохраняем выражение
    }
}

/// <summary>
/// Узел подстановки значения без HTML-кодирования <c>$raw{выражение}</c>.
/// Использовать только для разметки, которая уже очищена на сервере.
/// </summary>
internal sealed class RawVariableNode : Node // Подстановка «как есть»
{
    /// <summary>Путь к значению.</summary>
    public string Expression { get; } // Выражение внутри $raw{...}

    /// <summary>Создаёт узел.</summary>
    /// <param name="expression">Путь к значению.</param>
    public RawVariableNode(string expression) // Конструктор
    {
        Expression = expression; // Сохраняем выражение
    }
}

/// <summary>
/// Узел условия <c>$if ... $else ... $endif</c>.
/// </summary>
internal sealed class IfNode : Node // Условная конструкция
{
    /// <summary>Текст условия внутри скобок.</summary>
    public string Condition { get; } // Условие

    /// <summary>Узлы, выполняемые если условие истинно.</summary>
    public List<Node> ThenBranch { get; set; } = new(); // Ветка «то»

    /// <summary>Узлы, выполняемые если условие ложно (может быть пустой).</summary>
    public List<Node> ElseBranch { get; set; } = new(); // Ветка «иначе»

    /// <summary>Создаёт узел условия.</summary>
    /// <param name="condition">Текст условия.</param>
    public IfNode(string condition) // Конструктор
    {
        Condition = condition; // Сохраняем условие
    }
}

/// <summary>
/// Узел цикла <c>$foreach(x in коллекция) ... $endfor</c>.
/// </summary>
internal sealed class ForeachNode : Node // Цикл по коллекции
{
    /// <summary>Имя переменной цикла (<c>x</c>).</summary>
    public string VariableName { get; } // Имя текущего элемента

    /// <summary>Путь к коллекции, по которой идёт обход.</summary>
    public string Collection { get; } // Выражение коллекции

    /// <summary>Узлы тела цикла.</summary>
    public List<Node> Body { get; set; } = new(); // Тело цикла

    /// <summary>Создаёт узел цикла.</summary>
    /// <param name="variableName">Имя переменной цикла.</param>
    /// <param name="collection">Путь к коллекции.</param>
    public ForeachNode(string variableName, string collection) // Конструктор
    {
        VariableName = variableName; // Сохраняем имя переменной
        Collection = collection; // Сохраняем путь к коллекции
    }
}
