using System.Text;
using Npgsql;

namespace MyHttpServer.Framework.Services
{
    /// <summary>
    /// Применяет SQL-скрипт создания таблиц и начальных данных при запуске сервера.
    /// Скрипт идемпотентный, поэтому повторный запуск безопасен. Если БД недоступна,
    /// сервер продолжает работать — страницы, которым нужна БД, покажут ошибку.
    /// </summary>
    public static class DatabaseInitializer
    {
        public static async Task<bool> TryInitializeAsync(string scriptPath = "Database/cluedo.sql")
        {
            try
            {
                string fullPath = Path.Combine(AppContext.BaseDirectory, scriptPath);
                if (!File.Exists(fullPath))
                {
                    fullPath = Path.Combine(Directory.GetCurrentDirectory(), scriptPath);
                }

                if (!File.Exists(fullPath))
                {
                    Console.WriteLine($"SQL-скрипт не найден: {scriptPath}");
                    return false;
                }

                string sql = await File.ReadAllTextAsync(fullPath, Encoding.UTF8);

                await using var connection = new NpgsqlConnection(Settings.Current.Database.ConnectionString);
                await connection.OpenAsync();
                await using var command = new NpgsqlCommand(sql, connection);
                await command.ExecuteNonQueryAsync();

                Console.WriteLine("База данных готова (таблицы и начальные данные применены).");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Не удалось подготовить базу данных: {ex.Message}");
                return false;
            }
        }
    }
}
