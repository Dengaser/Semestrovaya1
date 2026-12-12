namespace MyHttpServer.Repositories
{
    /// <summary>Сущность, у которой есть читаемый адрес (slug) для ссылок вида ?slug=secret-passages.</summary>
    public interface ISluggable
    {
        string Slug { get; }
    }

    /// <summary>
    /// Репозиторий: единственное место, через которое контроллеры получают данные.
    /// Скрывает от них ORM и имена таблиц.
    /// </summary>
    public interface IRepository<T> where T : class, new()
    {
        Task<IReadOnlyList<T>> GetAllAsync();

        Task<T?> GetByIdAsync(int id);

        Task AddAsync(T entity);

        Task UpdateAsync(int id, T entity);

        Task DeleteAsync(int id);

        /// <summary>Выбирает сущности по условию. ORM не умеет WHERE, поэтому фильтрация идёт в памяти (данных в вики немного).</summary>
        Task<IReadOnlyList<T>> FindAsync(Func<T, bool> predicate);
    }

    public static class RepositoryExtensions
    {
        public static async Task<T?> GetBySlugAsync<T>(this IRepository<T> repository, string? slug)
            where T : class, ISluggable, new()
        {
            if (string.IsNullOrWhiteSpace(slug))
            {
                return null;
            }

            var found = await repository.FindAsync(e => string.Equals(e.Slug, slug, StringComparison.OrdinalIgnoreCase));
            return found.FirstOrDefault();
        }
    }
}
