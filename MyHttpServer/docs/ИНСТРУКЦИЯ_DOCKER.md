# Как запустить проект в Docker (пошагово)

После запуска будут работать два контейнера:

- **server** — твой сайт Cluedo Wiki (порт 9999);
- **db** — PostgreSQL 17 (база создаётся сама, руками ничего настраивать не нужно).

---

> **В полном архиве проекта все файлы уже лежат на своих местах** (Dockerfile, docker-compose.yml, .dockerignore, settings.docker.json, исправленный Program.cs). Шаг 1 («Разложи файлы») можно пропустить: сразу переходи к шагу 2.

## Что было не так (почему не получалось)

1. **`.dockerignore` был сломан.** Внутри лежала команда для Windows (`for /d /r %d in (bin obj) ...`) вместо списка исключений. Из-за этого в сборку попадали папки `bin` и `obj` с твоего компьютера (с путями Windows), и `dotnet publish` внутри Linux-контейнера падал.
2. **`settings.json` не подходил для Docker.** Там `Host = 127.0.0.1` — внутри контейнера сервер слушал только «сам себя», и с твоего браузера до него было не достучаться. Там же база указана как `127.0.0.1:5433` — внутри контейнера базы по этому адресу нет, она в соседнем контейнере `db`.
3. **`Program.cs` без консоли.** В Docker нет клавиатуры, `Console.ReadLine()` сразу возвращает `null`, и цикл `while (true)` крутился вхолостую, грузя процессор. Теперь программа в этом случае просто ждёт.
4. **Порт базы `5432:5432`** мог конфликтовать с PostgreSQL, установленным у тебя на компьютере. Теперь наружу база открыта на `55432`.
5. Мелочи: `healthcheck` базы мог сказать «готово» раньше времени; для запуска хватает образа `runtime`, а не `aspnet`; в `restore` собирались все тестовые проекты — теперь только нужные.

---

## Что поменялось в файлах

| Файл | Куда положить | Что сделано |
|---|---|---|
| `Dockerfile` | в корень (рядом с `MyHttpServer.slnx`) | переписан: быстрый `restore`, `publish`, лёгкий runtime-образ |
| `docker-compose.yml` | в корень | сервер + БД, подключение по имени `db`, исправленный healthcheck |
| `.dockerignore` | в корень | нормальный список исключений (`bin`, `obj`, `.vs`, `.git`) |
| `MyHttpServer/settings.docker.json` | в папку `MyHttpServer/MyHttpServer/` | **новый**: настройки для Docker (`Host = +`, БД `db:5432`) |
| `MyHttpServer/Program.cs` | в папку `MyHttpServer/MyHttpServer/` (заменить) | исправлено ожидание команд без консоли |

Твой обычный `settings.json` **не тронут** — локальный запуск из Visual Studio работает как раньше.

---

## Шаг 0. Установи Docker (один раз)

1. Скачай **Docker Desktop** с https://www.docker.com/products/docker-desktop/ и установи.
2. На Windows при установке оставь включённым **WSL 2** и после установки перезагрузи компьютер.
3. Запусти Docker Desktop и **дождись**, пока внизу слева станет зелёный значок «Engine running».
4. Открой терминал (PowerShell) и проверь:

   ```powershell
   docker --version
   docker compose version
   ```

   Обе команды должны вывести версии. Если пишет «не является командой» — Docker не установлен или нужно перезапустить терминал/компьютер.

---

## Шаг 1. Разложи файлы

