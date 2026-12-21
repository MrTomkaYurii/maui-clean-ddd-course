# Код лекції 2

| Тека | Що в ній |
|---|---|
| `start` | модель, якою закінчилася лекція 1, і чотири тести, що показують, які нісенітниці вона приймає |
| `steps` | короткі приклади до кроків 2.1-2.9: спершу помилка, потім виправлення |
| `model` | готова модель, її тести та консольний показ одного дня студії |

Потрібен .NET SDK 11. Команди виконуйте з цієї теки:

```bash
dotnet run --project start/tests/WhatTheFirstModelAccepts
dotnet run --project steps
dotnet run --project model/tests/GymBooking.Domain.Tests
dotnet run --project model/src/GymBooking.Demo
```

У моделі ще немає сховищ, екранів і бази: вони з'являться в лекціях 3-6.
