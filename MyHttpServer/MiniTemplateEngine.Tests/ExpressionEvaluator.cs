using System.Collections; // Нужен для неуниверсального IEnumerable
using System.Globalization; // Нужен для CultureInfo.InvariantCulture
using System.Reflection; // Рефлексия: доступ к свойствам и полям объекта

namespace MiniTemplateEngine.Internal; // Внутренние типы движка

/// <summary>
/// Вычисляет выражения шаблона: пути к значениям (<c>user.Name</c>) и условия (<c>user.Age &gt;= 18</c>).
/// Для чтения данных использует рефлексию.
/// </summary>
internal static class ExpressionEvaluator // Статический класс без состояния
{
    /// <summary>Поддерживаемые операторы сравнения. Двухсимвольные идут раньше односимвольных.</summary>
    private static readonly string[] Operators = { "==", "!=", ">=", "<=", ">", "<" }; // Порядок важен

    /// <summary>
    /// Находит значение по пути вида <c>user.Name</c>.
    /// Первый сегмент ищется: 1) среди переменных цикла, 2) среди членов корневой модели,
    /// 3) иначе считается псевдонимом самой модели и пропускается.
    /// </summary>
    /// <param name="path">Путь, разделённый точками.</param>
    /// <param name="root">Корневая модель данных.</param>
    /// <param name="scope">Переменные, доступные в текущем месте шаблона (например, из $foreach).</param>
    /// <returns>Найденное значение или <c>null</c>, если путь не удалось разрешить.</returns>
    public static object? Resolve(string path, object root, Dictionary<string, object?> scope) // Разбор пути
    {
        string[] parts = path.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries); // Делим путь на сегменты
        if (parts.Length == 0) // Пустой путь
        {
            return null; // Значения нет
        }

        object? current; // Текущий объект при проходе по пути
        int startIndex; // С какого сегмента начинать чтение свойств

        if (scope.TryGetValue(parts[0], out object? scoped)) // Первый сегмент — переменная цикла?
        {
            current = scoped; // Стартуем с этой переменной
            startIndex = 1; // Сам сегмент уже использован
        }
        else if (TryGetMember(root, parts[0], out _)) // Первый сегмент — член корневой модели?
        {
            current = root; // Стартуем с корневой модели
            startIndex = 0; // Первый сегмент — это свойство модели
        }
        else // Иначе первый сегмент — просто имя модели (например, «user»)
        {
            if (parts.Length == 1) // Одно неизвестное имя («Missing») — это не псевдоним, а несуществующее значение
            {
                return null; // Значения нет
            }

            current = root; // Стартуем с корневой модели
            startIndex = 1; // Пропускаем псевдоним
        }

        for (int i = startIndex; i < parts.Length; i++) // Идём по оставшимся сегментам
        {
            if (current == null) // Если на пути встретился null
            {
                return null; // Дальше идти некуда
            }

            if (!TryGetMember(current, parts[i], out current)) // Читаем следующее свойство через рефлексию
            {
                return null; // Такого члена нет
            }
        }

