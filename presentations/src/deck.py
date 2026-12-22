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
        if ty == 'code':
            while raw[i].strip() != '@end': L.append(raw[i].rstrip()); i += 1
            i += 1
        else:
            while i < len(raw) and raw[i].strip() and not raw[i].startswith('> ') and not raw[i].startswith('~ '): L.append(raw[i].rstrip()); i += 1
        if ty in ('g', 'seq'): a, _, b = (rest.partition(' ; ')); o = opts(b); o['_'] = a.strip()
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
        elif s.startswith('= '): cur = dict(title=s[2:].strip(), d=[], p=[], n='', dg=None, cap=''); sec['slides'].append(cur); mode = 's'
        elif mode == 's':
            if s.startswith('! '): cur['d'].append([q.strip() for q in s[2:].split('|', 2)])
            elif s.startswith('~ '): cur['n'] = s[2:]
            elif s.startswith('> '): cur['cap'] = s[2:]
            else: cur['p'].append(nl(s))
        elif mode == 'res': K['res'].append(s)
        elif mode == 'map': K['mapcap'] = s[2:]
        elif mode in ('sum', 'final'):
            if s.startswith('? '): (sec if mode == 'sum' else K)['ask'].append(s[2:])
            else: (sec['sum'] if mode == 'sum' else K['final']).append(s)
        elif mode == 'src': K['src'].append(s)
    return K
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
        self.p.core_properties.title = f'Презентація {n}. {K["title"]}'; self.p.core_properties.author = 'Курс .NET MAUI, DDD і Clean Architecture'; self.p.core_properties.language = 'uk-UA'; self.p.core_properties.last_modified_by = 'Курс .NET MAUI, DDD і Clean Architecture'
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
        c = 'mut' if lay == 'Зміст' else 'B7C9E0'
        if lay != 'Титул':
            b = s.shapes.add_textbox(E(X), E(7.05), E(10), E(.26)); put(b.text_frame, f'Презентація {self.n}. {self.K["title"]}', 11, c); b.name = 'Нижній колонтитул'
        b = s.shapes.add_textbox(E(11.7), E(7.05), E(1.03), E(.26)); tf = b.text_frame; tf.margin_left = tf.margin_right = tf.margin_top = tf.margin_bottom = 0; b.name = 'Номер слайда'
        p = tf.paragraphs[0]; p.alignment = PP_ALIGN.RIGHT; f = etree.SubElement(p._p, qn('a:fld')); f.set('id', '{' + str(uuid.uuid5(uuid.NAMESPACE_OID, f'{self.n}-{self.no}')).upper() + '}'); f.set('type', 'slidenum')
        r = etree.SubElement(f, qn('a:rPr')); r.set('lang', 'uk-UA'); r.set('sz', '1200'); sf = etree.SubElement(r, qn('a:solidFill')); etree.SubElement(sf, qn('a:srgbClr')).set('val', '43546A' if lay == 'Зміст' else 'B7C9E0'); etree.SubElement(f, qn('a:t')).text = str(self.no)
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
        if kind == 'f':
            self.rect(s, x, y, w, h - ch - .04, 'panel', 'Тло схеми'); self.txt(s, full, x, y + h - ch + .02, w, ch, 13, 'mut', 'Підпис', align='c'); pd = .22; g = G(s, full); g.bx = (x, y, x + w, y + h - ch - .04); D[ty](g, dg['L'], dg['o'], x + pd, y + pd, w - 2 * pd, h - ch - .04 - 2 * pd)
        else:
            self.txt(s, full, x, y, w, ch, 13, 'mut', 'Підпис'); y += ch + .02; h -= ch + .02
            if ty == 't': raw_table(s, dg['L'], dg['o'], x, y, w, h, full)
            else: g = G(s, full); D['code'](g, dg['L'], dg['o'], x, y, w, h)
    def content(self, kicker, q, ref):
        note = (q['n'] + '\n\n' if q['n'] else '') + f'Далі на прикладі курсу: {ref}.'; s = self.slide('Зміст', kicker, q['title'], note); kit_sid = q['title']; dg = q['dg']; n0 = len(WARN)
        for t in q['d']: self.terms.append(t)
        if not dg: WARN.append('без схеми: ' + q['title']); return
        ty = dg['t']; o = dg['o']; wide = 'B' in o or ('R' not in o and (ty in ('st', 'tl', 'steps', 'lanes') or (ty == 'seq' and o['_'].count(',') >= 3) or (ty == 't' and dg['L'][0].count('|') >= 3) or (ty == 'code' and any(l.startswith('## ') for l in dg['L'][1:]) and 'v' not in o)))
        o.pop('B', None); o.pop('R', None); H = BOT - TOP
        if not wide:
            k = o.pop('tw', None); t0 = [float(k)] if k else ([.33, .36, .4] if ty == 'code' else [.4])
            for tk in t0:
                tw_ = W * tk - .15
                if self.dfh(q['d'], tw_, 16) + height(q['p'], 16, tw_, 8) <= H: break
            z = 18
            while z >= 15.5:
                hh = self.dfh(q['d'], tw_, z) + height(q['p'], z, tw_, 8)
                if hh <= H: break
                z -= .5
            if z < 16: WARN.append(f'{q["title"]}: текст завеликий ({hh:.2f} > {H:.2f})'); z = 16
            y = self.dfn(s, q['d'], X, TOP, tw_, z)
            if q['p']: self.txt(s, q['p'], X, y, tw_, BOT - y, z, gap=8)
            self.draw(s, dg, q['cap'], X + tw_ + .3, TOP, W - tw_ - .3, H)
        else:
            z = 17; need = float(o.pop('dh', 2.7)); ga = .4
            while True:
                if q['d'] and q['p']: wl = W * .46; cols = [('d', wl), ('p', W - wl - ga)]; hh = max(self.dfh(q['d'], wl, z) - .16, height(q['p'], z, W - wl - ga, 6))
                elif q['d']: hh = self.dfh(q['d'], W, z) - .16
                else:
                    cw2 = (W - ga) / 2; hs = [height(p, z, cw2, 0) + .08 for p in q['p']]
                    if len(q['p']) == 1: hh = height(q['p'], z, W, 0)
                    else:
                        best = min(range(1, len(hs)), key=lambda k: max(sum(hs[:k]), sum(hs[k:]))); hh = max(sum(hs[:best]), sum(hs[best:]))
                if H - hh - .22 >= need or z <= 16: break
                z -= .5
            if H - hh - .22 < 2.3: WARN.append(f'{q["title"]}: мало місця для схеми ({H - hh - .22:.2f})')
            if q['d'] and q['p']: self.dfn(s, q['d'], X, TOP, wl, z); self.txt(s, q['p'], X + wl + ga, TOP + .02, W - wl - ga, hh, z, gap=6)
            elif q['d']: self.dfn(s, q['d'], X, TOP, W, z)
            elif len(q['p']) == 1: self.txt(s, q['p'], X, TOP, W, hh, z)
            else: self.txt(s, q['p'][:best], X, TOP, cw2, hh, z, gap=6, name='Текст ліворуч'); self.txt(s, q['p'][best:], X + cw2 + ga, TOP, cw2, hh, z, gap=6, name='Текст праворуч')
            y = TOP + hh + .22; self.draw(s, dg, q['cap'], X, y, W, BOT - y)
        for k in range(n0, len(WARN)): WARN[k] = f'[{self.no}] ' + WARN[k]
    def build(self, out):
        K = self.K; self.sec('Вступ'); names = [q['name'] for q in K['secs']]
        s = self.slide('Титул', f'Презентація {self.n} · вступ до лекції {self.n}', K['title'], 'Загальна теорія теми. Приклади з різних галузей; розробка на одному домені починається в лекції у Word.'); self.txt(s, K['goal'], .9, 4.3, 10.8, 1.5, 20, 'white', 'Мета'); self.txt(s, 'Курс: розробка застосунку на .NET MAUI за принципами DDD і Clean Architecture', .9, 6.5, 11, .35, 14, 'focus', 'Курс')
        s = self.slide('Зміст', 'Вступ', 'Результати навчання', 'Запитайте аудиторію, що з цього їм уже знайоме.'); n0 = len(WARN); g = G(s, 'Результати навчання'); D['cards'](g, K['res'], dict(c=2, num=True), X, TOP, W, BOT - TOP - .1)
        s = self.slide('Зміст', 'Вступ', 'Карта понять презентації', 'Поверніться до карти наприкінці: студенти мають пояснити кожен зв\'язок.'); self.draw(s, K['map'], K['mapcap'], X, TOP, W, BOT - TOP)
        s = self.slide('Зміст', 'Вступ', 'План презентації'); raw_table(s, ['Розділ | Головне запитання | Слайдів'] + [f'{q["name"]} | {q["q"]} | {len(q["slides"])}' for q in K['secs']], dict(w='4/7/1'), X, TOP, W, BOT - TOP, 'План презентації')
        for i, q in enumerate(K['secs']):
            self.sec(q['name']); kick = q['name']; s = self.slide('Розділ', f'Розділ {i+1} з {len(names)}', re.sub(r'^\d+\.\s*', '', q['name']), 'Поставте головне запитання розділу до пояснення й поверніться до нього на підсумку.')
            self.txt(s, 'Головне запитання', .9, 2.15, 4.6, .3, 15, 'focus', 'Мітка'); self.txt(s, q['q'], .9, 2.5, 4.6, 2.9, 24, 'white', 'Запитання'); tl_ = [re.sub(r'\bMicrosoft\.Extensions\.', '', x['title']) for x in q['slides']]; c2 = len(tl_) > 13; m = math.ceil(len(tl_) / (2 if c2 else 1)); cwx = 3.35 if c2 else 6.9; z = 15
            while max(sum(nlines(t, z, cwx - .25) for t in tl_[:m]), sum(nlines(t, z, cwx - .25) for t in tl_[m:]) if c2 else 0) * z * LH / 72 + (m - 1) * 4 / 72 > 3.8 and z > 12: z -= .5
            self.txt(s, 'Теми', 5.9, 2.15, 6, .3, 15, 'focus', 'Мітка тем')
            for k in range(2 if c2 else 1): self.txt(s, ['- ' + t for t in tl_[k * m:(k + 1) * m]], 5.9 + k * 3.5, 2.5, cwx, 4.0, z, 'white', 'Теми', gap=4)
            bw = 11.5 / len(names)
            for j in range(len(names)): r = self.rect(s, .9 + j * bw, 6.55, bw - .08, .32, 'focus' if j == i else '2C4A78', f'Розділ {j+1}'); put(r.text_frame, str(j + 1), 13, 'title' if j == i else 'B7C9E0', 'c', 'm', 'b')
            for x in q['slides']: self.content(kick, x, q['ref'])
            s = self.slide('Зміст', kick, 'Підсумок розділу', 'Дайте хвилину на письмові відповіді, потім обговоріть у парах.'); lw_ = 7.1; z = fit(q['sum'], lw_, BOT - TOP - .5, 18, 15, 10); self.txt(s, '**Головне**', X, TOP, lw_, .35, 18, 'title', 'Мітка'); self.txt(s, q['sum'], X, TOP + .5, lw_, BOT - TOP - .5, z or 15, gap=10)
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
    n = int(sys.argv[1]); K = parse(f's{n}.txt')
    dk = Deck(n, K); out = f'out/presentation-0{n}.pptx'; os.makedirs('out', exist_ok=True); dk.build(out)
    print(f'{n}: {len(dk.p.slides)} слайдів, рис {dk.c}, термінів {len(dk.terms)}')
    for v in WARN: print('  !', v)
