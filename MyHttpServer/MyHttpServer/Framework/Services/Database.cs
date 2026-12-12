using MyHttpServer.ORM;
using Npgsql;

namespace MyHttpServer.Framework.Services
{
    /// <summary>Создаёт ORM-контекст для PostgreSQL по строке подключения из settings.json.</summary>
    public static class Database
    {
        public static IOrmContext CreateOrm()
        {
            // Строку читаем при каждом создании: Settings.Current заполняется при старте сервера
            string connectionString = Settings.Current.Database.ConnectionString;
            return new OrmContext(() => new NpgsqlConnection(connectionString));
        }
    }
}
