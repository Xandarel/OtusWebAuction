# Скрипты миграции данных Auth

## Порядок (существующая БД auction с полной таблицей Users)

1. Применить миграции Auth и создать базу `auth`:
   - `dotnet ef database update -p src/OtusWebAuction.Auth.DB -s src/OtusWebAuction.Auth`
2. Перенести пользователей, пока в `auction` у `Users` ещё есть колонки email/пароль/роль:
   - `.\docker\scripts\migrate-users.ps1`
   - или вручную: `Get-Content docker\scripts\migrate-users.sql | docker exec -i postgres-sql psql -U testUser -d auth`
3. Только после успешного переноса применить миграцию сокращения Users в auction:
   - `dotnet ef database update -p src/OtusWebAuction.DB -s src/OtusWebAuction`

Альтернатива шагу 2 (схемы таблиц совпадают): из контейнера Postgres

```bash
pg_dump -U testUser -d auction --data-only -t '"Roles"' -t '"Users"' | psql -U testUser -d auth
```

Роли в `auth` уже сидируются миграцией `UserTable`; при использовании `pg_dump` убедитесь, что дубликаты `Roles` не мешают (или копируйте только `Users`).

Подключение к Postgres с Windows: в строках подключения предпочитайте `127.0.0.1` вместо `localhost`.