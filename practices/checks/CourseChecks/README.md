# CourseChecks — курсова автоперевірка восьми лабораторних робіт

CourseChecks — тестовий проєкт xUnit v3 на Microsoft Testing Platform. Він перевіряє структуру вашого репозиторію, правило залежностей між шарами та вимірні показники готовності (KPI) кожної лабораторної роботи. Перевірка не знає назви вашої теми: проєкти вона знаходить за конвенцією імен `src/<Product>.Domain`, `src/<Product>.Application` тощо, тому однаково працює для ветеринарної клініки, бібліотеки чи прокату велосипедів.

Перевірка оцінює лише те, що можна виміряти автоматично. Зміст правил предметної області, якість моделі, доречність меж контекстів і чесність звіту оцінює викладач на захисті.

## 1. Як додати перевірку у свій репозиторій

1. Скопіюйте теку `CourseChecks` повністю в `checks/CourseChecks` у корені вашого репозиторію. Нічого в ній не змінюйте: на захисті викладач порівнює її з еталонною копією.
2. Переконайтеся, що у вашому `Directory.Packages.props` є версії пакетів `xunit.v3` і `NetArchTest.Rules`. Без них проєкт перевірки не збереться (помилка NU1010).
3. Назва продукту `<Product>` визначається за текою `src/<Product>.Domain`. Вона має бути латиницею в PascalCase і однаковою в усіх проєктах.
4. Додавати `checks/CourseChecks` у `<Product>.slnx` не обов'язково.

Корінь репозиторію перевірка шукає сама: піднімається від теки збирання до першої теки, де є `src/` і файл `*.slnx` або `global.json`. Якщо репозиторій має незвичну будову, задайте змінну середовища `CHECK_ROOT` зі шляхом до кореня.

## 2. Як запускати

Запускайте з кореня репозиторію. Команда перезбирає ваші проєкти, тож окремо `dotnet build` робити не потрібно.

```bash
# вимоги однієї лаби (N = 1…8)
dotnet run --project checks/CourseChecks -- --filter-trait "Lab=N"

# усі вимоги ЛР1…ЛРN одним запуском (вимоги кумулятивні)
dotnet run --project checks/CourseChecks -- --filter-trait "UpTo=N"

# показати також пройдені перевірки
dotnet run --project checks/CourseChecks -- --filter-trait "Lab=N" --output detailed
```

Кожен тест має ознаку `[Trait("Lab", "N")]`, де N — лаба, яка вперше вводить вимогу. Вимоги не зникають: до лаби 5 мають бути зеленими запуски `Lab=1` … `Lab=5` або один запуск `UpTo=5`. Тест `Знайдено_репозиторій_продукт_і_коректні_пороги` належить до кожної лаби.

У конвеєрі CI достатньо одного кроку:

```yaml
- name: CourseChecks
  run: dotnet run --project checks/CourseChecks -- --filter-trait "UpTo=4"   # номер поточної лаби
```

Червоний тест завжди пояснює, що не так, і називає файл, тип або поріг, а також розділ інструкції, де шукати. Типовий вигляд повідомлення:

```
ЛР2: агрегатів (неабстрактних нащадків AggregateRoot<TId>) — 2, потрібно щонайменше 3 (поріг Lab2.Aggregates).
Знайдено: Loan, Reader.
Де дивитися: src/LibraryLoans.Domain (інструкція ЛР2).
```

### Ранні лаби

Проєкти з'являються поступово. Перевірка посилається на всі проєкти `src/*/*.csproj`, які вже існують (крім `*.Maui.csproj`), і не ламається, якщо пізніших шарів ще немає. Тести ЛР1 і ЛР2 працюють, коли є лише `src/<Product>.Domain`. Тест лаби, для якої потрібного проєкту ще немає, падає з повідомленням на зразок «Немає проєкту src/<Product>.Application/<Product>.Application.csproj: для ЛР4 він обов'язковий».

Якщо якийсь із ваших проєктів у `src/` не компілюється, не збереться й перевірка. Спершу виправте збирання (`dotnet build`).

## 3. Що перевіряється

Пороги наведено типові. У дужках — ключ порога для `checks/thresholds.json`.

