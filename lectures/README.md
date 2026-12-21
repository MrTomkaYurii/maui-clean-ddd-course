# Лекції курсу

Сім лекцій-глав курсу «.NET MAUI + EF Core + MVVM + DDD + Clean Architecture» на прикладі
застосунку «Запис до спортзалу» (GymBooking). Кожна лекція складається з двох частин і
спирається на код цього репозиторію.

| № | Лекція | Word | Текст | Рисунки |
| --- | --- | --- | --- | --- |
| 1 | Від листа студії до каркаса застосунку (перероблена) | [lecture-01.docx](01-clean-architecture/lecture-01.docx) | [lecture-01.md](01-clean-architecture/lecture-01.md) | [figures](01-clean-architecture/figures) |
| 2 | Стратегічний DDD: від розмов з бізнесом до обмежених контекстів | [lecture-02.docx](02-strategic-ddd/lecture-02.docx) | [lecture-02.md](02-strategic-ddd/lecture-02.md) | [figures](02-strategic-ddd/figures) |
| 3 | Тактичний DDD: будівельні блоки моделі | [lecture-03.docx](03-tactical-ddd/lecture-03.docx) | [lecture-03.md](03-tactical-ddd/lecture-03.md) | [figures](03-tactical-ddd/figures) |
| 4 | Шар застосунку: сценарії, CQRS і порти | [lecture-04.docx](04-application-layer/lecture-04.docx) | [lecture-04.md](04-application-layer/lecture-04.md) | [figures](04-application-layer/figures) |
| 5 | Збереження даних: EF Core і SQLite як адаптер | [lecture-05.docx](05-persistence-ef-core-sqlite/lecture-05.docx) | [lecture-05.md](05-persistence-ef-core-sqlite/lecture-05.md) | [figures](05-persistence-ef-core-sqlite/figures) |
| 6 | Шар представлення: MVVM, .NET MAUI і дизайн інтерфейсу | [lecture-06.docx](06-presentation-mvvm-maui/lecture-06.docx) | [lecture-06.md](06-presentation-mvvm-maui/lecture-06.md) | [figures](06-presentation-mvvm-maui/figures) |
| 7 | Застосунок цілком: наскрізні сценарії, якість і випуск | [lecture-07.docx](07-app-end-to-end/lecture-07.docx) | [lecture-07.md](07-app-end-to-end/lecture-07.md) | [figures](07-app-end-to-end/figures) |

Лекції по черзі переробляються за єдиним планом: одна наскрізна історія розробки, пояснення
кожного поняття з повним кодом, діаграми UML і типові помилки. Формат — воркшоп: студент будує застосунок разом із текстом. Готова лекція 1, лекції 2–7 поки що
в попередній редакції. Попередня редакція лекції 1 лишилася в історії репозиторію.

- [Код до лекції 1](01-clean-architecture/code): три стани швидкої версії, лабораторія понять, каркас із п'яти проєктів.
- [Додаток Б. Середовище і збирання](appendices/appendix-b.md) ([Word](appendices/appendix-b.docx)).
- [Стиль рисунків і вихідні файли діаграм](diagrams/README.md).

Файл Word — основний формат для друку і читання. Markdown-версія зручна для перегляду на
GitHub і для порівняння змін між версіями; для лекцій 2–7 її згенеровано з файлу Word,
тож таблиці й рисунки в ній можуть виглядати простіше. Рисунки пронумеровано в порядку появи в тексті:
`fig-07-03.png` — третій рисунок лекції 7.

Лекції оновлюються разом із кодом: коли змінюється лекція або рисунок, у тому самому коміті
оновлюються файли в цій теці.
