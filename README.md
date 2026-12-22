# OtusWebAuction
Учебный проект для Otus

## Авторы:
- Бордюг Александр (@Xandarel)
- Тулендинов Данияр (@danimsu)
- Ильдар (@dev-itsec)

## Структура
- OtusWebAuction - REST API бэкенд аукциона (лоты, ставки, категории).
- OtusWebAuction.Auth - микросервис регистрации и авторизации.
- OtusWebAuction.Gateway - шлюз Ocelot (единая точка входа для фронта, порт https `7000`).
- OtusWebAuction.Contracts - общие контракты (JWT, RabbitMQ, события).
- OtusWebAuction.BL - Слой бизнесс логики.
- OtusWebAuction.DB - Слой работы с базой данных (PostgreSQL)
- OtusWebAuction.Domain - Слой для общих сущностей

Перенос пользователей из `auction` в `auth` при разделении: [docker/scripts/README.md](docker/scripts/README.md).

## Docker
Для локальной разработки в паке docker собрар docker-compose.yml. В нем заведены 3 сервиса
- PostgreSQL база данных
- GrafanaLoki для хранения логов
- Grafana для мониторинга логов

userName и pass прописать в секрете OtusWebAuction в секции Postgres

## Frontend
[компоненты](https://ui.shadcn.com/docs/components/base/input)

Фронт ходит в шлюз: `VITE_API_BASE_URL=https://localhost:7000`.
Порты: Gateway `7000`, основной сервис `7140`, Auth `7150`.

## Перенос пользователей в Auth
Порядок обязателен:
1. Применить миграции Auth: `dotnet ef database update -p src/OtusWebAuction.Auth.DB -s src/OtusWebAuction.Auth`.
2. Пока в `auction.Users` ещё полная схема, выполнить `docker/scripts/migrate-users.ps1`.
3. Только после этого применить миграцию основного сервиса `UserTableProection`, которая оставляет в `Users` колонки `Id` и `CreatedDate`.

## Схема БД
![Схема базы](docs/Auction.svg)

## Диаграмма приложения
![Схема приложения](www.plantuml.com/plantuml/png/TL1DJuGm4BttLpHxtp_WGNVnmqqa1eKRyJ0f0pOBBPcs9cRZVxS3AYL4BipCUszUvnsS1_9XwCK8wWmTojq3MUFHDCUWTl8YwamtBeTFf3TH_s9pBwNu4d_29sZF4Fa5sIOeXlUohkoeLHJEVvxSMkF24E5K-tfVLiTHHyleAEF7D4-sxv5-p5cRvNFD5EuMv2xZUhsqiCvtX5Y-v1V1bBKbDjhn_0JkVIj-jbwtMe7NrfH87rhX3RChxB4Z68RC-fNWaQ050zFxwzns7TAoDKrHxlVNSabf6-g4R--_agUgAgQen9BYFsp1YIHsV3m7bepIIpPW4ie1JHE6Rm00)