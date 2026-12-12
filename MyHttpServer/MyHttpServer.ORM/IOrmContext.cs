namespace MyHttpServer.ORM;

/// <summary>
/// Единый контракт универсальных CRUD-операций мини-ORM.
/// Все методы работают с любой моделью: имя таблицы передаётся параметром,
/// а столбцы сопоставляются со свойствами модели через Reflection.
/// </summary>
public interface IOrmContext
{
    /// <summary>Возвращает все записи таблицы.</summary>
    Task<IReadOnlyList<T>> GetAllAsync<T>(string tableName, CancellationToken cancellationToken = default)
        where T : class, new();

    /// <summary>Возвращает запись по первичному ключу Id или <c>null</c>, если записи нет.</summary>
    Task<T?> GetByIdAsync<T>(string tableName, int id, CancellationToken cancellationToken = default)
        where T : class, new();

    /// <summary>Добавляет запись. Столбец Id не вставляется (его создаёт БД). Возвращает число добавленных строк.</summary>
    Task<int> InsertAsync<T>(string tableName, T entity, CancellationToken cancellationToken = default)
        where T : class;

    /// <summary>Обновляет запись с указанным Id значениями из модели. Id не меняется. Возвращает число изменённых строк.</summary>
    Task<int> UpdateAsync<T>(string tableName, int id, T entity, CancellationToken cancellationToken = default)
        where T : class;

    /// <summary>Удаляет запись по Id. Если записи нет — возвращает 0 (это не ошибка).</summary>
    Task<int> DeleteAsync(string tableName, int id, CancellationToken cancellationToken = default);
}
