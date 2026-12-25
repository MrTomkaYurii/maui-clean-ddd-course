# Чернетка моделі GymBooking (лекція 1, розділи 1.12–1.16)

- `basics` — короткі досліди. Запуск: `dotnet run --project basics`.
- `model` — перша модель студії: бібліотека `GymBooking.Domain`, тести, консольний показ і проєктні документи в `docs`.

```bash
cd model
dotnet test
dotnet run --project src/GymBooking.Demo
```

Потрібен .NET SDK 11. Тестів двадцять: заняття 5, абонемент 4, переклад між контекстами 4, межі 7.
Захищена модель лежить у сусідній теці `final`.
