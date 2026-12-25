#!/usr/bin/env python3
"""Lay the scene. compose.py <plan.json> <groundDir> <outDir> <name> <day|dusk> <cellsDir>...

Everything is sited in true plan metres at 32 px to the metre and drawn back to front by the row its foot stands on. Shadows are the
rigs' own masks: where one falls, the ground's copy lit under full shade shows instead, so a shadow has the ground's own colours. Under
leaves a little under half the sun comes through, the ground kit's own figure, and the two copies are mixed by it.
At dusk three pictures come out: the colour alone, the glow alone (window glass, lenses, the clock), and the two together.

A plan laid in blocks (plan-port.cjs) is composed by window: WINDOW="x0 y0 x1 y1" in metres. Every place and every draw of chance is
taken in the whole picture's pixels, and the window is drawn PAD pixels too big and cut, so two windows that touch join exactly.
The region's plan (plan-region.cjs) lays squares of open country under those blocks, each one picture of land and water together with a mask of
which is which, and has several shores with a bank to show."""
import json, os, sys
import numpy as np
from PIL import Image
M = 32
plan, ground, out, name, hour = json.load(open(sys.argv[1])), sys.argv[2], sys.argv[3], sys.argv[4], sys.argv[5]
dirs = sys.argv[6:]
FW, FH, LAND, DROP = round(plan['w'] * M), round(plan['h'] * M), round(plan['land'] * M), plan['drop']
BLOCKS = 'floors' in plan; PAD = 8 if BLOCKS else 0
box = [round(float(v) * M) for v in os.environ['WINDOW'].split()] if 'WINDOW' in os.environ else [0, 0, FW, FH]
OX, OY, W, H = box[0] - PAD, box[1] - PAD, box[2] - box[0] + 2 * PAD, box[3] - box[1] + 2 * PAD          # the window's corner and size
NIGHT = hour == 'dusk'
# a plan may give its land as rectangles [x0, y0, x1, y1] and its water as bands [y0, y1]; without them the land is the top and the sea the rest
TOP = round(plan.get('floorTop', 0) * M); isle = np.zeros((H, W), bool)
Image.MAX_IMAGE_PIXELS = None
load = lambda p: np.asarray(Image.open(p).convert('RGBA'))
for a, b, c, d in plan.get('lands') or [[0, 0, plan['w'], plan['land']]]: isle[max(0, round(b * M) - OY):max(0, round(d * M) - OY), max(0, round(a * M) - OX):max(0, round(c * M) - OX)] = True
cache = {}
def cell(n):
    if n in cache: return cache[n]
    d = next((d for d in dirs if os.path.exists(f'{d}/{n}.json')), None)
    if d is None: raise SystemExit(f'no cell {n}')
    j = json.load(open(f'{d}/{n}.json')); c = dict(j=j, dir=d, px=j['px'], py=j['py'], front=j.get('front', j['py'])); cache[n] = c; return c
def full(n):                                             # its pictures, read when it is first drawn
    c = cell(n)
    if 'img' in c: return c
    d, j = c['dir'], c['j']; has = lambda s: os.path.exists(f'{d}/{n}{s}.png')
    c['img'] = load(f'{d}/{n}{"-dusk" if NIGHT and has("-dusk") else ""}.png')
    c['glow'] = load(f'{d}/{n}-glow.png') if NIGHT and has('-glow') else None
    c['depth'] = None
    if has('-below'):                                    # how many rows of the hull lie between this pixel and the waterline above it
        b = load(f'{d}/{n}-below.png')[..., 3] > 0; e = np.zeros(b.shape, np.int32); q = np.zeros(b.shape[1], np.int32)
        for r in range(b.shape[0]): q = np.where(b[r], q + 1, 0); e[r] = q
        c['depth'] = e
    return c
