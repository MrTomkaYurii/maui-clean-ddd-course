import os
# Спільний стиль і набір схем для презентацій курсу. Схеми будуються фігурами PowerPoint.
import re, math, copy, functools
from pptx import Presentation
from pptx.util import Emu, Pt
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE as S, MSO_CONNECTOR
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.dml import MSO_THEME_COLOR as TC
from pptx.oxml.ns import qn
from lxml import etree
from PIL import ImageFont

IN = 914400
def E(v): return Emu(int(round(v * IN)))
def _font(v):  # Liberation Sans має ті самі ширини літер, що й Arial
    f = f'/usr/share/fonts/truetype/liberation/LiberationSans-{v}.ttf'
    return f if os.path.exists(f) else 'C:/Windows/Fonts/' + dict(Regular='arial', Bold='arialbd', Italic='ariali')[v] + '.ttf'
F = {k: ImageFont.truetype(_font(v), 1000) for k, v in dict(r='Regular', b='Bold', i='Italic').items()}
@functools.lru_cache(None)
def cw(ch, st): return F[st].getlength(ch) / 1000
MONO = 'Consolas'; MW = 0.602
COL = dict(text=TC.TEXT_1, title=TC.TEXT_2, mut=TC.ACCENT_5, focus=TC.ACCENT_2, panel=TC.ACCENT_6, navy=TC.ACCENT_1, red=TC.ACCENT_3, green=TC.ACCENT_4, white=TC.BACKGROUND_1, bg=TC.BACKGROUND_2)
ST = dict(e='F6B26B', c='A9CCF0', p='CDB4E4', a='FFF3A3', r='B7DDA0', s='F4B6C8', x='FBE58A', h='F2789F')
LINE = '24364B'
WARN = []

def setcol(fmt, c):
    if c in COL: fmt.theme_color = COL[c]
    else: fmt.rgb = RGBColor.from_string(c)

def toks(t, base='r'):
    """**жирний**, `код`, _курсив_ -> [(текст, стиль)]"""
    out = []; i = 0
    for m in re.finditer(r'\*\*(.+?)\*\*|`([^`]+)`|(?<![\w`])_([^_`]+)_(?!\w)', t):
        if m.start() > i: out.append((t[i:m.start()], base))
        if m.group(1): out += toks(m.group(1), 'b') if '`' in m.group(1) else [(m.group(1), 'b')]
        elif m.group(2): out.append((m.group(2), 'm' if base != 'b' else 'mb'))
        else: out.append((m.group(3), 'i'))
        i = m.end()
    if i < len(t): out.append((t[i:], base))
    return out
def tw(s, st): return len(s) * MW if st[0] == 'm' else sum(cw(c, st) for c in s)
def width(t, size, base='r'): return max(sum(tw(s, st) for s, st in toks(l, base)) for l in t.split('\n')) * size / 72
def nlines(t, size, w, base='r'):
    """Кількість рядків після перенесення за словами"""
    n = 0; lim = w * 72 / size
    for para in t.split('\n'):
        x = 0; k = 1
        words = []
        for s, st in toks(para, base):
            for part in re.findall(r'\S+|\s+', s): words.append((tw(part, st), part.isspace()))
        merged = []; cur = 0
        for wd, sp in words:
            if sp: merged.append(cur); merged.append(-wd); cur = 0
            else: cur += wd
        merged.append(cur); sp = 0
        for v in merged:
            if v < 0: sp = -v; continue
            if v == 0: continue
            if x and x + sp + v > lim: k += 1; x = v
            else: x += (sp if x else 0) + v
            if v > lim * .95: return 999
            sp = 0
        n += k
    return n
LH = 1.17
def height(paras, size, w, gap=6, base='r', ind=0.0):
    paras = [paras] if isinstance(paras, str) else paras
    h = 0
    for i, p in enumerate(paras):
        bl = p.startswith('- '); q = p[2:] if bl else p
        h += nlines(q, size, w - (0.22 if bl else 0), base) * size * LH / 72 + (gap / 72 if i < len(paras) - 1 else 0)
    return h
def fit(paras, w, h, mx, mn, gap=6, base='r'):
    s = mx
    while s >= mn:
        if height(paras, s, w, gap, base) <= h + 1e-6: return s
        s -= 0.5
    return None

class G:
    """Полотно схеми: група фігур"""
    def __init__(self, slide, name, panel=None):
        self.slide = slide; self.g = slide.shapes.add_group_shape(); self.g.name = name
        self.g._element.nvGrpSpPr.cNvPr.set('descr', name); self.sid = name
    def shape(self, kind, x, y, w, h, fill='panel', line=LINE, lw=1, dash=None, name=None):
        if x < .59 or x + w > 12.75 or y + h > 7 or w < 0 or h < 0: WARN.append(f'{self.sid}: фігура за межами {x:.2f},{y:.2f},{w:.2f},{h:.2f}')
        if getattr(self, 'bx', None) and (x < self.bx[0] - .02 or y < self.bx[1] - .02 or x + w > self.bx[2] + .02 or y + h > self.bx[3] + .02): WARN.append(f'{self.sid}: фігура виходить за тло {x:.2f},{y:.2f},{w:.2f},{h:.2f}')
        s = self.g.shapes.add_shape(kind, E(x), E(y), E(w), E(h)); st = s._element.find(qn('p:style'))
        if st is not None: s._element.remove(st)
        if fill: s.fill.solid(); setcol(s.fill.fore_color, fill)
        else: s.fill.background()
        if line: setcol(s.line.color, line); s.line.width = Pt(lw)
        else: s.line.fill.background()
        if dash: ln(s, dash=dash)
        if name: s.name = name
        return s
    def text(self, t, x, y, w, h, size=14, color='text', align='l', valign='t', base='r', gap=4, fill=None, name=None):
        if x < .59 or x + w > 12.75 or y + h > 7 or w < 0 or h < 0: WARN.append(f'{self.sid}: текст за межами {t}')
        b = self.g.shapes.add_textbox(E(x), E(y), E(w), E(h))
        if fill: b.fill.solid(); setcol(b.fill.fore_color, fill)
        put(b.text_frame, t, size, color, align, valign, base, gap)
        if name: b.name = name
        return b
    def box(self, t, x, y, w, h, fill='panel', kind=S.RECTANGLE, mx=16, mn=12, align='c', valign='m', base='r', pad=0.07, color='text', line=LINE, lw=1, dash=None, gap=2):
        s = self.shape(kind, x, y, w, h, fill, line, lw, dash)
        fx = {S.OVAL: .1465, S.DIAMOND: .25, S.HEXAGON: .15, S.CLOUD: .12}.get(kind, 0); pad = .03 if fx else pad
        iw = w - 2 * pad - 2 * fx * w; ih = h - 2 * (0.04 if not fx else .02) - 2 * fx * h
        if kind == S.ROUNDED_RECTANGLE: iw -= .1 * min(w, h); ih -= .1 * min(w, h)
        if kind == S.FOLDED_CORNER: ih -= .17 * min(w, h)
        if kind == S.CAN: ih -= .3 * min(w, h)
        z = fit(t, iw, ih, mx, mn, gap, base)
        if z is None: z = fit(t, iw, ih, mn, mn - 1, gap, base)
        if z is None: WARN.append(f'{self.sid}: не вміщується {w:.2f}x{h:.2f}: {t if isinstance(t, str) else t[:2]}'); z = mn
        put(s.text_frame, t, z, color, align, valign, base, gap)
        tf = s.text_frame; tf.margin_left = tf.margin_right = E(pad); tf.margin_top = tf.margin_bottom = E(0.04 if not fx else .02)
        s.name = (t if isinstance(t, str) else t[0])[:40].replace('*', '').replace('`', '').replace('\n', ' '); return s
    def line(self, x1, y1, x2, y2, end='tri', start=None, dash=None, lw=1.4, color=LINE):
        c = self.g.shapes.add_connector(MSO_CONNECTOR.STRAIGHT, E(x1), E(y1), E(x2), E(y2))
        st = c._element.find(qn('p:style'))
        if st is not None: c._element.remove(st)
        setcol(c.line.color, color); c.line.width = Pt(lw); ln(c, dash, start, end); c.name = 'Лінія'; return c
    def poly(self, pts, end='tri', start=None, dash=None, lw=1.4, color=LINE, fill=None, close=False):
        fb = self.g.shapes.build_freeform(E(pts[0][0]), E(pts[0][1]), 1.0)
        fb.add_line_segments([(E(a), E(b)) for a, b in pts[1:]], close=close); s = fb.convert_to_shape()
        st = s._element.find(qn('p:style'))
        if st is not None: s._element.remove(st)
        if fill: s.fill.solid(); setcol(s.fill.fore_color, fill)
        else: s.fill.background()
        if color: setcol(s.line.color, color); s.line.width = Pt(lw)
        else: s.line.fill.background()
        ln(s, dash, start, end); s.name = 'Лінія'; return s
    def label(self, t, cx, cy, size=13, fill='panel', w=None, align='c', color='text'):
        w0 = width(t, size) + 0.1
        if w and w0 > w: h = height(t, size, w - 0.06, 0); w0 = w
        else: h = height(t, size, w0 + 1, 0)
        x = cx - w0 / 2 if align == 'c' else cx
        return self.text(t, x, cy - h / 2, w0, h, size, color, 'c' if align == 'c' else 'l', 'm', fill=fill)
def ln(s, dash=None, start=None, end=None):
    l = s.line._get_or_add_ln()
    for tag in ('a:prstDash', 'a:headEnd', 'a:tailEnd'):
        for e in l.findall(qn(tag)): l.remove(e)
    T = dict(tri='triangle', open='arrow', dia='diamond', oval='oval')
    if dash: e = etree.SubElement(l, qn('a:prstDash')); e.set('val', dash)
    for tag, v in (('a:headEnd', start), ('a:tailEnd', end)):
        if v in T: e = etree.SubElement(l, qn(tag)); e.set('type', T[v]); e.set('w', 'med'); e.set('len', 'med')
