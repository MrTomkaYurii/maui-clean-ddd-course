# Презентації до лекцій

Кожна презентація йде за розділами своєї лекції: спершу загальна теорія, потім GymBooking. На початку кожного розділу стоїть головне запитання, наприкінці підсумок і запитання для перевірки. Запитання до аудиторії записано в нотатках доповідача.

Фон білий. Поруч зі схемою, таблицею чи кодом більшість слайдів має блок «Конспект»: пояснення, приклади й типові помилки з тексту лекції. Абзаци, які не вмістилися, зібрано на слайді «Підсумок розділу». Тому презентацію можна і показувати, і читати як конспект.

| Файл | Тема | Слайдів | Лекція |
|---|---|---|---|
| [lecture-01.pptx](lecture-01.pptx), [PDF](lecture-01.pdf) | Domain-Driven Design | 146 | [текст](../lecture-01/lecture-01-ddd.md), [Word](../lecture-01/lecture-01-ddd.docx), [PDF](../lecture-01/lecture-01-ddd.pdf) |
| [lecture-02.pptx](lecture-02.pptx), [PDF](lecture-02.pdf) | Бази даних і Entity Framework Core | 115 | [текст](../lecture-02/lecture-02-databases.md), [Word](../lecture-02/lecture-02-databases.docx), [PDF](../lecture-02/lecture-02-databases.pdf) |
| [lecture-03.pptx](lecture-03.pptx), [PDF](lecture-03.pdf) | Чиста архітектура і бекенд | 149 | [текст](../lecture-03/lecture-03-architecture.md), [Word](../lecture-03/lecture-03-architecture.docx), [PDF](../lecture-03/lecture-03-architecture.pdf) |
| [lecture-04.pptx](lecture-04.pptx), [PDF](lecture-04.pdf) | .NET MAUI: структура і компоненти | 141 | [текст](../lecture-04/lecture-04-maui.md), [Word](../lecture-04/lecture-04-maui.docx), [PDF](../lecture-04/lecture-04-maui.pdf) |
| [lecture-05.pptx](lecture-05.pptx), [PDF](lecture-05.pdf) | .NET MAUI: MVVM | 103 | [текст](../lecture-05/lecture-05-mvvm.md), [Word](../lecture-05/lecture-05-mvvm.docx), [PDF](../lecture-05/lecture-05-mvvm.pdf) |
| [lecture-06.pptx](lecture-06.pptx), [PDF](lecture-06.pdf) | Застосунок цілком: екран, сервер, база | 63 | [текст](../lecture-06/lecture-06-app.md), [Word](../lecture-06/lecture-06-app.docx), [PDF](../lecture-06/lecture-06-app.pdf) |
| [lecture-07.pptx](lecture-07.pptx), [PDF](lecture-07.pdf) | Випуск і розвиток | 125 | [текст](../lecture-07/lecture-07-release.md), [Word](../lecture-07/lecture-07-release.docx), [PDF](../lecture-07/lecture-07-release.pdf) |

Слайдів більше, ніж показують за одну пару: розділи можна брати окремо, а решту лишити студентам для самостійної роботи.

## Як перебудувати

Текст слайдів лежить у `src/s1.txt` … `src/s7.txt`, рисунки беруться з тек `figures` лекцій. Потрібні Python 3 і пакети `python-pptx` та `Pillow`.

```bash
python course/presentations/src/deck.py 1    # результат: course/presentations/src/out/lecture-01.pptx
```

Рядок, що починається з `§ `, потрапляє в блок «Конспект» свого слайда. PDF експортують із PowerPoint після перебудови.

Правки, зроблені прямо в PowerPoint, після перебудови зникнуть: змінюйте або файл `.pptx`, або текст у `src`.
