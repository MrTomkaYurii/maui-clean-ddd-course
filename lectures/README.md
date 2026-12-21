# Лекції курсу

Сім лекцій-воркшопів курсу «.NET MAUI + EF Core + MVVM + DDD + Clean Architecture» на прикладі
застосунку «Запис до спортзалу» (GymBooking). Лекції розповідають одну історію: від листа власниці
студії через модель і архітектуру до випуску застосунку й першої зміни вимог. Кожна має дві частини:
перша для розповіді на парі, друга для роботи з кодом на консультації.

| № | Лекція | Про що | Word | Текст | Рисунки | Код |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Мова студії та межі моделі | стратегічне проєктування, DDD | [docx](01-strategic-design/lecture-01.docx) | [md](01-strategic-design/lecture-01.md) | [figures](01-strategic-design/figures) | [code](01-strategic-design/code) |
| 2 | Правила, які неможливо порушити | тактичне проєктування: сутності, value objects, агрегати | [docx](02-tactical-design/lecture-02.docx) | [md](02-tactical-design/lecture-02.md) | [figures](02-tactical-design/figures) | [code](02-tactical-design/code) |
| 3 | Від моделі до застосунку: чиста архітектура | швидка версія, правило залежностей, п'ять проєктів | [docx](03-clean-architecture/lecture-03.docx) | [md](03-clean-architecture/lecture-03.md) | [figures](03-clean-architecture/figures) | [code](03-clean-architecture/code) |
| 4 | Дії адміністратора: сценарії застосунку | шар застосунку, порти, CQRS | [docx](04-application-layer/lecture-04.docx) | [md](04-application-layer/lecture-04.md) | [figures](04-application-layer/figures) | [code](04-application-layer/code) |
| 5 | Дані переживають перезапуск | EF Core і SQLite | [docx](05-persistence-ef-core-sqlite/lecture-05.docx) | [md](05-persistence-ef-core-sqlite/lecture-05.md) | [figures](05-persistence-ef-core-sqlite/figures) | [code](05-persistence-ef-core-sqlite/code) |
| 6 | Планшет на рецепції | MVVM і .NET MAUI | [docx](06-presentation-mvvm-maui/lecture-06.docx) | [md](06-presentation-mvvm-maui/lecture-06.md) | [figures](06-presentation-mvvm-maui/figures) | [code](06-presentation-mvvm-maui/code) |
| 7 | Випуск і перша зміна після нього | якість, випуск, нова вимога | [docx](07-app-end-to-end/lecture-07.docx) | [md](07-app-end-to-end/lecture-07.md) | [figures](07-app-end-to-end/figures) | [code](07-app-end-to-end/code) |

- [Додаток Б. Середовище і збирання](appendices/appendix-b.md) ([Word](appendices/appendix-b.docx)).
- [Стиль рисунків і вихідні файли діаграм](diagrams/README.md).

Файл Word є основним форматом для друку і читання, Markdown зручний для перегляду на GitHub.
Рисунки пронумеровано в порядку появи в тексті: `fig-07-03.png` це третій рисунок лекції 7.
Попередні версії лекцій, з іншим порядком тем, лишилися в історії репозиторію.

Лекції оновлюються разом із кодом: коли змінюється лекція або рисунок, у тому самому коміті
оновлюються файли в цій теці. Приклади збирає і перевіряє робочий процес «Lecture samples».