### ЛР1 — дослідження предметної області
- Кореневі файли: `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `README.md`, `<Product>.slnx`.
- Документи `docs/design/01…06` і `09-rules.md` існують і не порожні (щонайменше 300 значущих символів).
- `09-rules.md`: різних правил `BR-xx` ≥ 10 (`Lab1.BusinessRules`), інваріантів `I-x`/`Ix` ≥ 4 (`Lab1.Invariants`), політик `P-x`/`Px` ≥ 4 (`Lab1.Policies`).
- Глосарій `06-glossary.md`: термінів ≥ 25 (`Lab1.GlossaryTerms`) — рядки таблиці, заголовки `###` або пункти `- **Термін**`.
- Канваси контекстів `05-bounded-context-canvases.md`: розділів `##` ≥ 2 (`Lab1.ContextCanvases`).
- ADR у `docs/adr/0001-*.md` ≥ 1 (`Lab1.Adr`); тека `docs/figures` не порожня.
- `src/<Product>.Domain` не посилається на інші проєкти й на пакети EF Core, SQLite, MAUI.
- Просторів імен контекстів `<Product>.Domain.<Контекст>` ≥ 2 (`Lab1.Contexts`), без `SharedKernel` і шару інтеграції.
- Ізоляція контекстів (NetArchTest): тип із `<Product>.Domain.<A>` не залежить від `<Product>.Domain.<B>`. Дозволено `SharedKernel` і простори імен, у назві яких є `Integration`, `AntiCorruption` або `Acl`.
- `tests/<Product>.Domain.Tests`: тестів ≥ 8 (`Lab1.DomainTests`); у `tests/` є тест ізоляції (NetArchTest `HaveDependencyOn` або назва з Isolation/Ізоляція).
- `demo/<Product>.Demo/<Product>.Demo.csproj` існує.
- Звіт `docs/labs/lab-01.md` із таблицею KPI: заповнених рядків ≥ 5 (`Lab1.ReportRows`; так само для кожної лаби).

### ЛР2 — модель: сутності, агрегати, події
- Відкритих сеттерів у Domain = 0 (`Lab2.PublicSetters` — максимум); `init` дозволено.
- Є базові типи `Entity<TId>`, `Result`, `Result<T>`, `Error(Code, Message)`.
- Сутностей ≥ 3 (`Lab2.Entities`) — неабстрактні нащадки `Entity<TId>`, разом із коренями агрегатів.
- Кожна сутність має строгий ідентифікатор `readonly record struct <Name>Id(...)`, а не `Guid`, `int` чи `string`.
- Value objects ≥ 6 (`Lab2.ValueObjects`): `record`/`record struct` або нащадки `ValueObject` без властивості `Id` (крім ідентифікаторів, подій, `Error`, `Result`). З них ≥ 3 мають фабрику `static Result<Тип> …(...)` (`Lab2.ValueObjectsWithFactory`).
- Каталог помилок ≥ 10 (`Lab2.ErrorCodes`): статичні поля або властивості типу `Error` і статичні методи, що повертають `Error`.
- Агрегатів ≥ 3 (`Lab2.Aggregates`) — нащадки `AggregateRoot<TId>`; з них ≥ 1 має поле з дочірньою сутністю або колекцією таких (`Lab2.AggregatesWithChildren`).
- Скінченний автомат: найбільший `enum` у Domain має ≥ 4 значення (`Lab2.StateMachineStates`).
- Доменних подій (реалізацій `IDomainEvent`) ≥ 5 (`Lab2.DomainEvents`).
- У Domain немає `DateTime.Now`, `UtcNow`, `Today`, `DateTimeOffset.Now`/`UtcNow`: час передається параметром.
- `docs/design/07-aggregate-canvases.md`: розділів `##` ≥ 2 (`Lab2.AggregateCanvases`).
- Тестів Domain ≥ 50 (`Lab2.DomainTests`).

### ЛР3 — база даних
- Міграцій у теці `Migrations` проєкту Infrastructure ≥ 1 (`Lab3.Migrations`); у `src/` немає `EnsureCreated`; є виклик `Migrate()`/`MigrateAsync()`.
- В Infrastructure є нащадок `DbContext` і хоча б одна `IEntityTypeConfiguration<T>`; Domain не залежить від EF Core і `System.ComponentModel.DataAnnotations`.
- Для кожного строгого ідентифікатора є `ValueConverter<Id, …>` або тип згадано в конфігураціях Infrastructure.
- Є маркер паралельних змін (`IsConcurrencyToken`/`IsRowVersion`) і обробка `DbUpdateConcurrencyException`.
- `tests/<Product>.Infrastructure.Tests`: тестів ≥ 15 (`Lab3.InfrastructureTests`), рядок з'єднання `:memory:`, жодного провайдера EF Core InMemory у `tests/`.

