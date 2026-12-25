"""Збирає Word-конспекти з Markdown: зміст, колонтитули, оформлення лістингів, таблиць, означень і рисунків.

    pip install pypandoc_binary python-docx
    python tools/course/build-docx.py                # усі лекції, додаток і лабораторні
    python tools/course/build-docx.py lecture-05     # лише один документ
    python tools/course/build-docx.py --toc          # ще й заповнити зміст і номери сторінок (потрібен Word)

Правте лише Markdown: файл .docx щоразу створюється заново.
"""
import pathlib
import re
import sys
from concurrent.futures import ThreadPoolExecutor

import docx
import pypandoc
from docx.enum.style import WD_STYLE_TYPE
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_TAB_ALIGNMENT, WD_TAB_LEADER
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Emu, Pt, RGBColor

ROOT = pathlib.Path(__file__).resolve().parents[2]
SERIF, SANS, MONO = "Cambria", "Calibri", "Consolas"
INK, GREEN, RED, GREY = "1B2430", "18604B", "A3243B", "5B6673"
SHADE, LINE = "F4F6F7", "C9D0D6"
TEXT_WIDTH, MAX_HEIGHT = Cm(16.5), Cm(20.5)


def sources():
    yield from sorted((ROOT / "course").glob("lecture-0*/lecture-0*.md"))
    yield from sorted((ROOT / "lectures").glob("0*/lecture-0*.md"))
    yield ROOT / "lectures" / "appendices" / "appendix-b.md"
    yield from sorted((ROOT / "practices").glob("lab-0*/lab-0*.md"))


def child(parent, tag, **attributes):
    node = parent.find(qn(tag))
    if node is None:
        node = OxmlElement(tag)
        parent.append(node)
    for name, value in attributes.items():
        node.set(qn("w:" + name), str(value))
    return node


# Порядок дочірніх елементів pPr задає схема; Word не відкриє файл, де його порушено.
PPR = ("pStyle keepNext keepLines pageBreakBefore framePr widowControl numPr suppressLineNumbers pBdr shd tabs "
       "suppressAutoHyphens kinsoku wordWrap overflowPunct topLinePunct autoSpaceDE autoSpaceDN bidi adjustRightInd "
       "snapToGrid spacing ind contextualSpacing mirrorIndents suppressOverlap jc textDirection textAlignment "
       "textboxTightWrap outlineLvl divId cnfStyle rPr sectPr pPrChange").split()


def order(ppr):
    ppr[:] = sorted(ppr, key=lambda n: PPR.index(n.tag.split("}")[1]) if n.tag.split("}")[1] in PPR else 99)


def box(ppr, color=None, fill=None, sides=("left",), size=18, space=8):
    if color:
        borders = child(ppr, "w:pBdr")
        for side in ("top", "left", "bottom", "right"):
            if side in sides:
                child(borders, f"w:{side}", val="single", sz=size, space=space, color=color)
    if fill:
        child(ppr, "w:shd", val="clear", color="auto", fill=fill)
    order(ppr)


def style(document, name, font=None, size=None, color=None, bold=None, italic=None, before=None, after=None,
          line=None, align=None, next_=None, together=None, left=None, right=None):
    try:
        target = document.styles[name]
    except KeyError:
        return None
    if font:
        fonts = child(target.element.get_or_add_rPr(), "w:rFonts")
        for key in list(fonts.attrib):
            del fonts.attrib[key]
        for key in ("ascii", "hAnsi", "cs", "eastAsia"):
            fonts.set(qn("w:" + key), font)
    if size:
        target.font.size = Pt(size)
    if color:
        target.font.color.rgb = RGBColor.from_string(color)
    if bold is not None:
        target.font.bold = bold
    if italic is not None:
        target.font.italic = italic
    if target.type == 1:
        form = target.paragraph_format
        for key, value in (("space_before", before), ("space_after", after), ("left_indent", left), ("right_indent", right)):
            if value is not None:
                setattr(form, key, Pt(value))
        if line:
            form.line_spacing = line
        if align is not None:
            form.alignment = align
        if next_ is not None:
            form.keep_with_next = next_
        if together is not None:
            form.keep_together = together
        order(target.element.get_or_add_pPr())
    return target


