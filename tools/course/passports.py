#!/usr/bin/env python3
"""Вставляє в лекції паспорти кроків із passports.tsv: що на вході, що на виході, коли крок завершено.

Запуск з кореня курсу: python3 tools/course/passports.py [--check]
Джерело одне, тож план і лекції не розходяться. Повторний запуск оновлює вставлене, а не додає вдруге.
"""
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
START, END = "<!-- паспорт -->", "<!-- /паспорт -->"


def rows():
    text = Path(__file__).with_name("passports.tsv").read_text(encoding="utf-8")
    return [line.split("\t") for line in text.splitlines() if line and not line.startswith("#")]


def render(path: Path, steps) -> str:
    text = path.read_text(encoding="utf-8")
    text = re.sub(rf"{START}\n.*?{END}\n\n", "", text, flags=re.S)
    number = steps[0][0].split(".")[0]
    table = ["| Крок | Вхід | Вихід | Знадобиться |", "|:---|:---------|:------------|:------|"]
    table += [f"| {s[0]} | {s[1]} | {s[3]} | {s[5]} |" for s in steps]
    card = (f"{START}\n\n**Паспорт лекції.** Кожен крок бере результат попереднього і лишає по собі щось, що можна "
            f"відкрити, запустити або перевірити. Тримайте таблицю під рукою: якщо вихід кроку у вас ще не готовий, "
            f"наступний крок не складеться.\n\n" + "\n".join(table) + f"\n\nПаспорт лекції {number}\n\n{END}\n\n")
    text = text.replace("\n# Частина 1.", "\n" + card + "# Частина 1.", 1)
    for step, enter, action, leave, done, _ in steps:
        heading = re.search(rf"^## {re.escape(step)} .*\n\n", text, re.M)
        if not heading:
            raise SystemExit(f"{path.name}: немає кроку {step}")
        box = (f"{START}\n\n> **Вхід:** {enter}.\n> **Що робимо:** {action}.\n> **Вихід:** {leave}.\n"
               f"> **Готово, коли:** {done}.\n\n{END}\n\n").replace(".\n> ", ".\\\n> ")
        text = text[:heading.end()] + box + text[heading.end():]
    return text


def main() -> int:
    steps, stale = rows(), 0
    for path in sorted((ROOT / "lectures").glob("0*/lecture-0*.md")):
        number = str(int(path.stem[-2:]))
        fresh = render(path, [s for s in steps if s[0].split(".")[0] == number])
        if fresh != path.read_text(encoding="utf-8"):
            stale += 1
            if "--check" not in sys.argv:
                path.write_text(fresh, encoding="utf-8", newline="\n")
        print(path.name, "ok")
    return 1 if stale and "--check" in sys.argv else 0


if __name__ == "__main__":
    raise SystemExit(main())
