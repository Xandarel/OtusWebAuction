-- Перенос пользователей из auction в auth.
-- Запускать, подключившись к базе auth, пока в auction.Users ещё полная схема.
-- Роли в auth уже созданы миграцией UserTable (Id 1 = User, Id 2 = Admin).

CREATE EXTENSION IF NOT EXISTS dblink;

INSERT INTO "Users" (
    "Id",
    "Name",
    "Surname",
    "CreatedDate",
    "LastUpdatedDate",
    "Password",
    "Email",
    "RoleId"
)
SELECT
    src."Id",
    src."Name",
    src."Surname",
    src."CreatedDate",
    src."LastUpdatedDate",
    src."Password",
    src."Email",
    src."RoleId"
FROM dblink(
    'dbname=auction user=testUser password=12345 host=127.0.0.1',
    'SELECT "Id", "Name", "Surname", "CreatedDate", "LastUpdatedDate", "Password", "Email", "RoleId" FROM "Users"'
) AS src (
    "Id" uuid,
    "Name" text,
    "Surname" text,
    "CreatedDate" timestamptz,
    "LastUpdatedDate" timestamptz,
    "Password" text,
    "Email" text,
    "RoleId" bigint
)
WHERE NOT EXISTS (
    SELECT 1
    FROM "Users" existing
    WHERE existing."Id" = src."Id"
       OR existing."Email" = src."Email"
);

-- Проверка
SELECT COUNT(*) AS auth_users FROM "Users";
SELECT "Id", "Email", "RoleId" FROM "Users" ORDER BY "CreatedDate";
