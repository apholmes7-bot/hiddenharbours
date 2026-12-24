#!/usr/bin/env python3
"""The sheets. sheets.py <what> <args>   run from the kit's folder.
map <out>                              the plan, north up: depths, roads, places and scenes, 2 px to the metre
tenth <pics> <scene.json> <out> <hour> the whole region at one tenth: plain tones from the height file, with every mini region drawn so far laid in
pieces <cells> <out>                   every new piece, day over dusk over winter
shapes <cells> <out>                   the houses as black shapes
beside <a.png> <b.png> <out> <x> <y>   a full-size picture beside home's city at the same scale, both cut to 1920 x 3584"""
import json, sys, os, colorsys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
Image.MAX_IMAGE_PIXELS = None; K = json.load(open('ground/plan.json')); F = lambda s: ImageFont.load_default(s)
Z = lambda: -24 + 48 * np.asarray(Image.open('ground/NewScotlandSeabed_HeightTex_plan.png')).astype(np.float64) / 65535
P = lambda x, y, s=2: ((x + 480) * s, (280 - y) * s)
BANDS = [(-30, (24, 52, 74)), (-15, (32, 68, 92)), (-10.2, (46, 90, 114)), (-5.8, (74, 122, 142)), (-2.2, (142, 170, 168)), (2.2, (150, 158, 146)), (3.8, (124, 132, 112)), (7, (108, 120, 94)), (11, (122, 128, 104)), (15, (140, 142, 122)), (19, (164, 162, 146))]
def tone(z):
    o = np.zeros(z.shape + (3,), np.uint8)
    for a, c in BANDS: o[z >= a] = c
    return o
