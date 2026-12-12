using MyHttpServer.ORM;

namespace MyHttpServer.Repositories
{
    /// <summary>Репозиторий поверх собственной ORM (<see cref="IOrmContext"/>).</summary>
    public sealed class Repository<T> : IRepository<T> where T : class, new()
    {
        private readonly IOrmContext _orm;
        private readonly string _table;

        public Repository(IOrmContext orm, string table)
        {
            _orm = orm ?? throw new ArgumentNullException(nameof(orm));
            _table = table ?? throw new ArgumentNullException(nameof(table));
        }

        public Task<IReadOnlyList<T>> GetAllAsync() => _orm.GetAllAsync<T>(_table);

        public Task<T?> GetByIdAsync(int id) => _orm.GetByIdAsync<T>(_table, id);

        public Task AddAsync(T entity) => _orm.InsertAsync(_table, entity);

        public Task UpdateAsync(int id, T entity) => _orm.UpdateAsync(_table, id, entity);

        public Task DeleteAsync(int id) => _orm.DeleteAsync(_table, id);

        public async Task<IReadOnlyList<T>> FindAsync(Func<T, bool> predicate)
        {
            var all = await _orm.GetAllAsync<T>(_table);
            return all.Where(predicate).ToList();
        }
    }
}
