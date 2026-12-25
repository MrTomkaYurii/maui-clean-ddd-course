# Готова модель GymBooking (лекція 1, розділи 1.17–1.21)

| Тека | Що в ній |
|---|---|
| `start` | перша модель із теки `draft` і чотири тести, що показують, які нісенітниці вона приймає |
| `steps` | короткі приклади до розділів 1.17–1.20: спершу помилка, потім виправлення |
| `model` | готова модель, її тести та консольний показ одного дня студії |

Потрібен .NET SDK 11. Команди виконуйте з цієї теки:

```bash
dotnet run --project start/tests/WhatTheFirstModelAccepts
dotnet run --project steps
dotnet run --project model/tests/GymBooking.Domain.Tests
dotnet run --project model/src/GymBooking.Demo
```

У моделі ще немає сховищ, екранів і бази: вони з'являться в лекціях 2–5.
