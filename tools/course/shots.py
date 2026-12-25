"""Складає рисунки лекцій зі знімків застосунку: один або кілька екранів поруч і виноски з номерами.

    python tools/course/shots.py          # усі рисунки
    python tools/course/shots.py 06-30    # лише один

Знімки (464 × 932, вікно Windows без заголовка) лежать у lectures/screens. Нове фото того самого
розміру кладуть під старим іменем і запускають скрипт: виноски лишаються на своїх місцях.
Виноска — це (x, y, текст) у пікселях знімка; номер стоїть у точці, а пояснення праворуч під тим самим номером.
"""
import pathlib
import sys
import textwrap

from PIL import Image, ImageDraw, ImageFont

ROOT = pathlib.Path(__file__).resolve().parents[2]
SCREENS = ROOT / "lectures" / "screens"
CHAPTERS = {path.name[:2]: path for path in (ROOT / "lectures").glob("0*-*")}
K = 2                      # знімок збільшено вдвічі, щоб підписи були різкими
INK, LINE = "#1B2430", "#8A94A0"
TEXT = ImageFont.truetype("arial.ttf", 15 * K)
BOLD = ImageFont.truetype("arialbd.ttf", 14 * K)

# рисунок: ([(знімок, підпис під ним, (верх, низ) вирізу)], [(номер екрана, x, y, пояснення)], ширина стовпця пояснень)
FIGURES = {
    "01-43": ([("session-full", "усі місця зайнято", (0, 850)), ("session-late", "до початку менш як дві години", (0, 850))], [
        (0, 290, 232, "Слово «заняття» з глосарія, а не «тренування» чи «група»"),
        (0, 232, 403, "BR-01: записаних не більше, ніж місць. Один диск — одне місце"),
        (0, 160, 470, "«Черга» — окреме слово і окремий список; порядок у ній вирішує BR-05"),
        (0, 105, 708, "Стан запису: одне слово для рецепції, тренерки й коду"),
        (1, 425, 520, "Гаряча точка H2: скасування пізніше ніж за дві години списує візит (BR-04), тож про це попереджають"),
        (1, 330, 636, "Команда з процесу «Запис на заняття»"),
        (1, 280, 797, "Команда з процесу «Скасування запису»"),
    ], 330),
    "06-30": ([("schedule", "", (0, 932))], [
        (0, 385, 160, "Заголовок дня: коли"),
        (0, 446, 205, "Стрічка днів: жовтий диск — обраний день, жовте число — сьогодні"),
        (0, 240, 345, "Фільтр: звузити список"),
        (0, 14, 398, "Час початку: табло, яке видно здалеку"),
        (0, 226, 498, "Штанга: одне місце — один диск"),
        (0, 150, 542, "Висновок словами: чи можна записатися"),
        (0, 440, 820, "Головна дія під великим пальцем"),
    ], 250),
    "06-31": ([("session-open", "до початку", (0, 932)), ("session-now", "під час заняття", (0, 932))], [], 0),
    "06-32": ([("new-session", "Нове заняття", (0, 932)), ("member", "Клієнт", (0, 932))], [], 0),
    "06-39": ([("schedule", "світла", (0, 932)), ("schedule-dark", "темна", (0, 932))], [], 0),
    "06-42": ([("schedule", "", (0, 932))], [
        (0, 385, 160, "П'ятниця, 25 грудня. Заголовок"),
        (0, 20, 226, "четвер, 24 грудня, сьогодні"),
        (0, 142, 270, "п'ятниця, 25 грудня, обрано"),
        (0, 240, 345, "Ще можна записатися. Кнопка"),
        (0, 290, 420, "Ранкова йога, 08:00–09:00, Олена Коваль, Малий зал. Вільно: 10 місць. Записано 0 з 10."),
        (0, 440, 820, "Нове заняття. Кнопка"),
    ], 260),
    "06-64": ([("schedule", "", (0, 932))], [
        (0, 215, 26, "Shell: заголовок сторінки"),
        (0, 385, 92, "Tab: вкладки застосунку"),
        (0, 385, 160, "Label зі стилем FieldTitle"),
        (0, 446, 205, "ScrollView із BindableLayout: чотирнадцять днів"),
        (0, 240, 345, "Button із DataTrigger: змінює вигляд, коли фільтр увімкнено"),
        (0, 440, 470, "CollectionView: сам прокручується, рядки описано шаблоном"),
        (0, 226, 498, "BarbellView, спадкоємець GraphicsView: малюємо самі"),
        (0, 440, 820, "Button зі стилем Fab лежить поверх списку в тій самій клітинці Grid"),
    ], 270),
    "06-65": ([("new-session", "початок форми", (0, 932)), ("new-session-end", "кінець форми", (0, 932))], [
        (0, 300, 197, "Entry: один рядок тексту"),
        (0, 300, 411, "Picker: тренерів небагато, усі знайомі"),
        (1, 432, 345, "ScrollView: форма довша за екран"),
        (0, 208, 716, "DatePicker: рідний календар"),
        (0, 425, 716, "TimePicker"),
        (1, 300, 757, "Label і Stepper в одному Grid: число змінюють по одиниці"),
        (1, 432, 780, "FormField, наш елемент: підпис, рамка і підказка або помилка"),
        (1, 390, 880, "Button: команда SaveCommand"),
    ], 310),
    "06-62": ([("purchase", "вибір тарифу", (0, 640)), ("member-frozen", "заморожений абонемент", (0, 640)),
               ("freeze", "пауза", (0, 640))], [], 0),
    "06-61": ([("schedule", "вільні місця", (456, 566)), ("session-full", "місць немає", (350, 490)),
               ("member", "візити лишилися", (445, 535)), ("member-frozen", "абонемент на паузі", (525, 620))], [], -1),
}


