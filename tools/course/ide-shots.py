"""Складає рисунки зі знімків Visual Studio: вирізає потрібні ділянки й ставить виноски.

    python tools/course/ide-shots.py            # усі рисунки
    python tools/course/ide-shots.py b-02       # лише один

Повне вікно на сторінці нечитне, тому рисунок збирають із вирізів. Знімки лежать у lectures/screens/ide.
Координати вирізів і виносок задано в пікселях початкового знімка.
"""
import pathlib
import sys
import textwrap

from PIL import Image, ImageDraw, ImageFont

ROOT = pathlib.Path(__file__).resolve().parents[2]
SCREENS = ROOT / "lectures" / "screens" / "ide"
K = 2
INK, LINE = "#1B2430", "#8A94A0"
TEXT = ImageFont.truetype("arial.ttf", 19 * K)
BOLD = ImageFont.truetype("arialbd.ttf", 16 * K)


def chapter(number):
    return next((ROOT / "lectures").glob(f"{number}-*")) / "figures"


COURSE4 = ROOT / "course" / "lecture-04" / "figures"
COURSE5 = ROOT / "course" / "lecture-05" / "figures"
APPENDIX = ROOT / "lectures" / "appendices" / "figures"

# рисунок: (файл, [(знімок, (ліво, верх, право, низ))], [(номер вирізу, x, y, пояснення)], "right" | "below")
FIGURES = {
    "b-01": (APPENDIX / "fig-b-01.png",
             [("solution", (392, 38, 1000, 80)), ("solution", (1047, 86, 1478, 645))], [
        (0, 478, 59, "Конфігурація: Debug для роботи, Release для випуску"),
        (0, 622, 59, "Проєкт запуску. Має бути GymBooking.Maui, бо інші не мають екрана"),
        (0, 960, 59, "Де запускати: Windows Machine, емулятор або телефон"),
        (1, 1440, 264, "src: п'ять проєктів застосунку"),
        (1, 1440, 384, "Жирним виділено проєкт запуску"),
        (1, 1440, 444, "tests: кожному проєктові свої тести й окремо тести архітектури"),
        (1, 1440, 624, "Спільні налаштування тестових проєктів"),
    ], "right"),
    "b-02": (APPENDIX / "fig-b-02.png", [("live-preview", (44, 86, 1054, 638))], [
        (0, 300, 300, "Розмітка SchedulePage.xaml"),
        (0, 860, 330, "Вікно застосунку, який зараз працює"),
        (0, 790, 362, "Той самий екран: зміна в розмітці з'являється тут без перезапуску"),
    ], "below"),
    "b-03": (APPENDIX / "fig-b-03.png", [("test-explorer", (44, 613, 1002, 862))], [
        (0, 62, 640, "Запустити всі тести"),
        (0, 325, 640, "Скільки пройшло, скільки впало; клацання лишає в списку тільки їх"),
        (0, 700, 780, "Проєкт тестів і його тривалість. Infrastructure найдовший, бо працює зі справжнім файлом бази"),
    ], "below"),
    "04-39": (chapter("04") / "fig-04-39.png",
              [("breakpoint", (10, 268, 830, 442)), ("breakpoint", (728, 650, 1440, 866)), ("step-over", (10, 268, 1052, 465)),
               ("step-over", (10, 715, 720, 786))], [
        (0, 800, 366, "Точка зупину спрацювала. Жовтий рядок ще не виконано"),
        (1, 1420, 751, "Стек читають згори вниз: ми в ValidationBehavior"),
        (1, 1420, 797, "Її викликала LoggingBehavior, зовнішня ланка"),
        (1, 1420, 843, "А її через MediatR («Внешний код») викликав Dispatcher"),
        (2, 136, 451, "Після F10: рядок із next(…) пропущено, виконання на дужці методу"),
        (3, 700, 751, "errors.Count дорівнює 2"),
        (3, 700, 775, "Обидві помилки зібрано в одну відмову"),
    ], "below"),
    "06-63": (chapter("06") / "fig-06-63.png", [("maui-project", (1013, 368, 1440, 790))], [
        (0, 1400, 474, "Controls: власні елементи, серед них BarbellView"),
        (0, 1400, 534, "Handlers: підправляємо рідні поля платформи"),
        (0, 1400, 564, "Platforms: код, який справді різний для Android і Windows"),
        (0, 1400, 594, "Resources: шрифти, кольори, стилі, іконки"),
        (0, 1400, 654, "Views: сторінки за розділами застосунку"),
        (0, 1400, 774, "MauiProgram.cs: тут застосунок збирають докупи"),
    ], "right"),
    # Лекції 4 і 5: «Кав'ярня» та GymBooking у Visual Studio. «row» ставить вирізи поруч.
    "4-new": (COURSE4 / "ide-new.png", [("new-project", (0, 0, 1113, 719))], [
        (0, 1045, 109, "Фільтр за типом проєкту: MAUI"),
        (0, 1040, 185, ".NET MAUI App: екрани мовою XAML, саме цей шаблон потрібен"),
        (0, 1040, 340, "MAUI Blazor Hybrid: екрани мовою HTML, іншого разу"),
        (0, 925, 683, "«Далі»: назва, тека й версія .NET"),
    ], "below"),
    "4-project": (COURSE4 / "ide-project.png", [("cafe-project", (0, 0, 436, 708))], [
        (0, 400, 211, "Зависимости (Dependencies): пакети й цілі збирання"),
        (0, 400, 241, "Controls: власні компоненти"),
        (0, 400, 331, "Pages: сторінки, по одній на приклад"),
        (0, 400, 361, "Platforms: код для окремої системи"),
        (0, 400, 451, "Resources: іконка, картинки, заставка"),
        (0, 400, 571, "App.xaml: спільні ресурси й перше вікно"),
        (0, 400, 631, "MauiProgram.cs: складання застосунку"),
    ], "right"),
    "4-target": (COURSE4 / "ide-target.png",
                 [("startup-project", (0, 0, 640, 328)), ("run-target", (0, 0, 900, 158))], [
        (0, 520, 61, "Проєкт запуску: після відкриття рішення тут може стояти API"),
        (0, 520, 241, "Потрібен GymBooking.Maui"),
        (1, 590, 63, "Де запускати: Windows Machine або телефон"),
        (1, 572, 98, "Платформа (Framework): Android чи Windows"),
    ], "below"),
    "4-grid": (COURSE4 / "ide-tree-grid.png",
               [("tree-grid", (0, 0, 442, 378)), ("app-grid", (0, 0, 272, 152))], [
        (0, 82, 24, "Показ меж макета увімкнено"),
        (0, 330, 299, "Вибрано напис «Капучино»"),
        (1, 200, 46, "Той самий напис підсвічено в застосунку"),
        (1, 86, 120, "Лінії продовжують його краї: обидва рядки тексту починаються від однієї вертикалі"),
    ], "row"),
    "4-list": (COURSE4 / "ide-tree-list.png",
               [("tree-list", (0, 0, 442, 531)), ("app-list", (0, 0, 272, 244))], [
        (0, 330, 239, "CollectionView: у розмітці шаблон один"),
        (0, 330, 299, "Grid: шість копій шаблону, по одній на напій"),
        (0, 330, 359, "Усередині копії те, що було в DataTemplate"),
        (1, 165, 78, "Вибрана в дереві копія підсвічена в застосунку"),
    ], "row"),
    "4-component": (COURSE4 / "ide-component.png",
                    [("tree-component", (0, 0, 442, 555)), ("props-component", (0, 0, 362, 740))], [
        (0, 370, 269, "Компонент DrinkCard; сторінка бачить тільки його"),
        (0, 370, 329, "Його нутро: рамка, сітка, два написи"),
        (0, 370, 419, "Друга картка: той самий клас, інші значення"),
        (1, 350, 285, "DrinkName прийшла зі сторінки"),
        (1, 350, 600, "Price теж прийшла зі сторінки"),
    ], "row"),
    "5-typo": (COURSE5 / "ide-typo.png",
               [("typo-code", (0, 0, 900, 145)), ("app-typo", (0, 0, 272, 120)), ("typo-error", (0, 0, 1130, 208))], [
        (0, 800, 76, "Властивості DrinkTitle немає, є DrinkName"),
        (1, 120, 56, "Поки це лише попередження, застосунок запускається, але назв на картках немає"),
        (2, 250, 20, "Із WarningsAsErrors це помилка, і збирання зупинено"),
        (2, 145, 172, "Код MAUIG2045 і назва властивості"),
        (2, 1090, 172, "Файл; подвійне клацання веде до рядка"),
    ], "below"),
    "5-generated": (COURSE5 / "ide-generated.png", [("generated", (0, 0, 1029, 516))], [
        (0, 780, 85, "Файл створив генератор, правити його не можна"),
        (0, 580, 162, "Властивість, яку ми оголосили одним рядком"),
        (0, 470, 396, "Запис значення"),
        (0, 660, 416, "Точка розширення"),
        (0, 960, 502, "Сповіщення про OnlyOpenForBooking і про EmptyMessage"),
    ], "below"),
}


