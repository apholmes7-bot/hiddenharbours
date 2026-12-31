#!/usr/bin/env python3
"""Review sheets 07 to 12. sheets.py ship <dir> <out> | scenes <dir> <out> <id|title>... | pieces <cells> <out> | strips <out> <title> <picture|words>...
Every sheet is 1600 px wide, with large words. Scenes and pieces stand at true size; what is shown smaller says so."""
import json, os, sys
from PIL import Image, ImageDraw, ImageFont
W = 1600; GAP = 16; PAPER = (238, 234, 224); INK = (30, 40, 48); SOFT = (74, 84, 90)
F = lambda s, k=1: ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf' % ('-Bold' if k else ''), s)
class Sheet:
    def __init__(s): s.parts = []; s.y = GAP
    def words(s, t, size=40, bold=1, soft=0): s.parts.append(('t', s.y, t, size, bold, soft)); s.y += round(size * 1.36); return s
    def pic(s, im, x=0, y=None, step=1): s.parts.append(('p', s.y if y is None else y, im, x)); s.y = s.y + im.height + 14 if step else s.y; return s
    def save(s, out):
        o = Image.new('RGB', (W, s.y + 6), PAPER); d = ImageDraw.Draw(o)
        for q in s.parts:
            if q[0] == 't':
                f = F(q[3], q[4]); assert d.textlength(q[2], font=f) <= W - 2 * GAP, 'too long: ' + q[2]; d.text((GAP, q[1]), q[2], fill=SOFT if q[5] else INK, font=f)
            elif q[0] == 'p': o.paste(q[2], (q[3], q[1]))
            else: d.text((q[2], q[1]), q[3], fill=INK, font=F(q[4]))
        assert o.height <= 4096, 'too high: %d' % o.height; o.save(out, optimize=True); print(out, o.size)
rgb = lambda p: Image.open(p).convert('RGB')
fit = lambda im, w: im.resize((w, round(im.height * w / im.width)), Image.LANCZOS)
def ship(d, out):
    s = Sheet().words('One hull, one year', 54).words('112 m of the great yard, less than half size. The ground is drawn as in summer', 32, 0, 1)
    for n, t in (('keel', 'Winter: a new keel'), ('spring', 'Spring: her ribs'), ('summer', 'Summer: plates, from the stern forward'), ('autumn', 'Early autumn: red lead and paint'), ('launch', 'Launch day, on the big tide'), ('afloat', 'And afloat at the quay')): s.words(t); im = fit(rgb('%s/%s.png' % (d, n)), W); k = 44 if n == 'afloat' else 0; s.pic(im.crop((0, k, W, k + 585)))
    s.save(out)