def styles(document):
    left, center = WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.CENTER
    style(document, "Normal", SERIF, 11, INK, line=1.12)
    child(document.styles["Normal"].element.get_or_add_rPr(), "w:lang", val="uk-UA")
    style(document, "Body Text", before=0, after=7, align=left)
    style(document, "First Paragraph", before=0, after=7)
    style(document, "Compact", before=1, after=2)
    style(document, "Heading 1", SANS, 24, GREEN, True, False, 0, 14, 1.0, left, True)
    style(document, "Heading 2", SANS, 17, GREEN, True, False, 24, 8, 1.0, left, True)
    style(document, "Heading 3", SANS, 13, INK, True, False, 16, 5, 1.0, left, True)
    style(document, "Heading 4", SANS, 11.5, INK, True, False, 12, 4, 1.0, left, True)
    code = style(document, "Source Code", MONO, 8, before=2, after=10, line=1.0, left=6, right=4)
    if code is not None:
        code.paragraph_format.widow_control = True
        box(code.element.get_or_add_pPr(), LINE, SHADE, ("top", "left", "bottom", "right"), 4, 5)
    style(document, "Verbatim Char", MONO, 8)      # від нього успадковує кожна лексема лістингу
    style(document, "Captioned Figure", before=8, after=2, align=center, next_=True)
    style(document, "Image Caption", SANS, 9.5, GREY, False, False, 2, 12, 1.0, center)
    style(document, "Block Text", before=2, after=6, left=12, right=6)
    style(document, "Hyperlink", color=GREEN)
    for level, (size, bold, before, indent) in enumerate(((10.5, True, 6, 0), (10, False, 2, 10), (9, False, 0, 22)), 1):
        entry = document.styles.add_style(f"toc {level}", WD_STYLE_TYPE.PARAGRAPH, builtin=True)
        entry.element.set(qn("w:styleId"), f"TOC{level}")
        entry.base_style = document.styles["Normal"]
        style(document, f"toc {level}", SANS, size, INK, bold, False, before, 1, 1.0, left, left=indent)
        entry.paragraph_format.tab_stops.add_tab_stop(TEXT_WIDTH, WD_TAB_ALIGNMENT.RIGHT, WD_TAB_LEADER.DOTS)
        order(entry.element.get_or_add_pPr())


def field(paragraph, code):
    for kind in ("begin", None, "separate", "text", "end"):
        run = paragraph.add_run()
        if kind is None:
            node = OxmlElement("w:instrText")
            node.set(qn("xml:space"), "preserve")
            node.text = f" {code} "
            run._r.append(node)
        elif kind == "text":
            run.text = "…"
        else:
            child(run._r, "w:fldChar", fldCharType=kind)


def contents(document):
    """Зміст одразу після вступу: перед другим заголовком документа."""
    headings = [p for p in document.paragraphs if p.style.name.startswith("Heading")]
    if len(headings) < 4:
        return
    title = headings[1].insert_paragraph_before("Зміст", style="Body Text")
    between = [p._p for p in document.paragraphs]
    intro = between.index(headings[1]._p) - between.index(headings[0]._p)      # сам заголовок сторінки не займає
    title.paragraph_format.page_break_before = len(headings) > 25 and intro > 5
    title.runs[0].font.name, title.runs[0].font.size, title.runs[0].bold = SANS, Pt(17), True
    title.runs[0].font.color.rgb = RGBColor.from_string(GREEN)
    line = headings[1].insert_paragraph_before("", style="Body Text")
    field(line, r'TOC \o "1-3" \h \z \u')


def frame(document, title):
    section = document.sections[0]
    section.page_width, section.page_height = Cm(21), Cm(29.7)
    section.left_margin, section.right_margin = Cm(2.5), Cm(2)
    section.top_margin, section.bottom_margin = Cm(2.2), Cm(2)
    section.different_first_page_header_footer = True
    head = section.header.paragraphs[0]
    head.text = title
    head.runs[0].font.name, head.runs[0].font.size = SANS, Pt(9)
    head.runs[0].font.color.rgb = RGBColor.from_string(GREY)
    box(head._p.get_or_add_pPr(), LINE, None, ("bottom",), 4, 4)
    for footer in (section.footer, section.first_page_footer):
        foot = footer.paragraphs[0]
        foot.alignment = WD_ALIGN_PARAGRAPH.CENTER
        field(foot, "PAGE")
        for run in foot.runs:
            run.font.name, run.font.size = SANS, Pt(9)