def badge(draw, x, y, number):
    r = 13 * K
    draw.ellipse((x - r - K, y - r - K, x + r + K, y + r + K), fill="white")
    draw.ellipse((x - r, y - r, x + r, y + r), fill=INK)
    draw.text((x, y), str(number), "white", BOLD, anchor="mm")


def compose(name):
    target, pieces, notes, side = FIGURES[name]
    crops = [Image.open(SCREENS / f"{file}.png").convert("RGB").crop(box) for file, box in pieces]
    crops = [c.resize((c.width * K, c.height * K), Image.LANCZOS) for c in crops]
    gap, column = 14 * K, 390 * K
    row = side == "row"
    wide = sum(c.width + gap for c in crops) - gap if row else max(c.width for c in crops)
    chars = int(((column if side == "right" else wide) / K - 40) / 9.8)
    wrapped = [textwrap.wrap(text, chars) for *_, text in notes]
    text_height = sum(len(lines) * 25 * K + 9 * K for lines in wrapped)
    tall = max(c.height for c in crops) + gap if row else sum(c.height + gap for c in crops)
    if side == "right":
        size = (wide + gap * 2 + column, max(tall, text_height + gap))
    else:
        size = (wide + 4 * K, tall + text_height + gap)
    canvas = Image.new("RGB", size, "white")
    draw, corners, x, y = ImageDraw.Draw(canvas), [], 2 * K, 2 * K
    for crop in crops:
        canvas.paste(crop, (x, y))
        draw.rectangle((x - 1, y - 1, x + crop.width, y + crop.height), outline=LINE, width=K)
        corners.append((x, y))
        x, y = (x + crop.width + gap, y) if row else (x, y + crop.height + gap)
    if row:
        y += tall
    x, y = (wide + gap * 2, 4 * K) if side == "right" else (4 * K, y)
    for number, ((index, px, py, _), lines) in enumerate(zip(notes, wrapped), 1):
        left, top = pieces[index][1][:2]
        badge(draw, corners[index][0] + (px - left) * K, corners[index][1] + (py - top) * K, number)
        badge(draw, x + 12 * K, y + 11 * K, number)
        draw.multiline_text((x + 34 * K, y), "\n".join(lines), INK, TEXT, spacing=5 * K)
        y += len(lines) * 25 * K + 9 * K
    target.parent.mkdir(exist_ok=True)
    canvas.save(target, optimize=True, dpi=(300, 300))
    return target


if __name__ == "__main__":
    for figure in sys.argv[1:] or FIGURES:
        print(compose(figure).relative_to(ROOT))