def run(p, s, st, size, color):
    r = p.add_run(); r.text = s; f = r.font; f.size = Pt(size)
    if st in ('b', 'mb'): f.bold = True
    if st == 'i': f.italic = True
    if st[0] == 'm':
        f.name = MONO
        if color == 'text': color = 'title'
    setcol(f.color, color); r._r.get_or_add_rPr().set('lang', 'uk-UA')
def put(tf, t, size, color='text', align='l', valign='t', base='r', gap=6):
    tf.word_wrap = True; tf.margin_left = tf.margin_right = tf.margin_top = tf.margin_bottom = 0
    tf.vertical_anchor = dict(t=MSO_ANCHOR.TOP, m=MSO_ANCHOR.MIDDLE, b=MSO_ANCHOR.BOTTOM)[valign]
    paras = [t] if isinstance(t, str) else t; first = True; n = len(paras)
    for i, para in enumerate(paras):
        bl = para.startswith('- '); q = para[2:] if bl else para
        subs = q.split('\n')
        for j, sub in enumerate(subs):
            p = tf.paragraphs[0] if first else tf.add_paragraph(); first = False
            p.alignment = dict(l=PP_ALIGN.LEFT, c=PP_ALIGN.CENTER, r=PP_ALIGN.RIGHT)[align]
            p.space_after = Pt(gap if j == len(subs) - 1 and i < n - 1 else 0); p.space_before = Pt(0)
            pPr = p._p.get_or_add_pPr()
            if bl:
                pPr.set('marL', str(int(.22 * IN))); pPr.set('indent', str(-int(.22 * IN)))
                b = etree.SubElement(pPr, qn('a:buFont')); b.set('typeface', 'Arial'); b = etree.SubElement(pPr, qn('a:buChar')); b.set('char', '•')
            else: etree.SubElement(pPr, qn('a:buNone'))
            for s, st in toks(sub, base): run(p, s, st, size, color)

def split(s, sep):  # розділити за роздільником, не чіпаючи `код`
    out = ['']; q = False
    i = 0
    while i < len(s):
        if s[i] == '`': q = not q
        if not q and s.startswith(sep, i): out.append(''); i += len(sep); continue
        out[-1] += s[i]; i += 1
    return [x.strip() for x in out]
def nl(s): return s.replace('\\n', '\n')
def tt(s):
    """'Назва: текст' -> (назва, текст)"""
    m = re.match(r'^((?:`[^`]*`|[^:`])+?):\s+(.*)$', s)
    return (nl(m.group(1).strip()), nl(m.group(2).strip())) if m else (nl(s), '')
def tb(a, b): return [f'**{a}**'] + ([b] if b else [])
HL = lambda s: (s[1:].strip(), True) if s.startswith('*') and not s.startswith('**') else (s, False)

# ---------- схеми: кожна функція малює у прямокутнику x,y,w,h ----------
D = {}
def d(name):
    def f(fn): D[name] = fn; return fn
    return f

@d('flow')
def flow(g, L, o, x, y, w, h):
    n = len(L); v = 'v' in o; per = int(o.get('per', n if v or n <= 5 else math.ceil(n / 2))); rows = math.ceil(n / per)
    items = [HL(s) for s in L]
    if v:
        ga = min(.38, .3); bh = min((h - ga * (n - 1)) / n, 1.3); y0 = y + (h - bh * n - ga * (n - 1)) / 2; bw = min(w, float(o.get('w', 5.2))); bx = x + (w - bw) / 2
        for i, (s, hl) in enumerate(items):
            a, b = tt(s); yy = y0 + i * (bh + ga); g.box(tb(a, b), bx, yy, bw, bh, 'focus' if hl else 'white')
            if i < n - 1 and 'na' not in o: g.line(x + w / 2, yy + bh, x + w / 2, yy + bh + ga)
        return
    ga = .42 if per <= 4 else .34; bw = (w - ga * (per - 1)) / per; gy = .55
    bh = min((h - gy * (rows - 1)) / rows, float(o.get('h', 2.0))); y0 = y + (h - bh * rows - gy * (rows - 1)) / 2
    pos = []
    for i, (s, hl) in enumerate(items):
        r, c = divmod(i, per); c = per - 1 - c if r % 2 and 'snake' in o else c
        xx = x + c * (bw + ga); yy = y0 + r * (bh + gy); a, b = tt(s)
        if 'n' in o: a = f'{i+1}. {a}'
        g.box(tb(a, b), xx, yy, bw, bh, 'focus' if hl else 'white'); pos.append((xx, yy))
    for i in range(n - 1):
        (xa, ya), (xb, yb) = pos[i], pos[i + 1]
        if ya == yb: g.line(xa + bw if xb > xa else xa, ya + bh / 2, xb if xb > xa else xb + bw, yb + bh / 2)
        elif xa == xb: g.line(xa + bw / 2, ya + bh, xb + bw / 2, yb)
        else: m = ya + bh + gy / 2; g.poly([(xa + bw / 2, ya + bh), (xa + bw / 2, m), (xb + bw / 2, m), (xb + bw / 2, yb)])
    if 'loop' in o:
        (xa, ya), (xb, yb) = pos[-1], pos[0]; m = ya + bh + .32
        g.poly([(xa + bw / 2, ya + bh), (xa + bw / 2, m), (xb + bw / 2, m), (xb + bw / 2, yb + bh)] if rows == 1 else [(xa, ya + bh / 2), (x - .18, ya + bh / 2), (x - .18, yb + bh / 2), (xb, yb + bh / 2)])
        if o['loop'] is not True: g.label(nl(o['loop']), (xa + xb + bw) / 2, m + .0)

@d('cyc')
def cyc(g, L, o, x, y, w, h):
    n = len(L); bw = float(o.get('w', min(2.3, w / 2.7))); bh = float(o.get('h', .95 if n <= 6 else .8)); cx, cy = x + w / 2, y + h / 2
    if n >= 7 and 'w' not in o: bw = min(bw, w / 3.9); bh = min(bh, h / 6.4)
    rx, ry = (w - bw) / 2, (h - bh) / 2
    P = [(cx + rx * math.sin(2 * math.pi * i / n), cy - ry * math.cos(2 * math.pi * i / n)) for i in range(n)]
    for i in range(n):
        a, b = P[i], P[(i + 1) % n]; g.line(*clip(a, b, bw, bh), *clip(b, a, bw + .06, bh + .06))
    for (px, py), s in zip(P, L):
        s, hl = HL(s); a, b = tt(s); g.box(tb(a, b), px - bw / 2, py - bh / 2, bw, bh, 'focus' if hl else 'white', S.ROUNDED_RECTANGLE)
    if 'c' in o: g.text(nl(o['c']), cx - 1.1, cy - .5, 2.2, 1, 15, 'title', 'c', 'm', 'b')
def clip(a, b, bw, bh, ov=False):
    dx, dy = b[0] - a[0], b[1] - a[1]
    if not dx and not dy: return a
    if ov: k = 1 / math.sqrt((dx / (bw / 2)) ** 2 + (dy / (bh / 2)) ** 2)
    else: k = min(bw / 2 / abs(dx) if dx else 9e9, bh / 2 / abs(dy) if dy else 9e9)
    k = min(k, 1); return a[0] + dx * k, a[1] + dy * k

@d('hub')
def hub(g, L, o, x, y, w, h):
    n = len(L); bw = float(o.get('w', min(2.1, w / 3.2))); bh = float(o.get('h', .9)); cx, cy = x + w / 2, y + h / 2; rx, ry = (w - bw) / 2, (h - bh) / 2; cwid, chei = min(2.1, w / 3.2), 1.0
    col = n >= 6 and 'w' not in o; k = math.ceil(n / 2)
    if col: bh = min(.95, (h - .2 * (k - 1)) / k)
    for i, s in enumerate(L):
        an = 2 * math.pi * i / n + (math.pi / n if 'rot' in o else 0); p = (cx + rx * math.sin(an), cy - ry * math.cos(an)); c = (cx, cy)
        if col: j, q = (i, 1) if i < k else (n - 1 - i, -1); m_ = k if q > 0 else n - k; p = (cx + q * rx, y + h * (j + .5) / m_)
        a = clip(c, p, cwid, chei); b = clip(p, c, bw, bh); m = o.get('dir', 'none')
        g.line(*a, *b, end='tri' if m in ('out', 'both') else None, start='tri' if m in ('in', 'both') else None)
        t, sub = tt(HL(s)[0]); g.box(tb(t, sub), p[0] - bw / 2, p[1] - bh / 2, bw, bh, 'focus' if HL(s)[1] else 'white')
    g.box('\n'.join(f'**{z}**' for z in nl(o.get('c', '')).split('\n')), cx - cwid / 2, cy - chei / 2, cwid, chei, 'focus', S.ROUNDED_RECTANGLE)

@d('layers')
def layers(g, L, o, x, y, w, h):
    n = len(L); ga = .3 if 'arr' in o else .1; bh = min((h - ga * (n - 1)) / n, 1.25); y0 = y + (h - bh * n - ga * (n - 1)) / 2; tw_ = w * float(o.get('k', .36))
    for i, s in enumerate(L):
        s, hl = HL(s); a, b = tt(s); yy = y0 + i * (bh + ga); g.shape(S.RECTANGLE, x, yy, w, bh, 'focus' if hl else 'white')
        if b:
            g.box(f'**{a}**', x, yy, tw_, bh, None, align='l', pad=.14, line=None); g.box(b, x + tw_, yy, w - tw_, bh, None, align='l', pad=.12, line=None, mx=15)
        else: g.box(f'**{a}**', x, yy, w, bh, None, line=None)
        if i < n - 1 and 'arr' in o: g.line(x + w / 2, yy + bh, x + w / 2, yy + bh + ga, dash='dash' if o['arr'] == 'dash' else None) if o['arr'] != 'up' else g.line(x + w / 2, yy + bh + ga, x + w / 2, yy + bh)