def scenes(d, out, *what):
    title, what = what[0], what[1:]; s = Sheet().words(title, 54).words('The player\'s own window, 25 x 14 m, at true size' + ('; the telescope shows more, and smaller' if 'glass' in ' '.join(what) else ''), 32, 0, 1)
    rows = [what[i:i + 2] for i in range(0, len(what), 2)]; w = W // 2
    for r in rows:
        y0 = s.y
        for k, q in enumerate(r):
            i, t = q.split('|'); im = rgb('%s/%s.png' % (d, i)); im = im if im.width == 800 else fit(im, 800); s.parts.append(('x', y0, k * w + (GAP if k == 0 else GAP // 2), t, 34)); s.parts.append(('p', y0 + 48, im.crop((0, 0, w - 4, 448)), k * w + (4 if k else 0)))
        s.y = y0 + 48 + 448 + 18
    s.save(out)
def strips(out, title, *what):
    s = Sheet().words(title, 54)
    for q in what:
        if os.path.exists(q): im = rgb(q); s.pic(im if im.width <= W else fit(im, W))
        elif q.startswith('-'): s.words(q[1:], 30, 0, 1)
        else: s.words(q)
    s.save(out)
def pieces(cells, out, *groups):
    s = Sheet().words('New pieces', 54).words('A choice, all at one scale, a third of true size', 32, 0, 1); K = 3
    for g in groups:
        t, names = g.split('|'); ims = []
        for n in names.split():
            im = Image.open('%s/%s.png' % (cells, n)).convert('RGBA'); ims.append(im.resize((max(1, im.width // K), max(1, im.height // K)), Image.BOX))
        s.words(t); x = GAP; row = []; rows = []
        for im in ims:
            if x + im.width > W - GAP and row: rows.append(row); row = []; x = GAP
            row.append(im); x += im.width + 14
        rows.append(row)
        for r in rows:
            h = max(i.height for i in r); b = Image.new('RGB', (W, h + 8), (126, 134, 124)); x = GAP; free = W - 2 * GAP - sum(i.width for i in r); gap = min(40, free // max(1, len(r) - 1)) if len(r) > 1 else 0
            for i in r: b.paste(i, (x, h - i.height + 4), i); x += i.width + gap
            s.pic(b)
    s.save(out)
def joins(d, out):   # true size; the marks at both ends show where the two pictures lie edge to edge
    import numpy as np
    G = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../ground/'); plan = json.load(open(G + 'plan.json')); red = lambda f, lo, hi: lo + (hi - lo) * np.asarray(Image.open(G + f)).astype('f8') / 65535
    up, lo = red('NewScotlandUpper_HeightTex_plan.png', -48, 80), red('NewScotland_HeightTex_plan.png', -24, 24); X = 110; WW = W - X - GAP
    s = Sheet().words('Where the pictures meet', 54).words('Two pictures lie edge to edge between the red marks. True size.', 34, 0, 1)
    def mark(im, at):
        im = im.copy(); q = ImageDraw.Draw(im)
        for x in (0, im.width): q.polygon([(x, at - 14), (x, at + 14), (abs(x - 26), at)], fill=(206, 62, 44))
        return im
    for n, t in (('wood', 'City above, harbour below: the west wood'), ('stair', 'City above, harbour below: the Long Stair'), ('tram', 'City above, harbour below: the tram street'), ('road', 'City above, harbour below: Quarry Road and its brook')): s.words(t, 36); im = rgb('%s/%s.png' % (d, n)); s.pic(mark(im, im.height // 2))
    def chart(h, ys, lines, fmt):
        im = Image.new('RGB', (W, h), PAPER); q = ImageDraw.Draw(im); y0, y1 = ys; Y = lambda v: 20 + (y1 - v) / (y1 - y0) * (h - 40)
        for v in fmt: q.line([(X, Y(v)), (W - GAP, Y(v))], fill=(204, 200, 188), width=2); q.text((X - 12, Y(v)), '%d m' % v, fill=SOFT, font=F(26, 0), anchor='rm')
        for v, c, w in lines: q.line([(X + WW * i / (len(v) - 1), Y(z)) for i, z in enumerate(v)], fill=c, width=w, joint='curve')
        return im
    a, b = up[-1], lo[0]; s.words('Height along the whole join, west to east', 36).words('Wide: the city\'s last row. Thin: the harbour\'s first. The two rows, half a metre apart, differ by at most %d cm.' % round(100 * np.abs(a - b)[260:].max()), 28, 0, 1); s.pic(chart(300, (-24, 30), [(a, (226, 178, 74), 13), (b, INK, 4)], (-20, 0, 20)))
    e = plan['strait']['edge']; w = np.arange(-652, -372, .5) + .25; want = np.interp(w, [p[0] for p in e], [p[1] for p in e]); mine = up[::-1, 0]
    s.words('Depth along the strait, south to north', 36).words('Wide: the strait\'s own bed. Thin: the new ground. Nowhere more than %d mm apart.' % max(1, round(1000 * np.abs(want - mine).max())), 28, 0, 1); s.pic(chart(260, (-38, -14), [(want, (120, 160, 172), 13), (mine, INK, 4)], (-20, -30)))
    s.words('The shore road today, and the same stretch grown', 36); s.pic(rgb(d + '/was.png')); s.pic(rgb(d + '/now.png')); s.save(out)
def city(day, dusk, out):
    s = Sheet().words('The whole city', 54).words('960 x 840 m. Today\'s harbour below, the upper city above', 32, 0, 1); s.pic(fit(rgb(day), W)); s.words('Dusk, closer', 40); im = rgb(dusk); s.pic(fit(im.crop((1600, 380, 3840, 2700)), W)); s.save(out)
if __name__ == '__main__': globals()[sys.argv[1]](*sys.argv[2:])
