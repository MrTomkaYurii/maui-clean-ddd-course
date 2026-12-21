#!/usr/bin/env python3
"""Поріг покриття коду для CI (лекція 7, розділ 2.2).

Читає звіт Cobertura, який створює `dotnet test --coverage --coverage-output-format cobertura`,
і перевіряє покриття рядків для однієї збірки. Звіт тестів Application містить і Domain,
і Infrastructure, бо тести шару застосунку викликають їхній код; тому поріг задаємо
для конкретної збірки, а не для звіту загалом.

Приклад:
    python3 tools/coverage-gate.py report.xml GymBooking.Domain 80
"""
import sys
import xml.etree.ElementTree as ET


def main(argv: list[str]) -> int:
    if len(argv) != 4:
        print(__doc__)
        return 2
    report, assembly, minimum = argv[1], argv[2], float(argv[3])
    root = ET.parse(report).getroot()
    package = next((p for p in root.iter("package") if p.get("name") == assembly), None)
    if package is None:
        print(f"У звіті {report} немає збірки {assembly}.")
        return 1
    lines = float(package.get("line-rate", 0)) * 100
    branches = float(package.get("branch-rate", 0)) * 100
    verdict = "OK" if lines >= minimum else "НИЖЧЕ ПОРОГУ"
    print(f"{assembly}: рядки {lines:.1f}%, розгалуження {branches:.1f}%, поріг для рядків {minimum:.0f}% — {verdict}")
    return 0 if lines >= minimum else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv))