@d('nest')
def nest(g, L, o, x, y, w, h):
    n = len(L); top = min(.62, h / (n + .8)); px = .28; pb = .2
    for i, s in enumerate(L):
        s, hl = HL(s); a, b = tt(s); xx, yy, ww, hh = x + px * i, y + top * i, w - 2 * px * i, h - top * i - pb * i
        g.shape(S.ROUNDED_RECTANGLE, xx, yy, ww, hh, 'focus' if hl else ('white' if i % 2 == 0 else 'panel')).adjustments[0] = .04
        last = i == n - 1; g.box((f'**{a}**' + (f': {b}' if b else '')) if not last else tb(a, b), xx + .1, yy + .04, ww - .2, (hh if last else top) - .08, None, line=None, align='c' if last else 'l', mx=15)

@d('rings')
def rings(g, L, o, x, y, w, h):
    n = len(L); r = min(h, w * .62) / 2; cx = x + r; cy = y + h / 2; core = r * .36; st = (r - core) / (n - 1); ty = cx + r + .35; hh = h / n
    for i, s in enumerate(L):
        s, hl = HL(s); R = r - st * i; g.shape(S.OVAL, cx - R, cy - R, 2 * R, 2 * R, 'focus' if i == n - 1 or hl else ('white' if i % 2 == 0 else 'panel'))
    if 'arr' in o:
        for sg in (-1, 1): g.line(cx + sg * r * .55, cy + r * .78, cx + sg * core * .62, cy + core * .82, lw=2.2)
        g.line(cx - r * .97, cy, cx - core * 1.03, cy, lw=2.2)
    for i, s in enumerate(L):
        s, hl = HL(s); a, b = tt(s); R = r - st * (i + .5) if i < n - 1 else core * .3; yy = y + hh * (i + .5); dy = max(-R * .9, min(R * .9, yy - cy)); px = cx + math.sqrt(max(R * R - dy * dy, 0)); 
        if i == n - 1: px, dy = cx + core * .35, core * .3
        g.shape(S.OVAL, px - .05, cy + dy - .05, .1, .1, 'navy', None); g.line(px, cy + dy, ty - .05, yy, None, lw=1, color='mut')
        g.box(tb(a, b), ty, yy - hh / 2 + .03, x + w - ty, hh - .06, None, line=None, align='l', mx=16, pad=.05)

@d('venn')
def venn(g, L, o, x, y, w, h):
    a, b, c = [tt(HL(s)[0]) for s in L[:3]]; r = min(h / 2, w / 3.1); cy = y + h / 2; d0 = r * 1.1; cx = x + w / 2
    for sx, t in ((-1, a), (1, b)): s = g.shape(S.OVAL, cx + sx * d0 / 2 - r, cy - r, 2 * r, 2 * r, 'white' if sx < 0 else 'white'); alpha(s, 60)
    ov = g.shape(S.OVAL, cx - (r - d0 / 2) * .97, cy - r * .74, (r - d0 / 2) * 1.94, r * 1.48, 'focus', None)
    for sx, t in ((-1, a), (1, b)): g.box(tb(*t), cx + sx * (d0 / 2 + r * .42) - r * .5, cy - r * .6, r * 1.0, r * 1.2, None, line=None, pad=0)
    iw = 2 * (r - d0 / 2) * .92; g.box(tb(*c), cx - iw / 2, cy - r * .62, iw, r * 1.24, None, line=None, pad=0)
def alpha(s, pct):
    for e in s._element.iter(qn('a:solidFill')):
        for c in e: a = etree.SubElement(c, qn('a:alpha')); a.set('val', str(pct * 1000)); return

