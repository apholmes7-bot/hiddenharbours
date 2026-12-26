#!/usr/bin/env python3
"""Lay a window of the grown city, across the seam where asked. A copy of new-scotland-1/lib/compose.py, which stays as it is; new here: rows north of the seam (m stands for minus in ground names),
pieces lifted off the ground they are keyed to, several cell folders, rain and fog. compose2.py <scene.json> <groundDir> <facesDir> <cellsDir> <outFile> <day|dusk|winter> x0 y0 x1 y1
Picture metres: x + 480 east, 280 - y down, 32 px each. Method after the city's compose.py (main-port-city-kit, b8e84ec6): back to front by the row a foot stands on; shadows are the rigs' own
masks, and where one falls the ground's copy lit under full shade shows; hulls and piles fade into the water in three flat steps. Every place is taken in the region's own pixels and the window
is drawn PAD too big and cut, so windows that touch join to the pixel."""
import json, os, sys
import numpy as np
from PIL import Image
Image.MAX_IMAGE_PIXELS = None; M = 32; PAD = 8
scene, ground, faces, cells, outf, hour = json.load(open(sys.argv[1])), *sys.argv[2:7]; box = [round(float(v.replace('m', '-')) * M) for v in sys.argv[7:11]]
OX, OY, W, H = box[0] - PAD, box[1] - PAD, box[2] - box[0] + 2 * PAD, box[3] - box[1] + 2 * PAD; NIGHT = hour == 'dusk'; WINTER = hour == 'winter'
load = lambda p: np.asarray(Image.open(p).convert('RGBA'))
def clip(x, y, w, h):
    x -= OX; y -= OY; x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x + w, W), min(y + h, H)
    return None if x1 <= x0 or y1 <= y0 else (slice(y0, y1), slice(x0, x1), slice(y0 - y, y1 - y), slice(x0 - x, x1 - x))
levels = [0] if NIGHT else [0, 3]; LEAF = .45; base = {s: np.zeros((H, W, 3), np.uint8) for s in levels}; seen = np.zeros((H, W), bool)
for f in sorted(os.listdir(ground)):
    n = f[:-4].split('-')
    if len(n) != 3 or n[1] != hour or int(n[2]) not in levels: continue
    b = [round(float(v.replace('m', '-')) * M) for v in n[0].split('_')]; k = clip(b[0], b[1], b[2] - b[0], b[3] - b[1])
    if k: base[int(n[2])][k[0], k[1]] = load(f'{ground}/{f}')[k[2], k[3]][..., :3]; seen[k[0], k[1]] = True
if not seen[PAD:-PAD, PAD:-PAD].all(): print('ground missing in', outf, seen.mean())
cache = {}
def cell(n):
    if n not in cache:
        if not os.path.exists(f'{cells}/{n}.json'):
            if not os.environ.get('MISS'): raise SystemExit('no cell ' + n)
            cache[n] = None; print('no cell', n); return None
        cache[n] = dict(j=json.load(open(f'{cells}/{n}.json')))
    return cache[n]
def full(n):
    c = cell(n)
    if 'img' in c: return c
    has = lambda s: os.path.exists(f'{cells}/{n}{s}.png'); c['img'] = load(f'{cells}/{n}{"-dusk" if NIGHT and has("-dusk") else "-winter" if WINTER and has("-winter") else ""}.png'); c['glow'] = load(f'{cells}/{n}-glow.png') if NIGHT and has('-glow') else None; c['depth'] = None
    if has('-below'):
        b = load(f'{cells}/{n}-below.png')[..., 3] > 0; e = np.zeros(b.shape, np.int32); q = np.zeros(b.shape[1], np.int32)
        for r in range(b.shape[0]): q = np.where(b[r], q + 1, 0); e[r] = q
        c['depth'] = e
        if 'under' in c['j']:   # what lies on a slope under the water: how deep each pixel lies, from its own height
            hh = load(f'{cells}/{n}-height.png').astype(np.int32); z = (hh[..., 0] * 256 + hh[..., 1]) / 1000 - 10; c['depth'] = np.where(b, np.floor((c['j']['under'] - z) * 24.5).astype(np.int32) + 1, 0)
    return c
place = {}; items = []
for i in scene['items']:
    if cell(i['c']) is None: continue
    if WINTER and i.get('summer') or not WINTER and i.get('winter') or i.get('hour') and i['hour'] != hour: continue
    x, y = round(i['X'] * M), round(i['Y'] * M) + i.get('dy', 0); place[i.get('id', i['c'])] = (x, y); items.append((i, x, y, i.get('key', i['Y'] * M)))
