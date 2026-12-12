-- Cluedo Wiki: структура базы данных и начальные данные (PostgreSQL).
-- Скрипт идемпотентный: его можно запускать повторно, данные не дублируются.
-- Имена в нижнем регистре: PostgreSQL приводит неквотированные идентификаторы к нижнему регистру, ORM их не квотирует.

-- ---------- Пользователи сайта ----------
CREATE TABLE IF NOT EXISTS site_users (
    id            SERIAL PRIMARY KEY,
    login         VARCHAR(20)  NOT NULL UNIQUE,
    display_name  VARCHAR(40)  NOT NULL,
    email         VARCHAR(120) NOT NULL,
    role          VARCHAR(10)  NOT NULL DEFAULT 'reader' CHECK (role IN ('reader', 'editor', 'admin')),
    password_hash VARCHAR(200) NOT NULL,
    created_at    TIMESTAMP    NOT NULL DEFAULT now()
);

-- ---------- Статьи ----------
CREATE TABLE IF NOT EXISTS articles (
    id         SERIAL PRIMARY KEY,
    title      VARCHAR(120) NOT NULL,
    slug       VARCHAR(60)  NOT NULL UNIQUE,
    category   VARCHAR(30)  NOT NULL,
    summary    VARCHAR(300) NOT NULL,
    content    TEXT         NOT NULL,
    author_id  INTEGER      NOT NULL REFERENCES site_users (id),
    created_at TIMESTAMP    NOT NULL DEFAULT now(),
    updated_at TIMESTAMP    NOT NULL DEFAULT now()
);

-- ---------- Персонажи, оружие, комнаты, издания ----------
CREATE TABLE IF NOT EXISTS characters (
    id         SERIAL PRIMARY KEY,
    name       VARCHAR(60)   NOT NULL,
    slug       VARCHAR(60)   NOT NULL UNIQUE,
    color      VARCHAR(7)    NOT NULL,
    occupation VARCHAR(80)   NOT NULL,
    description VARCHAR(2000) NOT NULL
);

CREATE TABLE IF NOT EXISTS weapons (
    id          SERIAL PRIMARY KEY,
    name        VARCHAR(60)   NOT NULL,
    slug        VARCHAR(60)   NOT NULL UNIQUE,
    icon        VARCHAR(8)    NOT NULL,
    kind        VARCHAR(40)   NOT NULL,
    description VARCHAR(2000) NOT NULL
);

CREATE TABLE IF NOT EXISTS rooms (
    id              SERIAL PRIMARY KEY,
    name            VARCHAR(60)   NOT NULL,
    slug            VARCHAR(60)   NOT NULL UNIQUE,
    icon            VARCHAR(8)    NOT NULL,
    description     VARCHAR(2000) NOT NULL,
    passage_room_id INTEGER REFERENCES rooms (id) ON DELETE SET NULL
);

-- Изображения карточек: ссылка http(s) или загруженная картинка (data URL). Пусто — картинки нет.
-- ADD COLUMN IF NOT EXISTS: скрипт безопасно обновляет и уже существующую базу.
ALTER TABLE characters ADD COLUMN IF NOT EXISTS image_url TEXT NOT NULL DEFAULT '';
ALTER TABLE weapons    ADD COLUMN IF NOT EXISTS image_url TEXT NOT NULL DEFAULT '';
ALTER TABLE rooms      ADD COLUMN IF NOT EXISTS image_url TEXT NOT NULL DEFAULT '';

CREATE TABLE IF NOT EXISTS editions (
    id          SERIAL PRIMARY KEY,
    title       VARCHAR(100)  NOT NULL,
    year        INTEGER,
    publisher   VARCHAR(80)   NOT NULL,
    description VARCHAR(1000) NOT NULL
);

