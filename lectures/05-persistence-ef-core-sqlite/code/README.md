# Код до лекції 5

| Тека | Що в ній |
|---|---|
| `lab` | п'ятнадцять дослідів лекції; використовує справжні `src/GymBooking.Domain`, `Application` та `Infrastructure` |
| `lab/output` | справжній вивід кожного досліду, наведений у лекції |
| `lab.Tests` | 17 тестів, які закріплюють висновки |

```bash
dotnet run --project lab                          # усі досліди
dotnet run --project lab -- 3                     # один дослід: 1, 2, 2b, 3, 4, 4b, 4c, 5, 5b, 6, 7, 8, 8b, 9, 9b
dotnet run --project lab -- save lab/output       # усі й записати вивід
dotnet run --project lab.Tests                    # тести
```

Версію .NET і пакетів задають `Directory.Build.props` та `Directory.Packages.props` у корені репозиторію.
Готовий шар збереження лежить у `src/GymBooking.Infrastructure`, його інтеграційні тести в `tests/GymBooking.Infrastructure.Tests`.

| Крок | Файл |
|---|---|
| 5.1 | `Step1a_HandMadeHalls.cs`, `Step1b_FirstContext.cs` |
| 5.2 | `Step2_Converters.cs`, `Step2b_WhoCreatesTheKey.cs` |
| 5.3 | `Step3_Time.cs` |
| 5.4 | `Step4_Aggregate.cs`, `Step4b_SplitQuery.cs`, `Step4c_Schema.cs` |
| 5.5 | `Step5_Migrations.cs`, `Step5b_MigrationLog.cs`, `sql/look.sql` (запити до бази застосунку, вивід у `output/look.txt`) |
| 5.6 | `Step6_Tracking.cs` |
| 5.7 | `Step7_Outbox.cs` |
| 5.8 | `Step8_Concurrency.cs`, `Step8b_TwoRegistrations.cs` |
| 5.9 | `Step9_Reading.cs`, `Step9b_Specification.cs` |