def leant(n, s):                                         # a car on a slope: its columns stepped by s pixels a metre, so that upright lines stay upright
    if (n, s) in cache: return cache[n, s]
    c = full(n); q = dict(c)
    for k in ('img', 'glow'):
        if c[k] is None: continue
        q[k] = np.zeros_like(c[k]); h = len(c[k])
        for x in range(c[k].shape[1]):
            d = -int(round((x - c['px']) * s / M)); a, b = max(0, d), min(h, h + d); q[k][a:b, x] = c[k][a - d:b - d, x]
    cache[n, s] = q; return q
def shadow_of(n):
    c = cell(n); s = c['j'].get('shadow')
    if NIGHT or not s or not os.path.exists(f'{c["dir"]}/{n}-shadow.png'): return None
    if 'shadow' not in c: c['shadow'] = (load(f'{c["dir"]}/{n}-shadow.png')[..., 3], s['px'], s['py'])
    return c['shadow']
def clip(x, y, w, h):
    x -= OX; y -= OY; x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x + w, W), min(y + h, H)
    return None if x1 <= x0 or y1 <= y0 else (slice(y0, y1), slice(x0, x1), slice(y0 - y, y1 - y), slice(x0 - x, x1 - x))
def strips(n, h):
    fs = sorted((f for f in os.listdir(ground) if f.startswith(n + '-') and f.endswith('.png')), key=lambda f: int(f[:-4].split('-')[-1]))
    return np.concatenate([load(f'{ground}/{f}') for f in fs], 1)[:h, :, :3]
levels = [0] if NIGHT else [0, 3]; LEAF = .45          # how much sun comes through leaves or a rail (shade 2); 3 is full shade
WILDS = [[x, y, x + 64, y + 64] for x, y in plan.get('wilds', [])]
def blocks(tag, boxes, base=None):
    o = np.zeros((H, W, 3), np.uint8) if base is None else base.copy()
    for k, (a, b, c, d) in enumerate(boxes):
        q = clip(round(a * M), round(b * M), round(c * M) - round(a * M), round(d * M) - round(b * M))
        if q: o[q[0], q[1]] = np.asarray(Image.open(f'{ground}/{tag}-{k}.png').convert('RGB'))[q[2], q[3]]
    return o
if BLOCKS:
    wild = {s: blocks(f'wild-{hour}-{s}', WILDS) if WILDS else None for s in levels}
    floors = {s: blocks(f'floor-{hour}-{s}', plan['floors'], wild[s]) for s in levels}; TOP, LAND = 0, H - DROP
    bands, seas = [(0, H)], [{s: blocks(f'sea-{hour}-{s}', plan['waters'], wild[s]) for s in ([0] if NIGHT else [0, 3])}]; del wild
    shores = []
    for n, b in [('shore', plan['shore']['box'])] + [('shore-' + s['name'], s['box']) for s in plan.get('shores', [])]:
        bx = [round(v * M) for v in b]; sk = clip(bx[0], bx[1], bx[2] - bx[0], bx[3] - bx[1])
        if sk: isle[sk[0], sk[1]] |= load(f'{ground}/{n}-mask.png')[sk[2], sk[3]][..., 3] > 0; shores.append((n, sk))
    hard = isle.copy()                                   # land that ends at a wall or a bank
    if WILDS:
        w = np.zeros((H, W), bool)
        for k, (a, b, c, d) in enumerate(WILDS):
            q = clip(round(a * M), round(b * M), 64 * M, 64 * M)
            if q: w[q[0], q[1]] = np.asarray(Image.open(f'{ground}/wild-land-{k}.png').convert('L'))[q[2], q[3]] > 0
        for a, b, c, d in plan['drawn']: w[max(0, round(b * M) - OY):max(0, round(d * M) - OY), max(0, round(a * M) - OX):max(0, round(c * M) - OX)] = False
        isle |= w; del w
else:
    floors = {s: strips(f'floor-{hour}-{s}', LAND - TOP) for s in levels}
    bands = [(round(a * M), round(b * M)) for a, b in plan['seas']] if 'seas' in plan else [(LAND + DROP, H)]
    seas = [{s: load(f'{ground}/sea{k or ""}-{hour}-{s}.png')[..., :3] for s in ([0] if NIGHT else [0, 3])} for k in range(len(bands))]