def screen(name, crop):
    image = Image.open(SCREENS / f"{name}.png").convert("RGB")
    image = image.crop((0, crop[0], image.width, crop[1]))
    return image.resize((image.width * K, image.height * K), Image.LANCZOS)


def compose(name):
    shots, notes, column = FIGURES[name]
    images = [screen(file, crop) for file, _, crop in shots]
    # Два екрани поруч друкуються дрібніше, тож виноски до них більші.
    big = 1.4 if len(shots) > 1 and notes else 1.15
    text, bold = TEXT.font_variant(size=int(15 * K * big)), BOLD.font_variant(size=int(14 * K * big))
    gap, foot = 24 * K, (34 * K if any(title for _, title, _ in shots) else 6 * K)
    if column == -1:       # вирізи один під одним, підпис ліворуч
        left = 190 * K
        canvas = Image.new("RGB", (left + images[0].width + gap, sum(i.height + gap // 2 for i in images)), "white")
        draw, y = ImageDraw.Draw(canvas), 0
        for image, (_, title, _) in zip(images, shots):
            image = image.crop((8 * K, 0, image.width - 12 * K, image.height))
            canvas.paste(image, (left, y))
            draw.text((8 * K, y + image.height / 2), title, INK, TEXT, anchor="lm")
            y += image.height + gap // 2
    else:
        width = sum(i.width for i in images) + gap * (len(images) - 1) + (column * K + gap if notes else 0) + 4 * K
        canvas = Image.new("RGB", (width, max(i.height for i in images) + foot), "white")
        draw, x, lefts = ImageDraw.Draw(canvas), 2 * K, []
        for image, (_, title, _) in zip(images, shots):
            canvas.paste(image, (x, 2 * K))
            draw.rectangle((x - 1, 2 * K - 1, x + image.width, 2 * K + image.height), outline=LINE, width=K)
            draw.text((x + image.width / 2, image.height + 18 * K), title, INK, text, anchor="mm")
            lefts.append(x)
            x += image.width + gap
        step, r = int(20 * K * big), int(11 * K * big)
        wrapped = [textwrap.wrap(note, int((column - 36 * big) / (7.6 * big))) for *_, note in notes]
        tall = [len(lines) * step + int(9 * K) for lines in wrapped]
        tops, floor = [], 2 * K
        for (_, _, py, _), height in zip(notes, tall):       # напис навпроти своєї точки, але не поверх попереднього
            tops.append(max(py * K - step // 2, floor))
            floor = tops[-1] + height
        limit = canvas.height
        for at in reversed(range(len(tops))):                # і не нижче краю рисунка
            tops[at] = min(tops[at], limit - tall[at])
            limit = tops[at]
        for number, ((index, px, py, _), lines, top) in enumerate(zip(notes, wrapped, tops), 1):
            for bx, by in ((lefts[index] + px * K, py * K), (x + r, top + step // 2)):
                draw.ellipse((bx - r, by - r, bx + r, by + r), fill="white", outline="white", width=3 * K)
                draw.ellipse((bx - r, by - r, bx + r, by + r), fill=INK)
                draw.text((bx, by), str(number), "white", bold, anchor="mm")
            for row, line in enumerate(lines):
                draw.text((x + 2 * r + 8 * K, top + step // 2 + row * step), line, INK, text, anchor="lm")
    target = CHAPTERS[name[:2]] / "figures" / f"fig-{name}.png"
    canvas.save(target, optimize=True, dpi=(300, 300))
    return target


if __name__ == "__main__":
    for figure in sys.argv[1:] or FIGURES:
        print(compose(figure).relative_to(ROOT))
