using System.Net;
using System.Text;
using System.Text.Json;
using MyHttpServer.Framework.Core;


HttpServer server = new HttpServer();
server.Start();

// Таблицы и начальные данные вики (если БД недоступна, сервер всё равно работает)
await MyHttpServer.Framework.Services.DatabaseInitializer.TryInitializeAsync();

Console.WriteLine("Введите 'exit' для остановки сервера...");

while (true)
{
    string? command = Console.ReadLine();
    if (command == null)
    {
        // Консоли нет (например, Docker без -i): ReadLine сразу возвращает null.
        // Не крутим цикл вхолостую, а просто ждём, пока процесс остановят.
        await Task.Delay(Timeout.Infinite);
    }
    if (command.ToLower() == "exit")
    {
        server.Stop();
        break;
    }
}

