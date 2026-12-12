namespace MyHttpServer
{
    public class Settings
    {
        // Доступ к настройкам из любого места (контроллеры создаются через Activator)
        public static Settings Current { get; set; } = new();

        public Server Server { get; set; } = new();
        public SmtpSettings Smtp { get; set; } = new();
        public HomeworkSettings Homework { get; set; } = new();
        public DatabaseSettings Database { get; set; } = new();
    }

    public class Server
    {
        public string Port { get; set; } = "8888";
        public string Host { get; set; } = "127.0.0.1";
        public string Path { get; set; } = "";
    }

    public class SmtpSettings
    {
        public string Host { get; set; } = "smtp.yandex.ru";
        public int Port { get; set; } = 465;
        public bool EnableSsl { get; set; } = true;
        public string User { get; set; } = "";
        public string Password { get; set; } = "";
        public string From { get; set; } = "";
    }

    public class HomeworkSettings
    {
        public string Group { get; set; } = "";       // номер группы
        public string FullName { get; set; } = "";    // ФИО
        public string ProjectPath { get; set; } = ""; // папка проекта (необязательно, иначе ищется автоматически)
    }

    public class DatabaseSettings
    {
        // Строка подключения к PostgreSQL (Npgsql)
        public string ConnectionString { get; set; } =
            "Host=localhost;Port=5432;Database=minihttpserver;Username=postgres;Password=postgres";
    }
}
