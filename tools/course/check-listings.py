#!/usr/bin/env python3
"""Звіряє лістинги лекцій із файлами, на які вони посилаються.

Лістинг може бути уривком: кожен його рядок має стояти у файлі, у тому самому порядку. Коментарі, порожні рядки,
відступи й «…» не враховуються. Запуск з кореня курсу: python3 tools/course/check-listings.py [номер лекції]
"""
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
LISTING = re.compile(r"^\*\*Лістинг ([\d.x]+)\*\* — (.*?)\n\n```(\w+)\n(.*?)\n```", re.M | re.S)
NOISE = re.compile(r"^(//|<!--|\{$|\}\)?;?$|\.\.\.|…|\[Fact|#)")


def lines(text):
    text = re.sub(r"<!--.*?-->", "", text, flags=re.S)
    found = [re.sub(r"\s+//.*$", "", re.sub(r"\s+", " ", line.strip())) for line in text.splitlines()]
    return [line for line in found if line and not NOISE.match(line)]


def main():
    bad = total = skipped = 0
    for path in sorted([*(ROOT / "lectures").glob("0*/lecture-0*.md"), *(ROOT / "course").glob("lecture-0*/lecture-0*.md")]):
        if len(sys.argv) > 1 and sys.argv[1] not in (path.stem, str(int(re.search(r"lecture-(\d+)", path.stem)[1]))):
            continue
        for number, title, language, body in LISTING.findall(path.read_text(encoding="utf-8")):
            if language == "diff":  # лишаємо те, що стало
                body = "\n".join(line[1:] for line in body.splitlines() if not line.startswith(("-", "@")))
            names = re.findall(r"`([^`]+\.(?:cs|xaml|csproj|props|xml|yml|py))`", title)
            if not names:
                skipped += 1
                continue
            places = [ROOT / names[-1], path.parent / "code" / names[-1], path.parent / names[-1]]
            places += [p / names[-1] for p in (path.parent / "code").glob("*") if p.is_dir()]
            files = [p for p in places if p.exists()]
            total += 1
            if not files:
                bad += 1
                print(f"{number}: немає файлу {names[-1]}")
                continue
            wanted, best = lines(body), None
            for file in files:
                have, at, missing = lines(file.read_text(encoding="utf-8-sig")), 0, []
                for line in wanted:
                    try:
                        at = have.index(line, at) + 1
                    except ValueError:
                        missing.append(line)
                if best is None or len(missing) < len(best):
                    best = missing
            if best:
                bad += 1
                print(f"{number}: {names[-1]}: не збігається {len(best)} з {len(wanted)}")
                for line in best[:3]:
                    print("      ", line[:150])
    print(f"лістингів із файлом {total}, розбіжностей {bad}, без файлу {skipped}")
    return 1 if bad else 0


if __name__ == "__main__":
    raise SystemExit(main())
