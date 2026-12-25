# GymBooking: курс .NET MAUI, DDD і чистої архітектури

[![CI](https://github.com/MrTomkaYurii/maui-clean-ddd-course/actions/workflows/ci.yml/badge.svg)](https://github.com/MrTomkaYurii/maui-clean-ddd-course/actions/workflows/ci.yml)
[![Lecture samples](https://github.com/MrTomkaYurii/maui-clean-ddd-course/actions/workflows/lecture-samples.yml/badge.svg)](https://github.com/MrTomkaYurii/maui-clean-ddd-course/actions/workflows/lecture-samples.yml)

У репозиторії дві речі, які доповнюють одна одну:

1. **Застосунок GymBooking** для запису до фітнес-студії: мобільний клієнт на .NET MAUI, сервер на ASP.NET Core, база SQLite, 311 автоматичних тестів, збирання пакета Android і образу Docker.
2. **Курс «Технології .NET розробки мобільних аплікацій»**: 7 лекцій, 7 презентацій, 8 лабораторних робіт, 40 варіантів технічних завдань і програма автоматичної перевірки студентських робіт.

Лекції пояснюють теорію на простих прикладах, а потім показують ті самі рішення в коді GymBooking. У лабораторних студент повторює цей шлях на власній темі.

<p>
  <img src="lectures/screens/schedule.png" width="220" alt="Розклад на день: три заняття зі шкалою вільних місць">
  <img src="lectures/screens/session-full.png" width="220" alt="Картка заповненого заняття з листом очікування">
  <img src="lectures/screens/member.png" width="220" alt="Картка клієнта з абонементом і залишком візитів">
  <img src="lectures/screens/schedule-dark.png" width="220" alt="Розклад у темній темі">
</p>

## Зміст

- [З чого почати](#з-чого-почати)
- [Застосунок: що він робить](#застосунок-що-він-робить)
- [Швидкий запуск](#швидкий-запуск)
- [Архітектура](#архітектура)
- [Доменна модель](#доменна-модель)
- [Збереження даних](#збереження-даних)
- [Сервер і HTTP API](#сервер-і-http-api)
- [Мобільний застосунок](#мобільний-застосунок)
- [Тести](#тести)
- [CI і випуск](#ci-і-випуск)
- [Курс](#курс)
- [Структура репозиторію](#структура-репозиторію)
- [Як змінювати проєкт](#як-змінювати-проєкт)
- [Якщо щось не працює](#якщо-щось-не-працює)
- [Відомі обмеження](#відомі-обмеження)

## З чого почати

| Хто ви | Куди йти |
| --- | --- |
| Студент | [Перелік лекцій](course/README.md), потім [лабораторні](practices/README.md) і [40 тем](practices/topics/topics.md) |
| Викладач | [Презентації](course/presentations/README.md), [автоперевірка](practices/checks/CourseChecks/README.md), [відповідність лекцій і лабораторних](docs/plan/lecture-lab-map.md) (російською) |
| Розробник, який хоче запустити код | [Швидкий запуск](#швидкий-запуск) |
| Розробник, який хоче зрозуміти рішення | [Архітектура](#архітектура), [проєктні документи](docs/design/README.md), [записи рішень ADR](docs/architecture/adr/README.md) |

## Застосунок: що він робить

Замовник навчального проєкту: невелика студія групових тренувань. Записи вели в зошиті й месенджері, тому заняття переповнювалися, скасовані місця стояли порожніми, а клієнти ходили за простроченими абонементами. Повний опис: [бачення продукту](docs/design/01-vision.md).

Застосунком користується адміністратор на рецепції. Він може:

- переглядати розклад по днях і залишати лише заняття, на які ще можна записатися;
- ставити заняття в розклад і скасовувати їх;
- записувати клієнта, а якщо місць немає, ставити його в лист очікування;
- скасовувати запис: звільнене місце автоматично отримує перший у черзі;
- відмічати відвідування й неявку, після чого з абонемента списується візит;
- реєструвати клієнтів, шукати їх за ім'ям або телефоном;
- оформлювати й заморожувати абонементи;
- вести довідники тренерів і залів.

### Головні бізнес-правила

| Код | Правило |
| --- | --- |
| BR-01 | Записаних не більше, ніж місць; решта йде в лист очікування |
| BR-02 | Клієнт не може бути записаний на одне заняття двічі |
| BR-03 | Записатися можна лише на заплановане заняття, яке ще не почалося |
| BR-04 | Скасування пізніше ніж за 2 години до початку списує візит |
| BR-05 | Звільнене місце автоматично отримує перший у листі очікування |
| BR-06 | Тренер і зал не можуть мати два заняття одночасно |
| BR-07 | Для запису потрібен чинний абонемент, не заморожений на дату заняття, із залишком візитів |
| BR-08 | За один запис візит списується рівно один раз |
| BR-09 | Заморозка можлива один раз за строк, на 1–14 днів, і подовжує абонемент |
| BR-12 | Відвідування відмічають від початку заняття до 24 годин після завершення |
| BR-13 | Телефон клієнта унікальний |

Усі 14 правил і сценарії використання описано в [docs/design/08-use-cases.md](docs/design/08-use-cases.md). Коди правил повертає і сервер, тож помилку легко знайти в документації.

## Швидкий запуск

### Що встановити

| Потрібно | Для чого |
| --- | --- |
| .NET SDK 11.0.100 або новіший з лінійки 11.0 (версію задає [global.json](global.json)) | усе |
| Робоче навантаження MAUI: `dotnet workload install maui` | мобільний застосунок |
| Android SDK, JDK 17 і емулятор або пристрій з Android 7.0+ (API 24) | запуск на Android |
| Visual Studio 2026 | зручно, але не обов'язково |
| Docker | лише для образу сервера |

Для доменної моделі, сервера й тестів MAUI не потрібен: вони працюють на Windows, Linux і macOS.

```bash
git clone https://github.com/MrTomkaYurii/maui-clean-ddd-course.git
cd maui-clean-ddd-course
```

### Застосунок без сервера

У цьому режимі база лежить на самому пристрої, інтернет не потрібен.

**Windows** (найшвидший спосіб побачити екрани, емулятор не потрібен):

```bash
dotnet build src/GymBooking.Maui/GymBooking.Maui.csproj -t:Run -f net11.0-windows10.0.19041.0
```

**Android** (спершу запустіть емулятор або під'єднайте пристрій):

```bash
dotnet build src/GymBooking.Maui/GymBooking.Maui.csproj -t:Run -f net11.0-android
```

**Visual Studio:** відкрийте `GymBooking.slnx`, оберіть стартовим проєктом `GymBooking.Maui`, вкажіть Windows або емулятор і натисніть F5.

Збірка Debug під час першого запуску створює демонстраційну студію: трьох тренерів, два зали, шістьох клієнтів з абонементами і розклад на тиждень. Збірка Release починає з порожньої бази.

### Сервер

```bash
dotnet run --project src/GymBooking.Api
```

Сервер слухає `http://localhost:5080`. У середовищі розробки він сам створює базу й демонстраційні дані.

| Адреса | Що там |
| --- | --- |
| <http://localhost:5080/scalar> | документація API, з якої можна надсилати запити |
| <http://localhost:5080/openapi/v1.json> | опис OpenAPI |
| <http://localhost:5080/health> | перевірка стану, зокрема доступу до бази |

Облікові записи існують лише в середовищі розробки:

| Логін | Пароль | Роль | Що дозволено |
| --- | --- | --- | --- |
| `marina` | `admin-demo-2027` | адміністратор | усе |
| `koval` | `trainer-demo-2027` | тренер | розклад, картка заняття, відмітка відвідування |

### Застосунок із сервером

Адресу сервера задають **під час збирання** параметром `StudioServer`. Сервер має вже працювати.

```bash
# Android-емулятор: 10.0.2.2 — це ваш комп'ютер з погляду емулятора
dotnet build src/GymBooking.Maui/GymBooking.Maui.csproj -t:Run -f net11.0-android -p:StudioServer=http://10.0.2.2:5080

# Windows
dotnet build src/GymBooking.Maui/GymBooking.Maui.csproj -t:Run -f net11.0-windows10.0.19041.0 -p:StudioServer=http://localhost:5080
```

Адреса `http://` на Android працює лише у збірці Debug. Для Release сервер мусить мати HTTPS із дійсним сертифікатом.

З'явиться екран входу, далі ті самі екрани працюють через мережу. Щоб повернутися до локальної бази, зберіть застосунок без цього параметра.

### Сервер у Docker

Зібрати образ самостійно (з кореня репозиторію):

```bash
docker build -f src/GymBooking.Api/Dockerfile -t gymbooking-api .
```

Або взяти готовий з Docker Hub: [mrdrudkh/gymbooking-api](https://hub.docker.com/r/mrdrudkh/gymbooking-api/tags). Тег дорівнює номеру запуску CI, тега `latest` немає.

Демонстраційних облікових записів і даних в образі немає, тому ключ підпису й адміністратора треба передати самому:

```bash
docker run -d --name gymbooking -p 5080:8080 -v gymbooking-data:/data \
  -e Auth__SigningKey="ваш-випадковий-ключ-щонайменше-32-символи" \
  -e Auth__Accounts__0__Login=marina \
  -e Auth__Accounts__0__DisplayName=Марина \
  -e Auth__Accounts__0__Role=admin \
  -e 'Auth__Accounts__0__PasswordHash=геш-пароля' \
  mrdrudkh/gymbooking-api:63
```

Геш беруть в одинарні лапки, бо він може містити символи, які оболонка сприйме по-своєму. У PowerShell замість `\` наприкінці рядка пишуть `` ` ``.

Геш пароля створює файл `hash.cs` з трьох рядків. Покладіть його в окрему теку поза репозиторієм:

```csharp
#:package Microsoft.Extensions.Identity.Core@11.0.1
using Microsoft.AspNetCore.Identity;
Console.WriteLine(new PasswordHasher<object>().HashPassword(new object(), args[0]));
```

```bash
dotnet run hash.cs -- "мій-пароль"
```

База зберігається в томі `/data` і переживає перезапуск контейнера. Зовні сервер має стояти за проксі з HTTPS: сам контейнер віддає звичайний HTTP на порту 8080.

## Архітектура

Проєкт побудовано за чистою архітектурою: бізнес-правила в центрі, а база, мережа й екрани зовні. **Залежності в коді спрямовані лише всередину.** Домен не знає, що існують EF Core, HTTP чи MAUI.

```mermaid
flowchart LR
    MAUI["Maui<br/>екрани, платформи"] --> CLIENT["Client<br/>HTTP-клієнт"]
    MAUI --> PRES["Presentation<br/>ViewModels"]
    MAUI --> INFRA["Infrastructure<br/>EF Core, SQLite"]
    API["Api<br/>Minimal API"] --> INFRA
    API --> APP
    CLIENT --> PRES
    PRES --> APP["Application<br/>сценарії, порти"]
    INFRA --> APP
    APP --> DOMAIN["Domain<br/>бізнес-правила"]
```

| Проєкт | Відповідальність | Основні пакети |
| --- | --- | --- |
| `GymBooking.Domain` | Агрегати, об'єкти-значення, доменні події, інтерфейси репозиторіїв | жодних |
| `GymBooking.Application` | Сценарії (команди й запити), валідація, порти до зовнішнього світу | MediatR 12.5 |
| `GymBooking.Infrastructure` | Збереження в SQLite, outbox, журнал у файлах, годинник студії | EF Core 11 |
| `GymBooking.Presentation` | ViewModels, форматування, порти навігації та діалогів. Без MAUI | CommunityToolkit.Mvvm |
| `GymBooking.Client` | Ті самі порти, але відповідає на них сервер через HTTP | Microsoft.Extensions.Http |
| `GymBooking.Maui` | Сторінки XAML, власні компоненти, платформний код, збирання всіх шарів | .NET MAUI 11 |
| `GymBooking.Api` | HTTP-маршрути, вхід за токеном JWT, перевірка стану | Minimal API, Scalar |

Шари з'єднуються у двох точках: [MauiProgram.cs](src/GymBooking.Maui/MauiProgram.cs) для застосунку і [Program.cs](src/GymBooking.Api/Program.cs) для сервера. Обидва викликають ті самі `AddApplication()` і `AddInfrastructure()`, тому правила на пристрої та на сервері однакові.

### Шлях однієї дії

Адміністратор записує клієнта на заняття:

```mermaid
sequenceDiagram
    participant VM as ViewModel
    participant M as Конвеєр MediatR
    participant H as BookSessionHandler
    participant G as IMembershipGateway
    participant S as ClassSession
    participant DB as SQLite

    VM->>M: BookSession(заняття, клієнт)
    M->>M: журнал, потім валідація
    M->>H: команда
    H->>G: чи дозволяє абонемент?
    G-->>H: так або причина відмови
    H->>S: Book(клієнт, зараз)
    S-->>H: записано або в черзі
    H->>DB: заняття і події в одній транзакції
    H-->>VM: Result
```

У режимі із сервером змінюється лише реалізація порту `ISender`: `HttpSender` надсилає HTTP-запит, а все після нього виконується на сервері. ViewModel цього не помічає.

### Ключові рішення

- **Очікувана відмова не є винятком.** Сценарії повертають `Result` з кодом і поясненням. Винятки лишаються для справжніх збоїв.
- **Читання окремо від запису.** Команди працюють з агрегатами, а розклад і пошук клієнтів читаються запитами просто до бази.
- **MediatR схований за власним інтерфейсом `IDispatcher`**, а його версію зафіксовано на 12.5.0, останній з ліцензією Apache 2.0.
- **Час береться з `TimeProvider`.** Тести задають будь-який момент, а студія завжди живе за київським часом, хоч який пояс на пристрої.

Причини й наслідки кожного рішення записано в ADR:

| ADR | Рішення |
| --- | --- |
| [0001](docs/architecture/adr/0001-clean-architecture.md) | Чиста архітектура |
| [0002](docs/architecture/adr/0002-dotnet-11.md) | .NET 11 і .NET MAUI 11 |
| [0003](docs/architecture/adr/0003-no-commercial-libraries.md) | MediatR 12, без AutoMapper і FluentAssertions |
| [0004](docs/architecture/adr/0004-xunit-v3-mtp.md) | xUnit v3 на Microsoft.Testing.Platform |
| [0005](docs/architecture/adr/0005-contexts-as-namespaces.md) | Обмежені контексти як простори імен |
| [0006](docs/architecture/adr/0006-membership-acl.md) | Шар захисту між розкладом і абонементами |
| [0007](docs/architecture/adr/0007-persistence-ef-core-sqlite-outbox.md) | EF Core, SQLite і outbox |
| [0008](docs/architecture/adr/0008-release-versioning-diagnostics.md) | Версії, підпис, демодані, журнал |
| [0009](docs/architecture/adr/0009-web-api-minimal.md) | Web API на Minimal API |
| [0010](docs/architecture/adr/0010-client-server.md) | Робота із сервером через ті самі порти |

## Доменна модель

Предметну область поділено на два обмежені контексти в коді:

| Контекст | Агрегати | За що відповідає |
| --- | --- | --- |
| **Scheduling** (розклад) | `ClassSession`, `Trainer`, `Hall` | заняття, місця, записи, лист очікування, відвідування |
| **Membership** (абонементи) | `Member`, `Membership` | клієнти, абонементи, заморозка, списання візитів |

Контексти не посилаються один на одного. Спільний у них лише простір імен `SharedKernel` з базовими типами й ідентифікатором клієнта. Спілкуються вони двома способами:

- розклад питає «чи може клієнт прийти в цю дату?» через порт `IMembershipGateway`;
- абонементи дізнаються про відвідування, неявку й пізнє скасування з доменних подій, і `ConsumeVisitPolicy` списує візит.

Найважливіший клас: [`ClassSession`](src/GymBooking.Domain/Scheduling/ClassSession.cs). Записи й лист очікування змінюються тільки через нього, тому переповнити заняття неможливо, хоч який екран чи запит це спробує.

Документи моделі: [Event Storming](docs/design/02-event-storming.md), [піддомени](docs/design/03-subdomains.md), [карта контекстів](docs/design/04-context-map.md), [глосарій](docs/design/06-glossary.md), [полотна агрегатів](docs/design/07-aggregate-canvases.md).

## Збереження даних

- **База:** один файл SQLite. На пристрої це `gymbooking.db3` у закритій теці застосунку, на сервері `gymbooking-server.db3` або `/data/gymbooking.db3` в контейнері.
- **Міграції** застосовуються автоматично під час запуску застосунку й сервера.
- **Паралельні зміни:** кожен агрегат має номер версії. Якщо двоє змінили його одночасно, друга зміна отримує конфлікт, а не мовчки затирає першу.
- **Outbox:** події записуються в ту саму транзакцію, що й дані. Якщо програму закрили до обробки, подію буде доставлено під час наступного запуску. Обробник розрахований на повторну доставку.

Додати міграцію після зміни моделі (потрібен інструмент `dotnet tool install -g dotnet-ef`):

```bash
dotnet ef migrations add НазваЗміниЛатиницею --project src/GymBooking.Infrastructure --output-dir Persistence/Migrations
```

## Сервер і HTTP API

Усі маршрути, крім входу й `/health`, вимагають заголовок `Authorization: Bearer <токен>`. Токен діє 8 годин.

| Метод і маршрут | Дія | Роль |
| --- | --- | --- |
| `POST /api/auth/login` | обміняти логін і пароль на токен | без входу |
| `GET /api/schedule?from=&to=&onlyOpen=` | заняття за період | будь-яка |
| `GET /api/sessions/{id}` | картка заняття | будь-яка |
| `PUT /api/sessions/{id}/attendance/{memberId}` | відмітити відвідування або неявку | будь-яка |
| `POST /api/sessions` | поставити заняття в розклад | адміністратор |
| `POST /api/sessions/{id}/cancellation` | скасувати заняття | адміністратор |
| `POST /api/sessions/{id}/bookings` | записати клієнта | адміністратор |
| `DELETE /api/sessions/{id}/bookings/{memberId}` | скасувати запис | адміністратор |
| `DELETE /api/sessions/{id}/waitlist/{memberId}` | прибрати з листа очікування | адміністратор |
| `GET /api/members?term=&limit=` | знайти клієнтів | адміністратор |
| `POST /api/members` | зареєструвати клієнта | адміністратор |
| `GET /api/members/{id}` | картка клієнта | адміністратор |
| `GET /api/members/{id}/memberships` | абонементи клієнта | адміністратор |
| `POST /api/members/{id}/memberships` | продати абонемент | адміністратор |
| `POST /api/memberships/{id}/freeze` | заморозити абонемент | адміністратор |
| `GET /api/studio` | усі тренери й зали | адміністратор |
| `GET /api/studio/resources` | тренери й зали, доступні для розкладу | адміністратор |
| `POST /api/trainers` | додати тренера | адміністратор |
| `POST /api/trainers/{id}/deactivation` | тренер більше не працює | адміністратор |
| `POST /api/halls` | додати зал | адміністратор |

Готові запити для Visual Studio лежать у [GymBooking.Api.http](src/GymBooking.Api/GymBooking.Api.http). Приклад із командного рядка:

```bash
curl -X POST http://localhost:5080/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"login":"marina","password":"admin-demo-2027"}'
```

### Помилки

Відмови приходять у форматі Problem Details, а поле `code` містить код правила:

```json
{
  "title": "Правило студії не дозволяє",
  "status": 422,
  "detail": "Клієнт з таким телефоном уже зареєстрований.",
  "code": "BR-13"
}
```

| Статус | Коли |
| --- | --- |
| 400 | запит заповнено неправильно |
| 401 | немає токена, він недійсний або пароль неправильний |
| 403 | роль не має права на цю дію |
| 404 | заняття, клієнта чи інший об'єкт не знайдено |
| 409 | дані тим часом змінив хтось інший |
| 422 | бізнес-правило не дозволяє |

### Налаштування

Задаються в `appsettings.json` або змінними середовища, де рівні розділяють двома підкресленнями.

| Параметр | Змінна середовища | Значення |
| --- | --- | --- |
| `Auth:SigningKey` | `Auth__SigningKey` | ключ підпису токенів, щонайменше 32 символи; без нього сервер не стартує |
| `Auth:TokenLifetime` | `Auth__TokenLifetime` | строк дії токена, типово `08:00:00` |
| `Auth:Accounts` | `Auth__Accounts__0__Login` тощо | працівники: `Login`, `DisplayName`, `Role` (`admin` або `trainer`), `PasswordHash` |
| `ConnectionStrings:Studio` | `ConnectionStrings__Studio` | рядок підключення SQLite |
| `DemoData` | `DemoData` | `true` наповнює порожню базу прикладами |

## Мобільний застосунок

Три вкладки, «Розклад», «Клієнти» і «Студія», та сторінки, що відкриваються поверх них. Повна карта: [docs/design/10-screens.md](docs/design/10-screens.md).

| Екран | Що робить |
| --- | --- |
| Запуск, вхід | готує базу або просить увійти на сервер |
| Розклад, заняття, нове заняття | день, записані й черга, форма планування |
| Клієнти, картка, реєстрація, вибір клієнта | пошук, абонементи, новий клієнт |
| Новий абонемент, заморозка | тариф і дата початку, період паузи |
| Студія, новий тренер, новий зал | довідники, тема, версія, журнал |

- **MVVM:** ViewModels лежать в окремому проєкті без MAUI, тому перевіряються звичайними тестами без емулятора.
- **Прив'язки перевіряє компілятор:** помилка в назві властивості зупиняє збирання.
- **Штанга** ([BarbellView](src/GymBooking.Maui/Controls/BarbellView.cs)): один диск дорівнює одному місцю або візиту. Поруч завжди є текст, тож колір не єдина підказка.
- **Світла й темна теми.** Контраст кольорів перевіряє CI за WCAG 2.2 AA.
- **Журнал** зберігається на пристрої, його можна надіслати з вкладки «Студія».
- **Без мережі** в серверному режимі застосунок повідомляє про це й пропонує повторити. Автоматично повторюється лише читання, щоб нікого не записати двічі.

| Платформа | Мінімальна версія | Де збирається |
| --- | --- | --- |
| Android | 7.0 (API 24) | Windows, Linux, macOS |
| Windows | 10, збірка 17763 | Windows |
| iOS, Mac Catalyst | 15.0 | лише macOS; у CI не перевіряється |

### Параметри збирання

| Параметр | Що робить |
| --- | --- |
| `-p:StudioServer=АДРЕСА` | застосунок працює із сервером |
| `-p:DemoData=true` | демонстраційні дані в Release (у Debug вони є завжди) |
| `-p:ApplicationVersion=N` | номер збірки (versionCode); CI підставляє номер запуску |

## Тести

| Набір | Тестів | Що перевіряє |
| --- | ---: | --- |
| `Domain.Tests` | 66 | бізнес-правила й інваріанти |
| `Application.Tests` | 61 | сценарії, валідацію, взаємодію контекстів |
| `Infrastructure.Tests` | 66 | EF Core на справжній SQLite, міграції, outbox |
| `Presentation.Tests` | 73 | ViewModels без емулятора |
| `Api.Tests` | 20 | HTTP від запиту до бази, права, клієнт |
| `ArchitectureTests` | 25 | напрям залежностей та ізоляцію контекстів |
| **Разом** | **311** | |

Один набір:

```bash
dotnet test --project tests/GymBooking.Domain.Tests/GymBooking.Domain.Tests.csproj
```

Усі набори в PowerShell:

```powershell
Get-ChildItem tests -Recurse -Filter *.csproj | ForEach-Object { dotnet test --project $_.FullName }
```

Усі набори в bash:

```bash
for p in tests/*/*.csproj; do dotnet test --project "$p"; done
```

Для жодного з них не потрібні MAUI, емулятор чи запущений сервер. Архітектурні тести перетворюють правила на перевірку: якщо домен почне залежати від EF Core, збирання в CI стане червоним.

## CI і випуск

### Конвеєр `CI`

Запускається на кожен push у `main`, на pull request і вручну. Файл: [ci.yml](.github/workflows/ci.yml).

| Робота | Що робить |
| --- | --- |
| Build and test | контраст кольорів, усі 311 тестів, покриття Domain і Application не нижче 80 % рядків |
| Server image | збирає образ Docker, запускає його й чекає відповіді `/health`, для `main` публікує в Docker Hub |
| Android release package | збирає підписані AAB і APK та викладає їх як артефакт запуску |

Друга й третя роботи починаються, лише якщо перша зелена.

### Конвеєр `Lecture samples`

Збирає приклади коду з лекцій і запускає їхні тести, щоб лістинги в тексті завжди відповідали робочому коду. Спрацьовує після змін у прикладах або в `src`. Файл: [lecture-samples.yml](.github/workflows/lecture-samples.yml).

### Секрети й змінні

Задаються в GitHub: Settings → Secrets and variables → Actions. Без них конвеєр теж проходить.

| Назва | Тип | Для чого | Якщо немає |
| --- | --- | --- | --- |
| `DOCKERHUB_USERNAME` | змінна | акаунт Docker Hub | образ перевіряється, але не публікується |
| `DOCKERHUB_TOKEN` | секрет | токен з правом запису | з іменем, але без токена крок публікації впаде |
| `ANDROID_KEYSTORE_BASE64` | секрет | ключ підпису в Base64 | пакет підписується ключем налагодження |
| `ANDROID_KEY_ALIAS` | секрет | назва ключа | |
| `ANDROID_KEY_PASSWORD` | секрет | пароль ключа | |
| `ANDROID_STORE_PASSWORD` | секрет | пароль сховища | |

Пакет, підписаний ключем налагодження, годиться для свого пристрою, але не для Google Play. Ключ підпису не можна зберігати в репозиторії: `.gitignore` відсікає `*.keystore` і `*.jks`.

### Пакет Android локально

```bash
dotnet publish src/GymBooking.Maui/GymBooking.Maui.csproj -f net11.0-android -c Release -o artifacts/android
```

Версію для людей (`ApplicationDisplayVersion`, зараз 1.1) змінюють у [GymBooking.Maui.csproj](src/GymBooking.Maui/GymBooking.Maui.csproj). Докладно про випуск: [лекція 7](course/lecture-07/lecture-07-release.md).

## Курс

### Лекції

Кожна лекція має дві частини: теорія на загальних прикладах і практика на GymBooking. Є Markdown, Word і PDF.

| № | Лекція | Презентація | Лабораторна |
| --- | --- | --- | --- |
| 1 | [Domain-Driven Design](course/lecture-01/lecture-01-ddd.md) ([PDF](course/lecture-01/lecture-01-ddd.pdf)) | [PDF](course/presentations/lecture-01.pdf) | [ЛР1](practices/lab-01/lab-01.md), [ЛР2](practices/lab-02/lab-02.md) |
| 2 | [Бази даних і Entity Framework Core](course/lecture-02/lecture-02-databases.md) ([PDF](course/lecture-02/lecture-02-databases.pdf)) | [PDF](course/presentations/lecture-02.pdf) | [ЛР3](practices/lab-03/lab-03.md) |
| 3 | [Чиста архітектура і бекенд](course/lecture-03/lecture-03-architecture.md) ([PDF](course/lecture-03/lecture-03-architecture.pdf)) | [PDF](course/presentations/lecture-03.pdf) | [ЛР4](practices/lab-04/lab-04.md) |
| 4 | [.NET MAUI: структура і компоненти](course/lecture-04/lecture-04-maui.md) ([PDF](course/lecture-04/lecture-04-maui.pdf)) | [PDF](course/presentations/lecture-04.pdf) | [ЛР5](practices/lab-05/lab-05.md) |
| 5 | [.NET MAUI: MVVM](course/lecture-05/lecture-05-mvvm.md) ([PDF](course/lecture-05/lecture-05-mvvm.pdf)) | [PDF](course/presentations/lecture-05.pdf) | [ЛР6](practices/lab-06/lab-06.md) |
| 6 | [Застосунок цілком: екран, сервер, база](course/lecture-06/lecture-06-app.md) ([PDF](course/lecture-06/lecture-06-app.pdf)) | [PDF](course/presentations/lecture-06.pdf) | [ЛР7](practices/lab-07/lab-07.md) |
| 7 | [Випуск і розвиток](course/lecture-07/lecture-07-release.md) ([PDF](course/lecture-07/lecture-07-release.pdf)) | [PDF](course/presentations/lecture-07.pdf) | [ЛР8](practices/lab-08/lab-08.md) |

Файли PowerPoint лежать поруч із PDF у [course/presentations](course/presentations/README.md). На слайдах, крім схем і коду, є блок «Конспект», тому їх можна читати й без доповідача.

### Лабораторні роботи

Студент обирає тему з [40 технічних завдань](practices/topics/topics.md) або пропонує власну й веде один репозиторій через увесь курс:

1. мова предметної області, події, межі моделі;
2. сутності, агрегати, доменні події;
3. база даних і міграції;
4. архітектура, сценарії, Web API, CI;
5. верстка екранів і компонентів;
6. MVVM, навігація, форми;
7. застосунок разом із сервером;
8. випуск 1.0 і зміна вимог у версії 1.1.

Кожна робота оцінюється у 6 балів. Перелік результатів і правила: [practices/README.md](practices/README.md).

### Автоперевірка

[CourseChecks](practices/checks/CourseChecks/README.md) студент копіює у свій репозиторій. Вона знаходить проєкти за назвами й перевіряє структуру, залежності та кількісні вимоги для будь-якої теми:

```bash
dotnet run --project checks/CourseChecks -- --filter-trait "Lab=3"    # лише ЛР3
dotnet run --project checks/CourseChecks -- --filter-trait "UpTo=3"   # ЛР1–ЛР3 разом
```

Якість моделі й розуміння рішень оцінює викладач на захисті.

## Структура репозиторію

```text
├── src/                        код застосунку, сім проєктів
├── tests/                      шість наборів тестів
├── course/                     чинний курс
│   ├── lecture-01 … lecture-07/   текст, Word, PDF, рисунки, приклади коду
│   └── presentations/             слайди й скрипт, який їх створює
├── practices/                  лабораторні
│   ├── lab-01 … lab-08/           інструкції
│   ├── topics/                    40 варіантів завдань
│   └── checks/CourseChecks/       автоперевірка
├── docs/
│   ├── design/                    модель предметної області, сценарії, екрани
│   ├── architecture/adr/          записи архітектурних рішень
│   └── plan/                      робочі плани курсу
├── tools/                      скрипти CI та складання матеріалів
├── lectures/, presentations/   попередня редакція курсу
├── Directory.Build.props       спільні налаштування проєктів
├── Directory.Packages.props    версії всіх пакетів NuGet
└── GymBooking.slnx             рішення для Visual Studio
```

Теки `lectures/` і `presentations/` збережено для довідки, але `lectures/screens` досі містить знімки екранів для чинних лекцій і цього файлу, тому видаляти її не можна.

## Як змінювати проєкт

### Код

Нову можливість додають зсередини назовні:

1. правило в `Domain` і тест на нього;
2. команда або запит з обробником в `Application`, валідатор у [DependencyInjection.cs](src/GymBooking.Application/DependencyInjection.cs);
3. якщо змінилася модель даних, відображення й міграція в `Infrastructure`;
4. маршрут в `Api` і відповідний виклик у `Client`;
5. ViewModel з тестом у `Presentation`, сторінка й маршрут у `Maui`.

Версії пакетів змінюють тільки в `Directory.Packages.props`. Важливе архітектурне рішення записують новим [ADR](docs/architecture/adr/README.md). Повний приклад зміни вимог розібрано в лекції 7.

### Матеріали курсу

Правлять лише Markdown. Word створюється з нього:

```bash
pip install pypandoc_binary python-docx
python tools/course/build-docx.py lecture-05         # один документ
python tools/course/build-docx.py lecture-05 --toc   # ще й зміст; потрібен Microsoft Word
```

PDF експортують із Word. Текст презентацій лежить у `course/presentations/src`, порядок складання описано [поруч](course/presentations/README.md).

| Скрипт | Для чого |
| --- | --- |
| `tools/contrast-check.py` | контраст кольорів обох тем |
| `tools/coverage-gate.py` | поріг покриття тестами |
| `tools/server-smoke.sh` | перевірка образу сервера |
| `tools/course/build-docx.py` | Word із Markdown |
| `tools/course/check-listings.py` | чи збігаються лістинги лекцій з кодом |
| `tools/course/renumber.py` | нумерація рисунків, таблиць і лістингів |
| `tools/course/shots.py`, `ide-shots.py` | рисунки зі знімків застосунку й Visual Studio |

## Якщо щось не працює

| Ознака | Що зробити |
| --- | --- |
| Не знайдено потрібну версію SDK | встановіть .NET 11 SDK; `dotnet --version` у корені має показати 11.0.1xx або новішу |
| Помилка NETSDK1147 про відсутнє навантаження | `dotnet workload install maui` |
| Android не бачить сервера | в емуляторі пишіть `10.0.2.2`, а не `localhost`; перевірте, що сервер запущено |
| Сервер не стартує і згадує `Auth:SigningKey` | поза середовищем розробки задайте ключ щонайменше з 32 символів |
| Вхід у контейнері не працює | в образі немає демонстраційних користувачів, додайте `Auth__Accounts__0__…` |
| Порт 5080 зайнятий | `dotnet run --project src/GymBooking.Api -- --urls http://localhost:5090` |
| Треба почати з чистої бази | сервер: зупиніть його й видаліть `src/GymBooking.Api/gymbooking-server.db3*`; Android: очистьте дані застосунку. Усі записи буде втрачено |

## Відомі обмеження

- **Сповіщень немає.** Контекст Notifications описано в проєктних документах, у коді його ще не реалізовано.
- **Заморозка не скасовує наявні записи.** Подія `MembershipFrozen` зберігається, але обробника в розкладі поки немає.
- **Перенести заняття або змінити місткість** можна лише в доменній моделі: сценарію й екрана для цього немає.
- **Локальна й серверна бази не синхронізуються.** Режим обирають під час збирання.
- **Екран не оновлюється сам,** коли дані змінив інший пристрій: він перечитує їх під час відкриття й повернення в застосунок.
- **Облікові записи працівників** задаються налаштуваннями сервера, екрана керування ними немає.

Файл ліцензії в репозиторії поки відсутній, тому умови використання коду й матеріалів погоджуйте з автором. Шрифт Sofia Sans поширюється за [ліцензією OFL](docs/SofiaSans-OFL.txt).

Автор курсу: Томка Юрій.