def tables(document):
    for table in document.tables:
        properties = table._tbl.tblPr
        borders = child(properties, "w:tblBorders")
        for side in ("top", "left", "bottom", "right", "insideH", "insideV"):
            child(borders, f"w:{side}", val="single", sz=4, space=0, color=LINE)
        margins = child(properties, "w:tblCellMar")
        for side in ("top", "left", "bottom", "right"):
            child(margins, f"w:{side}", w=50 if side in ("top", "bottom") else 90, type="dxa")
        names = ("tblStyle tblpPr tblOverlap bidiVisual tblStyleRowBandSize tblStyleColBandSize tblW jc tblCellSpacing "
                 "tblInd tblBorders shd tblLayout tblCellMar tblLook tblCaption tblDescription").split()
        properties[:] = sorted(properties, key=lambda n: names.index(n.tag.split("}")[1]))
        for index, row in enumerate(table.rows):
            child(row._tr.get_or_add_trPr(), "w:cantSplit")
            for cell in row.cells:
                if index == 0:
                    child(cell._tc.get_or_add_tcPr(), "w:shd", val="clear", color="auto", fill="E4ECE8")
                for paragraph in cell.paragraphs:
                    paragraph.paragraph_format.keep_with_next = index == 0 or None
                    for run in paragraph.runs:
                        mono = run.style is not None and run.style.name == "Verbatim Char"
                        run.font.size = Pt(8.5 if mono else 9.5)
                        if mono:      # довга назва в вузькій колонці має де перенестися
                            run.text = re.sub(r"(?<=[a-zа-я])(?=[A-Z])|(?<=[._/])(?=\w)", "\u200b", run.text)
                        if index == 0:
                            run.bold = True
        widths(table)
        properties[:] = sorted(properties, key=lambda n: names.index(n.tag.split("}")[1]))


def widths(table):
    """Жодна колонка не вужча за своє найдовше слово: інакше Word рве «Крок» на «Кр» і «ок»."""
    grid = table._tbl.tblGrid.findall(qn("w:gridCol"))
    total = int(TEXT_WIDTH / 635)
    given = [int(c.get(qn("w:w")) or 1) for c in grid]
    given = [w * total / sum(given) for w in given]
    need = [0] * len(grid)
    for number, row in enumerate(table.rows):
        for index, cell in enumerate(row.cells[:len(grid)]):
            words = re.split(r"[\s\u200b\-]+", cell.text)
            need[index] = max(need[index], max(map(len, words)) * (118 if number == 0 else 108) + 210)
    need = [min(n, total * 0.45) for n in need]
    if sum(need) < total:
        for _ in range(8):
            lack = sum(max(0, n - w) for n, w in zip(need, given))
            spare = sum(max(0, w - n) for n, w in zip(need, given))
            if lack < 1 or not spare:
                break
            given = [n if w < n else w - (w - n) * lack / spare for n, w in zip(need, given)]
    table.autofit = False
    for column, width in zip(grid, given):
        column.set(qn("w:w"), str(round(width)))
    for row in table.rows:
        for cell, width in zip(row.cells, given):
            cell.width = Emu(round(width) * 635)