### ЛР4 — архітектура і бекенд
- Проєкти `src/<Product>.Domain`, `.Application`, `.Infrastructure`.
- Посилання в `.csproj` (точно ці, не більше й не менше): Domain — жодного; Application → Domain; Infrastructure → Application.
- Правило залежностей за збірками (NetArchTest): Domain не знає жодного шару, EF Core, SQLite, MAUI і CommunityToolkit.Mvvm; Application не знає Infrastructure, EF Core, SQLite, MAUI; Infrastructure не знає екранів і MAUI.
- Кожен порт `I…Repository` і `IUnitOfWork` має реалізацію в Infrastructure і другу, у пам'яті (в Infrastructure або в тестовому проєкті).
- Application не має пакетів і посилань на збірки EF Core, SQLite, MAUI.
- `tests/<Product>.ArchitectureTests`: тестів ≥ 6 (`Lab4.ArchitectureTests`).
- `.github/workflows/*.yml` існує і містить `dotnet test` або `dotnet run`.
- ADR ≥ 3 (разом із записом ЛР1) (`Lab4.Adr`).
- `prototype/` містить код (`.cs`); проєкт прототипу не має `ProjectReference` і не входить у `<Product>.slnx`.
- `docs/quality.md` із таблицею щонайменше трьох сценаріїв якості.
- Різних команд ≥ 6 (`Lab4.Commands`) — типи `TCommand` у реалізаціях `ICommandHandler<TCommand>` / `ICommandHandler<TCommand, TResult>` в Application та Infrastructure.
- Різних запитів ≥ 3 (`Lab4.Queries`) — типи `TQuery` у реалізаціях `IQueryHandler<TQuery, TResult>`; `TResult` (разом із вкладеними `Task<>`, `Result<>`, списками) не містить жодної сутності чи агрегата.
- Інтерфейси `I<X>Repository` (в Application або Domain) ≥ 1 (`Lab4.Repositories`); кожен `<X>` — корінь агрегата; жоден метод репозиторію не називається `Update…` і не повертає `IQueryable`. Є порт `IUnitOfWork`.
- Валідаторів (`IValidator<T>`) ≥ 1 (`Lab4.Validators`), без залежностей від репозиторіїв; поведінок конвеєра ≥ 1 (`Lab4.PipelineBehaviors`) — клас реалізує `IPipelineBehavior<TRequest, TResponse>` з MediatR.
- Слухачів подій ≥ 2 (`Lab4.EventHandlers`) — пари «клас, подія» в реалізаціях `IDomainEventHandler<TEvent>`.
- В Application немає `DateTime.Now` тощо: час — через порт.
- `docs/design/08-use-cases.md` існує.
- `tests/<Product>.Application.Tests`: тестів ≥ 30 (`Lab4.ApplicationTests`).
- У Infrastructure є типи outbox (назва містить `Outbox`), у тестах — перевірки доставки.
- `src/<Product>.Api` посилається лише на Application та Infrastructure; маршрутів (`MapGet`, `MapPost`, `MapPut`, `MapPatch`, `MapDelete`) ≥ 6 (`Lab4.Routes`); у файлах маршрутів немає `DbContext`.
- `tests/<Product>.Api.Tests`: тестів ≥ 8 (`Lab4.ApiTests`).

### ЛР5 — верстка: екрани і компоненти
- Екранів у `src/<Product>.Maui` (`*Page.xaml` або `ContentPage`) ≥ 5 (`Lab5.Screens`); є `docs/design/10-screens.md`.
- У розмітці сторінок немає кольорів (`#…` або назва кольору, крім `Transparent`): вони живуть у `Resources/Styles`.
- Кожна сторінка з прив'язками має `x:DataType`.
- Файлів із власними компонентами (`BindableProperty.Create`) у `src/<Product>.Maui` ≥ 3 (`Lab5.Components`).
- Знімків екрана (PNG/JPG/WebP у `docs/labs/lab-05/` або `docs/screenshots/`) ≥ 6 (`Lab5.Screenshots`).

### ЛР6 — MVVM
- Presentation посилається лише на Application; Maui — на Presentation та Infrastructure (з ЛР7 ще й на Client).
- Presentation не посилається на `Microsoft.Maui` (пакети, `UseMaui`, збірки, типи) і посилається на `CommunityToolkit.Mvvm`.
- Кожен клас `…ViewModel` зі станом (публічний сеттер) або командами — нащадок `ObservableObject`. Незмінні рядки списків можуть бути простими класами. ViewModels-нащадків `ObservableObject` ≥ 5 (`Lab6.ViewModels`).
- У Presentation немає `Shell.Current` і `Routing.RegisterRoute`: навігація через порт. Теки `Sample` з вигаданими даними в проєкті MAUI немає.
- `tests/<Product>.Presentation.Tests`: тестів ≥ 20 (`Lab6.PresentationTests`).

### ЛР7 — застосунок цілком
- `src/<Product>.Client` посилається лише на Presentation (і, за потреби, Application); не знає Infrastructure, Api, EF Core, MAUI. `<Product>.Maui` посилається на Client.
- У Client є клас, що реалізує порт `ISender` з Presentation.
- Токен не лежить у `Preferences`; у `src/` використано `SecureStorage`.
- `tests/<Product>.Api.Tests` посилається на Client; тестів разом із тестами ЛР4 ≥ 16 (`Lab7.ApiTests`).
- `docs/design/12-client-server.md` існує.