items.sort(key=lambda q: q[3])
shade = np.zeros((H, W), np.uint8)
if not NIGHT:
    for i, x, y, _ in items:
        j = cell(i['c'])['j'].get('shadow')
        if not j or i.get('noShadow') or clip(x - j['px'], y - j['py'], j['w'], j['h']) is None: continue
        c = cell(i['c'])
        if 'sh' not in c: c['sh'] = load(f'{cells}/{i["c"]}-shadow.png')[..., 3]
        k = clip(x - j['px'], y - j['py'], j['w'], j['h']); v = c['sh'][k[2], k[3]]; m = shade[k[0], k[1]]; np.maximum(m, np.where(v >= 200, 3, np.where(v > 0, 2, 0)).astype(np.uint8), out=m)
img = base[0].copy(); drawn = np.zeros((H, W), bool); glow = np.zeros((H, W, 4), np.uint8); dark = None
if not NIGHT:
    np.copyto(img, base[3], where=(shade == 3)[..., None]); m = shade == 2; img[m] = (base[0][m] * LEAF + base[3][m] * (1 - LEAF)).astype(np.uint8); dark = np.array([.60, .64, .70])
# the granite that stands: cliffs and bluffs, in the shade that falls on them
for f in sorted(os.listdir(faces)):
    if not f.endswith(f'-{hour}.png'): continue
    q = json.load(open(f'{faces}/{f[:-len(hour) - 5]}.json')); k = clip(q['x'], q['y'], q['w'], q['h'])
    if k: a = load(f'{faces}/{f}')[k[2], k[3]]; m = a[..., 3] > 0; v = a[..., :3].copy(); img[k[0], k[1]][m] = v[m]