def do_map(out):
    z = Z(); o = tone(z).astype(np.int16); step = np.zeros_like(z); step[:-1] = np.maximum(0, z[:-1] - z[1:]); o[(step > 1.2)] = (40, 44, 48); im = Image.fromarray(np.clip(o, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(im); L = lambda pts, c, w: d.line([P(*p) for p in pts], fill=c, width=w, joint='curve')
    for r in K['roads']: L(r['pts'], (70, 72, 78) if r['surface'] == 'asphalt' else (196, 190, 176), max(3, round(r['width'])))
    for r in K['lanes']: L(r['pts'], (206, 200, 184), 5)
    for r in K['paths']: L(r['pts'], (226, 216, 178), 2)
    for l in K['lots']['list']: d.polygon([P(*p) for p in l['footprint']], fill=(66, 46, 40), outline=(20, 20, 20))
    f = K['ferry']; L(f['way'], (250, 226, 120), 3); d.rectangle([*P(-158, 47.5), *P(-100, 32.5)], fill=(232, 226, 206)); d.rectangle([*P(-97, 44), *P(-60, 36)], fill=(170, 174, 174)); c = K['water']['circle']; d.ellipse([*P(c['at'][0] - 110, c['at'][1] + 110), *P(c['at'][0] + 110, c['at'][1] - 110)], outline=(250, 226, 120), width=2)
    for y in (-55, -125): L([[-480, y], [-70, y]], (250, 226, 120), 1)
    L([[-480, -90], [455, -90]], (250, 160, 90), 1)
    for b, w in ((92, 110), (212, 90)): d.rectangle([*P(b, -2), *P(b + w, -17)], outline=(240, 240, 230), width=2)
    x0, x1, y0, y1 = K['dock']['inside']; d.rectangle([*P(x0, y1), *P(x1, y0)], outline=(240, 240, 230), width=2)
    for s in K['keyscenes']['list']: a, b, c0, e = s['box']; d.rectangle([*P(a, e), *P(b, c0)], outline=(214, 92, 74), width=2); d.text((P(a, e)[0] + 5, P(a, e)[1] + 3), s['id'][13:].replace('_', ' '), font=F(15), fill=(255, 214, 200))
    for i in range(1, 8): d.line([i * 240, 0, i * 240, 1120], fill=(255, 255, 255, 60), width=1); d.text((i * 240 - 124, 1100), str(i), font=F(14), fill=(235, 235, 235))
    d.text((1916 - 124, 1100), '8', font=F(14), fill=(235, 235, 235))
    for i, c in enumerate('ABCDE'): d.line([0, (i + 1) * 224, 1920, (i + 1) * 224], fill=(255, 255, 255), width=1); d.text((4, i * 224 + 100), c, font=F(14), fill=(235, 235, 235))
    T = lambda x, y, s, z=16, c=(250, 248, 236): d.text(P(x, y), s, font=F(z), fill=c, anchor='mm', stroke_width=2, stroke_fill=(24, 30, 36))
    for x, y, s in [(-415, 40, 'OCEAN STRAIT'), (-415, 26, 'home lies far to the north-west'), (-240, -104, 'fairway, 70 m, bed -10.4'), (40, -135, 'turning circle 220 m'), (-330, -218, 'the ledges, top -1.0'), (-338, 224, 'headland +12'), (-252, 92, 'cove'), (-129, 14, 'ferry, 58 m'), (10, 22, 'landing +3.4'), (200, 16, 'cargo quay, 225 m'), (380, -78, 'dry dock 70.8 x 19.8'), (456, -124, 'mud'), (150, 262, 'hill +22'), (130, 98, 'market hall'), (250, 134, 'rope works'), (396, 160, 'spruce and heath'), (330, -246, 'low spruce point'), (-338, 130, 'light'), (-130, 206, 'pond'), (460, 84, 'road, shut'), (-10, 176, '+9'), (-20, 216, '+14'), (40, 252, '+16')]: T(x, y, s)
    for s in K['depths']['soundings']: x, y = s['at']; T(x, y + (0 if s['what'] != 'the turning circle' else -12), f"{s['bed']:.1f}", 13, (190, 226, 240))
    im.save(out, optimize=True); print(out, im.size)
def do_tenth(pics, sc, out, hour):
    z = Z(); s = np.zeros(z.shape + (3,), np.uint8)   # what is not drawn yet, in the drawn part's own tones: sea, shallows, shore, heath
    for lo, c in ((-30, (56, 91, 99)), (-2.2, (66, 104, 108)), (1.1, (120, 124, 122)), (2.8, (102, 103, 71)), (15, (110, 110, 80))): s[z >= lo] = c
    im = Image.fromarray(s).resize((3072, 1792), Image.NEAREST); d = ImageDraw.Draw(im); T = lambda x, y: ((x + 480) * 3.2, (280 - y) * 3.2)
    for w in K['heaths']: d.polygon([T(*p) for p in w['poly']], fill=(98, 98, 66))
    for w in K['woods']: d.polygon([T(*p) for p in w['poly']], fill=(92, 78, 62))
    for r in K['roads']: d.line([T(*p) for p in r['pts']], fill=(82, 86, 90), width=round(r['width'] * 3.2))
    for i in json.load(open(sc))['items']:
        c = i['c']; X, Y = i['X'] * 3.2, i['Y'] * 3.2
        if c[:2] == 'y_' and 'birch' not in c: d.polygon([(X, Y - 15), (X + 4, Y), (X - 4, Y)], fill=(38, 62, 54) if (int(X) & 1) else (46, 72, 60))
        elif c[:3] == 'gr_': d.rectangle([X - 2, Y - 2, X + 1, Y], fill=(136, 144, 144))
    a = np.asarray(im).copy()
    if hour == 'dusk':  # the sea keeps more of its colour at dusk than the land does
        sea = (a[..., 2].astype(int) - a[..., 0]) > 35
        a = (a * np.array([.4417, .4431, .4368]) + np.array([27.9, 27.8, 40.9])).astype(np.uint8)
        a[sea] += np.array([0, 4, 5], np.uint8)
    S0 = np.zeros((1792, 3072, 3)); N0 = np.zeros((1792, 3072, 1))
    for f in sorted(os.listdir(pics)):
        n = f.split('-')[0]
        if not f.endswith(f'-{hour}.png') or n not in K['cells']['built'] + list(K['cells']['strips']): continue
        q = np.asarray(Image.open(f'{pics}/{f}').convert('RGB')).astype(np.float64); x0, y0 = ((int(n[1]) - 1) * 3840, 'ABCDE'.index(n[0]) * 3584) if len(n) == 2 else (92 * 32, (112 if n[0] == 'B' else 224) * 32)
        xi, yi = (np.arange(q.shape[1]) + x0) // 10, (np.arange(q.shape[0]) + y0) // 10; xs, ys = np.flatnonzero(np.r_[True, np.diff(xi) > 0]), np.flatnonzero(np.r_[True, np.diff(yi) > 0]); r = np.add.reduceat(np.add.reduceat(q, ys, 0), xs, 1); cx, cy = np.diff(np.r_[xs, q.shape[1]]), np.diff(np.r_[ys, q.shape[0]]); S0[yi[0]:yi[-1] + 1, xi[0]:xi[-1] + 1] += r; N0[yi[0]:yi[-1] + 1, xi[0]:xi[-1] + 1] += (cy[:, None] * cx[None])[..., None]
    m = N0[..., 0] > 0; a[m] = (S0[m] / N0[m]).astype(np.uint8); Image.fromarray(a).save(out, optimize=True); print(out, a.shape, 'cells laid in', int(m.sum()))
def do_pieces(cells, out):
    names = sorted(f[:-5] for f in os.listdir(cells) if f.startswith('ns') and f.endswith('.json') and not f.startswith(('ns_wall', 'ns_streetrail'))) + ['ns_wall_50_12', 'ns_wall_30_15W', 'ns_wall_15_18W']; pg, x, y, row, sheets = Image.new('RGB', (3840, 4000), (84, 92, 84)), 10, 10, 0, []; O = lambda n, s: Image.open(f'{cells}/{n}{s}.png') if os.path.exists(f'{cells}/{n}{s}.png') else None
    for n in names:
        a = O(n, '')
        if a is None or a.width > 1900: continue
        v = [a, O(n, '-dusk'), O(n, '-winter')]; g = O(n, '-glow')
        if g and v[1]: v[1] = v[1].copy(); v[1].paste(g, (0, 0), g)
        w, h = a.width * 3 + 20, a.height
        if x + w > 3830: x, y, row = 10, y + row + 14, 0
        if y + h > 3990: sheets.append(pg.crop((0, 0, 3840, y))); pg, x, y, row = Image.new('RGB', (3840, 4000), (84, 92, 84)), 10, 10, 0
        for k, q in enumerate(v):
            if q: pg.paste(q, (x + k * (a.width + 10), y), q)
        x += w + 24; row = max(row, h)
    sheets.append(pg.crop((0, 0, 3840, min(3999, y + row + 10))))
    for i, s in enumerate(sheets): s.save(f'{out}-{i + 1}.png', optimize=True); print(out, i + 1, s.size)
def do_shapes(cells, out):
    ns = sorted(f[:-5] for f in os.listdir(cells) if f.startswith('ns') and f[2].isupper() and f.endswith('.json')); im = Image.new('RGB', (2560, 1500), (196, 200, 196)); x, y = 20, 480
    for n in ns:
        a = np.asarray(Image.open(f'{cells}/{n}.png'))[..., 3] > 0; h, w = a.shape
        if x + w > 2540: x, y = 20, y + 500
        b = np.full((h, w, 3), 24, np.uint8); im.paste(Image.fromarray(b), (x, y - h), Image.fromarray((a * 255).astype(np.uint8))); x += w + 24
    im.crop((0, 0, 2560, y + 20)).save(out, optimize=True); print(out, len(ns))
def do_beside(a, b, out, x, y):
    A, B = Image.open(a).convert('RGB').crop((960, 0, 2880, 3584)), Image.open(b).convert('RGB').crop((int(x), int(y), int(x) + 1920, int(y) + 3584)); o = Image.new('RGB', (3856, 3584), (240, 240, 240)); o.paste(A, (0, 0)); o.paste(B, (1936, 0)); o.save(out, optimize=True); print(out)
globals()['do_' + sys.argv[1]](*sys.argv[2:])
