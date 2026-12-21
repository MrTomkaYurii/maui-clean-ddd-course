# ADR-0004. xUnit v3 на Microsoft.Testing.Platform

- Статус: прийнято
- Дата: 2026-12-21

## Контекст

Починаючи з .NET 10 SDK, команда `dotnet test` може працювати через Microsoft.Testing.Platform
(MTP) замість VSTest. xUnit v3 генерує тестовий проєкт як виконуваний файл і підтримує MTP.
Поєднання VSTest-пакетів (`Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio`) з MTP
призводить до помилки запуску.

## Рішення

- Тестові проєкти: xUnit v3 (`xunit.v3`), `OutputType=Exe`.
- Режим MTP оголошено в `global.json`: `"test": { "runner": "Microsoft.Testing.Platform" }`.
- Пакети VSTest не підключаються. Запуск: `dotnet test --project <шлях до .csproj>`.

## Наслідки

- Плюс: один режим запуску локально і в CI; тестовий проєкт можна запустити напряму.
- Мінус: інструкції з мережі для xUnit v2 і VSTest не підходять без змін.