def paragraphs(document):
    previous = None
    kind = None
    for paragraph in document.paragraphs:
        text, name, ppr = paragraph.text, paragraph.style.name, paragraph._p.get_or_add_pPr()
        if name == "Heading 1" and previous is not None and text.startswith("Частина"):
            paragraph.paragraph_format.page_break_before = True
        if name != "Source Code":
            for run in paragraph.runs:
                if run.style is not None and run.style.name == "Verbatim Char":
                    run.font.size = Pt(9.5)
        if previous is not None and previous.style.name == "Compact" and name != "Compact":
            previous.paragraph_format.space_after = Pt(7)
        if name == "Block Text":
            if previous is None or previous.style.name != "Block Text":
                kind = None
            if text.startswith("Визначення"):
                kind = (GREEN, "EEF5F1")
            elif text.startswith("Типова помилка"):
                kind = (RED, "FBF1F2")
            elif text.startswith("Поясніть своїми словами"):
                kind = None
            elif re.match(r"Вхід:", text):
                kind = (GREY, SHADE)
            box(ppr, *(kind or (LINE, None)))
            if re.fullmatch(r"Типова помилка\. [^.]+\.", text):
                paragraph.paragraph_format.keep_with_next = True   # заголовок не відривати від пояснення
        elif re.match(r"(Таблиця|Рисунок) [\dБ]+\.\d+ —|Паспорт лекції \d$", text) and name != "Image Caption":
            if text.startswith("Рисунок") and previous is not None:
                previous.alignment = WD_ALIGN_PARAGRAPH.CENTER
                previous.paragraph_format.keep_with_next = True
            paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
            paragraph.paragraph_format.space_before, paragraph.paragraph_format.space_after = Pt(4), Pt(12)
            for run in paragraph.runs:
                run.font.name, run.font.size = SANS, Pt(9.5)
                run.font.color.rgb = RGBColor.from_string(GREY)
        elif re.match(r"Лістинг \d+\.\d+", text):
            paragraph.paragraph_format.keep_with_next = True
            paragraph.paragraph_format.space_after = Pt(3)
            for run in paragraph.runs:
                run.font.size = Pt(9.5)
        elif name == "Source Code" and text.count("\n") < 22:
            paragraph.paragraph_format.keep_together = True
        elif text.startswith(("Що маєте побачити", "Робимо")):
            paragraph.paragraph_format.keep_with_next = True
        previous = paragraph
        following = paragraph._p.getnext()
        if text.startswith("Таблиця") and following is not None and following.tag == qn("w:tbl"):
            paragraph.paragraph_format.keep_with_next = True       # підпис над таблицею
            paragraph.paragraph_format.space_before, paragraph.paragraph_format.space_after = Pt(10), Pt(5)
        before = paragraph._p.getprevious()
        if before is not None and before.tag == qn("w:tbl") and not re.match(r"Таблиця|Паспорт", text):
            paragraph.paragraph_format.space_before = Pt(10)
    # Останній рядок таблиці тримається за свій підпис.
    for table in document.tables:
        for cell in table.rows[-1].cells:
            for paragraph in cell.paragraphs:
                paragraph.paragraph_format.keep_with_next = True


def pictures(document):
    for shape in document.inline_shapes:
        scale = min(1, TEXT_WIDTH / shape.width, MAX_HEIGHT / shape.height)
        if scale < 1:
            shape.width, shape.height = Emu(int(shape.width * scale)), Emu(int(shape.height * scale))


def build(path):
    target = path.with_suffix(".docx")
    text = re.sub(r"<!-- /?паспорт -->\n?", "", path.read_text(encoding="utf-8"))
    text = re.sub(r"\A---\n.*?\n---\n", "", text, flags=re.S)      # службова шапка YAML
    pypandoc.convert_text(
        text, "docx", format="markdown-yaml_metadata_block+lists_without_preceding_blankline",
        outputfile=str(target),
        extra_args=[f"--resource-path={path.parent}", "--syntax-highlighting=tango", "--metadata=lang:uk-UA"])
    document = docx.Document(str(target))
    title = document.paragraphs[0].text
    document.core_properties.title = title
    styles(document)
    frame(document, title)
    pictures(document)
    tables(document)
    paragraphs(document)
    contents(document)
    settings = document.settings.element
    if settings.find(qn("w:autoHyphenation")) is None:
        node = OxmlElement("w:autoHyphenation")
        zoom = settings.find(qn("w:zoom"))
        (zoom.addnext if zoom is not None else lambda n: settings.insert(0, n))(node)
    document.save(str(target))
    return target


def fill_contents(targets):
    """Word сам рахує сторінки: оновлюємо зміст в окремому невидимому вікні."""
    import win32com.client
    word = win32com.client.DispatchEx("Word.Application")
    word.Visible, word.DisplayAlerts = False, 0
    try:
        for target in targets:
            opened = word.Documents.Open(str(target), AddToRecentFiles=False)
            for table in opened.TablesOfContents:
                table.Update()
            opened.Save()
            print(f"{target.name}: сторінок {opened.ComputeStatistics(2)}")
            opened.Close(False)
    finally:
        word.Quit()


if __name__ == "__main__":
    wanted = [a for a in sys.argv[1:] if not a.startswith("--")]
    chosen = [p for p in sources() if not wanted or p.stem in wanted]
    with ThreadPoolExecutor(4) as pool:
        ready = list(pool.map(build, chosen))
    print("зібрано:", ", ".join(p.name for p in ready))
    if "--toc" in sys.argv:
        fill_contents(ready)
