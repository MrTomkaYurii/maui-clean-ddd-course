#!/usr/bin/env python3
"""Готує три файли шрифтів застосунку зі змінних шрифтів Sofia Sans (ліцензія OFL, docs/SofiaSans-OFL.txt).

Sofia Sans за замовчуванням показує болгарські форми кирилиці («т» схоже на «m»), а звичні для нас
вмикає лише для російської мови тексту. Скрипт робить звичні форми основними і вирізає потрібні накреслення.
Запуск: pip install fonttools; python3 tools/build-fonts.py <тека зі змінними шрифтами>
Джерело: https://github.com/google/fonts, ofl/sofiasans і ofl/sofiasansextracondensed.
"""
import sys
from pathlib import Path

from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

OUT = Path(__file__).resolve().parent.parent / "src/GymBooking.Maui/Resources/Fonts"
FACES = [("SofiaSans[wght].ttf", 400, "SofiaSans-Regular"),
         ("SofiaSans[wght].ttf", 700, "SofiaSans-Bold"),
         ("SofiaSansExtraCondensed[wght].ttf", 800, "SofiaSansExtraCondensed-ExtraBold")]


def standard_cyrillic(font: TTFont) -> int:
    """Замінює в таблиці символів болгарські форми на звичні (функція шрифту locl)."""
    gsub, swap = font["GSUB"].table, {}
    for record in gsub.FeatureList.FeatureRecord:
        if record.FeatureTag != "locl":
            continue
        for index in record.Feature.LookupListIndex:
            for table in gsub.LookupList.Lookup[index].SubTable:
                mapping = getattr(getattr(table, "ExtSubTable", table), "mapping", {})
                swap.update({a: b for a, b in mapping.items() if str(b).endswith(".loclRUS")})
    for table in font["cmap"].tables:
        for code, glyph in table.cmap.items():
            table.cmap[code] = swap.get(glyph, glyph)
    return len(swap)


def main(source: Path) -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    for file, weight, name in FACES:
        font = instantiateVariableFont(TTFont(source / file), {"wght": weight})
        swapped = standard_cyrillic(font)
        names = font["name"]
        for record in list(names.names):
            if record.nameID in (16, 17, 21, 22, 25):
                names.removeNames(nameID=record.nameID)
        # Кожне накреслення — окрема родина: Windows шукає шрифт саме за назвою родини.
        for name_id, value in ((1, name), (2, "Regular"), (3, name), (4, name), (6, name)):
            names.setName(value, name_id, 3, 1, 0x409)
        font["OS/2"].fsSelection = (font["OS/2"].fsSelection & ~0x21) | 0x40
        font["head"].macStyle = 0
        font.save(OUT / f"{name}.ttf")
        print(f"{name}: замінено форм {swapped}")


if __name__ == "__main__":
    main(Path(sys.argv[1]))