# ---- where each piece goes
place = {}
def spot(i, water):
    if NIGHT and 'eve' in i: i['c'] = i['eve']            # the clock tells the hour of the picture
    c = cell(i['c'])
    if 'on' in i: p = place[i['on']]; x, y = p[0] + i['dx'], p[1] + i['dy']; key = p[2] + 0.3 + i['dy'] / 3200
    else: x = round(i['x'] * M); y = round(i['y'] * M) + (DROP if water else 0) - round(i.get('z', 0) * 24.5) - (c['front'] - c['py'] if not water else 0); key = i.get('key', i['y'])
    place.setdefault(i.get('id', i['c']), (x, y, key)); return x, y, key
sheets = [(i, *spot(i, True)) for i in plan.get('sheets', [])]
items = [(i, *spot(i, False)) for i in plan['items']] + [(i, *spot(i, True)) for i in plan.get('water', [])]
wet = set(id(i) for i in plan.get('water', []))
items.sort(key=lambda q: q[3])
# ---- the shade on the ground
shade = np.zeros((H, W), np.uint8)
def cast(i, x, y, shade=shade):
    j = cell(i['c'])['j'].get('shadow')
    if not j or i.get('noShadow') or (i.get('z') and shade is not deck) or clip(x - j['px'], y - j['py'], j['w'], j['h']) is None: return
    s = shadow_of(i['c'])
    if s is None: return
    a, px, py = s; k = clip(x - px, y - py, a.shape[1], a.shape[0])
    v = a[k[2], k[3]]; lv = np.where(v >= 200, 3, np.where(v > 0, 2, 0)); m = shade[k[0], k[1]]; np.maximum(m, lv.astype(np.uint8), out=m)
deck = np.zeros((H, W), np.uint8)                        # what stands on a bridge shades the bridge
for i, x, y, _ in items: cast(i, x, y)
for i, x, y, _ in items:
    if i.get('deck'): cast(i, x, y, deck)
img = np.zeros((H, W, 3), np.uint8); glow = np.zeros((H, W, 4), np.uint8)
def pick(src, lv):
    r = src[0].copy()
    if 3 in src: np.copyto(r, src[3], where=(lv == 3)[..., None]); m = lv == 2; r[m] = (r[m] * LEAF + src[3][m] * (1 - LEAF)).astype(np.uint8)
    return r
wy = LAND + DROP
for (a, b), q in zip(bands, seas): b = min(b, H, a + q[0].shape[0]); img[a:b] = pick({s: v[:b - a] for s, v in q.items()}, shade[a:b])
if BLOCKS: f = pick(floors, shade); img[isle] = f[isle]; del f
else: f = pick(floors, shade[TOP:LAND]); img[TOP:LAND][isle[TOP:LAND]] = f[isle[TOP:LAND]]; del f
if 'lands' in plan:    # a dark line where the land ends without a face to show: its back and its ends
    g = hard if BLOCKS else isle; e = np.zeros_like(g); e[:, 1:] |= g[:, :-1]; e[:, :-1] |= g[:, 1:]; e[:-1] |= g[1:]; e[:, 2:] |= g[:, :-2]; e[:, :-2] |= g[:, 2:]; e[:-2] |= g[2:]; e &= ~isle; img[e] = (img[e] * .45).astype(np.uint8); del e
# the shade as a colour change, for the decks that are pictures and not floor: the ground's own ratio of shade to sun
dark = None if NIGHT else np.array(plan['dark']) if 'dark' in plan else (floors[3].reshape(-1, 3).mean(0) / floors[0].reshape(-1, 3).mean(0))
def dim(v, lv):
    for s, f in ((3, dark), (2, dark + (1 - dark) * LEAF)): h = lv == s; v[h] = (v[h] * f).astype(np.uint8)
for n, sk in shores if BLOCKS else []:                   # each shore's bank and turf lip, in the shade that falls there
    e = load(f'{ground}/{n}-{hour}.png')[sk[2], sk[3]]; m = e[..., 3] > 0; v = e[..., :3].copy()
    if dark is not None: dim(v, shade[sk[0], sk[1]])
    img[sk[0], sk[1]][m] = v[m]
