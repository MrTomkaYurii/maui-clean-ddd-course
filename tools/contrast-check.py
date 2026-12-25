#!/usr/bin/env python3
"""Перевіряє контраст колірних пар з Colors.xaml за формулою WCAG 2.2 (лекція 6, крок 6.9).

Запуск: python3 tools/contrast-check.py
Скрипт читає токени Light/Dark, обчислює відносну яскравість і коефіцієнт контрасту
кожної пари «текст / фон» і завершується з кодом 1, якщо хоч одна пара нижча за поріг.
"""
import re
import sys
from pathlib import Path

COLORS = Path(__file__).resolve().parent.parent / "src/GymBooking.Maui/Resources/Styles/Colors.xaml"

# (передній план, тло, мінімальний контраст). 4.5 — звичайний текст, 3.0 — межі полів і значки.
PAIRS = [
    ("OnSurface", "Surface", 4.5),
    ("OnSurface", "Background", 4.5),
    ("OnSurfaceVariant", "Surface", 4.5),
    ("OnSurfaceVariant", "Background", 4.5),
    ("OnSurfaceVariant", "SurfaceVariant", 4.5),
    ("Primary", "Surface", 4.5),
    ("Primary", "Background", 4.5),
    ("OnPrimary", "Primary", 4.5),
    ("OnPrimaryContainer", "PrimaryContainer", 4.5),
    ("OnSuccessContainer", "SuccessContainer", 4.5),
    ("OnWarningContainer", "WarningContainer", 4.5),
    ("OnDangerContainer", "DangerContainer", 4.5),
    ("OnInfoContainer", "InfoContainer", 4.5),
    ("OnNeutralContainer", "NeutralContainer", 4.5),
    ("Danger", "Surface", 4.5),
    ("OnField", "Field", 4.5),
    ("OnFieldVariant", "Field", 4.5),
    ("OnPlateYellow", "PlateYellow", 4.5),
    ("PlateYellow", "Field", 3.0),
    ("OnDangerContainer", "Surface", 4.5),
    ("OnSuccessContainer", "Surface", 4.5),
    ("OnInfoContainer", "Surface", 4.5),
    ("OnNeutralContainer", "Surface", 4.5),
    ("PlateGreen", "Background", 3.0),
    ("PlateBlue", "Background", 3.0),
    ("PlateRed", "Background", 3.0),
    ("PlateIron", "Background", 3.0),
    ("OutlineStrong", "Surface", 3.0),
    ("OutlineStrong", "Background", 3.0),
]


def luminance(hex_color: str) -> float:
    channels = [int(hex_color[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    linear = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in channels]
    return 0.2126 * linear[0] + 0.7152 * linear[1] + 0.0722 * linear[2]


def contrast(a: str, b: str) -> float:
    la, lb = luminance(a), luminance(b)
    return (max(la, lb) + 0.05) / (min(la, lb) + 0.05)


def main() -> int:
    tokens = dict(re.findall(r'x:Key="(\w+)">(#[0-9A-Fa-f]{6})<', COLORS.read_text(encoding="utf-8")))
    failed = 0
    for theme in ("Light", "Dark"):
        print(f"{theme}:")
        for fg, bg, minimum in PAIRS:
            ratio = contrast(tokens[fg + theme], tokens[bg + theme])
            mark = "ok " if ratio >= minimum else "FAIL"
            failed += ratio < minimum
            print(f"  {mark} {fg:>20} / {bg:<18} {ratio:5.2f}:1 (потрібно {minimum}:1)")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
