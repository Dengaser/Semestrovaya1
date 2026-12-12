# Cluedo Wiki — семестровая работа №1 (ОРИС)

Сайт-энциклопедия настольной игры Cluedo (Clue) в стиле Fandom-вики на собственном HTTP-сервере
(`HttpListener`), собственном шаблонизаторе (`MiniTemplateEngine`) и собственной ORM (`MyHttpServer.ORM`).

## Запуск

1. Нужны .NET 10 SDK и PostgreSQL. База из `settings.json` (`Database.ConnectionString`) должна существовать
   (по умолчанию `minihttpserver`, порт `5433`).
2. `cd MyHttpServer/MyHttpServer && dotnet run`
3. При старте сервер сам применяет `Database/cluedo.sql` (таблицы + начальные данные; скрипт можно запускать повторно).
   Вручную: `psql -h 127.0.0.1 -p 5433 -U postgres -d minihttpserver -f Database/cluedo.sql`
4. Откройте http://127.0.0.1:9999/connection/

## Запуск в Docker

```
docker compose up --build
```

Сайт: http://localhost:9999/connection/ (сервер и PostgreSQL поднимаются сами, настройки для контейнера —
`MyHttpServer/settings.docker.json`). Подробно: `docs/ИНСТРУКЦИЯ_DOCKER.md`.

## Изображения и страница 404

- У персонажей, оружия и комнат есть поле «Изображение» (файл или ссылка) — задаётся в админ-панели,
  показывается на карточках и страницах. Подробно: `docs/ИНСТРУКЦИЯ_КАРТИНКИ.md`.
- Несуществующие адреса, статьи, персонажи и т. д. показывают оформленную страницу 404
  (`Views/Wiki/NotFound.html`, `NotFoundController`, `NotFoundHandler`).

## Учётные записи

| Логин  | Пароль       | Роль          |
|--------|--------------|---------------|
| admin  | Admin123!    | администратор |
| editor | Editor123!   | редактор      |

Читатели регистрируются сами (`/connection/account/register`). Редактор управляет статьями, персонажами,
оружием, комнатами, изданиями и комментариями; пользователи и обратная связь — только администратор.

## Структура

- `Controllers/Wiki` — MVC-контроллеры (Home, Wiki, Account, Feedback, Admin, Api)
- `Models/Wiki` — сущности (с атрибутами `[Field]`: правила формы и проверки), `Models/Views` — модели страниц
- `Repositories` — паттерн Repository поверх ORM
- `Views` — шаблоны (`Shared/Layout.html` — общий макет), `static/cluedo` — CSS и JS (без библиотек)
- `Database/cluedo.sql` — схема и данные
