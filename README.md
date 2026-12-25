# GymBooking — запис до спортзалу

Навчальний проєкт курсу «.NET MAUI + EF Core + MVVM + DDD + Clean Architecture».
Мобільний застосунок для адміністратора фітнес-студії: розклад групових занять, клієнти,
абонементи, запис на заняття з лімітом місць і листом очікування, відмітка відвідувань.

## Шари і правило залежностей

```
GymBooking.Maui ──► GymBooking.Client ──► GymBooking.Presentation ──► GymBooking.Application ──► GymBooking.Domain
        │                                                                     ▲
        └────────────► GymBooking.Infrastructure ─────────────────────────────┤
GymBooking.Api ──────► GymBooking.Infrastructure ─────────────────────────────┘
```

| Проєкт | Що містить | Може залежати від |
| --- | --- | --- |
| `GymBooking.Domain` | Агрегати, сутності, value objects, доменні події, інтерфейси репозиторіїв | нічого |
| `GymBooking.Application` | Use cases (команди й запити), порти, DTO | Domain |
| `GymBooking.Infrastructure` | EF Core + SQLite, реалізації портів | Application (а через нього Domain) |
| `GymBooking.Presentation` | ViewModels (CommunityToolkit.Mvvm), без MAUI | Application |
| `GymBooking.Client` | Клієнт сервера: ті самі порти через HTTP | Presentation |
| `GymBooking.Maui` | XAML-сторінки, Shell, платформи, composition root | Presentation, Client, Infrastructure |
| `GymBooking.Api` | Сервер: Minimal API, вхід за токеном, стан здоров'я | Application, Infrastructure |

Правило залежностей: залежності в коді спрямовані лише всередину, до домену.
Внутрішній шар нічого не знає про зовнішній. Правило перевіряють тести в
`tests/GymBooking.ArchitectureTests`, тож порушення видно одразу в CI.

## Як запустити

1. Встановіть .NET 11 SDK і робоче навантаження MAUI: `dotnet workload install maui`.
2. Тести (працюють на будь-якій ОС, без емулятора):
   ```
   dotnet test --project tests/GymBooking.Domain.Tests/GymBooking.Domain.Tests.csproj
   dotnet test --project tests/GymBooking.ArchitectureTests/GymBooking.ArchitectureTests.csproj
   ```
   Перший набір перевіряє доменну модель (інваріанти й бізнес-правила), другий —
   правила залежностей між шарами і між контекстами.
3. Застосунок на Android-емуляторі:
   ```
   dotnet build src/GymBooking.Maui/GymBooking.Maui.csproj -t:Run -f net11.0-android
   ```
   Або відкрийте `GymBooking.slnx` у Visual Studio 2026 і запустіть проєкт `GymBooking.Maui`.

4. Сервер студії:
   ```
   dotnet run --project src/GymBooking.Api
   ```
   Застосунок, який працює через нього (адреса комп'ютера з боку емулятора):
   ```
   dotnet build src/GymBooking.Maui/GymBooking.Maui.csproj -t:Run -f net11.0-android -p:StudioServer=http://10.0.2.2:5080
   ```

## Структура репозиторію

- `src/` — код застосунку за шарами.
- `tests/` — тести.
- `docs/design/` — проєктні документи DDD: Event Storming, карти контекстів, канваси, глосарій.
- `docs/architecture/adr/` — записи архітектурних рішень.
- `course/` — **сім лекцій курсу** (Markdown і Word), приклади коду і [презентації](course/presentations/README.md). Почніть із [course/README.md](course/README.md).
- `practices/` — вісім лабораторних робіт і курсова автоперевірка.
- `lectures/`, `presentations/` — попередня редакція матеріалів, залишена для довідки.
