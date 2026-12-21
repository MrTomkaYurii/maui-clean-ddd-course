# Код лекції 6

| Тека | Що там | Як запустити |
|---|---|---|
| `lab` | маленькі приклади до кроків 6.1–6.6, 6.8, 6.9 і 34 тести; MAUI не потрібен | `cd lab && dotnet run` |
| `responsive` | `BackgroundSender`: обгортка над `ISender`, яка виконує операції у фоновому потоці, і тест | `cd responsive && dotnet run` |
| `cards` | картка заняття з трьох написів; перевірка розмітки компілятором XAML | `cd cards && dotnet build -c Release` |
| `generated` | уривки коду, який створив CommunityToolkit.Mvvm (для читання) | |

`responsive` і `cards` посилаються на проєкт `src/GymBooking.Presentation` основного рішення. Застосунок цілком лежить у `src`.
