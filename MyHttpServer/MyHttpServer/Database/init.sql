-- Таблицы для мини-ORM. Имена в нижнем регистре: PostgreSQL приводит неквотированные
-- идентификаторы (Users, Name...) к нижнему регистру, ORM их не квотирует.
CREATE TABLE IF NOT EXISTS users (
    id    SERIAL PRIMARY KEY,
    name  VARCHAR(100) NOT NULL,
    email VARCHAR(200) NOT NULL,
    age   INTEGER      NOT NULL
);

CREATE TABLE IF NOT EXISTS products (
    id    SERIAL PRIMARY KEY,
    name  VARCHAR(100)  NOT NULL,
    price NUMERIC(10,2) NOT NULL,
    stock INTEGER       NOT NULL
);

INSERT INTO users (name, email, age) VALUES
    ('Oleg', 'oleg@example.com', 22),
    ('Maria', 'maria@example.com', 19);

INSERT INTO products (name, price, stock) VALUES
    ('Keyboard', 49.90, 15),
    ('Mouse', 19.99, 40);
