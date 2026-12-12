using System.Collections; // Нужен для неуниверсального IEnumerable
using System.Globalization; // Нужен для CultureInfo.InvariantCulture
using System.Net; // Нужен для WebUtility.HtmlEncode
using System.Text; // Нужен для StringBuilder и Encoding
using MiniTemplateEngine.Internal; // Внутренние типы: токены, узлы, парсер

namespace MiniTemplateEngine; // Пространство имён библиотеки шаблонизатора

/// <summary>
/// HTML-шаблонизатор: подставляет значения модели, выполняет условия и циклы.
/// </summary>
/// <remarks>
/// Синтаксис:
/// <code>
/// ${user.Name}
/// $if(user.Age &gt;= 18) ... $else ... $endif
/// $foreach(book in Books) ${book.Name} $endfor
/// </code>
/// Значения при выводе HTML-кодируются, чтобы данные не ломали разметку;
/// <c>$raw{...}</c> выводит значение как есть (для заранее очищенной разметки).
/// </remarks>
public sealed class HtmlTemplateRenderer : IHtmlTemplateRenderer // Реализация контракта шаблонизатора
{
    /// <inheritdoc />
    public string RenderFromString(string htmlTemplate, object dataModel) // Основной метод рендеринга
    {
        ArgumentNullException.ThrowIfNull(htmlTemplate); // Шаблон обязателен
        ArgumentNullException.ThrowIfNull(dataModel); // Модель обязательна

        List<Token> tokens = Tokenizer.Tokenize(htmlTemplate); // Шаг 1: разбиваем шаблон на лексемы
        List<Node> nodes = new TemplateParser(tokens).Parse(); // Шаг 2: строим дерево узлов

        var scope = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase); // Переменные цикла (в начале пусто)
        var builder = new StringBuilder(); // Сюда собираем результат
        RenderNodes(nodes, dataModel, scope, builder); // Шаг 3: выполняем дерево
        return builder.ToString(); // Возвращаем готовый HTML
    }

    /// <inheritdoc />
    public string RenderFromFile(string filePath, object dataModel) // Рендер шаблона из файла
    {
        ArgumentNullException.ThrowIfNull(filePath); // Путь обязателен
        string template = File.ReadAllText(filePath, Encoding.UTF8); // Читаем файл целиком
        return RenderFromString(template, dataModel); // Рендерим прочитанную строку
    }

    /// <inheritdoc />
    public string RenderToFile(string inputFilePath, string outputFilePath, object dataModel) // Рендер файл → файл
    {
        ArgumentNullException.ThrowIfNull(outputFilePath); // Путь для результата обязателен
        string result = RenderFromFile(inputFilePath, dataModel); // Рендерим шаблон из входного файла
        File.WriteAllText(outputFilePath, result, Encoding.UTF8); // Сохраняем результат в выходной файл
        return result; // Возвращаем тот же результат вызывающему коду
    }

    /// <summary>
    /// Выполняет список узлов и дописывает результат в <paramref name="builder"/>.
    /// </summary>
    /// <param name="nodes">Узлы для выполнения.</param>
    /// <param name="root">Корневая модель.</param>
    /// <param name="scope">Переменные текущей области видимости.</param>
    /// <param name="builder">Накопитель результата.</param>
    private static void RenderNodes(List<Node> nodes, object root, Dictionary<string, object?> scope, StringBuilder builder) // Обход дерева
    {
        foreach (Node node in nodes) // Идём по узлам по порядку
        {
            switch (node) // Определяем тип узла
            {
                case TextNode text: // Обычный текст
                    builder.Append(text.Text); // Выводим как есть
                    break; // Следующий узел

                case VariableNode variable: // ${...}
                    object? value = ExpressionEvaluator.Resolve(variable.Expression, root, scope); // Ищем значение через рефлексию
                    string asText = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty; // null превращаем в пустую строку
                    builder.Append(WebUtility.HtmlEncode(asText)); // Выводим, экранируя спецсимволы HTML
                    break; // Следующий узел

                case RawVariableNode raw: // $raw{...}
                    object? rawValue = ExpressionEvaluator.Resolve(raw.Expression, root, scope); // Ищем значение так же, как для ${...}
                    builder.Append(Convert.ToString(rawValue, CultureInfo.InvariantCulture) ?? string.Empty); // Без экранирования
                    break; // Следующий узел

                case IfNode ifNode: // $if ... $endif
                    bool condition = ExpressionEvaluator.EvaluateCondition(ifNode.Condition, root, scope); // Считаем условие
                    RenderNodes(condition ? ifNode.ThenBranch : ifNode.ElseBranch, root, scope, builder); // Выполняем нужную ветку
                    break; // Следующий узел

                case ForeachNode loop: // $foreach ... $endfor
                    object? collection = ExpressionEvaluator.Resolve(loop.Collection, root, scope); // Находим коллекцию
                    if (collection is IEnumerable items && collection is not string) // Это перечисляемая коллекция (не строка)?
                    {
                        foreach (object? item in items) // Берём каждый элемент
                        {
                            var innerScope = new Dictionary<string, object?>(scope, StringComparer.OrdinalIgnoreCase); // Копия области видимости
                            innerScope[loop.VariableName] = item; // Кладём текущий элемент под именем переменной цикла
                            RenderNodes(loop.Body, root, innerScope, builder); // Выполняем тело цикла для элемента
                        }
                    }

                    break; // Следующий узел
            }
        }
    }
}
