using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data;
using System.Globalization;
using System.Reflection;

namespace MyHttpServer.ORM;

/// <summary>
/// Сопоставление свойств модели со столбцами таблицы и преобразование значений БД в типы C#.
/// Не знает про SQL-запросы и соединения.
/// </summary>
public static class EntityMapper
{
    public const string PrimaryKeyColumn = "Id";

    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> Cache = new();

    /// <summary>
    /// Свойства, которые ORM читает и пишет: публичные, с get и set, простого типа,
    /// без индексаторов и без [NotMapped]. Id входит в список.
    /// </summary>
    public static IReadOnlyList<PropertyInfo> GetMappedProperties(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return Cache.GetOrAdd(type, static t => t
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(p => p.GetMethod is { IsPublic: true }
                        && p.SetMethod is { IsPublic: true }
                        && p.GetIndexParameters().Length == 0
                        && p.GetCustomAttribute<NotMappedAttribute>() == null
                        && IsSupportedType(p.PropertyType))
            .ToArray());
    }

    /// <summary>Имя столбца: из [Column("...")] или имя свойства.</summary>
    public static string GetColumnName(PropertyInfo property)
    {
        ArgumentNullException.ThrowIfNull(property);
        return property.GetCustomAttribute<ColumnAttribute>()?.Name is { Length: > 0 } name ? name : property.Name;
    }

    /// <summary>Свойство — первичный ключ (столбец Id, регистр не важен).</summary>
    public static bool IsPrimaryKey(PropertyInfo property) =>
        string.Equals(GetColumnName(property), PrimaryKeyColumn, StringComparison.OrdinalIgnoreCase);

    /// <summary>Допустимые типы свойств: примитивы, string, decimal, даты, Guid, enum, byte[] и их Nullable.</summary>
    public static bool IsSupportedType(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        Type t = Nullable.GetUnderlyingType(type) ?? type;
        return t.IsPrimitive || t.IsEnum
               || t == typeof(string) || t == typeof(decimal) || t == typeof(Guid)
               || t == typeof(DateTime) || t == typeof(DateTimeOffset) || t == typeof(TimeSpan)
               || t == typeof(DateOnly) || t == typeof(TimeOnly) || t == typeof(byte[]);
    }

    /// <summary>
    /// Для каждого столбца результата находит свойство модели (или null, если подходящего нет).
    /// Сравнение без учёта регистра и знаков «_»: created_at ↔ CreatedAt, name ↔ Name.
    /// </summary>
    public static PropertyInfo?[] CreateColumnMap(IReadOnlyList<string> columnNames, Type type)
    {
        ArgumentNullException.ThrowIfNull(columnNames);
        var properties = GetMappedProperties(type);
        var map = new PropertyInfo?[columnNames.Count];

        for (int i = 0; i < columnNames.Count; i++)
        {
            string column = Normalize(columnNames[i]);
            map[i] = properties.FirstOrDefault(p => Normalize(GetColumnName(p)) == column)
                     ?? properties.FirstOrDefault(p => Normalize(p.Name) == column);
        }

        return map;
    }

    /// <summary>Создаёт объект из текущей строки <paramref name="record"/> по карте столбцов.</summary>
    public static T MapRecord<T>(IDataRecord record, PropertyInfo?[] map) where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(map);

        var entity = new T();
        for (int i = 0; i < map.Length; i++)
        {
            PropertyInfo? property = map[i];
            if (property == null) continue; // лишний столбец в таблице — пропускаем

            object? raw = record.IsDBNull(i) ? null : record.GetValue(i);
            property.SetValue(entity, ConvertValue(raw, property.PropertyType));
        }

        return entity;
    }

    /// <summary>Преобразует значение из БД (long, double, string, DBNull...) в тип свойства C#.</summary>
    public static object? ConvertValue(object? value, Type targetType)
    {
        ArgumentNullException.ThrowIfNull(targetType);

        Type? nullableUnderlying = Nullable.GetUnderlyingType(targetType);
        Type target = nullableUnderlying ?? targetType;

        if (value is null or DBNull)
        {
            if (nullableUnderlying != null || !targetType.IsValueType) return null;
            throw new InvalidCastException($"NULL из БД нельзя записать в свойство типа {targetType.Name}.");
        }

        if (target.IsInstanceOfType(value) && !target.IsEnum) return value;

        if (target.IsEnum)
        {
            if (value is string text) return Enum.Parse(target, text, ignoreCase: true);
            return Enum.ToObject(target, Convert.ChangeType(value, Enum.GetUnderlyingType(target), CultureInfo.InvariantCulture));
        }

        if (target == typeof(string)) return Convert.ToString(value, CultureInfo.InvariantCulture);
        if (target == typeof(Guid))
            return value switch { string s => Guid.Parse(s), byte[] b => new Guid(b), _ => throw InvalidConversion(value, target) };
        if (target == typeof(DateTimeOffset) && value is DateTime dt) return new DateTimeOffset(dt);
        if (target == typeof(DateTime) && value is DateTimeOffset dto) return dto.DateTime;
        if (target == typeof(DateTime) && value is string ds) return DateTime.Parse(ds, CultureInfo.InvariantCulture);
        if (target == typeof(DateOnly) && value is DateTime d) return DateOnly.FromDateTime(d);
        if (target == typeof(TimeOnly) && value is TimeSpan ts) return TimeOnly.FromTimeSpan(ts);

        try
        {
            return Convert.ChangeType(value, target, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException)
        {
            throw InvalidConversion(value, target, ex);
        }
    }

    /// <summary>Значение свойства → значение SQL-параметра (enum записывается как число).</summary>
    public static object? ToDbValue(object? value)
    {
        if (value is null) return null;
        Type type = value.GetType();
        return type.IsEnum ? Convert.ChangeType(value, Enum.GetUnderlyingType(type), CultureInfo.InvariantCulture) : value;
    }

    private static string Normalize(string name) => name.Replace("_", "").ToLowerInvariant();

    private static InvalidCastException InvalidConversion(object value, Type target, Exception? inner = null) =>
        new($"Не удалось преобразовать значение '{value}' ({value.GetType().Name}) в {target.Name}.", inner);
}
