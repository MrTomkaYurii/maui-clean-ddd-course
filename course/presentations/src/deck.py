import sys, re, os, copy, uuid
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit
from kit import *
X, W, TOP, BOT = .6, 12.13, 1.42, 6.85
def opts(s):
    o = {}
    for m in re.finditer(r'(\w+)=("([^"]*)"|\S+)|(\S+)', s):
        if m.group(1): o[m.group(1)] = m.group(3) if m.group(3) is not None else m.group(2)
        else: o[m.group(4)] = True
    return o
def parse(path):
    K = dict(secs=[], res=[], final=[], src=[], map=None, goal='', title=''); cur = None; mode = None; sec = None
    raw = open(path, encoding='utf-8').read().split('\n'); i = 0
    def diagram(i):
        m = re.match(r'^@(\w+)\s*(.*)$', raw[i]); ty = m.group(1); rest = m.group(2); L = []; i += 1
        if ty in ('code', 'shot'):
            while raw[i].strip() != '@end': L.append(raw[i].rstrip()); i += 1
            i += 1
        else:
            while i < len(raw) and raw[i].strip() and not raw[i].startswith('> ') and not raw[i].startswith('~ '): L.append(raw[i].rstrip()); i += 1
        if ty in ('img', 'shot'): o = opts(rest.partition(' ')[2]); o['_'] = rest.split(' ')[0]
        elif ty in ('g', 'seq'): a, _, b = (rest.partition(' ; ')); o = opts(b); o['_'] = a.strip()
        else: o = opts(rest)
        return dict(t=ty, o=o, L=L), i
    while i < len(raw):
        s = raw[i].rstrip()
        if s.startswith('@'): dg, i = diagram(i); (cur if mode == 's' else K).__setitem__('dg' if mode == 's' else 'map', dg); continue
        i += 1
        if not s.strip(): continue
        if s.startswith('# '): K['title'] = s[2:]; mode = None
        elif s.startswith('#goal '): K['goal'] = s[6:]
        elif s == '#res': mode = 'res'
        elif s == '#map': mode = 'map'
        elif s.startswith('#sec '): p = [q.strip() for q in s[5:].split('||')]; sec = dict(name=p[0], q=p[1], ref=p[2], slides=[], sum=[], ask=[]); K['secs'].append(sec); mode = None
        elif s == '#sum': mode = 'sum'
        elif s == '#final': mode = 'final'; K['ask'] = []
        elif s == '#src': mode = 'src'
        elif s.startswith('= '): cur = dict(title=s[2:].strip(), d=[], p=[], x=[], n='', dg=None, cap=''); sec['slides'].append(cur); mode = 's'
        elif mode == 's':
            if s.startswith('! '): cur['d'].append([q.strip() for q in s[2:].split('|', 2)])
            elif s.startswith('~ '): cur['n'] = s[2:]
            elif s.startswith('§ '): cur['x'].append(s[2:])
            elif s.startswith('> '): cur['cap'] = s[2:]
            else: cur['p'].append(nl(s))
        elif mode == 'res': K['res'].append(s)
        elif mode == 'map': K['mapcap'] = s[2:]
        elif mode in ('sum', 'final'):
            if s.startswith('§ '): sec.setdefault('err', []).append(s[2:])
            elif s.startswith('? '): (sec if mode == 'sum' else K)['ask'].append(s[2:])
            else: (sec['sum'] if mode == 'sum' else K['final']).append(s)
        elif mode == 'src': K['src'].append(s)
    return K
ROOT = os.path.dirname(os.path.abspath(__file__))
def picture(path):
    """Рисунок лекції: шлях від теки course, для слайда зменшений"""
    from PIL import Image
    src = os.path.join(ROOT, '..', '..', path); im = Image.open(src); w, h = im.size
    k = min(1, 1800 / w, 1400 / h); os.makedirs(os.path.join(ROOT, 'out', 'img'), exist_ok=True)
    if im.mode in ('RGBA', 'LA', 'P'): a = im.convert('RGBA'); im = Image.new('RGB', a.size, 'white'); im.paste(a, mask=a.split()[3])
    im = im.convert('RGB')
    if k < 1: im = im.resize((int(w * k), int(h * k)), Image.LANCZOS)
    dst = os.path.join(ROOT, 'out', 'img', path.replace('/', '_')); im.quantize(256, dither=0).save(dst, optimize=True); return dst, w / h
