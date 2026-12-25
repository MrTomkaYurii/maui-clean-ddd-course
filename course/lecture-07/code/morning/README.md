# Ранковий абонемент: зміни версії 1.1

Тут лежать лише файли, яких торкнулася вимога BR-15 «Абонемент з обмеженням за часом діє лише на заняття, що починаються раніше вказаної години». Структура тек така сама, як у рішенні курсу.

## Як запустити

1. Зробіть окрему гілку або копію рішення: файли замінять наявні.
2. Скопіюйте вміст цієї теки (`src` і `tests`) поверх кореня рішення.
3. Запустіть тести кожного проєкту з теки `tests`.

| Проєкт | Було | Стало |
|:--|--:|--:|
| GymBooking.Domain.Tests | 66 | 75 |
| GymBooking.Application.Tests | 61 | 63 |
| GymBooking.Infrastructure.Tests | 66 | 74 |
| GymBooking.Presentation.Tests | 73 | 76 |
| GymBooking.Api.Tests | 20 | 23 |
| ArchitectureTests | 25 | 25 |
| Разом | 311 | 336 |

Два з нових тестів Infrastructure належать запиту `GetFailedEvents`, решта двадцять три перевіряють BR-15.

## З чого почати читати

- `src/GymBooking.Domain/Membership/MembershipPlan.cs` — єдине місце, де порівнюють годину.
- `src/GymBooking.Infrastructure/Persistence/Migrations` — новий стовпець і чому він може бути порожнім.
- `tests/GymBooking.Infrastructure.Tests/UpgradeTests.cs` і `EventCompatibilityTests.cs` — дані версії 1.0 у версії 1.1.
- `tests/GymBooking.Api.Tests/ContractTests.cs` — телефон версії 1.0 проти сервера версії 1.1.
