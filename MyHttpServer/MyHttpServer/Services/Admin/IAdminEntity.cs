using MyHttpServer.Models.Views;
using MyHttpServer.Models.Wiki;

namespace MyHttpServer.Services.Admin
{
    /// <summary>
    /// Описание сущности, которой можно управлять в админке. Контроллер работает только
    /// с этим интерфейсом и не знает ни про конкретные модели, ни про таблицы.
    /// </summary>
    public interface IAdminEntity
    {
        string Key { get; }
        string Title { get; }
        string SingularTitle { get; }
        bool CanCreate { get; }
        bool CanEdit { get; }
        bool CanDelete { get; }
        /// <summary>Раздел доступен только администратору (редактору — нет).</summary>
        bool AdminOnly { get; }

        List<string> ColumnTitles();

        Task<int> CountAsync();

        Task<List<AdminRow>> ListAsync();

        /// <summary>Строит поля формы. Если переданы введённые значения — подставляет их (после ошибки), иначе берёт данные записи.</summary>
        Task<List<FormField>> BuildFormAsync(int? id, Func<string, string?>? enteredValues, IReadOnlyDictionary<string, string>? errors);

        /// <summary>Проверяет и сохраняет запись. Возвращает ошибки по полям; пустой словарь — запись сохранена.</summary>
        Task<Dictionary<string, string>> SaveAsync(int? id, Func<string, string?> getValue, SiteUser actor);

        Task DeleteAsync(int id);
    }
}
