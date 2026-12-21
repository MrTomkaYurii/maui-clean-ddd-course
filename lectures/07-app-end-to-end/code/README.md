# Код лекції 7

| Тека | Що в ній | Як запустити |
|:--|:--|:--|
| `basics/trim` | клас, який зникає після вилучення невикористаного коду | `dotnet run -- WelcomeReport`, далі команди з кроку 7.1 |
| `basics/signing` | що захищає підпис (навчальний ключ створюється і лишається в тимчасовій теці) | `bash try-signature.sh`, потрібен JDK |
| `basics/journal` | найпростіший журнал у файлі | `dotnet run` |
| `basics/events` | три способи змінити тип події і що стається зі старим записом | `dotnet run` |
| `samples` | команди й зразки, наведені в лекції | читати |
| `sql` | SQL-команди запису й пошуку з журналу EF Core, скорочені | читати |
| `quick-morning` | три файли швидкої версії з правилом BR-15; скопіювати поверх `quick-3-two-changes` лекції 3 | як у лекції 3 |
| `morning` | накладка на основне рішення: змінені й нові файли версії з ранковим абонементом | див. нижче |

## Накладка `morning`

```bash
git switch -c morning-plan
cp -r lectures/07-app-end-to-end/code/morning/. .
dotnet run --project tests/GymBooking.Domain.Tests
dotnet run --project tests/GymBooking.Application.Tests
dotnet run --project tests/GymBooking.Infrastructure.Tests
dotnet run --project tests/GymBooking.Presentation.Tests
dotnet run --project tests/GymBooking.ArchitectureTests
```

Очікувана кількість тестів: 75, 61, 72, 58 і 21, разом 287 (без накладки 266).

У накладці, крім правила BR-15, є виправлення читання початку заняття (`StudioTicksConverter`),
запит невдалих подій (`GetFailedEvents`) і вимкнена резервна копія в маніфесті Android.