-- ---------- Комментарии и обратная связь ----------
CREATE TABLE IF NOT EXISTS comments (
    id          SERIAL PRIMARY KEY,
    article_id  INTEGER      NOT NULL REFERENCES articles (id) ON DELETE CASCADE,
    author_name VARCHAR(40)  NOT NULL,
    text        VARCHAR(500) NOT NULL,
    created_at  TIMESTAMP    NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS feedback (
    id         SERIAL PRIMARY KEY,
    name       VARCHAR(40)   NOT NULL,
    email      VARCHAR(120)  NOT NULL,
    topic      VARCHAR(40)   NOT NULL,
    message    VARCHAR(1000) NOT NULL,
    created_at TIMESTAMP     NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS ix_comments_article ON comments (article_id);

-- =====================================================================
-- Начальные данные (вставляются только в пустые таблицы)
-- Тестовые учётные записи: admin / Admin123!  и  editor / Editor123!
-- =====================================================================

INSERT INTO site_users (login, display_name, email, role, password_hash)
SELECT v.login, v.display_name, v.email, v.role, v.password_hash
FROM (VALUES
    ('admin',  'Администратор', 'admin@cluedo.local',  'admin',  'AQIDBAUGBwgJCgsMDQ4PEA==:HcXuAK10SjWLJPp2fjPLGDZzYBUHjuLTj/VUPgmfEuE='),
    ('editor', 'Редактор',      'editor@cluedo.local', 'editor', 'FRYXGBkaGxwdHh8gISIjJA==:07jXvQD6VeHegBZyZ2tjY/44EZY92kj8I5C7Ak/MBD8=')
) AS v (login, display_name, email, role, password_hash)
WHERE NOT EXISTS (SELECT 1 FROM site_users);

INSERT INTO characters (name, slug, color, occupation, description)
SELECT v.name, v.slug, v.color, v.occupation, v.description
FROM (VALUES
    ('Мисс Скарлет', 'miss-scarlett', '#b3202a', 'Светская львица',
     'Эффектная и самоуверенная гостья особняка. Её красная фишка по правилам классической версии ходит первой. Скарлет часто изображают роковой женщиной, у которой всегда есть что скрывать.'),
    ('Полковник Мастард', 'colonel-mustard', '#d9a21b', 'Отставной военный',
     'Бравый офицер в отставке с жёлтой фишкой. В истории игры он привычно играет роль человека, который любит порядок и дисциплину, но не всегда может объяснить, где был в момент преступления.'),
    ('Миссис Уайт', 'mrs-white', '#e6e6e6', 'Домоправительница',
     'Хозяйственная и наблюдательная женщина с белой фишкой. Как и положено прислуге, она знает о доме больше остальных гостей — и, возможно, больше, чем хочет рассказать.'),
    ('Мистер Грин', 'mr-green', '#2e8b57', 'Бизнесмен',
     'Персонаж с зелёной фишкой. В британской версии игры его называют преподобным Грином, в американской — мистером Грином. Имя и род занятий отличаются в разных изданиях.'),
    ('Миссис Пикок', 'mrs-peacock', '#2a5db0', 'Светская дама',
     'Утончённая дама с синей фишкой. Миссис Пикок обычно показывают как представительницу высшего общества, умеющую сохранять самообладание в любой ситуации.'),
    ('Профессор Плам', 'professor-plum', '#6b3fa0', 'Учёный',
     'Рассеянный интеллектуал с фиолетовой фишкой. Профессор Плам — типичный «человек науки», который так увлечён своими идеями, что легко упускает из виду происходящее вокруг.')
) AS v (name, slug, color, occupation, description)
WHERE NOT EXISTS (SELECT 1 FROM characters);

INSERT INTO weapons (name, slug, icon, kind, description)
SELECT v.name, v.slug, v.icon, v.kind, v.description
FROM (VALUES
    ('Подсвечник', 'candlestick', '🕯️', 'Тупой предмет',
     'Тяжёлый подсвечник — одно из шести орудий в классической версии Cluedo. На поле его фишка перемещается в комнату, названную в предположении.'),
    ('Кинжал', 'dagger', '🗡️', 'Холодное оружие',
     'Единственное в наборе колюще-режущее оружие. В американской версии игры оно называется Knife, в британской — Dagger.'),
    ('Свинцовая труба', 'lead-pipe', '🔩', 'Тупой предмет',
     'Короткий отрезок свинцовой трубы. Наряду с подсвечником и гаечным ключом относится к оружию ближнего боя.'),
    ('Револьвер', 'revolver', '🔫', 'Огнестрельное оружие',
     'Единственное огнестрельное оружие среди шести улик. В некоторых изданиях называется пистолетом.'),
    ('Верёвка', 'rope', '🪢', 'Удушение',
     'Обычная верёвка. Её фишка, как и остальные орудия, участвует в предположениях и «переезжает» в нужную комнату.'),
    ('Гаечный ключ', 'wrench', '🔧', 'Тупой предмет',
     'Тяжёлый слесарный инструмент. В британской версии игры называется Spanner, в американской — Wrench.')
) AS v (name, slug, icon, kind, description)
WHERE NOT EXISTS (SELECT 1 FROM weapons);

INSERT INTO rooms (name, slug, icon, description)
SELECT v.name, v.slug, v.icon, v.description
FROM (VALUES
    ('Кухня', 'kitchen', '🍳', 'Угловая комната на игровом поле. Из неё ведёт тайный ход в Кабинет — по диагонали через весь особняк.'),
    ('Бальный зал', 'ballroom', '💃', 'Просторный зал особняка. В нём удобно делать предположения: сюда легко добраться с разных сторон поля.'),
    ('Оранжерея', 'conservatory', '🌿', 'Угловая комната со стеклянными стенами. Через тайный ход Оранжерея соединена с Гостиной.'),
    ('Столовая', 'dining-room', '🍽️', 'Просторная комната, где обычно собираются гости особняка. Хорошая точка для наблюдения за соседями.'),
    ('Бильярдная', 'billiard-room', '🎱', 'Комната с бильярдным столом. В ней можно спокойно обдумать очередное предположение.'),
    ('Библиотека', 'library', '📚', 'Тихая комната со множеством книг — классическое место для детективной сцены.'),
    ('Гостиная', 'lounge', '🛋️', 'Угловая комната, из которой ведёт тайный ход в Оранжерею.'),
    ('Холл', 'hall', '🚪', 'Главная прихожая особняка и одна из девяти комнат игрового поля. Предположение можно сделать в любой комнате, поэтому Холл важен так же, как и остальные.'),
    ('Кабинет', 'study', '🖋️', 'Угловая комната со столом и письменными принадлежностями. Тайный ход ведёт отсюда на Кухню.')
) AS v (name, slug, icon, description)
WHERE NOT EXISTS (SELECT 1 FROM rooms);

-- Тайные ходы (связь «комната → комната»): Кухня ↔ Кабинет, Оранжерея ↔ Гостиная.
-- Выполняется только пока ни у одной комнаты ходов ещё нет (то есть сразу после первичного заполнения).
UPDATE rooms AS r
SET passage_room_id = t.target_id
FROM (
    SELECT a.id AS room_id, b.id AS target_id
    FROM rooms a
    JOIN rooms b ON (a.slug, b.slug) IN (
        ('kitchen', 'study'), ('study', 'kitchen'),
        ('conservatory', 'lounge'), ('lounge', 'conservatory'))
) AS t
WHERE r.id = t.room_id
  AND NOT EXISTS (SELECT 1 FROM rooms WHERE passage_room_id IS NOT NULL);

INSERT INTO editions (title, year, publisher, description)
SELECT v.title, v.year, v.publisher, v.description
FROM (VALUES
    ('Cluedo', 1949, 'Waddingtons', 'Первое издание игры в Великобритании под названием Cluedo. Название — игра слов: «clue» (улика) и «ludo» (латинское «играю»).'),
    ('Clue', 1949, 'Parker Brothers', 'Американское издание игры под названием Clue, выпущенное в том же году. В США состав персонажей и названия некоторых предметов отличаются от британских.'),
    ('Современные издания', CAST(NULL AS INTEGER), 'Hasbro', 'Новые выпуски классической игры с обновлённым оформлением. Правила остаются прежними: найти убийцу, оружие и место преступления.')
) AS v (title, year, publisher, description)
WHERE NOT EXISTS (SELECT 1 FROM editions);

-- ---------- Статьи ----------
INSERT INTO articles (title, slug, category, summary, content, author_id)
SELECT v.title, v.slug, v.category, v.summary, v.content, (SELECT id FROM site_users WHERE login = 'admin')
FROM (VALUES
    ('Cluedo', 'cluedo', 'История',
     'Cluedo (в США — Clue) — настольная детективная игра для двух–шести участников: нужно выяснить, кто, где и чем убил хозяина особняка.',
     '<p><b>Cluedo</b> (в США — <b>Clue</b>) — настольная игра-детектив. В особняке совершено убийство, и игроки в роли сыщиков выясняют три вещи: <b>кто</b> убийца, <b>чем</b> совершено преступление и <b>в какой комнате</b>.</p><h2>Что входит в игру</h2><ul><li>игровое поле — план особняка с девятью комнатами;</li><li>шесть фишек подозреваемых;</li><li>шесть фигурок орудий;</li><li>21 карта: 6 подозреваемых, 6 орудий и 9 комнат;</li><li>кубики и блокноты для записей.</li></ul><p>Подробности — в статьях <a href="/wiki/page?slug=rules">Правила игры</a>, <a href="/wiki/page?slug=history">История создания</a> и <a href="/wiki/page?slug=strategy">Стратегия и советы</a>.</p>'),
    ('Правила игры', 'rules', 'Правила',
     'Как подготовиться к партии, как ходить, делать предположения и обвинения.',
     '<h2>Подготовка</h2><p>Из колод подозреваемых, орудий и комнат наугад вынимаются по одной карте и без просмотра кладутся в конверт. Эти три карты — разгадка. Остальные 18 карт перемешиваются и раздаются игрокам.</p><h2>Ход игрока</h2><ol><li>Бросьте кубики и переместите свою фишку по полю.</li><li>Попав в комнату, можно сделать <b>предположение</b>: назвать подозреваемого и орудие. Комната — та, в которой вы находитесь.</li><li>Фишка названного подозреваемого и фигурка орудия переносятся в эту комнату.</li><li>По часовой стрелке соперники проверяют свои карты; первый, у кого есть хотя бы одна из названных карт, тайно показывает её вам.</li></ol><h2>Обвинение</h2><p>Когда вы уверены в решении, можно сделать <b>обвинение</b>: назвать убийцу, орудие и комнату, а затем тайно заглянуть в конверт. Если все три карты названы верно — вы победили. Если нет — вы выбываете, но по-прежнему показываете свои карты соперникам.</p><p>См. также: <a href="/wiki/page?slug=secret-passages">Тайные ходы</a>, <a href="/wiki/page?slug=notebook">Листок детектива</a>.</p>'),
    ('История создания', 'history', 'История',
     'Как появилась игра Cluedo и чем отличаются британское и американское издания.',
     '<p>Идея игры пришла британскому клерку <b>Энтони Э. Прэтту</b> во время Второй мировой войны. Первоначально игра называлась <i>Murder!</i>. Компания <b>Waddingtons</b> приобрела права и в 1949 году выпустила игру под названием <b>Cluedo</b>.</p><p>В том же году в США игру выпустили под названием <b>Clue</b> (<b>Parker Brothers</b>). С тех пор вышло множество переизданий и вариаций.</p><h2>Название</h2><p>Cluedo — смесь английского <i>clue</i> («улика») и латинского <i>ludo</i> («я играю»).</p><p>Список изданий смотрите на странице <a href="/wiki/editions">Издания</a>.</p>'),
    ('Стратегия и советы', 'strategy', 'Стратегия',
     'Несколько приёмов, которые помогают быстрее вычислить убийцу.',
     '<h2>Основные приёмы</h2><ul><li><b>Ведите записи.</b> Внимательно отмечайте в листке детектива, кто какие карты показывал и кто отказывался.</li><li><b>Используйте свои карты.</b> Названные вами собственные карты помогают сбить соперников с толку.</li><li><b>Следите за вопросами соперников.</b> Если игрок не показал карту на предположение, значит, у него нет ни одной из названных карт.</li><li><b>Не спешите с обвинением.</b> Неверное обвинение выводит из игры.</li></ul><p>Ещё один важный элемент — <a href="/wiki/page?slug=secret-passages">тайные ходы</a>: они позволяют быстро перемещаться между комнатами.</p>'),
    ('Листок детектива', 'notebook', 'Правила',
     'Что записывать в блокнот и как отмечать информацию о картах.',
     '<p>В комплекте с игрой идут блокноты — <b>листки детектива</b>. В них перечислены все подозреваемые, орудия и комнаты, и игрок отмечает, какие карты уже точно не являются разгадкой.</p><h2>Как пользоваться</h2><ol><li>Сразу отметьте карты, которые у вас на руках.</li><li>Когда соперник показывает вам карту, отметьте её как исключённую.</li><li>Если игрок не смог ответить на предположение, пометьте, что ни одной из названных карт у него нет.</li></ol>'),
    ('Тайные ходы', 'secret-passages', 'Правила',
     'Угловые комнаты, соединённые тайными ходами: Кухня — Кабинет и Оранжерея — Гостиная.',
     '<p>На игровом поле есть две пары угловых комнат, соединённых <b>тайными ходами</b>:</p><ul><li><a href="/wiki/room?slug=kitchen">Кухня</a> ↔ <a href="/wiki/room?slug=study">Кабинет</a>;</li><li><a href="/wiki/room?slug=conservatory">Оранжерея</a> ↔ <a href="/wiki/room?slug=lounge">Гостиная</a>.</li></ul><p>Находясь в одной из этих комнат в начале своего хода, игрок может вместо броска кубиков переместиться в соседнюю по тайному ходу.</p>'),
    ('Мистер Бодди', 'mr-boddy', 'Персонажи',
     'Хозяин особняка и жертва, чьё убийство предстоит раскрыть. В британской версии его зовут доктор Блэк.',
     '<p><b>Мистер Бодди</b> — хозяин особняка и жертва преступления. В британской версии игры он известен как <b>доктор Блэк</b>. Игроки стараются выяснить, кто из шести подозреваемых, каким оружием и в какой комнате убил его.</p>'),
    ('Фильм «Улика» (1985)', 'clue-1985', 'Кино',
     'Комедийный детектив Джонатана Линна по мотивам настольной игры.',
     '<p>В 1985 году вышел комедийный детектив <b>«Улика»</b> (<i>Clue</i>) режиссёра <b>Джонатана Линна</b>. Фильм построен на героях и обстановке настольной игры: гости в особняке, оружие и комнаты.</p><p>Особенность фильма — несколько вариантов финала: в прокате разные кинотеатры показывали разные концовки.</p>')
) AS v (title, slug, category, summary, content)
WHERE NOT EXISTS (SELECT 1 FROM articles)
  AND EXISTS (SELECT 1 FROM site_users WHERE login = 'admin');

INSERT INTO comments (article_id, author_name, text)
SELECT (SELECT id FROM articles WHERE slug = 'rules'), v.author_name, v.text
FROM (VALUES
    ('Анна', 'Подскажите, можно ли делать предположение в коридоре? Нет — только в комнате, в которой находишься.'),
    ('Дмитрий', 'Отличная памятка, распечатал для друзей перед игровым вечером!')
) AS v (author_name, text)
WHERE NOT EXISTS (SELECT 1 FROM comments)
  AND EXISTS (SELECT 1 FROM articles WHERE slug = 'rules');
