"""Складає лекцію з частин part-*.md: нумерує рисунки, таблиці, листинги, означення, підставляє код із проєкту.
    python tools/course/assemble.py course/lecture-01 1 lecture-01-ddd"""
import re, sys
from pathlib import Path
sys.stdout.reconfigure(encoding="utf-8")
base, number, name = Path(sys.argv[1]), sys.argv[2], sys.argv[3]
text = "\n".join(p.read_text(encoding="utf-8") for p in sorted((base / "build" if (base / "build").is_dir() else base).glob("part-*.md")))
ids, problems = {}, []
for kind in "FTL":
    mark = r"^\{%s:([\w-]+)\|" % kind if kind != "L" else r"^(?:\{L:|\*\*Лістинг \{K:)([\w-]+)[|}]"   # {K:} — код уже в тексті
    for i, key in enumerate(re.findall(mark, text, re.M), 1):
        if (kind, key) in ids: problems.append(f"повтор {kind}:{key}")
        ids[kind, key] = f"{number}.{i}"
def figure(m):
    key, caption, width = m.groups()
    if not (base / "figures" / f"{key}.png").exists(): problems.append(f"немає рисунка {key}")
    return f"![Рисунок {ids['F', key]} — {caption}](figures/{key}.png){{width={width}in}}"
LANG = {".cs": "csharp", ".sql": "sql", ".xaml": "xml", ".csproj": "xml", ".xml": "xml", ".json": "json", ".ps1": "powershell", ".yml": "yaml", ".sh": "bash"}
def listing(m):
    key, caption, path, span = m.groups()
    lines = (base / "code" / path).read_text(encoding="utf-8").splitlines()
    if span[0] == "@":                       # від рядка з цим текстом до кінця його блоку
        a = next(i for i, l in enumerate(lines, 1) if span[1:] in l)
        b, depth, seen = a - 1, 0, False
        while not seen or depth: depth += lines[b].count("{") - lines[b].count("}"); seen |= "{" in lines[b]; b += 1
    else: a, b = map(int, span.split("-"))
    part = lines[a - 1:b]
    if b > len(lines) or not part[0].strip() or not part[-1].strip(): problems.append(f"межі листинга {key}: {a}-{b} із {len(lines)}")
    if sum(l.count("{") - l.count("}") for l in part): problems.append(f"дужки в {key} (може бути навмисно)")
    cut = min(len(l) - len(l.lstrip()) for l in part if l.strip())
    long = [l for l in part if len(l) - cut > 100]
    if long: problems.append(f"довгий рядок у {key}: {len(long[0]) - cut}")
    return f"**Лістинг {ids['L', key]}** — {caption} (`code/{path}`)\n\n```{LANG.get(Path(path).suffix, 'text')}\n" + "\n".join(l[cut:] for l in part) + "\n```"
text = re.sub(r"(^>.*)\n\n(?=> )", r"\1\n\n<!-- -->\n\n", text, flags=re.M)      # сусідні врізки не зливаються
used = set(re.findall(r"\{([ftl]):([\w-]+)\}", text))
text = re.sub(r"^\{F:([\w-]+)\|(.+)\|([\d.]+)\}$", figure, text, flags=re.M)
text = re.sub(r"^\{T:([\w-]+)\|(.+)\}$", lambda m: f"Таблиця {ids['T', m[1]]} — {m[2]}", text, flags=re.M)
text = re.sub(r"^\{L:([\w-]+)\|(.+)\|([^|\n]+)\|([^|\n]+)\}$", listing, text, flags=re.M)
text = re.sub(r"^(\*\*Лістинг )\{K:([\w-]+)\}", lambda m: m[1] + ids["L", m[2]], text, flags=re.M)
count = 0
def definition(m):
    global count; count += 1
    return f"> **Визначення {number}.{count}. {m[1]}** {m[2]}"
text = re.sub(r"^\{D:([^|]+)\|(.+)\}$", definition, text, flags=re.M)
def ref(m):
    if (m[1].upper(), m[2]) not in ids: problems.append(f"посилання в нікуди {m[0]}"); return "?"
    return ids[m[1].upper(), m[2]]
text = re.sub(r"\{([ftl]):([\w-]+)\}", ref, text)
if left := re.findall(r"^\{[FTLD]:.*", text, re.M): problems.append(f"не розібрано: {left}")
cited = {int(n) for n in re.findall(r"\[(\d+)\]", re.sub(r"^```.*?^```$", "", text, flags=re.M | re.S))}
listed = {int(n) for n in re.findall(r"^(\d+)\. .*$", text.split("## Джерела")[-1], re.M)}
if cited != listed: problems.append(f"джерела: без посилань {listed - cited}, без запису {cited - listed}")
(base / f"{name}.md").write_text(text, encoding="utf-8", newline="\n")
print("слів", len(text.split()), {k: sum(1 for x in ids if x[0] == k) for k in "FTL"}, "означень", count)
print("\n".join(problems) or "зауважень немає")
