namespace MiniTemplateEngine; // Пространство имён библиотеки шаблонизатора

/// <summary>
/// Определяет контракт HTML-шаблонизатора для формирования HTML-разметки
/// на основе шаблона и переданной модели данных.
/// </summary>
/// <remarks>
/// Поддерживает подстановку значений свойств модели (<c>${Property}</c>),
/// условные конструкции (<c>$if(...)</c>, <c>$else</c>, <c>$endif</c>)
/// и циклы (<c>$foreach(item in collection)</c>, <c>$endfor</c>).
/// </remarks>
public interface IHtmlTemplateRenderer // Публичный интерфейс, чтобы им могли пользоваться другие проекты
{
    /// <summary>
    /// Выполняет обработку HTML-шаблона, переданного в виде строки.
    /// </summary>
    /// <param name="htmlTemplate">Строка с HTML-шаблоном (переменные, условия, циклы).</param>
    /// <param name="dataModel">Объект модели данных, значения свойств которого подставляются в шаблон.</param>
    /// <returns>Строка с готовой HTML-разметкой после обработки шаблона.</returns>
    /// <exception cref="ArgumentNullException">Если шаблон или модель равны <c>null</c>.</exception>
    /// <exception cref="FormatException">Если в шаблоне нарушена структура конструкций.</exception>
    string RenderFromString(string htmlTemplate, object dataModel); // Рендер из строки

    /// <summary>
    /// Выполняет обработку HTML-шаблона, загруженного из файла.
    /// </summary>
    /// <param name="filePath">Путь к файлу с исходным HTML-шаблоном.</param>
    /// <param name="dataModel">Объект модели данных.</param>
    /// <returns>Строка с готовой HTML-разметкой после обработки шаблона.</returns>
    string RenderFromFile(string filePath, object dataModel); // Рендер из файла

    /// <summary>
    /// Выполняет обработку HTML-шаблона из файла и сохраняет результат в указанный файл.
    /// </summary>
    /// <param name="inputFilePath">Путь к файлу с исходным HTML-шаблоном.</param>
    /// <param name="outputFilePath">Путь к файлу для сохранения результата.</param>
    /// <param name="dataModel">Объект модели данных.</param>
    /// <returns>Строка с готовой HTML-разметкой, сохранённой в файл.</returns>
    string RenderToFile(string inputFilePath, string outputFilePath, object dataModel); // Рендер файл → файл
}