@functools.lru_cache(None)
def pic(p): return picture(p)
class Deck:
    def __init__(self, n, K):
        self.n = n; self.K = K; self.p = Presentation(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'base.pptx'))
        ids = self.p.slides._sldIdLst
        for sid in list(ids): self.p.part.drop_rel(sid.rId); ids.remove(sid)
        for l in self.p.slide_layouts:
            for ph in l.placeholders:
                b = ph._element.txBody.find(qn('a:bodyPr'))
                for k in ('lIns', 'rIns', 'tIns', 'bIns'): b.set(k, '0')
        self.lay = {l.name: l for l in self.p.slide_layouts}; self.c = dict(f=0, t=0, l=0); self.sections = []; self.terms = []
        self.p.core_properties.title = f'Лекція {n}. {K["title"]}'; self.p.core_properties.author = 'Технології .NET розробки мобільних аплікацій'; self.p.core_properties.language = 'uk-UA'; self.p.core_properties.last_modified_by = 'Технології .NET розробки мобільних аплікацій'
    def sec(self, name): self.sections.append([name, []])
    def slide(self, lay, kicker, title, note=''):
        title = title.replace('`', '')
        s = self.p.slides.add_slide(self.lay[lay]); self.sections[-1][1].append(s.slide_id); self.no = len(self.p.slides)
        for ph in s.placeholders:
            if ph.placeholder_format.idx == 100: ph.text_frame.text = title; ph.name = 'Заголовок'; tt_ = ph
            else: ph.text_frame.text = kicker; ph.name = 'Розділ'
        if lay == 'Зміст':
            z = 28
            while width(title, z, 'b') > 12.0 and z > 22: z -= 1
            if z < 28: tt_.text_frame.paragraphs[0].runs[0].font.size = Pt(z)
            if width(title, z, 'b') > 12.0: WARN.append(f'довгий заголовок: {title}')
        c = 'mut'
        if lay != 'Титул':
            b = s.shapes.add_textbox(E(X), E(7.05), E(10), E(.26)); put(b.text_frame, f'Лекція {self.n}. {self.K["title"]}', 11, c); b.name = 'Нижній колонтитул'
        b = s.shapes.add_textbox(E(11.7), E(7.05), E(1.03), E(.26)); tf = b.text_frame; tf.margin_left = tf.margin_right = tf.margin_top = tf.margin_bottom = 0; b.name = 'Номер слайда'
        p = tf.paragraphs[0]; p.alignment = PP_ALIGN.RIGHT; f = etree.SubElement(p._p, qn('a:fld')); f.set('id', '{' + str(uuid.uuid5(uuid.NAMESPACE_OID, f'{self.n}-{self.no}')).upper() + '}'); f.set('type', 'slidenum')
        r = etree.SubElement(f, qn('a:rPr')); r.set('lang', 'uk-UA'); r.set('sz', '1200'); sf = etree.SubElement(r, qn('a:solidFill')); etree.SubElement(sf, qn('a:srgbClr')).set('val', '43546A'); etree.SubElement(f, qn('a:t')).text = str(self.no)
        if note: s.notes_slide.notes_text_frame.text = note
        return s
    def txt(self, s, t, x, y, w, h, size=16, color='text', name='Текст', **k):
        b = s.shapes.add_textbox(E(x), E(y), E(w), E(h)); put(b.text_frame, t, size, color, **k); b.name = name; return b
    def rect(self, s, x, y, w, h, fill, name='Тло'):
        r = s.shapes.add_shape(S.RECTANGLE, E(x), E(y), E(w), E(h)); st = r._element.find(qn('p:style')); r._element.remove(st); r.fill.solid(); setcol(r.fill.fore_color, fill); r.line.fill.background(); r.name = name; return r
    def dfn(self, s, ds, x, y, w, z):
        for t, en, tx in ds:
            pr = [f'**{t}**' + (f' _({en})_' if en else ''), tx]; h = height(pr, z, w - .4, 3) + .28; self.rect(s, x, y, w, h, 'focus', 'Тло означення'); self.txt(s, pr, x + .2, y + .14, w - .4, h - .28, z, name=f'Означення: {t}', gap=3); y += h + .16
        return y
    def dfh(self, ds, w, z): return sum(height([f'**{t}** _({en})_', tx], z, w - .4, 3) + .28 + .16 for t, en, tx in ds)
    def draw(self, s, dg, cap, x, y, w, h):
        ty = dg['t']; kind = 't' if ty == 't' else 'l' if ty == 'code' else 'f'; self.c[kind] += 1; full = {'t': 'Таблиця', 'l': 'Лістинг', 'f': 'Рисунок'}[kind] + f' {self.n}.{self.c[kind]} — {cap}'
        ch = height(full, 13, w, 0) + .06
        if ty == 'shot':  # код і знімок екрана, який він дає
            f, a = dg['pic']; hh = h - ch - .04; g = G(s, full); L = trim(list(dg['L'])); lang = dg['o'].get('l', 'xml')
            if a < 1.25:
                pw = min(hh * a, w - .2 - (max(len(v) for v in L) * MW * 12 / 72 + .34)); cw_ = w - pw - .2; codebox(g, L, lang, x, y, cw_, hh); px, py = x + cw_ + .2 + (w - cw_ - .2 - pw) / 2, y; hh = max(pw / a, 0)
            else:
                need = codeh(L, 13) + .3; pw = min(w, max(hh * .4, min(hh * .62, hh - need - .15)) * a); ph = pw / a; room = hh - ph - .15; z = codez(L, w, room, None); ye = codebox(g, L, lang, x, y, w, room, None, z); left = y + hh - ye - .15; pw = min(w, left * a); px, py = x + (w - pw) / 2, ye + .15; hh = py + pw / a - y
            self.txt(s, full, x, y + hh + .08, w, ch, 13, 'mut', 'Підпис', align='c'); self.rect(s, px - .03, py - .03, pw + .06, pw / a + .06, 'B4C4D8', 'Рамка знімка'); p = s.shapes.add_picture(f, E(px), E(py), E(pw)); p.name = 'Знімок екрана'; p._element.nvPicPr.cNvPr.set('descr', cap)
        elif ty == 'img':
            f, a = dg['pic']; hh = h - ch - .04; self.rect(s, x, y, w, hh, 'white', 'Тло рисунка'); self.txt(s, full, x, y + h - ch + .02, w, ch, 13, 'mut', 'Підпис', align='c')
            iw = w - .2; ih = hh - .2; pw = min(iw, ih * a); p = s.shapes.add_picture(f, E(x + (w - pw) / 2), E(y + (hh - pw / a) / 2), E(pw)); p.name = 'Рисунок'; p._element.nvPicPr.cNvPr.set('descr', cap)
        elif kind == 'f':
            self.rect(s, x, y, w, h - ch - .04, 'panel', 'Тло схеми'); self.txt(s, full, x, y + h - ch + .02, w, ch, 13, 'mut', 'Підпис', align='c'); pd = .22; g = G(s, full); g.bx = (x, y, x + w, y + h - ch - .04); D[ty](g, dg['L'], dg['o'], x + pd, y + pd, w - 2 * pd, h - ch - .04 - 2 * pd)
        else:
            self.txt(s, full, x, y, w, ch, 13, 'mut', 'Підпис'); y += ch + .02; h -= ch + .02
            if ty == 't': raw_table(s, dg['L'], dg['o'], x, y, w, h, full)
            else: g = G(s, full); D['code'](g, dg['L'], dg['o'], x, y, w, h)
    def notes_fit(self, xs, w, h, cols=1):
        """Скільки абзаців конспекту вміщується: (кегль, стовпчики, висота)"""
        best = None
        for z in (14, 13.5, 13):
            take = [[] for _ in range(cols)]; cw_ = (w - .3 - .35 * (cols - 1)) / cols
            for t in xs:
                k = min(range(cols), key=lambda i: height(take[i], z, cw_, 4) if take[i] else 0); c = take[k] + ['- ' + t]
                if height(c, z, cw_, 4) + .5 <= h: take[k] = c
                elif not t.startswith('**Помилка'):
                    ps = re.split(r'(?<=[.!?»*])\s+(?=[А-ЯІЇЄҐ«*`_])', t)
                    for m in range(len(ps) - 1, 0, -1):
                        u = ' '.join(ps[:m]); c = take[k] + ['- ' + u]
                        if len(u) >= 90 and u[-1] in '.!?' and u.count('**') % 2 == 0 and height(c, z, cw_, 4) + .5 <= h: take[k] = c; break
            n = sum(len(t) for c in take for t in c)
            if n and (not best or n > best[0] * 1.12): best = (n, z, take, max(height(c, z, cw_, 4) if c else 0 for c in take) + .5, cw_)
        return best
    def notes(self, s, b, x, y, w, head='Конспект'):
        n, z, take, h, cw_ = b; self.rect(s, x, y, w, h, 'panel', 'Тло конспекту'); self.txt(s, f'**{head}**', x + .15, y + .09, 3, .22, 12, 'mut', 'Мітка конспекту')
        for k, c in enumerate(take):
            if c: self.txt(s, c, x + .15 + k * (cw_ + .35), y + .35, cw_, h - .45, z, gap=4, name='Конспект' + (f' {k+1}' if len(take) > 1 else ''))
    def content(self, kicker, q, ref):
        """Пробує розкладки від звичайної до щільної і лишає ту, де вмістилося найбільше тексту без нових попереджень"""
        tree = None; base = None; best = None; c0 = dict(self.c); note = (q['n'] + '\n\n' if q['n'] else '') + f'У конспекті: {ref}.'; s = self.slide('Зміст', kicker, q['title'], note); keep = len(s.shapes._spTree)
        for t in q['d']: self.terms.append(t)
        if not q['dg']: WARN.append('без схеми: ' + q['title']); return
        orig = copy.deepcopy(q['dg'])
        def attempt(v):
            self.took = []
            for e in list(s.shapes._spTree)[keep:]: s.shapes._spTree.remove(e)
            self.c = dict(c0); q['dg'] = copy.deepcopy(orig); n0 = len(WARN); got = self.body(s, q, v); w = WARN[n0:]; del WARN[n0:]; return got, w
        got, base = attempt(0); best = (got, 0, base); xs = q['x']
        if xs and base:  # конспект тіснить схему: порівнюємо з розкладкою без нього
            q['x'] = []; g0, w0 = attempt(0); q['x'] = xs
            if len(w0) < len(base): base = w0; best = (0, -1, w0)
        if q['x']:
            for v in range(1, 7):
                got, w = attempt(v)
                if len(w) <= len(base) and got > best[0] * 1.08: best = (got, v, w)
            if best[1] < 0: q['x'] = []; attempt(0); q['x'] = xs
            else: attempt(best[1])
            self.rest += [f'**{q["title"]}.** {t}' for t in q['x'] if not any(t.startswith(u[2:]) for u in self.took)]
        self.stat = getattr(self, 'stat', []) + [(self.no, q['title'], best[0], sum(map(len, q['x'])))]
        WARN.extend(f'[{self.no}] ' + w for w in best[2])
    def body(self, s, q, v):
        dg = q['dg']; got = 0; X_ = q['x']
        ty = dg['t']; o = dg['o']
        if ty == 'shot': dg['pic'] = pic(o.pop('_')); o['R'] = True; o.setdefault('tw', .33)
        if ty == 'img':
            dg['pic'] = pic(o.pop('_')); a = dg['pic'][1]
            if a > 1.95 and 'R' not in o: o['B'] = True; o.setdefault('dh', min(4.3, W / a))
            else: o.setdefault('tw', max(.3, min(.5, 1 - ((BOT - TOP - .3) * a + .5) / W)))
        wide = 'B' in o or ('R' not in o and (ty in ('st', 'tl', 'steps', 'lanes') or (ty == 'seq' and o['_'].count(',') >= 3) or (ty == 't' and dg['L'][0].count('|') >= 3) or (ty == 'code' and any(l.startswith('## ') for l in dg['L'][1:]) and 'v' not in o)))
        o.pop('B', None); o.pop('R', None); H = BOT - TOP
        if not wide:
            k = o.pop('tw', None); t0 = [float(k)] if k else ([.33, .36, .4] if ty == 'code' else [.4]); cap = .58 if ty in ('img', 'shot') else .46 if ty in ('code', 't') else .48; t1 = [min(t + .045 * v, max(cap, t)) for t in t0]
            if ty in ('img', 'shot'):  # знімок не меншає більш як на десяту частину
                a_ = dg['pic'][1]; dw = lambda t: min(W * (1 - t) - .15, (H - .3) * a_); t1 = [max([u for u in (t + .045 * i for i in range(v + 1)) if u <= max(cap, t) and dw(u) >= .9 * dw(t)] or [t]) for t in t0]
            t0 = t1
            for tk in t0:
                tw_ = W * tk - .15
                if self.dfh(q['d'], tw_, 16) + height(q['p'], 16, tw_, 8) <= H: break
            z = (15 if v == 5 else 14.5 if v == 6 else 16) if X_ else 18; z0 = min(z, 16)
            while z >= z0 - .5:
                hh = self.dfh(q['d'], tw_, z) + height(q['p'], z, tw_, 8)
                if hh <= H: break
                z -= .5
            if z < z0: WARN.append(f'{q["title"]}: текст завеликий ({hh:.2f} > {H:.2f})'); z = z0
            y = self.dfn(s, q['d'], X, TOP, tw_, z)
            
            if q['p']: hp = height(q['p'], z, tw_, 8); self.txt(s, q['p'], X, y, tw_, hp if X_ else BOT - y, z, gap=8); y += hp + .16
            b = self.notes_fit(X_, tw_, BOT - y) if X_ else None
            if b: self.notes(s, b, X, BOT - b[3], tw_) if BOT - y - b[3] < .3 else self.notes(s, b, X, y, tw_); got = b[0]; self.took += sum(b[2], [])
            k0 = len(s.shapes._spTree); self.draw(s, dg, q['cap'], X + tw_ + .3, TOP, W - tw_ - .3, H)
            left = [t for t in X_ if not any(t.startswith(u[2:]) for u in self.took)]
            if left:
                new_ = list(s.shapes._spTree)[k0:]; y2 = max([(e.top + e.height) / 914400 for e in s.shapes if any(e._element is n for n in new_)] or [BOT]) + .2
                b = self.notes_fit(left, W - tw_ - .3, BOT - y2, 2 if len(left) > 1 else 1) if BOT - y2 > .9 else None
                if b: self.notes(s, b, X + tw_ + .3, y2, W - tw_ - .3, 'Конспект, продовження' if got else 'Конспект'); got += b[0]; self.took += sum(b[2], [])
        else:
            z = (15 if v == 5 else 14.5 if v == 6 else 16) if X_ else 17; need = float(o.pop('dh', 2.7)); ga = .4
            while True:
                if q['d'] and q['p']: wl = W * .46; cols = [('d', wl), ('p', W - wl - ga)]; hh = max(self.dfh(q['d'], wl, z) - .16, height(q['p'], z, W - wl - ga, 6))
                elif q['d']: hh = self.dfh(q['d'], W, z) - .16
                else:
                    cw2 = (W - ga) / 2; hs = [height(p, z, cw2, 0) + .08 for p in q['p']]
                    if len(q['p']) == 1: hh = height(q['p'], z, W, 0)
                    else:
                        best = min(range(1, len(hs)), key=lambda k: max(sum(hs[:k]), sum(hs[k:]))); hh = max(sum(hs[:best]), sum(hs[best:]))
                if H - hh - .22 >= need or z <= (16 if v < 5 else 14): break
                z -= .5
            if H - hh - .22 < 2.3: WARN.append(f'{q["title"]}: мало місця для схеми ({H - hh - .22:.2f})')
            if q['d'] and q['p']: self.dfn(s, q['d'], X, TOP, wl, z); self.txt(s, q['p'], X + wl + ga, TOP + .02, W - wl - ga, hh, z, gap=6)
            elif q['d']: self.dfn(s, q['d'], X, TOP, W, z)
            elif len(q['p']) == 1: self.txt(s, q['p'], X, TOP, W, hh, z)
            else: self.txt(s, q['p'][:best], X, TOP, cw2, hh, z, gap=6, name='Текст ліворуч'); self.txt(s, q['p'][best:], X + cw2 + ga, TOP, cw2, hh, z, gap=6, name='Текст праворуч')
            y = TOP + hh + .22; free = BOT - y; b = None
            if X_:
                dia = max(need * (.93 if ty == 'img' else 1), 2.3) if v >= 4 else max(need, 2.7) + (3 - v) * .3 if v else max(need, free * .75)
                b = max((r for c in ((2, 1, 3) if len(X_) > 1 else (1,)) if (r := self.notes_fit(X_, W, free - dia - .18, c))), key=lambda r: r[0], default=None)
            if b: free -= b[3] + .18; self.notes(s, b, X, BOT - b[3], W); got = b[0]; self.took += sum(b[2], [])
            self.draw(s, dg, q['cap'], X, y, W, free)
        return got
    def build(self, out):
        K = self.K; self.sec('Вступ'); names = [q['name'] for q in K['secs']]
        s = self.slide('Титул', f'Лекція {self.n}', K['title'], 'Спершу загальна теорія на простих прикладах, потім те саме в застосунку GymBooking. Повний текст, код і вправи є в конспекті лекції.'); self.txt(s, K['goal'], .9, 3.75, 11.2, 1.0, 20, 'text', 'Мета'); h_ = math.ceil(len(names) / 2); [self.txt(s, names[k * h_:(k + 1) * h_], .9 + k * 5.6, 5.3 - .1 * max(0, h_ - 4), 5.3, 1.1, 14, 'mut', 'Розділи', gap=2) for k in (0, 1)]; self.txt(s, 'Курс «Технології .NET розробки мобільних аплікацій»', .9, 6.75, 11, .3, 14, 'mut', 'Курс')
        s = self.slide('Зміст', 'Вступ', 'Результати навчання', 'Запитайте аудиторію, що з цього їм уже знайоме.'); n0 = len(WARN); g = G(s, 'Результати навчання'); D['cards'](g, K['res'], dict(c=2, num=True), X, TOP, W, BOT - TOP - .1)
        s = self.slide('Зміст', 'Вступ', 'Карта понять лекції', 'Поверніться до карти наприкінці: студенти мають пояснити кожен зв\'язок.'); self.draw(s, K['map'], K['mapcap'], X, TOP, W, BOT - TOP)
        s = self.slide('Зміст', 'Вступ', 'План лекції'); raw_table(s, ['Розділ | Головне запитання | Слайдів'] + [f'{q["name"]} | {q["q"]} | {len(q["slides"])}' for q in K['secs']], dict(w='4/7/1'), X, TOP, W, BOT - TOP, 'План лекції')
        for i, q in enumerate(K['secs']):
            self.sec(q['name']); kick = q['name']; s = self.slide('Розділ', f'Розділ {i+1} з {len(names)}', re.sub(r'^\d+\.\s*', '', q['name']), 'Поставте головне запитання розділу до пояснення й поверніться до нього на підсумку.')
            self.txt(s, 'Головне запитання', .9, 2.15, 4.6, .3, 15, 'mut', 'Мітка'); self.txt(s, q['q'], .9, 2.5, 4.6, 1.7, 24, 'title', 'Запитання'); T_ = [f'- **{t[0]}**' + (f' _({t[1]})_' if t[1] and t[1] != t[0] else '') for x in q['slides'] for t in x['d']]; fz = lambda L: next((v for v in (14, 13, 12) if height(L, v, 4.6, 3) <= 1.95), None) if L else None; zt = fz(T_); T_ = T_ if zt else [re.sub(r' _\(.*\)_$', '', t) for t in T_]; zt = fz(T_)
            while T_ and not zt: T_ = T_[:-1]; zt = fz(T_)
            T_ and (self.txt(s, 'Терміни розділу', .9, 4.2, 4.6, .3, 15, 'mut', 'Мітка термінів'), self.txt(s, T_, .9, 4.5, 4.7, 1.95, zt or 12, name='Терміни', gap=3)); tl_ = [re.sub(r'\bMicrosoft\.Extensions\.', '', x['title']) for x in q['slides']]; c2 = len(tl_) > 13; m = math.ceil(len(tl_) / (2 if c2 else 1)); cwx = 3.35 if c2 else 6.9; z = 15
            while max(sum(nlines(t, z, cwx - .25) for t in tl_[:m]), sum(nlines(t, z, cwx - .25) for t in tl_[m:]) if c2 else 0) * z * LH / 72 + (m - 1) * 4 / 72 > 3.8 and z > 12: z -= .5
            self.txt(s, 'Теми', 5.9, 2.15, 6, .3, 15, 'mut', 'Мітка тем')
            for k in range(2 if c2 else 1): self.txt(s, ['- ' + t for t in tl_[k * m:(k + 1) * m]], 5.9 + k * 3.5, 2.5, cwx, 4.0, z, 'text', 'Теми', gap=4)
            bw = 11.5 / len(names)
            for j in range(len(names)): r = self.rect(s, .9 + j * bw, 6.55, bw - .08, .32, 'focus' if j == i else 'panel', f'Розділ {j+1}'); put(r.text_frame, str(j + 1), 13, 'title' if j == i else 'mut', 'c', 'm', 'b')
            self.rest = []
            for x in q['slides']: self.content(kick, x, q['ref'])
            s = self.slide('Зміст', kick, 'Підсумок розділу', 'Дайте хвилину на письмові відповіді, потім обговоріть у парах.'); lw_ = 7.1; z = fit(q['sum'], lw_, BOT - TOP - .5, 18, 15, 10); self.txt(s, '**Головне**', X, TOP, lw_, .35, 18, 'title', 'Мітка'); self.txt(s, q['sum'], X, TOP + .5, lw_, BOT - TOP - .5, z or 15, gap=10)
            y_ = TOP + .5 + height(q['sum'], z or 15, lw_, 10) + .25; seen = set(); tm = [f'**{t[0]}**: {t[2]}' for x in q['slides'] for t in x['d'] if not (t[0] in seen or seen.add(t[0]))]
            for L_, hd in ((q.get('err'), 'Типові помилки'), (self.rest, 'Додатково до слайдів'), (tm, 'Терміни')):
                b = self.notes_fit(L_, lw_, BOT - y_) if L_ and BOT - y_ > .8 else None
                if b: self.notes(s, b, X, y_, lw_, hd); y_ += b[3] + .15
            x0 = X + lw_ + .35; self.rect(s, x0, TOP, X + W - x0, BOT - TOP, 'panel', 'Тло запитань'); self.txt(s, '**Перевірте себе**', x0 + .25, TOP + .2, 4, .35, 18, 'title', 'Мітка запитань'); ask = [f'**{k+1}.** {t}' for k, t in enumerate(q['ask'])]; aw = X + W - x0 - .5; z = fit(ask, aw, BOT - TOP - 1, 18, 15, 14); self.txt(s, ask, x0 + .25, TOP + .75, aw, BOT - TOP - 1, z or 15, name='Запитання', gap=14)
            if len(q['sum']) < 3 or len(q['ask']) < 3: WARN.append('підсумок неповний: ' + kick)
        self.sec('Завершення'); rows = sorted({t[0]: t for t in self.terms}.values(), key=lambda t: [('абвгґдеєжзиіїйклмнопрстуфхцчшщьюя'.find(c) + 200) if c in 'абвгґдеєжзиіїйклмнопрстуфхцчшщьюя' else ord(c) for c in t[0].lower()]); pages = [[]]; used = 0; ws = [W * v / 12 for v in (2.9, 2.4, 6.7)]
        for t in rows:
            c = [t[0], t[1], t[2]]; h = max(height(v, 13, w - .2, 0, b) for v, w, b in zip(c, ws, 'brr')) + .15
            if used + h > BOT - TOP - .45: pages.append([]); used = 0
            pages[-1].append(' | '.join(c)); used += h
        for k, pg in enumerate(pages): s = self.slide('Зміст', 'Завершення', 'Словник термінів' + (f' ({k+1} з {len(pages)})' if len(pages) > 1 else '')); gl(s, pg, X, TOP, W, BOT - TOP)
        s = self.slide('Зміст', 'Завершення', 'Висновки', 'Поверніться до карти понять і результатів навчання.'); self.g_cards(s, K['final'])
        s = self.slide('Зміст', 'Завершення', 'Запитання для самоконтролю'); h = math.ceil(len(K['ask']) / 2); cw2 = (W - .5) / 2; A = [f'**{k+1}.** {t}' for k, t in enumerate(K['ask'])]; z = min(fit(A[:h], cw2, BOT - TOP, 18, 14, 12) or 14, fit(A[h:], cw2, BOT - TOP, 18, 14, 12) or 14); self.txt(s, A[:h], X, TOP, cw2, 5.4, z, gap=12, name='Запитання 1'); self.txt(s, A[h:], X + cw2 + .5, TOP, cw2, 5.4, z, gap=12, name='Запитання 2')
        s = self.slide('Зміст', 'Завершення', 'Джерела'); src = [f'{k+1}. {t}' for k, t in enumerate(K['src'])]; h = math.ceil(len(src) / 2) if len(src) > 9 else len(src); cols = 2 if len(src) > 9 else 1; cw2 = (W - .5) / 2 if cols == 2 else W; z = 16
        while z > 12 and max(height(src[:h], z, cw2, 7), height(src[h:], z, cw2, 7) if cols == 2 else 0) > BOT - TOP: z -= .5
        if max(height(src[:h], z, cw2, 7), height(src[h:], z, cw2, 7) if cols == 2 else 0) > BOT - TOP: WARN.append('джерела не вміщуються')
        self.txt(s, src[:h], X, TOP, cw2, 5.4, z, gap=7, name='Джерела 1')
        if cols == 2: self.txt(s, src[h:], X + cw2 + .5, TOP, cw2, 5.4, z, gap=7, name='Джерела 2')
        self.finish(out)
    def g_cards(self, s, L): g = G(s, 'Висновки'); D['cards'](g, L, dict(c=2, num=True), X, TOP, W, BOT - TOP - .1)
    def finish(self, out):
        pr = self.p.part._element; ext = pr.find(qn('p:extLst'))
        if ext is None: ext = etree.SubElement(pr, qn('p:extLst'))
        e = etree.SubElement(ext, qn('p:ext')); e.set('uri', '{521415D9-36F7-43E2-AB2F-B90AF26B5E84}'); P14 = 'http://schemas.microsoft.com/office/powerpoint/2010/main'; sl = etree.SubElement(e, f'{{{P14}}}sectionLst', nsmap={'p14': P14})
        for nm, ids in self.sections:
            x = etree.SubElement(sl, f'{{{P14}}}section'); x.set('name', nm); x.set('id', '{' + str(uuid.uuid5(uuid.NAMESPACE_OID, f'{self.n}{nm}')).upper() + '}'); l = etree.SubElement(x, f'{{{P14}}}sldIdLst')
            for i in ids: etree.SubElement(l, f'{{{P14}}}sldId').set('id', str(i))
        self.p.save(out)
def gl(s, rows, x, y, w, h):
    o = dict(w='2.9/2.4/6.7'); kitmax = 13
    L = ['Термін | Англійською | Означення'] + rows; raw = raw_table
    raw(s, L, o, x, y, w, h, 'Словник термінів')
if __name__ == '__main__':
    n = int(sys.argv[1]); os.chdir(ROOT); K = parse(f's{n}.txt')
    dk = Deck(n, K); out = f'out/lecture-0{n}.pptx'; os.makedirs('out', exist_ok=True); dk.build(out)
    print(f'{n}: {len(dk.p.slides)} слайдів, рис {dk.c}, термінів {len(dk.terms)}')
    for v in WARN: print('  !', v)
    if '-v' in sys.argv: [print(*r) for r in dk.stat]
    print(f'{n}: конспект на {sum(r[2] > 0 for r in dk.stat)} з {len(dk.stat)} слайдів, знаків {sum(r[2] for r in dk.stat)}')