1. Распакуй свой архив `HomeWork_101.zip`.
2. Найди папку, где лежит `MyHttpServer.slnx` — это **корень проекта**. Путь будет примерно такой:
   `HomeWork_101\HomeWork_10\MyHttpServer\`
3. Из моей папки `docker-fix` скопируй с заменой:
   - `Dockerfile`, `docker-compose.yml`, `.dockerignore` → в **корень проекта**;
   - `MyHttpServer\settings.docker.json` и `MyHttpServer\Program.cs` → в папку `MyHttpServer\MyHttpServer\` (рядом с `settings.json`).

   > `.dockerignore` — скрытый файл (начинается с точки). Если не видишь его в проводнике: «Вид → Показать → Скрытые элементы». Если в корне уже лежит старый `.dockerignore` — **замени** его.

4. Закрой Visual Studio / останови запущенный локально сервер — он занимает порт 9999.

Итоговая структура:

```
MyHttpServer\                      <- корень, здесь запускаем команды
├── Dockerfile
├── docker-compose.yml
├── .dockerignore
├── MyHttpServer.slnx
├── MyHttpServer\
│   ├── Program.cs                 <- заменён
│   ├── settings.json              <- как был
│   ├── settings.docker.json       <- новый
│   ├── Database\ (init.sql, cluedo.sql)
│   └── ...
├── MyHttpServer.ORM\
├── MiniTemplateEngine\
└── ...
```

---

## Шаг 2. Собери и запусти

В PowerShell перейди в корень проекта (туда, где лежит `docker-compose.yml`):

```powershell
cd "C:\путь\до\HomeWork_101\HomeWork_10\MyHttpServer"
docker compose up --build
```

Что произойдёт:

1. Скачаются образы .NET и PostgreSQL (первый раз 2–5 минут, нужен интернет).
2. Соберётся проект.
3. Запустится база, затем сервер.

Запуск успешен, когда в логах появятся строки:

```
server-1  | Сервер запущен и слушает: http://+:9999/connection/
server-1  | База данных готова (таблицы и начальные данные применены).
```

Окно с логами **не закрывай** — пока оно открыто, всё работает. Остановка: `Ctrl + C`.

Хочешь запустить в фоне (окно можно закрыть):

```powershell
docker compose up --build -d
```

---

## Шаг 3. Открой сайт

- Главная вики: **http://localhost:9999/connection/**

Учётные записи (создаются автоматически):

| Логин | Пароль | Роль |
|---|---|---|
| `admin` | `Admin123!` | администратор |
| `editor` | `Editor123!` | редактор |

Читатели регистрируются сами: `/connection/account/register`.

---

## Повседневные команды

| Что нужно | Команда |
|---|---|
| Запустить в фоне | `docker compose up -d` |
| Пересобрать после правки кода | `docker compose up --build -d` |
| Посмотреть логи сервера | `docker compose logs -f server` |
| Посмотреть логи базы | `docker compose logs -f db` |
| Статус контейнеров | `docker compose ps` |
| Остановить (данные в БД сохранятся) | `docker compose down` |
| **Остановить и стереть базу полностью** | `docker compose down -v` |
| Полная пересборка без кэша | `docker compose build --no-cache` |

> После правки **кода C#, шаблонов `Views` или статики** нужна пересборка (`--build`).
> После правки **`settings.docker.json`** достаточно `docker compose restart server` — файл подключается снаружи, не внутри образа.

---

## Если нужно зайти в базу (pgAdmin / DBeaver / DataGrip)

| Параметр | Значение |
|---|---|
| Host | `localhost` |
| Port | `55432` |
| Database | `appdb` |
| User | `appuser` |
| Password | `apppassword` |

Или без программ, прямо из терминала:

```powershell
docker compose exec db psql -U appuser -d appdb
```

Внутри `psql`: `\dt` — список таблиц, `\q` — выход.

---

## Частые ошибки и что делать

**`error during connect ... docker daemon is not running` / `cannot connect to the Docker daemon`**
Docker Desktop не запущен. Открой его и дождись зелёного «Engine running».

**`no configuration file provided: not found`**
Ты не в той папке. Команду нужно выполнять там, где лежит `docker-compose.yml` (`dir` должен его показать).

**`Bind for 0.0.0.0:9999 failed: port is already allocated` (или `address already in use`)**
Порт 9999 занят: запущен сервер из Visual Studio или старый контейнер. Останови их (`docker compose down`, закрой VS). Либо в `docker-compose.yml` поменяй `"9999:9999"` на `"8080:9999"` и открывай `http://localhost:8080/connection/`.

**Ошибка при сборке `COPY ... not found` / `file not found`**
Файлы лежат не в корне проекта. Проверь, что `Dockerfile` лежит рядом с папками `MyHttpServer`, `MiniTemplateEngine`, `MyHttpServer.ORM`.

**При сборке ошибки про `obj`, `project.assets.json`, `RestoreFallbackFolders`**
Не заменился `.dockerignore` (остался старый). Проверь, что внутри него список `**/bin/`, `**/obj/` и т. д.

**В логах `Не удалось подготовить базу данных: ...`**
- `Failed to connect to ... 127.0.0.1:5433` — сервер читает не тот файл настроек. Проверь, что в `docker-compose.yml` есть строка с `settings.docker.json` и файл лежит в `MyHttpServer\MyHttpServer\`.
- `password authentication failed` — ты менял пароль в compose, но том базы уже создан со старым. Выполни `docker compose down -v` и запусти заново.

**Сайт открывается, но в браузере ошибка/пустая страница на `http://localhost:9999/`**
Адрес должен содержать путь: **`/connection/`** (так настроено в `settings.json`).

**Контейнер `server` постоянно перезапускается**
Смотри причину: `docker compose logs server`. Скопируй последние 30 строк — по ним понятно, что не так.

**Письма (`/mail/send`) не уходят**
В `settings.docker.json` стоит `"Password": "CHANGE_ME"`. Впиши пароль приложения Яндекса и выполни `docker compose restart server`.

---

## Важные замечания

- **Данные базы сохраняются** между запусками (том `pgdata`). Чтобы начать с чистой базы — `docker compose down -v`.
- Пароли в `docker-compose.yml` (`apppassword`) — учебные. Для настоящего сервера их нужно менять и не выкладывать на GitHub.
- Юнит-тесты в Docker не запускаются — они остаются в Visual Studio (`Test Explorer`) или командой `dotnet test` на твоём компьютере (тесты ORM работают на временной SQLite, PostgreSQL им не нужен).
- Функция архивации проекта (`ProjectArchiver`) ищет папку с исходниками рядом с программой; в контейнере исходников нет, поэтому она там работать не будет. Для сайта Cluedo Wiki это не нужно.