# ---- under the water: a hull or a pile fades into the sea in three flat steps and is gone
FOAM = np.array([[0x6d, 0x8a, 0x90], [0x9a, 0xb4, 0xb6], [0xc6, 0xd7, 0xd6], [0xe2, 0xeb, 0xe9]], np.float32)
def hsh(a, b): h = (a * 374761393 + b * 668265263) & 0xffffffff; h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff; return ((h ^ (h >> 16)) & 0xffff) / 65535.0
def lace(r, q, thin=0.0):
    r, q = r.astype(np.int64) + OY, q.astype(np.int64) + OX; a = hsh(q // 4, r // 6) * .55 + hsh(q // 19, r // 12 + 7) * .45; c = hsh(q // 7, r // 5 + 31); r, q = r - OY, q - OX
    for f, lo, hi in ((0, 0, .3), (1, .3, .72), (2, .72, 1.01)):
        m = (a > .54 + thin) & (c >= lo) & (c < hi); v = FOAM[f] * (np.array([.5, .56, .72]) if NIGHT else 1); img[r[m], q[m]] = (img[r[m], q[m]] * .25 + v * .75).astype(np.uint8)
HEAD = dict(e=(1, 0), w=(-1, 0), n=(0, -1), s=(0, 1), ne=(.707, -.707), nw=(-.707, -.707), se=(.707, .707), sw=(-.707, .707))
def wake(i, x, y):
    # the broken water behind a boat with way on: dashes only, and it stops. The game draws the living one.
    c = cell(i['c']); m = c['j']['metres']; hx, hy = HEAD[i['c'].split('_')[-1]]; rng = np.random.default_rng(i.get('seed', 5)); L, B = m['L'] / 2, m['W'] / 2; R, Q = [], []
    for s in np.arange(0, 7.5 * i['wake'], .05):
        for side in (-1, 1, 0):
            if rng.random() > (.9 if side else .6) * (1 - s / (8 * i['wake'])): continue
            off = side * (B * .8 + s * .2) + rng.normal(0, .12 if side else B * .35); a = -(L + s - .3); gx, gy = hx * a - hy * off, hy * a + hx * off
            n = int(rng.integers(2, 7)); X, Y = int(x + gx * M), int(y + gy * M * .6428); R += [Y] * n; Q += range(X, X + n)
    R, Q = np.array(R) - OY, np.array(Q) - OX; ok = (R >= (0 if 'lands' in plan else wy)) & (R < H) & (Q >= 0) & (Q < W); ok[ok] &= ~isle[R[ok], Q[ok]]; lace(R[ok], Q[ok], -.12)
def rope(l):
    p = place[l['on']]; x0, y0 = p[0] + l['at'][0], p[1] + l['at'][1]; x1, y1 = l['to'][0] * M, l['to'][1] * M - l.get('z', 0) * 24.5; n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1; t = np.linspace(0, 1, n)
    X, Y = np.round(x0 + (x1 - x0) * t).astype(int), np.round(y0 + (y1 - y0) * t + 4 * l.get('sag', 5) * t * (1 - t)).astype(int); X, Y = X - OX, Y - OY; ok = (X >= 0) & (X < W) & (Y >= 0) & (Y < H - 1); X, Y = X[ok], Y[ok]
    if not l.get('wire'): img[Y + 1, X] = (img[Y + 1, X] * .6).astype(np.uint8)
    v = np.array([0x2a, 0x32, 0x3c] if l.get('wire') else [0xb9, 0xa8, 0x82]) * (np.array([.46, .5, .66]) if NIGHT else 1); img[Y, X] = v.astype(np.uint8); glow[Y, X] = 0
def draw(i, x, y, under=False):
    j = cell(i['c'])['j']; k = clip(x - j['px'], y - j['py'], j['w'], j['h'])
    if k is None: return
    c = leant(i['c'], i['slope']) if i.get('slope') else full(i['c']); a = c['img']; s = a[k[2], k[3]]; on = s[..., 3] > 0; dst = img[k[0], k[1]]; g = glow[k[0], k[1]]
    if i.get('behind'): on = on & ~isle[k[0], k[1]]     # lying off the back of the land: the quay hides what is lower than it
    if c['depth'] is not None:
        depth = c['depth'][k[2], k[3]]; b = (depth > 0) & on; dry = on & ~b
        for lo, hi, t in ((1, 2, .34), (3, 5, .62), (6, 9, .84)):
            m = b & (depth >= lo) & (depth <= hi); dst[m] = (s[..., :3][m] * (1 - t) + dst[m] * t).astype(np.uint8)
        # the lace where the water meets it, in the sea rig's own foam ramp: short uneven runs, many gaps
        rows, cols = np.nonzero(b & (depth <= 1)); lace(rows + k[0].start, cols + k[1].start)
        on = dry
    dst[on] = s[..., :3][on]; g[on] = 0
    if c['glow'] is not None: e = c['glow'][k[2], k[3]]; m = (e[..., 3] > 0) & on; g[m] = e[m]
for i, x, y, _ in sheets:
    if i.get('wake'): wake(i, x, y)
    draw(i, x, y)
    if i.get('wake') and dark is not None:               # a boat on her way under a bridge is in its shade as the water round her is
        c = full(i['c']); j = c['j']; k = clip(x - j['px'], y - j['py'], j['w'], j['h'])
        if k: a = c['img'][k[2], k[3]][..., 3] > 0; a = a if c['depth'] is None else a & (c['depth'][k[2], k[3]] == 0); r = img[k[0], k[1]]; dim(r, np.where(a, shade[k[0], k[1]], 0))
for i, x, y, _ in sheets if dark is not None else []:
    j = cell(i['c'])['j']; k = clip(x - j['px'], y - j['py'], j['w'], j['h'])
    if i.get('deck') and k: r = img[k[0], k[1]]; dim(r, np.where(full(i['c'])['img'][k[2], k[3]][..., 3] > 0, deck[k[0], k[1]], 0))
if dark is not None:   # shade that falls on the quay's own coping
    band = slice(0, H) if BLOCKS else slice(TOP if 'lands' in plan else LAND - 90, wy); reg = img[band]; top = np.zeros((H, W), bool)
    for i, x, y, _ in sheets:
        j = cell(i['c'])['j']; k = clip(x - j['px'], y - j['py'], j['w'], j['h'])
        if k: top[k[0], k[1]] |= full(i['c'])['img'][k[2], k[3]][..., 3] > 0
    dim(reg, np.where(top[band] & isle[band], shade[band], 0))
for i, x, y, _ in items:
    if i.get('wake'): wake(i, x, y)
for i, x, y, _ in items: draw(i, x, y)
for l in plan.get('lines', []): rope(l)
for i in plan.get('sky', []): x, y, _ = spot(i, False); draw(i, x, y)
os.makedirs(out, exist_ok=True)
if PAD: img, glow = img[PAD:-PAD, PAD:-PAD], glow[PAD:-PAD, PAD:-PAD]; OX += PAD; OY += PAD; W -= 2 * PAD; H -= 2 * PAD
if NIGHT:
    Image.fromarray(img).save(f'{out}/{name}-colour.png'); Image.fromarray(glow).save(f'{out}/{name}-glow.png')
    m = glow[..., 3] > 0; img[m] = glow[..., :3][m]
Image.fromarray(img).save(f'{out}/{name}.png'); print(name, W, H)
lamps = []
for i, x, y, _ in sheets + items:
    c = cell(i['c'])
    for l in c['j'].get('lamps') or []:
        X, Y = x - c['px'] + l['x'] - OX, y - c['py'] + l['y'] - OY
        if 0 <= X < W and 0 <= Y < H: lamps.append(dict(cell=i['c'], x=int(X), y=int(Y), kind=l.get('kind')))
json.dump(lamps, open(f'{out}/{name}-lamps.json', 'w'), indent=0)