### ЛР8 — випуск і зміна вимог
- Конвеєр містить крок покриття (`coverage`) і рядок кроку покриття або порогу з числом від 80 до 100 (`Lab8.CoverageThreshold`).
- Конвеєр містить релізну збірку (`dotnet publish` або `-c Release`), `upload-artifact` і `run_number` (versionCode із номера запуску).
- `src/<Product>.Maui/<Product>.Maui.csproj` має `ApplicationId`, `ApplicationDisplayVersion`, `ApplicationVersion`.
- Міграцій ≥ 2 (`Lab8.Migrations`): зміна вимог зачіпає базу; у `tests/<Product>.Infrastructure.Tests` є тест оновлення — файл або метод з `Upgrade`, `Migration` чи «Оновлення» (`Lab8.UpgradeTests`).
- Є `docs/release/trim-warnings.md`, `privacy.md`, `checklist.md`, `docs/design/11-change-request.md`, `11-change-impact.md`.
- Жоден `.csproj` чи `Directory.Build.*` не ховає попереджень `IL2xxx`/`IL3xxx` через `NoWarn`.
- Є `Dockerfile` (у `src/<Product>.Api` або в корені); в Api є `MapHealthChecks`; `tools/server-smoke.*` існує і викликається з конвеєра.

## 4. Чого перевірка не робить

Ці речі перевіряє викладач на захисті або видно в CI:
- зміст і якість моделі: чи правильно виділено контексти й агрегати, чи правила справді захищені інваріантами, чи назви відповідають єдиній мові;
- зміст документів: кількість подій і команд на дошці Event Storming, гарячих точок, ролей, якість канвасів і ADR (перевіряється лише наявність і обсяг);
- відповідність кожного інваріанта з `09-rules.md` тесту (простежуваність у звіті), ідемпотентність реакцій, доменні сервіси, антикорупційний шар;
- відсоток покриття коду (його міряє і зупиняє конвеєр ЛР8; перевірка дивиться лише, що поріг записано);
- кількість перетворювачів для value objects (перевіряються лише строгі ідентифікатори), SQL запитів читання, outbox із повтором;
- стани екранів, контраст, цілі дотику, доступність, відео, зелений запуск CI на GitHub.

Кількісні перевірки евристичні: вони рахують типи за назвами базових класів та інтерфейсів. Якщо ви назвали базовий тип інакше, перевірка вас не побачить — дотримуйтеся конвенцій.

## 5. Пороги для конкретної теми (для викладача)

Пороги розраховані на тему середньої складності. Якщо для теми погоджено інший поріг, викладач додає у репозиторій студента файл `checks/thresholds.json` (поряд із текою `CourseChecks`, а не всередині неї):

```json
{
  // Погоджено викладачем 2027-02-10: у темі лише два агрегати з правилами
  "Lab2.Aggregates": 2,
  "Lab2.ValueObjects": 5
}
```

Правила:
- ключі мають вигляд `LabN.Назва` і перелічені в розділі 3 (повний список — у `Support/Thresholds.cs`);
- значення — ціле невід'ємне число; для `Lab2.PublicSetters` це максимум, для решти — мінімум;
- коментарі `//` і кома наприкінці дозволені;
- невідомий ключ або неправильний JSON робить червоним тест `Знайдено_репозиторій_продукт_і_коректні_пороги` у кожній лабі, тож описка не залишиться непоміченою;
- кожне змінене значення перевірка показує в діагностичному виводі;
- ту саму зміну студент записує у звіт `docs/labs/lab-0N.md` рядком «Погоджено викладачем».

## 6. Будова проєкту

| Файл | Призначення |
|---|---|
| `CourseChecks.csproj` | Знаходить корінь, додає посилання на `src/*/*.csproj` (крім MAUI) і запускає тести на Microsoft Testing Platform |
| `SetupChecks.cs` | Корінь, назва продукту, файл порогів |
| `Lab1Checks.cs` … `Lab8Checks.cs` | Вимоги кожної лаби |
| `Support/Repo.cs` | Пошук кореня, продукту, проєктів, підрахунок тестів, читання `.csproj` |
| `Support/Model.cs` | Класифікація типів моделі за домовленостями курсу |
| `Support/Arch.cs` | Обгортка над NetArchTest |
| `Support/Docs.cs` | Перевірки Markdown: таблиці, номери правил, заголовки |
| `Support/Thresholds.cs` | Типові пороги і `checks/thresholds.json` |
| `Support/Fail.cs`, `CourseCheckException.cs` | Повідомлення про невиконану вимогу без стеку викликів |
| `Support/LabAttribute.cs` | Ознака `UpTo` для кумулятивного запуску |

Цільова платформа — `$(NetVersion)` з `Directory.Build.props` репозиторію студента; якщо властивість не задано, використовується `net11.0`.