FOAM = np.array([[0x6d, 0x8a, 0x90], [0x9a, 0xb4, 0xb6], [0xc6, 0xd7, 0xd6]], np.float32)
def hsh(a, b): h = (a * 374761393 + b * 668265263) & 0xffffffff; h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff; return ((h ^ (h >> 16)) & 0xffff) / 65535.0
def lace(r, q, thin=0.0):
    r, q = r.astype(np.int64) + OY, q.astype(np.int64) + OX; a = hsh(q // 4, r // 6) * .55 + hsh(q // 19, r // 12 + 7) * .45; c = hsh(q // 7, r // 5 + 31); r, q = r - OY, q - OX
    for f, lo, hi in ((0, 0, .3), (1, .3, .72), (2, .72, 1.01)): m = (a > .54 + thin) & (c >= lo) & (c < hi); v = FOAM[f] * (np.array([.5, .56, .72]) if NIGHT else 1); img[r[m], q[m]] = (img[r[m], q[m]] * .25 + v * .75).astype(np.uint8)
def wake(i, x, y):
    m = cell(i['c'])['j']['metres']; hx, hy = dict(e=(1, 0), w=(-1, 0), n=(0, -1), s=(0, 1), ne=(.707, -.707), nw=(-.707, -.707), se=(.707, .707), sw=(-.707, .707))[i['c'].split('_')[-1]]; rng = np.random.default_rng(i.get('seed', 5)); L, B = m['L'] / 2, m['W'] / 2; R, Q = [], []
    for s in np.arange(0, 7.5 * i['wake'], .05):
        for side in (-1, 1, 0):
            if rng.random() > (.9 if side else .6) * (1 - s / (8 * i['wake'])): continue
            off = side * (B * .8 + s * .2) + rng.normal(0, .12 if side else B * .35); a = -(L + s - .3); gx, gy = hx * a - hy * off, hy * a + hx * off; n = int(rng.integers(2, 7)); X, Y = int(x + gx * M), int(y + gy * M * .6428); R += [Y] * n; Q += range(X, X + n)
    R, Q = np.array(R) - OY, np.array(Q) - OX; ok = (R >= 0) & (R < H) & (Q >= 0) & (Q < W); lace(R[ok], Q[ok], -.12)
def rope(l):
    p = place[l['on']]; x0, y0 = p[0] + l['at'][0], p[1] + l['at'][1]; x1, y1 = l['X'] * M, l['Y'] * M - 8; n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1; t = np.linspace(0, 1, n); X, Y = np.round(x0 + (x1 - x0) * t).astype(int) - OX, np.round(y0 + (y1 - y0) * t + 4 * l.get('sag', 5) * t * (1 - t)).astype(int) - OY; ok = (X >= 0) & (X < W) & (Y >= 0) & (Y < H - 1); X, Y = X[ok], Y[ok]
    img[Y + 1, X] = (img[Y + 1, X] * .6).astype(np.uint8); img[Y, X] = (np.array([0xb9, 0xa8, 0x82]) * (np.array([.46, .5, .66]) if NIGHT else 1)).astype(np.uint8); glow[Y, X] = 0
def draw(i, x, y):
    j = cell(i['c'])['j']; k = clip(x - j['px'], y - j['py'], j['w'], j['h'])
    if k is None: return
    if i.get('wake'): wake(i, x, y)
    lim = i.get('clip')
    c = full(i['c']); s = c['img'][k[2], k[3]]; on = (s[..., 3] > 0).copy(); dst = img[k[0], k[1]]; g = glow[k[0], k[1]]
    if lim is not None:                                  # a pit's own opening, or the edge that hides what stands in it
        a, b, e, f = [round(v * M) for v in lim]; xs = np.arange(k[1].start, k[1].stop) + OX; ys = np.arange(k[0].start, k[0].stop) + OY; on &= (xs >= a) & (xs < e); on &= ((ys >= b) & (ys < f))[:, None]
    if c['depth'] is not None and not i.get('dry'):
        d = c['depth'][k[2], k[3]]; b = (d > 0) & on
        for lo, hi, t in ((1, 2, .34), (3, 5, .62), (6, 9, .84)): m = b & (d >= lo) & (d <= hi); dst[m] = (s[..., :3][m] * (1 - t) + dst[m] * t).astype(np.uint8)
        r, q = np.nonzero(b & (d <= 1)); lace(r + k[0].start, q + k[1].start); on = on & ~b
    dst[on] = s[..., :3][on]; g[on] = 0
    if not i.get('flat'): drawn[k[0], k[1]][on] = True
    if i.get('flat') and dark is not None: lv = shade[k[0], k[1]]; m = on & (lv == 3); dst[m] = (dst[m] * dark).astype(np.uint8)
    if c['glow'] is not None and not i.get('out'): e = c['glow'][k[2], k[3]]; m = (e[..., 3] > 0) & on; g[m] = e[m]
for i, x, y, _ in items: draw(i, x, y)
for l in scene.get('lines', []):
    if l['on'] in place: rope(l)
if NIGHT: m = glow[..., 3] > 0; img[m] = glow[..., :3][m]
# weather, laid over the finished picture in flat steps. WET=<y of a front line>: wet stone in front of it gives back what stands there, in broken bands. RAIN=1: slant strokes. FOG=<0..1>: three flat veils, thicker to the north
if os.environ.get('WET'):
    F = round((280 - float(os.environ['WET'])) * M) - OY; src = img.copy(); lit = glow[..., 3] > 0; cov = drawn
    for r in range(max(F, 0), H):
        s0 = 2 * F - r - 1
        if s0 < 0: break
        off = int((hsh(r // 3, 11) - .5) * 5); q = np.arange(W); from_ = np.clip(q + off, 0, W - 1); a = src[s0][from_]; l = lit[s0][from_]; n = np.array([hsh((c + OX) // 22, (r + OY) // 4 + 5) for c in range(0, W, 22)]).repeat(22)[:W]; m = ~cov[r] & (((r + OY) % 4 != 3) | (n > .8)) & (n > .12)
        l = np.convolve(l, np.ones(9) / 9, 'same') > .5; g = 16; a = np.stack([np.convolve(np.pad(a[:, k].astype(float), g, 'edge'), np.ones(2 * g + 1) / (2 * g + 1), 'valid') for k in range(3)], 1); a = np.round(a / 14) * 14   # wide soft bars, in steps
        t = np.where(l, .42, .16)[:, None] * max(.25, 1 - (r - F) / (7 * M)); img[r] = np.where(m[:, None], img[r] * (1 - t) + a * t, img[r]).astype(np.uint8)
if os.environ.get('RAIN'):
    img = (img * np.array([.93, .96, .99])).astype(np.uint8); c = np.array([0x9f, 0xb0, 0xbc])
    for gy in range(OY // 40 - 1, (OY + H) // 40 + 1):
        for gx in range(OX // 26 - 1, (OX + W) // 26 + 1):
            h = hsh(gx, gy)
            if h < .42: continue
            x, y, n = gx * 26 + int(hsh(gx + 91, gy) * 26) - OX, gy * 40 + int(hsh(gx, gy + 57) * 40) - OY, 8 + int(h * 10)
            for k in range(n):
                X, Y = x - k // 4, y + k
                if 0 <= X < W and 0 <= Y < H: img[Y, X] = (img[Y, X] * .62 + c * .38).astype(np.uint8)
if os.environ.get('FOG'):
    d = float(os.environ['FOG']); c = np.array([0x4d, 0x55, 0x66] if NIGHT else [0xb4, 0xbd, 0xc0]); keep = glow[..., 3] > 0; f = img * 1.0
    for k in range(3):
        b = np.array([int(H * (1 - (k + 1) / 4) + (hsh((x + OX) // 96, k) - .5) * 60) for x in range(W)]); m = np.arange(H)[:, None] < b[None, :]; f = np.where((m & ~keep)[..., None], f * (1 - d / 3) + c * d / 3, f)
    img = f.astype(np.uint8)
if outf == '-': sys.exit()
os.makedirs(os.path.dirname(outf) or '.', exist_ok=True); Image.fromarray(img[PAD:-PAD, PAD:-PAD]).save(outf, optimize=False, compress_level=6); print(os.path.basename(outf), W - 2 * PAD, H - 2 * PAD)