@d('m')
def matrix(g, L, o, x, y, w, h):
    xl, x0, x1 = split(o['x'], '|'); yl, y0, y1 = split(o['y'], '|'); lx, by = .75, .62; X, Y, W, H = x + lx, y, w - lx, h - by
    for i, s in enumerate(L[:4]):
        s, hl = HL(s); a, b = tt(s); g.box(tb(a, b), X + (i % 2) * W / 2, Y + (i // 2) * H / 2, W / 2, H / 2, 'focus' if hl else 'white', pad=.14, gap=5)
    g.line(X, Y + H, X + W + .1, Y + H, lw=2); g.line(X, Y + H, X, Y - .08, lw=2)
    g.text(x0, X, Y + H + .05, W * .3, .26, 13, 'mut'); g.text(x1, X + W * .7, Y + H + .05, W * .3, .26, 13, 'mut', 'r'); g.text(xl, X, Y + H + .3, W, .28, 14, 'title', 'c', base='b')
    vt(g, yl, x, Y, .32, H, 14, 'title', 'b'); vt(g, y1, x + .36, Y, .3, H * .45, 13, 'mut'); vt(g, y0, x + .36, Y + H * .55, .3, H * .45, 13, 'mut')
def vt(g, t, x, y, w, h, size, color, base='r'):
    b = g.text(t, x, y, w, h, size, color, 'c', 'm', base); b.text_frame._txBody.find(qn('a:bodyPr')).set('vert', 'vert270')

@d('tl')
def tl(g, L, o, x, y, w, h):
    n = len(L); alt = n > 4 and 'one' not in o; h0 = h
    sw = w / n; cy = y + h / 2; bh = h / 2 - .3
    if not alt:
        bw = min(sw * .94, 3.4); z = 16; bh = min(h - .45, max(height(tb(*tt(HL(s)[0])), 15, bw - .16, 2) for s in L) + .3); cy = y + (h - bh - .45) / 2 + .12
    g.line(x, cy, x + w, cy, lw=2.2)
    for i, s in enumerate(L):
        s, hl = HL(s); a, b = tt(s); cx = x + sw * (i + .5); r = .11; g.shape(S.OVAL, cx - r, cy - r, 2 * r, 2 * r, 'navy' if not hl else 'red', None)
        up = alt and i % 2 == 0; bw = min(sw * (1.55 if alt else .94), 3.4); bx = min(max(cx - bw / 2, x), x + w - bw)
        if up: g.line(cx, cy - r, cx, cy - .3, None, lw=1); g.box(tb(a, b), bx, y, bw, h / 2 - .3, 'white')
        else: g.line(cx, cy + r, cx, cy + .3, None, lw=1); g.box(tb(a, b), bx, cy + .3, bw, bh, 'white')

@d('lanes')
def lanes(g, L, o, x, y, w, h):
    """Смуги в часі: 'Назва | 0-3 текст; 4-6 *текст; @5 позначка'; масштаб t=10"""
    T = float(o.get('t', 10)); lw_ = float(o.get('k', 1.5)); n = len(L); ax = .42; rh = min((h - ax) / n, 1.15); y0 = y + (h - ax - rh * n) / 2; X, W = x + lw_, w - lw_; MK = []
    for i, s in enumerate(L):
        nm, rest = split(s, '|')[:2]; yy = y0 + i * rh
        if nm: g.box(f'**{nl(nm)}**', x, yy, lw_ - .1, rh, None, line=None, align='l', pad=.02)
        its = split(rest, ';'); mk = 'cut' not in o and any(q.startswith('@') for q in its) and any(not q.startswith('@') for q in its); f0 = .36 if mk else .14; mid = yy + rh * (f0 + .86 / 2 + .02 if mk else .5)
        if mk: mid = yy + rh * (f0 + .3)
        if not ('cut' in o and all(q.startswith('@') for q in its)): g.line(X, mid, X + W, mid, None, lw=.75, color='mut')
        for it in its:
            m = re.match(r'@([\d.]+)\s*(.*)', it)
            if m:
                xx = X + W * float(m.group(1)) / T; g.line(xx, y0, xx, y0 + rh * n, None, dash='dash', color='red', lw=1.5) if 'cut' in o else MK.append((xx, mid))
                if m.group(2): g.label(nl(m.group(2)), min(max(xx, X + .6), X + W - .6), (yy + rh * .17 if mk else yy + rh * .5 - .3), 13, None if 'cut' not in o else 'panel', color='red')
                continue
            m = re.match(r'([\d.]+)-([\d.]+)\s*(.*)', it)
            if not m: continue
            a, b = float(m.group(1)), float(m.group(2)); t, hl = HL(m.group(3)); g.box(nl(t), X + W * a / T, yy + rh * f0, W * (b - a) / T, rh * (.6 if mk else .72), 'focus' if hl else 'white', mx=14)
    for a, b in MK: g.shape(S.DIAMOND, a - .1, b - .1, .2, .2, 'red', None)
    if 'notime' not in o: g.line(X, y0 + rh * n + .12, X + W, y0 + rh * n + .12); g.text(o.get('ax', 'час'), X, y0 + rh * n + .15, W, .26, 13, 'mut', 'r')

@d('curve')
def curve(g, L, o, x, y, w, h):
    X, Y, W, H = x + .2, y + .3, w - .3, h - .72; g.line(X, Y + H, X + W, Y + H, lw=1.8); g.line(X, Y + H, X, Y - .12, lw=1.8)
    g.text(o.get('y', ''), X + .1, y - .02, W, .28, 14, 'mut'); g.text(o.get('x', ''), X, Y + H + .08, W, .28, 14, 'mut', 'r')
    fn = dict(exp=lambda t: .06 + .86 * t ** 2.6, lin=lambda t: .2 + .22 * t, log=lambda t: .12 + .72 * (1 - (1 - t) ** 2.4), down=lambda t: .9 - .75 * (1 - (1 - t) ** 2), decay=lambda t: .9 * math.exp(-3 * t) + .05, saw=lambda t: .15 + .6 * t + .12 * (((t * 5) % 1) - .5), flat=lambda t: .3, step=lambda t: .12 + .1 * t if t < .55 else .62 + .25 * (t - .55), up=lambda t: .1 + .8 * t, u=lambda t: .2 + 2.4 * (t - .5) ** 2, bump=lambda t: .15 + .65 * math.exp(-((t - .45) / .16) ** 2), high=lambda t: .62 + .05 * t, bigu=lambda t: .25 + 2.0 * (t - .45) ** 2)
    P = lambda t, v: (X + W * .97 * t, Y + H - H * v); ds = [None, 'dash', 'sysDot']; k = 0
    for s in L:
        m = re.match(r'(\w+)(?:@([\d.]+),([\d.]+))?\s*\*?(.*)', s); nm, lx, ly, t = m.groups()
        if nm == 'mark':
            tx = float(lx); g.line(*P(tx, 0), *P(tx, float(ly)), None, dash='sysDash', color='mut', lw=1.2)
            q = P(tx, float(ly)); wdt = width(nl(t), 13) + .1; g.label(nl(t), min(max(q[0], X + wdt / 2 + .05), X + W - wdt / 2), q[1] - .18, 13); continue
        if nm == 'text': g.label(nl(t), *P(float(lx), float(ly)), 14); continue
        f = fn[nm]; g.poly([P(i / 48, f(i / 48)) for i in range(49)], None, None, ds[k % 3], 2.6, ['navy', 'red', 'green'][k % 3])
        if t:
            q = P(float(lx or .7), float(ly or f(.7) + .1)); ww = min(width('**' + nl(t) + '**', 14) + .12, 2.6); g.label('**' + nl(t) + '**', min(max(q[0], X + ww / 2 + .08), X + W - ww / 2 + .1), q[1], 14, color=['navy', 'red', 'green'][k % 3], w=2.6)
        k += 1

@d('pyr')
def pyr(g, L, o, x, y, w, h):
    n = len(L); half = 'txt' in o or any(tt(HL(s)[0])[1] for s in L); W = w * .5 if half else w; cx = x + W / 2; rh = h / n; inv = 'inv' in o
    for i, s in enumerate(L):
        s, hl = HL(s); a, b = tt(s); k0, k1 = (i / n, (i + 1) / n) if not inv else (1 - i / n, 1 - (i + 1) / n); k0 = .36 + .64 * k0; k1 = .36 + .64 * k1
        yy = y + i * rh; g.poly([(cx - W / 2 * k0, yy), (cx + W / 2 * k0, yy), (cx + W / 2 * k1, yy + rh - .05), (cx - W / 2 * k1, yy + rh - .05)], None, fill='focus' if hl else 'white', close=True)
        wd = W * max(min(k0, k1), .3); g.box(f'**{a}**', cx - wd / 2, yy, wd, rh - .05, None, line=None, pad=.02)
        if b: g.line(cx + W / 2 * (k0 + k1) / 2, yy + rh / 2, x + W + .12, yy + rh / 2, None, dash='sysDot', lw=1, color='mut'); g.box(b, x + W + .15, yy, w - W - .15, rh - .05, None, line=None, align='l')

@d('steps')
def steps(g, L, o, x, y, w, h):
    n = len(L); bw = w / n; lo = min(1.35, h * .42); st = (h - lo) / (n - 1) if n > 1 else 0
    for i, s in enumerate(L):
        s, hl = HL(s); a, b = tt(s); hh = lo + st * i; xx = x + i * bw; g.shape(S.RECTANGLE, xx, y + h - hh, bw - .06, hh, 'focus' if hl else 'white')
        g.box(tb(a, b), xx, y + h - hh + .04, bw - .06, max(lo - .06, min(hh, lo + st * .8) - .06), None, line=None, valign='t', gap=4)

@d('scale')
def scale(g, L, o, x, y, w, h):
    l, r = split(o['ends'], '|'); cy = y + h * .5; g.line(x, cy, x + w, cy, start='tri', lw=2.2); g.text(l, x, cy + .12, w * .4, .3, 13, 'mut'); g.text(r, x + w * .6, cy + (.12 if len(L) % 2 else -.36), w * .4, .3, 13, 'mut', 'r')
    n = len(L); bw = min(w / math.ceil(n / 2) - .15, 3.1); bxs = []
    for i, s in enumerate(L):
        cx = x + w * float(s.split(' ', 1)[0]) / 100; b0 = min(max(cx - bw / 2, x), x + w - bw)
        if i > 1: b0 = max(b0, bxs[i - 2] + bw + .12)
        bxs.append(b0)
    for i in range(n - 1, -1, -1): bxs[i] = min(bxs[i], (bxs[i + 2] - bw - .12) if i + 2 < n else x + w - bw)
    for i, s in enumerate(L):
        p, t = s.split(' ', 1); t, hl = HL(t); a, b = tt(t); cx = x + w * float(p) / 100; top = i % 2 == 0; bx = bxs[i]; bh = min(h * .5 - .5, 1.5)
        by = cy - .5 - bh if top else cy + .5; g.line(cx, cy, cx, by + bh if top else by, None, lw=1); g.shape(S.OVAL, cx - .1, cy - .1, .2, .2, 'navy', None); g.box(tb(a, b), bx, by, bw, bh, 'focus' if hl else 'white')

@d('cmp')
def cmp(g, L, o, x, y, w, h):
    n = len(L); ga = .3 if 'arr' not in o else .55; bw = (w - ga * (n - 1)) / n; v = 'v' in o
    if not v:
        need = 0
        for s in L: a, b = tt(HL(s)[0]); need = max(need, height(['- ' + nl(q) for q in split(b, ';') if q], 16, bw - .32, 7) + (.5 if nlines(a, 16, bw - .2, 'b') == 1 else .72) + .4)
        H = min(h, max(need, 1.6)); y += (h - H) / 2; h = H
    for i, s in enumerate(L):
        s, hl = HL(s); a, b = tt(s); its = ['- ' + nl(q) for q in split(b, ';') if q]
        if v:
            bh = (h - ga * (n - 1)) / n; yy = y + i * (bh + ga); g.shape(S.RECTANGLE, x, yy, w, bh, 'white'); g.box(f'**{a}**', x, yy, w, .42, 'focus', align='l', pad=.14); g.box(its, x, yy + .42, w, bh - .42, None, line=None, align='l', pad=.14, gap=4); continue
        xx = x + i * (bw + ga); g.shape(S.RECTANGLE, xx, y, bw, h, 'white'); hh = .5 if nlines(a, 16, bw - .2, 'b') == 1 else .72; g.box(f'**{a}**', xx, y, bw, hh, 'focus')
        g.box(its, xx, y + hh + .06, bw, h - hh - .1, None, line=None, align='l', valign='t', pad=.16, gap=7)
        if 'arr' in o and i < n - 1: g.line(xx + bw + .06, y + h / 2, xx + bw + ga - .06, y + h / 2, lw=2.5)

@d('cards')
def cards(g, L, o, x, y, w, h):
    n = len(L); c = int(o.get('c', 2)); r = math.ceil(n / c); ga = .16; bw = (w - ga * (c - 1)) / c; bh = min((h - ga * (r - 1)) / r, 2.0); y0 = y + (h - bh * r - ga * (r - 1)) / 2
    for i, s in enumerate(L):
        s, hl = HL(s); a, b = tt(s); q, m = divmod(i, c)
        if 'num' in o: a = f'{i+1}. {a}'
        g.box(tb(a, b), x + m * (bw + ga), y0 + q * (bh + ga), bw, bh, 'focus' if hl else 'white', align='l', pad=.14, gap=3)

@d('chk')
def chk(g, L, o, x, y, w, h):
    n = len(L); c = int(o.get('c', 1)); r = math.ceil(n / c); bw = w / c; bh = min(h / r, .8); y0 = y + (h - bh * r) / 2
    for i, s in enumerate(L):
        m, q = divmod(i, r); xx = x + m * bw; yy = y0 + q * bh; g.shape(S.RECTANGLE, xx + .05, yy + bh / 2 - .11, .22, .22, 'white', LINE, 1.4); g.box(nl(s), xx + .36, yy, bw - .42, bh - .04, None, line=None, align='l', pad=.02)

@d('st')
def st(g, L, o, x, y, w, h):
    """Стікери: рядки 'e: текст > c: текст'; без > стрілок немає"""
    rows = []
    for s in L:
        arr = ' > ' in s; rows.append((arr, [re.match(r'([a-z]):\s*(.*)', q).groups() if re.match(r'([a-z]):\s*', q) else ('', q) for q in split(s, ' > ' if arr else ' | ')]))
    m = max(len(r[1]) for r in rows); ga = .3; sz = min((w - ga * (m - 1)) / m, (h - ga * (len(rows) - 1)) / len(rows) * 1.75, 2.15); sh = min(sz * .82, 1.35, (h - ga * (len(rows) - 1)) / len(rows)); y0 = y + (h - sh * len(rows) - ga * (len(rows) - 1)) / 2
    for i, (arr, r) in enumerate(rows):
        k = len(r); x0 = x + (w - sz * k - ga * (k - 1)) / 2 if 'left' not in o else x + (w - sz * m - ga * (m - 1)) / 2; yy = y0 + i * (sh + ga)
        for j, (c, t) in enumerate(r):
            xx = x0 + j * (sz + ga); a, b = tt(t)
            if c: g.box(tb(a, b) if b else nl(a), xx, yy, sz, sh, ST[c], pad=.06, mx=15)
            elif t: g.box(nl(t), xx, yy, sz, sh, None, line=None, mx=15)
            if arr and j < k - 1: g.line(xx + sz, yy + sh / 2, xx + sz + ga, yy + sh / 2)

@d('tree')
def tree(g, L, o, x, y, w, h):
    """Дерево за відступами; 'гілка>> Текст' підписує ребро; h = зліва направо"""
    N = []; stack = []
    for s in L:
        ind = (len(s) - len(s.lstrip())) // 2; t = s.strip(); e = ''
        if '>> ' in t: e, t = t.split('>> ', 1)
        nd = dict(t=t, e=e.strip(), k=[], d=ind); stack = stack[:ind]
        if stack: stack[-1]['k'].append(nd)
        stack.append(nd); N.append(nd)
    root = N[0]; dep = max(q['d'] for q in N) + 1; leaves = []
    def lv(q):
        if not q['k']: q['p'] = len(leaves); leaves.append(q)
        else:
            for c in q['k']: lv(c)
            q['p'] = (q['k'][0]['p'] + q['k'][-1]['p']) / 2
    lv(root); nL = len(leaves); hor = 'h' in o; lab = any(q['e'] for q in N)
    if hor:
        gx = .85 if lab else .45; bw = (w - gx * (dep - 1)) / dep; ry = h / nL; bh = min(ry - .12, 1.15)
        if 'widths' in o: ws = [float(v) for v in o['widths'].split('/')]; sm = sum(ws); BW = [(w - gx * (dep - 1)) * v / sm for v in ws]
        else: BW = [bw] * dep
        XS = [x + sum(BW[:i]) + gx * i for i in range(dep)]
        for q in N: q['x'], q['y'], q['w'], q['h'] = XS[q['d']], y + ry * (q['p'] + .5) - bh / 2, BW[q['d']], bh
        for q in N:
            if q['k'] and len(q['k']) > 1: q['h'] = min(bh * 1.35, ry * (q['k'][-1]['p'] - q['k'][0]['p'] + 1) - .12, 1.5); q['y'] = y + ry * (q['p'] + .5) - q['h'] / 2
    else:
        gy = .62 if lab else .42; bh = min((h - gy * (dep - 1)) / dep, 1.2); rx = w / nL; y0 = y + (h - bh * dep - gy * (dep - 1)) / 2
        for q in N: wd = min(rx * (1 if not q['k'] else len(q['k'])) - .14, 2.6 if q['k'] else 9); q['w'] = max(wd, min(2.6, w) if not q['d'] else 0); q['x'] = x + rx * (q['p'] + .5) - q['w'] / 2; q['h'] = bh; q['y'] = y0 + q['d'] * (bh + gy)
    for q in N:
        for c in q['k']:
            if hor:
                a = (q['x'] + q['w'], q['y'] + q['h'] / 2); b = (c['x'], c['y'] + c['h'] / 2); m = a[0] + .2
                g.poly([a, (m, a[1]), (m, b[1]), b], 'tri' if lab else None) if abs(a[1] - b[1]) > .01 else g.line(*a, *b, end='tri' if lab else None)
                if c['e']: g.label(c['e'], (m + b[0]) / 2 - .02, b[1] - (.0 if width(c['e'], 13) < .42 else .15), 13)
            else:
                a = (q['x'] + q['w'] / 2, q['y'] + q['h']); b = (c['x'] + c['w'] / 2, c['y']); m = a[1] + .18
                g.poly([a, (a[0], m), (b[0], m), b], 'tri' if lab else None) if abs(a[0] - b[0]) > .01 else g.line(*a, *b, end='tri' if lab else None)
                if c['e']: g.label(c['e'], b[0], (m + b[1]) / 2 - .02, 13)
    for q in N:
        t, hl = HL(q['t']); a, b = tt(t); qn_ = t.endswith('?')
        g.box((tb(a, b) if b or not lab else nl(a)), q['x'], q['y'], q['w'], q['h'], 'focus' if hl or qn_ or (not lab and q is root) else 'white', S.ROUNDED_RECTANGLE if qn_ else S.RECTANGLE, mx=15)

def gxauto(L, gx, C, w):
    pos = {}; need = gx
    for s in L:
        m = re.match(r'^(\w+)\s+([\d.]+)\s+([\d.]+)\s', s)
        if m and not re.match(r'^\w+\s+(<?-|\.\.|1-|\*-|<>)', s): pos[m.group(1)] = (float(m.group(2)), float(m.group(3)))
    for s in L:
        m = re.match(r'^(\w+)\s+[<\-.|>*1]+\s+(\w+)[^:]*:\s*(.*)$', s)
        if m and m.group(1) in pos and m.group(2) in pos and '~' not in s:
            a, b = pos[m.group(1)], pos[m.group(2)]
            if abs(a[1] - b[1]) < .3 and abs(a[0] - b[0]) <= 1.2: need = max(need, min(width(nl(m.group(3)), 13) + .3, 1.35))
    return min(need, (w - 1.25 * C) / max(C - 1, 1)) if C > 1 else need
@d('g')
def graph(g, L, o, x, y, w, h):
    """Вузли 'id c r [вид][*шир] Назва / рядок; рядок', ребра 'a -> b : підпис @0.4 ~ c,r'"""
    C, R = [float(v) for v in o['_'].split('x')]; nodes = {}; edges = []; gx = float(o.get('gx', .55)); gy = float(o.get('gy', .5)); gx = gxauto(L, gx, C, w) if 'gx' not in o else gx; cwid = (w - gx * (C - 1)) / C; chei = (h - gy * (R - 1)) / R; mxh = float(o.get('mh', 9))
    P = lambda c, r: (x + (c - 1) * (cwid + gx) + cwid / 2, y + (r - 1) * (chei + gy) + chei / 2)
    ops = r'(x>|<->|--\|>|-\|>|\.\.>|-->|->|<>-|--|1-\*|1-1|\*-\*)'
    for s in L:
        m = re.match(rf'^(\w+)\s+{ops}\s+(\w+)(.*)$', s)
        if m and m.group(1) in nodes: edges.append(m.groups()); continue
        m = re.match(r'^(\w+)\s+([\d.]+)\s+([\d.]+)\s+(?:\[(\w+)(?:\*([\d.]+))?(?:\s*x([\d.]+))?\]\s*)?(.*)$', s); assert m and not m.group(7).startswith('['), s
        i, c, r, k, sx, sy, t = m.groups(); c, r = float(c), float(r); k = k or 'box'; sx = float(sx or 1); sy = float(sy or 1); cx, cy = P(c, r)
        W, H = cwid * sx + gx * (sx - 1 if sx > 1 else 0), min(chei, mxh) * sy + gy * (sy - 1 if sy > 1 else 0)
        if k in ('start', 'end'): W = H = .3
        cx = min(max(cx, x + W / 2 - .03), x + w - W / 2 + .03); cy = min(max(cy, y + H / 2 - .03), y + h - H / 2 + .03)
        nodes[i] = dict(c=(cx, cy), w=W, h=H, k=k, t=t)
    def drawn(q):
        (cx, cy), W, H, k, t = q['c'], q['w'], q['h'], q['k'], q['t']; X, Y = cx - W / 2, cy - H / 2
        if k == 'start': g.shape(S.OVAL, X, Y, W, H, LINE, None); return
        if k == 'end': g.shape(S.OVAL, X, Y, W, H, 'white', LINE, 1.6); g.shape(S.OVAL, X + .07, Y + .07, W - .14, H - .14, LINE, None); return
        hl = k.endswith('F') and k != 'F' or k == 'F'; k0 = k[:-1] if hl and k != 'F' else ('box' if k == 'F' else k); fill = 'focus' if hl else 'white'
        if k0 in ('cls', 'er'):
            hd, *bd = split(t, ' / '); parts = [[nl(z) for z in split(b, ';') if z] for b in bd]; nm = nl(hd); nz = 14
            while nz > 11 and nlines(nm, nz, W - .14, 'b') > 90: nz -= .5
            hh = max(.36, height(nm, nz, W - .14, 0, 'b') + .1)
            if hh > 3: WARN.append(f'{g.sid}: назва класу не вміщується: {nm}'); hh = .4
            if nm.startswith('«'): hh = max(hh, .56)
            rows = sum(len(p) for p in parts); need = hh + sum(.12 + height(p, 13, W - .2, 1) for p in parts); H = min(H, max(need, .5)) if parts else min(H, max(hh + .1, .5)); Y = cy - H / 2; q['h'] = H
            g.shape(S.RECTANGLE, X, Y, W, H, 'white'); g.box(f'**{nm}**' if not nm.startswith('«') else [nm.split('» ')[0] + '»', '_' + nm.split('» ')[1] + '_'], X, Y, W, hh if parts else H, fill if hl or k0 == 'er' else 'panel', mx=nz, mn=11, gap=0); yy = Y + hh; rem = H - hh
            for j, p in enumerate(parts):
                ph = rem * (height(p, 13, W - .2, 1) + .12) / max(need - hh, .01); g.box(p, X, yy, W, ph, 'white', align='l', valign='m', pad=.1, mx=14, gap=1); yy += ph
            return
        if k0 == 'note': g.box(nl(t), X, Y, W, H, 'panel', S.FOLDED_CORNER, align='l', mx=14, line='mut', pad=.1); return
        if k0 == 'txt': g.box(nl(t), X, Y, W, H, None, line=None, mx=15); return
        if k0 == 'grp':
            a, b = tt(t); X -= .1; Y -= .06; W += .2; H += .12; s = g.shape(S.ROUNDED_RECTANGLE, X, Y, W, H, 'panel' if not hl else 'focus', LINE, 1.2, 'dash'); s.adjustments[0] = .04; g.text(f'**{a}**', X + .12, Y + .06, W - .24, .3, 14, 'title'); return
        if k0 in ('actor',):
            s = min(H * .62, .8); cy2 = Y + s * .5; g.shape(S.OVAL, cx - s * .16, Y, s * .32, s * .32, 'white', LINE, 1.4)
            for a in ((0, .32, 0, .68), (-.28, .44, .28, .44), (0, .68, -.24, 1), (0, .68, .24, 1)): g.line(cx + a[0] * s, Y + a[1] * s, cx + a[2] * s, Y + a[3] * s, None)
            g.box(nl(t), X, Y + s, W, H - s, None, line=None, valign='t', mx=14); return
        shp = dict(box=S.RECTANGLE, rnd=S.ROUNDED_RECTANGLE, ell=S.OVAL, db=S.CAN, hex=S.HEXAGON, dia=S.DIAMOND, dash=S.RECTANGLE, cloud=S.CLOUD).get(k0, S.RECTANGLE); a, b = tt(t)
        if k0 in ST: fill = ST[k0]
        g.box(tb(a, b), X, Y, W, H, fill, shp, mx=15, dash='dash' if k0 == 'dash' else None)
    for q in nodes.values():
        if q['k'].startswith('grp'): drawn(q)
    bodies = [q for q in nodes.values() if not q['k'].startswith('grp')]
    mark = len(g.g.shapes); LB = []
    for q in bodies: drawn(q)
    tx0 = g.text; lb0 = g.label
    def rec(b): LB.append((b.left / IN, b.top / IN, b.width / IN, b.height / IN, b.text_frame.text)); return b
    for a, op, b, rest in edges:
        A, B = nodes[a], nodes[b]; lab = ''; at = .5; wp = []; off = (0, 0)
        m = re.search(r'~\s*([\d., ]+)', rest)
        if m: wp = [P(*map(float, z.split(','))) for z in m.group(1).split()]; rest = rest[:m.start()] + rest[m.end():]
        m = re.search(r'@(-?[\d.]+)(?:,(-?[\d.]+),(-?[\d.]+))?', rest)
        if m: at = float(m.group(1)); off = (float(m.group(2) or 0), float(m.group(3) or 0)); rest = rest[:m.start()] + rest[m.end():]
        if ':' in rest: lab = nl(rest.split(':', 1)[1].strip())
        ov = lambda q: q['k'].rstrip('F') in ('ell', 'start', 'end', 'hex', 'cloud')
        def side(q, to):
            c = q['c']; hx, hy = q['w'] / 2, q['h'] / 2
            if not ov(q):  # пряма лінія, якщо проєкції перекриваються
                pass
            return clip(c, to, q['w'], q['h'], ov(q))
        ca, cb = A['c'], B['c']
        if not wp and not ov(A) and not ov(B):
            ox = (max(ca[0] - A['w'] / 2, cb[0] - B['w'] / 2), min(ca[0] + A['w'] / 2, cb[0] + B['w'] / 2)); oy = (max(ca[1] - A['h'] / 2, cb[1] - B['h'] / 2), min(ca[1] + A['h'] / 2, cb[1] + B['h'] / 2))
            if ox[1] - ox[0] > .25 and abs(ca[1] - cb[1]) > (A['h'] + B['h']) / 2: mx = sum(ox) / 2; sg = 1 if cb[1] > ca[1] else -1; pts = [(mx, ca[1] + sg * A['h'] / 2), (mx, cb[1] - sg * B['h'] / 2)]
            elif oy[1] - oy[0] > .2 and abs(ca[0] - cb[0]) > (A['w'] + B['w']) / 2: my = sum(oy) / 2; sg = 1 if cb[0] > ca[0] else -1; pts = [(ca[0] + sg * A['w'] / 2, my), (cb[0] - sg * B['w'] / 2, my)]
            else: pts = [side(A, cb), side(B, ca)]
        else: pts = [side(A, wp[0] if wp else cb)] + wp + [side(B, wp[-1] if wp else ca)]
        dash = 'dash' if op in ('-->', '--|>', '..>') else None; e, s0 = dict([('->', ('tri', None)), ('x>', ('tri', None)), ('-->', ('open', None)), ('..>', ('open', None)), ('--', (None, None)), ('<->', ('tri', 'tri')), ('<>-', (None, 'dia')), ('-|>', (None, None)), ('--|>', (None, None)), ('1-*', (None, None)), ('1-1', (None, None)), ('*-*', (None, None))])[op]
        if '|>' in op:  # порожній трикутник UML
            (px, py), (qx, qy) = pts[-2], pts[-1]; dl = math.hypot(qx - px, qy - py); ux, uy = (qx - px) / dl, (qy - py) / dl; bx, by = qx - ux * .2, qy - uy * .2
            g.poly([(qx, qy), (bx - uy * .11, by + ux * .11), (bx + uy * .11, by - ux * .11)], None, fill='white', close=True, lw=1.3); pts[-1] = (bx, by)
        rd = 'red' if op == 'x>' else LINE
        g.line(*pts[0], *pts[1], e, s0, dash, color=rd) if len(pts) == 2 else g.poly(pts, e, s0, dash, color=rd)
        if op == 'x>':
            mx_, my_ = (pts[0][0] + pts[1][0]) / 2, (pts[0][1] + pts[1][1]) / 2
            for sg in (-1, 1): g.line(mx_ - .1, my_ - .1 * sg, mx_ + .1, my_ + .1 * sg, None, color='red', lw=2)
        if op in ('1-*', '1-1', '*-*'):
            for (px, py), (qx, qy), many in ((pts[-2], pts[-1], op != '1-1'), (pts[1], pts[0], op == '*-*')):
                dl = math.hypot(qx - px, qy - py); ux, uy = (qx - px) / dl, (qy - py) / dl
                if many:
                    for sg in (-1, 1): g.line(qx - ux * .2, qy - uy * .2, qx - uy * .11 * sg, qy + ux * .11 * sg, None)
                else: c = (qx - ux * .16, qy - uy * .16); g.line(c[0] - uy * .1, c[1] + ux * .1, c[0] + uy * .1, c[1] - ux * .1, None)
        if lab:
            seg = [math.hypot(b_[0] - a_[0], b_[1] - a_[1]) for a_, b_ in zip(pts, pts[1:])]; T = sum(seg) * at; j = 0
            while j < len(seg) - 1 and T > seg[j]: T -= seg[j]; j += 1
            if op == 'x>': off = (off[0], off[1] - .1)
            k = T / seg[j] if seg[j] else 0; a_, b_ = pts[j], pts[j + 1]; lx, ly = a_[0] + (b_[0] - a_[0]) * k + off[0], a_[1] + (b_[1] - a_[1]) * k + off[1]
            if abs(a_[1] - b_[1]) < .02:
                ww = max(abs(a_[0] - b_[0]) - .12, .6); hh = height(lab, 13, ww, 0); hh = hh if hh < 3 else .5; w0 = min(width(lab, 13) + .06, ww) if hh < .3 else ww
                if hh > 3 or nlines(lab, 13, ww) > 90: rec(g.label(lab, lx, ly - .15, 13))
                else: rec(g.text(lab, lx - w0 / 2, ly - hh - .03, w0, hh, 13, align='c', valign='b'))
            elif abs(a_[0] - b_[0]) < .02 and 'cl' not in o: rec(g.label(lab, lx + .07, ly, 13, None, align='l', w=o.get('lw') and float(o['lw'])))
            else: rec(g.label(lab, lx, ly, 13))
        for (px, py), (qx, qy) in zip(pts, pts[1:]):
            for q in bodies:
                if q is A or q is B or q['k'] == 'txt': continue
                hx, hy = q['w'] / 2 - .06, q['h'] / 2 - .06
                if any(abs(px + (qx - px) * i / 40 - q['c'][0]) < hx and abs(py + (qy - py) * i / 40 - q['c'][1]) < hy for i in range(41)): WARN.append(f"{g.sid}: лінія {a}→{b} перетинає «{q['t'][:20]}»"); break
    for i, (lx, ly, lw_, lh, t) in enumerate(LB):
        for q in bodies:
            ox = min(lx + lw_, q['c'][0] + q['w'] / 2) - max(lx, q['c'][0] - q['w'] / 2); oy = min(ly + lh, q['c'][1] + q['h'] / 2) - max(ly, q['c'][1] - q['h'] / 2)
            if ox > .08 and oy > .06: WARN.append(f"{g.sid}: підпис «{t}» накриває «{q['t'][:20]}»")
        for (mx_, my_, mw, mh_, u) in LB[:i]:
            if min(lx + lw_, mx_ + mw) - max(lx, mx_) > .05 and min(ly + lh, my_ + mh_) - max(ly, my_) > .05: WARN.append(f'{g.sid}: підписи «{t}» і «{u}» накладаються')

@d('seq')
def seq(g, L, o, x, y, w, h):
    """Послідовність: _ = учасники через кому; 'A>B текст', 'A-->B', 'A>A', '| примітка', '== розділ'"""
    names = [nl(s) for s in split(o['_'], ',')]; n = len(names); sw = w / n; ids = {}; hh = .5 if all(nlines(nn.lstrip('*'), 14, sw - .2, 'b') == 1 for nn in names) else .68
    for i, nm in enumerate(names):
        nm, hl = HL(nm); ids[str(i + 1)] = i; cx = x + sw * (i + .5); g.line(cx, y + hh, cx, y + h, None, dash='dash', lw=1, color='mut'); g.box(f'**{nm}**', cx - sw / 2 + .08, y, sw - .16, hh, 'focus' if hl else 'white', mx=14)
    msgs = []
    for s in L:
        m = re.match(r'^(\d)(-->|->|x>|>)(\d)\s*(.*)$', s)
        msgs.append(('m',) + m.groups() if m else ('n', s))
    need = []
    for m in msgs:
        if m[0] == 'm':
            a, b = ids[m[1]], ids[m[3]]; span = abs(a - b) * sw - .3 if a != b else (sw * (1.45 if a < n - 1 else 1) - .5); need.append((nlines(nl(m[4]), 13, span) * 13 * LH / 72 + .2, span))
        else: need.append((.42 + (nlines(nl(m[1][1:].strip()), 13, w - .5) - 1) * .2, w))
    tot = sum(a for a, _ in need); av = h - hh - .22; ex = max(0, min((av - tot) / len(msgs), .22)); yy = y + hh + .12
    if tot > av + .02: WARN.append(f'{g.sid}: послідовність не вміщується {tot:.2f}>{av:.2f}')
    for m, (nh, span) in zip(msgs, need):
        if m[0] == 'n':
            t = nl(m[1][1:].strip()); red = m[1].startswith('!'); g.box(t, x + .08, yy + ex / 2, w - .16, nh - .06, 'panel' if not red else 'F6D9D3', mx=13, line='mut' if not red else 'red', gap=0); yy += nh + ex; continue
        a, b = ids[m[1]], ids[m[3]]; xa, xb = x + sw * (a + .5), x + sw * (b + .5); t = nl(m[4]); th = nh - .16; ly = yy + ex / 2 + th
        dsh = 'dash' if m[2] == '-->' else None
        if a == b:
            if a == n - 1 and n > 1:
                g.poly([(xa, yy + ex / 2 + .06), (xa - .3, yy + ex / 2 + .06), (xa - .3, ly + .04), (xa, ly + .04)]); g.text(t, xa - .36 - (sw - .5), yy + ex / 2, sw - .5, th + .06, 13, align='r', valign='m'); yy += nh + ex; continue
            g.poly([(xa, yy + ex / 2 + .06), (xa + .3, yy + ex / 2 + .06), (xa + .3, ly + .04), (xa, ly + .04)]); g.text(t, xa + .38, yy + ex / 2, span, th + .06, 13, valign='m')
        else:
            g.text(t, min(xa, xb) + .15, yy + ex / 2, span, th, 13, align='c', valign='b', fill='panel' if abs(a - b) > 1 else None)
            g.line(xa, ly + .02, xb, ly + .02, 'tri', None, dsh, color='red' if m[2] == 'x>' else LINE)
        yy += nh + ex

@d('hex')
def hexa(g, L, o, x, y, w, h):
    """перший рядок = ядро; далі 'l: Адаптер | порт' ліворуч, 'r: ...' праворуч"""
    a, b = tt(L[0]); hw = w * .34; hx = x + w / 2 - hw / 2; hh = min(h * .82, 3.8); hy = y + (h - hh) / 2; g.shape(S.HEXAGON, hx, hy, hw, hh, 'focus', LINE, 1.6).adjustments[0] = .22
    g.box(tb(a, b), hx + hw * .2, hy + hh * .25, hw * .6, hh * .5, None, line=None)
    for sd in 'lr':
        it = [s[2:].strip() for s in L[1:] if s.startswith(sd + ':')]; n = len(it); rh = h / n; bw = w * .23
        for i, s in enumerate(it):
            ad, po = (split(s, '|') + [''])[:2]; yy = y + rh * (i + .5); bx = x if sd == 'l' else x + w - bw; g.box(tb(*tt(ad)), bx, yy - min(rh * .42, .5), bw, min(rh * .84, 1.0), 'white')
            e = hx + hw * .085 if sd == 'l' else hx + hw * .915; py = min(max(yy, hy + hh * .16), hy + hh * .84); s_ = bx + bw if sd == 'l' else bx
            if 'dep' in o: g.line(s_, yy, e, py)
            else: g.line(s_, yy, e, py) if sd == 'l' else g.line(e, py, s_, yy)
            g.shape(S.OVAL, e - .1, py - .1, .2, .2, 'navy', None)
            if po: g.label(po, (s_ + e) / 2, (yy + py) / 2 - .19, 13)

@d('bars')
def bars(g, L, o, x, y, w, h):
    """'Назва | частка0-1:підпис; ...' горизонтальні стовпці з якісними частинами"""
    n = len(L); lw_ = float(o.get('k', 1.7)); rh = min(h / n, 1.1); y0 = y + (h - rh * n) / 2
    for i, s in enumerate(L):
        nm, rest = split(s, '|')[:2]; yy = y0 + i * rh; g.box(f'**{nl(nm)}**', x, yy, lw_ - .1, rh, None, line=None, align='l', pad=.02); xx = x + lw_
        for it in split(rest, ';'):
            v, t = it.split(' ', 1); t, hl = HL(t); ww = (w - lw_) * float(v); g.box(nl(t), xx, yy + rh * .14, ww, rh * .72, 'focus' if hl else 'white', mx=14, pad=.04); xx += ww

TOK = {
 'cs': r'(//.*$)|(\$?@?"(?:[^"\\]|\\.)*")|\b(public|private|internal|protected|static|readonly|class|interface|enum|async|await|var|new|return|if|else|is|not|null|out|using|void|int|long|string|bool|decimal|double|this|switch|true|false|catch|try|throw|params|object|record|struct|sealed|closed|union|abstract|override|virtual|where|get|set|init|foreach|for|in|while|namespace|partial|required|when|base|default|and|or|with|const|event|yield|file)\b',
 'xml': r'(<!--.*?-->)|("[^"]*")|(</?[\w:.]+|/?>)',
 'sql': r'(--.*$)|(\'[^\']*\')|\b(SELECT|FROM|WHERE|JOIN|LEFT|INNER|ON|GROUP|BY|ORDER|INSERT|INTO|VALUES|UPDATE|SET|DELETE|CREATE|TABLE|INDEX|UNIQUE|PRIMARY|KEY|FOREIGN|REFERENCES|NOT|NULL|AND|OR|AS|CHECK|BEGIN|COMMIT|ROLLBACK|EXPLAIN|QUERY|PLAN|HAVING|LIMIT|VACUUM|COUNT|SUM|IN|IS|STRICT|TEXT|INTEGER|REAL|PRAGMA|ALTER|ADD|COLUMN|DROP|LIKE)\b',
 'yaml': r'(#.*$)|("[^"]*"|\'[^\']*\')|^(\s*-?\s*[\w.-]+:)', 'txt': r'(\x00)|(\x00)|(\x00)'}
def codeh(L, z): return len(L) * z * 1.2 / 72
def codez(L, w, h, title):
    z = 16; mxl = max(len(s.lstrip('»')) for s in L); h -= .38 if title else 0
    while z >= 12 and (mxl * MW * z / 72 > w - .3 or codeh(L, z) > h - .2): z -= .5
    return max(z, 12)
def codebox(g, L, lang, x, y, w, h, title=None, mx=16, mn=12):
    mk = [];
    for i, s in enumerate(L):
        if s.startswith('»'): mk.append(i); L[i] = s[1:]
    y0 = y
    if title: g.box(f'**{title}**', x, y, w, .38, 'focus', align='l', pad=.14, mx=15); y0 += .38; h -= .38
    z = mx; mxl = max(len(s) for s in L)
    while z >= mn and (mxl * MW * z / 72 > w - .3 or codeh(L, z) > h - .2): z -= .5
    if z < mn: WARN.append(f'{g.sid}: код не вміщується ({mxl} симв., {len(L)} рядків у {w:.1f}x{h:.1f})'); z = mn
    H = codeh(L, z) + .26 if title is None or True else h; H = min(max(H, .8), h)
    g.shape(S.RECTANGLE, x, y0, w, H, 'F7FAFD', 'accent' if False else 'B4C4D8', .75, name='Тло коду'); lh = z * 1.2 / 72; ty = y0 + (H - codeh(L, z)) / 2
    for i in mk: g.shape(S.RECTANGLE, x + .02, ty + i * lh, w - .04, lh, 'focus', None, name='Виділення')
    b = g.g.shapes.add_textbox(E(x + .15), E(ty), E(w - .2), E(codeh(L, z))); tf = b.text_frame; tf.word_wrap = True; tf.margin_left = tf.margin_right = tf.margin_top = tf.margin_bottom = 0; b.name = 'Код'
    for i, s in enumerate(L):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph(); p.line_spacing = Pt(z * 1.2); j = 0
        def rn(t, c, bold=False):
            if not t: return
            r = p.add_run(); r.text = t; r.font.size = Pt(z); r.font.name = MONO; r.font.bold = bold or None; setcol(r.font.color, c); r._r.get_or_add_rPr().set('lang', 'en-US')
        for m in re.finditer(TOK[lang], s):
            rn(s[j:m.start()], 'text'); a, bb, c = m.group(1), m.group(2), m.group(3); rn(m.group(0), 'mut' if a else 'green' if bb else 'title', bool(c)); j = m.end()
        rn(s[j:], 'text')
    return y0 + H
@d('code')
def code(g, L, o, x, y, w, h):
    lang = o.get('l', 'cs'); blocks = []; cur = [None, []]
    for s in L:
        m = re.match(r'^## (.*)$', s)
        if m:
            if cur[1]: blocks.append(cur)
            cur = [m.group(1), []]
        else: cur[1].append(s)
    blocks.append(cur); blocks = [(t, trim(c)) for t, c in blocks if trim(c)]; n = len(blocks)
    if 'v' in o:
        tot = sum(len(c) + 2.2 for _, c in blocks); yy = y; H_ = [(h - .15 * (n - 1)) * (len(c) + 2.2) / tot for t, c in blocks]; zz = min(codez(c, w, hh, t) for (t, c), hh in zip(blocks, H_))
        for (t, c), hh in zip(blocks, H_): e = codebox(g, c, lang, x, yy, w, hh, t, zz); yy = e + .15
    else:
        ws = [float(v) for v in o['w'].split('/')] if 'w' in o else [1] * n; sm = sum(ws); xx = x; W = w - .2 * (n - 1); zz = min(codez(c, W * k / sm, h, t) for (t, c), k in zip(blocks, ws)) if n < 4 else 16
        for (t, c), k in zip(blocks, ws): codebox(g, c, lang, xx, y, W * k / sm, h, t, zz); xx += W * k / sm + .2
def trim(c):
    while c and not c[0].strip(): c = c[1:]
    while c and not c[-1].strip(): c = c[:-1]
    return c
def raw_table(slide, L, o, x, y, w, h, name):
    rows = [[nl(c) for c in split(s.strip().strip('|'), '|')] for s in L]; n = len(rows[0]); assert all(len(r) == n for r in rows), (name, [r for r in rows if len(r) != n]); ws = [float(v) for v in o['w'].split('/')] if 'w' in o else [1] * n; sm = sum(ws); W = [w * v / sm for v in ws]
    fb = lambda i, j: 'b' if i == 0 or (j == 0 and 'nb' not in o) else 'r'
    lw = lambda c, b: max([width(q, 14, b) for q in re.sub(r'\*\*', '', c).replace('\n', ' ').split() if q] or [0]) if '`' not in c else max([len(q.replace('`', '')) * MW * 14 / 72 for q in c.split()] or [0])
    mnw = [min(max(lw(r[j], 'b' if fb(i, j) == 'b' or '**' in r[j] else 'r') for i, r in enumerate(rows)) + .23, w * .45) for j in range(n)]
    for _ in range(4):
        lack = sum(max(0, m - v) for m, v in zip(mnw, W))
        if lack < .01: break
        free = [max(0, v - m) for m, v in zip(mnw, W)]; F_ = sum(free) or 1; W = [m if v < m else v - f / F_ * lack for m, v, f in zip(mnw, W, free)]
    def rh(r, z, b='r'): return max(height(c, z, cw_ - .2, 0, 'b' if b == 'b' or (j == 0 and 'nb' not in o) else 'r') for j, (c, cw_) in enumerate(zip(r, W))) + .13
    z = 16
    while z >= 12 and sum(rh(r, z, 'b' if i == 0 else 'r') for i, r in enumerate(rows)) > h: z -= .5
    if z < 12: WARN.append(f'{name}: таблиця не вміщується'); z = 12
    H = [rh(r, z, 'b' if i == 0 else 'r') for i, r in enumerate(rows)]; ex = min((h - sum(H)) / len(rows), .22) if sum(H) < h else 0; H = [v + ex for v in H]
    gf = slide.shapes.add_table(len(rows), n, E(x), E(y), E(w), E(sum(H))); gf.name = name; gf._element.nvGraphicFramePr.cNvPr.set('descr', name); t = gf.table
    tp = t._tbl.tblPr; [tp.remove(c) for c in list(tp)]; tp.set('bandRow', '0')
    for i, v in enumerate(W): t.columns[i].width = E(v)
    for i, r in enumerate(rows):
        t.rows[i].height = E(H[i])
        for j, c in enumerate(r):
            ce = t.cell(i, j); ce.margin_left = ce.margin_right = E(.1); ce.margin_top = ce.margin_bottom = E(.04); ce.fill.solid(); setcol(ce.fill.fore_color, 'focus' if i == 0 else ('white' if i % 2 else 'panel'))
            put(ce.text_frame, c, z, 'text', 'l', 'm', 'b' if i == 0 or (j == 0 and 'nb' not in o) else 'r', 0); ce.vertical_anchor = MSO_ANCHOR.MIDDLE; ce.margin_left = ce.margin_right = E(.1); ce.margin_top = ce.margin_bottom = E(.04)
            pr = ce._tc.get_or_add_tcPr()
            for k, tag in enumerate(('a:lnL', 'a:lnR', 'a:lnT', 'a:lnB')):
                l = etree.Element(qn(tag)); 
                if k < 2: l.set('w', '0'); etree.SubElement(l, qn('a:noFill'))
                else: l.set('w', '9525'); sf = etree.SubElement(l, qn('a:solidFill')); etree.SubElement(sf, qn('a:srgbClr')).set('val', 'B4C4D8')
                pr.insert(k, l)
    return sum(H)

@d('ui')
def ui(g, L, o, x, y, w, h):
    """Ескізи екранів. '# Назва [dark] [*шир]'; h заголовок; t/T текст/жирний; m дрібний; f Підпис: значення [!помилка]; b/B кнопка/головна; r рядок | праворуч; i рисунок; s заглушка; . пропуск; n вкладка; *вкладка; c по центру; e червоне"""
    S_ = []
    for s in L:
        if s.startswith('# '):
            m = re.match(r'# (.*?)(\s+dark)?(?:\s+\*([\d.]+))?$', s); S_.append(dict(t=m.group(1), dark=bool(m.group(2)), k=float(m.group(3) or 1), L=[]))
        else: S_[-1]['L'].append(s)
    n = len(S_); ga = float(o.get('gx', .35)); mxw = float(o.get('pw', 2.6)); tot = sum(q['k'] for q in S_); u = min((w - ga * (n - 1)) / tot, mxw); x0 = x + (w - u * tot - ga * (n - 1)) / 2; ch = .34; H = min(h - ch, float(o.get('ph', 9))); Y0 = y + (h - ch - H) / 2
    RH = dict(h=.44, t=.0, T=.0, m=.0, c=.0, e=.0, f=.66, b=.4, B=.4, r=.42, i=.8, s=.2)
    for q in S_:
        W = u * q['k']; D_ = q['dark']; bg, fg, pn, ln_, mu = ('1D2A3A', 'F2F5F9', '2C3D52', '8FA3BA', 'B9C6D6') if D_ else ('white', 'text', 'panel', LINE, 'mut')
        s = g.shape(S.ROUNDED_RECTANGLE, x0, Y0, W, H, bg, LINE, 1.6, name=q['t']); s.adjustments[0] = .05 / min(W, H) * 2.4
        X, ww = x0 + .12, W - .24; yy = Y0 + .12; bot = Y0 + H - .1; tabs = [z for z in q['L'] if z.startswith('n ')]
        if tabs:
            T_ = split(tabs[0][2:], ';'); tw2 = ww / len(T_); bot -= .42; g.line(X, bot + .04, X + ww, bot + .04, None, lw=1, color=ln_)
            for j, z in enumerate(T_):
                z, hl = HL(z); zz = fit(z, tw2, .36, 13, 9, 0) or 9; g.box(z if not hl else f'**{z}**', X + j * tw2, bot + .08, tw2, .36, None, line=None, mx=13, mn=9, pad=.01, color=fg)
        rt = [z[2:] for z in q['L'] if z.startswith('/ ')]; lt = [z for z in q['L'] if not z.startswith('/ ')]; y00 = yy; panes = [(X, ww, lt)] if not rt else [(X, ww * .42, lt), (X + ww * .46, ww * .54, rt)]
        if rt: g.line(X + ww * .44, Y0 + .1, X + ww * .44, Y0 + H - .1, None, lw=1, color=ln_)
        for X, ww, Z_ in panes:
            yy = y00
            for z in Z_:
                if z.startswith('n '): continue
                k, _, t = z.partition(' ')
                if k == '.': yy += float(t or .15); continue
                if k in 'tTmce':
                    sz = 13 if k in 'tce' else (16 if k == 'T' else 11); sz = min(sz, 13 if W < 1.9 else 16); t2 = f'**{t}**' if k == 'T' else t; hh = height(t2, sz, ww - .02, 0) + .06
                    if hh > 3: WARN.append(f'{g.sid}: ескіз: задовге слово «{t}»'); hh = .3
                    g.text(t2, X, yy, ww, hh, sz, 'red' if k == 'e' and not D_ else ('F0A8A8' if k == 'e' else (mu if k == 'm' else fg)), 'c' if k == 'c' else 'l'); yy += hh + .04
                elif k == 'h':
                    g.box(f'**{t}**', X, yy, ww, .4, pn if D_ else 'focus', line=None, mx=15, mn=11, align='l', pad=.1, color=fg); yy += .5
                elif k == 'f':
                    t, _, er = t.partition(' !'); a, b = tt(t); g.text(a, X, yy, ww, .24, 11, mu); yy += .23; g.box(b or ' ', X, yy, ww, .36, pn if D_ else 'white', S.RECTANGLE, mx=13, mn=10, align='l', pad=.08, color=fg, line='red' if er else ln_, lw=1.6 if er else 1); yy += .39
                    if er: hh = height(er, 11, ww, 0) + .02; g.text(er, X, yy, ww, hh, 11, 'red' if not D_ else 'F0A8A8'); yy += hh
                    yy += .06
                elif k in 'bB':
                    g.box(f'**{t}**', X, yy, ww, .38, 'navy' if k == 'B' and not D_ else ('8FB4E3' if k == 'B' else bg), S.ROUNDED_RECTANGLE, mx=13, mn=10, line=ln_, color=('white' if not D_ else '14202E') if k == 'B' else fg); yy += .47
                elif k == 'r':
                    t, hl = HL(t); a, _, b = t.partition(' | '); hh = .4
                    if hl: g.shape(S.RECTANGLE, X, yy, ww, hh, pn if D_ else 'focus', None)
                    rw = width(b, 12) + .1 if b else 0; g.box(nl(a), X, yy, ww - rw, hh, None, line=None, mx=13, mn=10, align='l', pad=.05, color=fg)
                    if b: g.box(b, X + ww - rw, yy, rw, hh, None, line=None, mx=12, mn=10, align='r', pad=.03, color=mu)
                    yy += hh; g.line(X, yy, X + ww, yy, None, lw=.5, color='mut'); yy += .04
                elif k == 'i':
                    hh = float(t.split()[0]) if t and re.match(r'[\d.]+', t) else .7; g.shape(S.RECTANGLE, X, yy, ww, hh, pn, ln_, .75); g.line(X, yy, X + ww, yy + hh, None, lw=.5, color=ln_); g.line(X, yy + hh, X + ww, yy, None, lw=.5, color=ln_); yy += hh + .08
                elif k == 's': g.shape(S.RECTANGLE, X, yy, ww * float(t or 1), .16, pn if D_ else 'focus', None); yy += .26
                else: raise ValueError(z)
            if yy > bot + .06: WARN.append(f'{g.sid}: ескіз «{q["t"]}» не вміщується на {yy - bot:.2f}')
        g.text(f'**{q["t"]}**', x0 - ga / 2, Y0 + H + .05, W + ga, .28, 13, 'text', 'c'); x0 += W + ga
