#!/usr/bin/env python3
"""Перенумеровує рисунки, таблиці, лістинги, визначення й типові помилки лекції та всі посилання на них у матеріалах курсу.

Нове дістає тимчасовий номер із літерою, наприклад «Рисунок 4.x1» чи «таблиці 4.x1». Скрипт іде підписами згори
вниз, дає їм номери підряд і виправляє посилання в лекціях, лабораторних і документах. Імена файлів рисунків
не змінюються. Запуск з кореня курсу: python3 tools/course/renumber.py [--check]
"""
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
NUM = r"(\d+)\.(x?\d+)"
CAPTIONS = {
    "рис": re.compile(rf"^!\[Рисунок {NUM} —", re.M),
    "табл": re.compile(rf"^Таблиця {NUM} —", re.M),
    "ліст": re.compile(rf"^\*\*Лістинг {NUM}\*\*", re.M),
    "виз": re.compile(rf"^> \*\*Визначення {NUM}\.", re.M),
    "пом": re.compile(rf"^> \*\*Типова помилка {NUM}\.", re.M),
}
WORD = r"(?:[Рр]исун\w*|[Тт]аблиц\w*|[Лл]істинг\w*|[Вв]изначен\w*|[Пп]омилк\w*|рис\.|табл\.)"
# «рисунки 4.16 і 4.17», «таблиці 4.1–4.3»: слово і весь перелік номерів після нього
REF = re.compile(rf"({WORD})(\s+)({NUM}(?:(?:\s*[,–-]\s*|\s+(?:і|й|та|або)\s+){NUM})*)")


def kind(word):
    word = word.lower()
    if word.startswith(("виз", "пом")):
        return word[:3]
    return "рис" if word.startswith("рис") else "табл" if word.startswith("таб") else "ліст"


def main():
    lectures = sorted((ROOT / "lectures").glob("0*/lecture-0*.md"))
    renames = {}
    for path in lectures:
        text, own = path.read_text(encoding="utf-8"), str(int(path.stem[-2:]))
        for name, pattern in CAPTIONS.items():
            found = [m.group(1, 2) for m in pattern.finditer(text) if m.group(1) == own]
            double = {x for x in found if found.count(x) > 1}
            if double:
                raise SystemExit(f"{path.name}: двічі {name} {double}")
            for place, (lecture, old) in enumerate(found, 1):
                renames[name, lecture, old] = str(place)
    changed, broken = 0, []
    files = lectures + sorted((ROOT / "lectures/appendices").glob("**/*.md")) + sorted((ROOT / "practices").glob("**/*.md"))
    for path in files:
        text = path.read_text(encoding="utf-8")
        is_lab = "practices" in path.parts

        def fix(match):
            name = kind(match[1])

            def one(m):
                new = renames.get((name, m[1], m[2]))
                if new is None:
                    if not is_lab:
                        broken.append(f"{path.name}: {match[1]} {m[0]}")
                    return m[0]
                return f"{m[1]}.{new}"

            return match[1] + match[2] + re.sub(NUM, one, match[3])

        if is_lab:  # у лабораторної власні рисунки; лекційні лише там, де поруч названо лекцію
            fresh = "\n".join(REF.sub(fix, l) if re.search(r"лекці", l) else l for l in text.split("\n"))
        else:
            fresh = REF.sub(fix, text)
        if fresh != text:
            changed += 1
            if "--check" not in sys.argv:
                path.write_text(fresh, encoding="utf-8", newline="\n")
    moved = sum(1 for (n, l, old), new in renames.items() if old != new)
    print(f"перенумеровано {moved}, змінено файлів {changed}")
    for item in broken:
        print("немає такого підпису:", item)
    return 1 if broken or ("--check" in sys.argv and changed) else 0


if __name__ == "__main__":
    raise SystemExit(main())