        return current; // Возвращаем найденное значение
    }

    /// <summary>
    /// Пытается прочитать свойство или поле объекта по имени (регистр не важен, видимость любая).
    /// </summary>
    /// <param name="obj">Объект, у которого читаем значение.</param>
    /// <param name="name">Имя свойства или поля.</param>
    /// <param name="value">Прочитанное значение.</param>
    /// <returns><c>true</c>, если член найден.</returns>
    public static bool TryGetMember(object obj, string name, out object? value) // Доступ через рефлексию
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.IgnoreCase; // Экземплярные члены, любая видимость, без учёта регистра
        Type type = obj.GetType(); // Получаем реальный тип объекта

        PropertyInfo? property = type.GetProperty(name, flags); // Ищем свойство
        if (property != null && property.GetIndexParameters().Length == 0) // Нашли и это не индексатор
        {
            value = property.GetValue(obj); // Читаем значение свойства
            return true; // Успех
        }

        FieldInfo? field = type.GetField(name, flags); // Ищем поле
        if (field != null) // Нашли поле
        {
            value = field.GetValue(obj); // Читаем значение поля
            return true; // Успех
        }

        value = null; // Ничего не нашли
        return false; // Неудача
    }

    /// <summary>
    /// Вычисляет условие из <c>$if(...)</c>.
    /// Поддерживает: путь, <c>!путь</c>, сравнения <c>== != &gt; &lt; &gt;= &lt;=</c>.
    /// </summary>
    /// <param name="condition">Текст условия.</param>
    /// <param name="root">Корневая модель.</param>
    /// <param name="scope">Переменные текущей области видимости.</param>
    /// <returns>Результат условия.</returns>
    public static bool EvaluateCondition(string condition, object root, Dictionary<string, object?> scope) // Вычисление условия
    {
        condition = condition.Trim(); // Убираем пробелы по краям

        foreach (string op in Operators) // Ищем оператор сравнения
        {
            int index = condition.IndexOf(op, StringComparison.Ordinal); // Позиция оператора
            if (index <= 0) // Не найден (или стоит в начале — тогда это не сравнение)
            {
                continue; // Пробуем следующий оператор
            }

            object? left = EvaluateOperand(condition.Substring(0, index).Trim(), root, scope); // Левая часть
            object? right = EvaluateOperand(condition.Substring(index + op.Length).Trim(), root, scope); // Правая часть
            return Compare(left, right, op); // Сравниваем и возвращаем результат
        }

        bool negate = condition.StartsWith('!'); // Условие начинается с «!»?
        if (negate) // Если да
        {
            condition = condition.Substring(1).Trim(); // Убираем «!»
        }

        bool result = IsTruthy(EvaluateOperand(condition, root, scope)); // Вычисляем «истинность» значения
        return negate ? !result : result; // Инвертируем при необходимости
    }

    /// <summary>
    /// Вычисляет один операнд: строковый или числовой литерал, true/false/null либо путь к значению.
    /// </summary>
    /// <param name="operand">Текст операнда.</param>
    /// <param name="root">Корневая модель.</param>
    /// <param name="scope">Переменные текущей области видимости.</param>
    /// <returns>Значение операнда.</returns>
    private static object? EvaluateOperand(string operand, object root, Dictionary<string, object?> scope) // Один операнд
    {
        bool quoted = operand.Length >= 2 && ((operand[0] == '\'' && operand[^1] == '\'') || (operand[0] == '"' && operand[^1] == '"')); // Операнд в кавычках?
        if (quoted) // Строковый литерал
        {
            return operand.Substring(1, operand.Length - 2); // Возвращаем текст без кавычек
        }

        if (operand.Equals("true", StringComparison.OrdinalIgnoreCase)) // Литерал true
        {
            return true; // Логическая истина
        }

        if (operand.Equals("false", StringComparison.OrdinalIgnoreCase)) // Литерал false
        {
            return false; // Логическая ложь
        }

        if (operand.Equals("null", StringComparison.OrdinalIgnoreCase)) // Литерал null
        {
            return null; // Пустое значение
        }

        if (double.TryParse(operand, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)) // Числовой литерал?
        {
            return number; // Возвращаем число
        }

        return Resolve(operand, root, scope); // Иначе это путь к значению модели
    }

    /// <summary>
    /// Сравнивает два значения указанным оператором.
    /// </summary>
    /// <param name="left">Левое значение.</param>
    /// <param name="right">Правое значение.</param>
    /// <param name="op">Оператор сравнения.</param>
    /// <returns>Результат сравнения.</returns>
    private static bool Compare(object? left, object? right, string op) // Сравнение двух значений
    {
        if (TryToDouble(left, out double l) && TryToDouble(right, out double r)) // Оба значения — числа?
        {
            return op switch // Выбираем действие по оператору
            {
                "==" => l == r, // Равно
                "!=" => l != r, // Не равно
                ">" => l > r, // Больше
                "<" => l < r, // Меньше
                ">=" => l >= r, // Больше или равно
                "<=" => l <= r, // Меньше или равно
                _ => false // Неизвестный оператор
            };
        }

        string leftText = Convert.ToString(left, CultureInfo.InvariantCulture) ?? string.Empty; // Левое значение как текст
        string rightText = Convert.ToString(right, CultureInfo.InvariantCulture) ?? string.Empty; // Правое значение как текст

        if (op == "==" || op == "!=") // Проверка на равенство
        {
            bool equal = (left is null) == (right is null) && string.Equals(leftText, rightText, StringComparison.OrdinalIgnoreCase); // null равен только null
            return op == "==" ? equal : !equal; // Для != инвертируем
        }

        int cmp = string.Compare(leftText, rightText, StringComparison.OrdinalIgnoreCase); // Лексикографическое сравнение
        return op switch // Выбираем действие по оператору
        {
            ">" => cmp > 0, // Больше
            "<" => cmp < 0, // Меньше
            ">=" => cmp >= 0, // Больше или равно
            "<=" => cmp <= 0, // Меньше или равно
            _ => false // Неизвестный оператор
        };
    }

    /// <summary>
    /// Пытается представить значение как число.
    /// </summary>
    /// <param name="value">Проверяемое значение.</param>
    /// <param name="result">Результат преобразования.</param>
    /// <returns><c>true</c>, если значение — числовой тип.</returns>
    private static bool TryToDouble(object? value, out double result) // Преобразование к double
    {
        result = 0; // Значение по умолчанию

        if (value is null or bool or string or char) // Эти типы числами не считаем
        {
            return false; // Не число
        }

        if (value is IConvertible convertible && (value.GetType().IsPrimitive || value is decimal)) // Примитивные числовые типы и decimal
        {
            result = convertible.ToDouble(CultureInfo.InvariantCulture); // Преобразуем в double
            return true; // Успех
        }

        return false; // Любой другой тип — не число
    }

    /// <summary>
    /// Определяет «истинность» значения: null, false, пустая строка, 0 и пустая коллекция — ложь.
    /// </summary>
    /// <param name="value">Проверяемое значение.</param>
    /// <returns>Истинность значения.</returns>
    private static bool IsTruthy(object? value) // Приведение значения к bool
    {
        if (value is null) // null
        {
            return false; // Ложь
        }

        if (value is bool flag) // Логическое значение
        {
            return flag; // Берём как есть
        }

        if (value is string text) // Строка
        {
            return text.Length > 0; // Непустая строка — истина
        }

        if (value is IEnumerable sequence) // Коллекция
        {
            return sequence.GetEnumerator().MoveNext(); // Есть хотя бы один элемент — истина
        }

        if (TryToDouble(value, out double number)) // Число
        {
            return number != 0; // Не ноль — истина
        }

        return true; // Любой другой объект считаем истиной
    }
}
