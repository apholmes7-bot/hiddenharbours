#!/usr/bin/env python3
"""Lay the scene. compose.py <plan.json> <groundDir> <outDir> <name> <day|dusk> <cellsDir>...

Everything is sited in true plan metres at 32 px to the metre and drawn back to front by the row its foot stands on. Shadows are the
rigs' own masks: where one falls, the ground's copy lit under full shade shows instead, so a shadow has the ground's own colours.
At dusk three pictures come out: the colour alone, the glow alone (window glass, lenses, the clock), and the two together.

A plan laid in blocks (plan-port.cjs) is composed by window: WINDOW="x0 y0 x1 y1" in metres. Every place and every draw of chance is
taken in the whole picture's pixels, and the window is drawn PAD pixels too big and cut, so two windows that touch join exactly."""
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
levels = [0] if NIGHT else [0, 2, 3]
def blocks(tag, boxes):
    o = np.zeros((H, W, 3), np.uint8)
    for k, (a, b, c, d) in enumerate(boxes):
        q = clip(round(a * M), round(b * M), round(c * M) - round(a * M), round(d * M) - round(b * M))
        if q: o[q[0], q[1]] = np.asarray(Image.open(f'{ground}/{tag}-{k}.png').convert('RGB'))[q[2], q[3]]
    return o
if BLOCKS:
    floors = {s: blocks(f'floor-{hour}-{s}', plan['floors']) for s in levels}; TOP, LAND = 0, H - DROP
    bands, seas = [(0, H)], [{s: blocks(f'sea-{hour}-{s}', plan['waters']) for s in ([0] if NIGHT else [0, 3])}]
    bx = [round(v * M) for v in plan['shore']['box']]; sk = clip(bx[0], bx[1], bx[2] - bx[0], bx[3] - bx[1])
    if sk: isle[sk[0], sk[1]] |= load(f'{ground}/shore-mask.png')[sk[2], sk[3]][..., 3] > 0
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
def cast(i, x, y):
    j = cell(i['c'])['j'].get('shadow')
    if not j or i.get('noShadow') or i.get('z') or clip(x - j['px'], y - j['py'], j['w'], j['h']) is None: return
    s = shadow_of(i['c'])
    if s is None: return
    a, px, py = s; k = clip(x - px, y - py, a.shape[1], a.shape[0])
    v = a[k[2], k[3]]; lv = np.where(v >= 200, 3, np.where(v > 0, 2, 0)); m = shade[k[0], k[1]]; np.maximum(m, lv.astype(np.uint8), out=m)
for i, x, y, _ in items: cast(i, x, y)
img = np.zeros((H, W, 3), np.uint8); glow = np.zeros((H, W, 4), np.uint8)
def pick(src, lv): r = src[0].copy(); [np.copyto(r, src[s], where=(lv == s)[..., None]) for s in src if s]; return r
wy = LAND + DROP
for (a, b), q in zip(bands, seas): b = min(b, H, a + q[0].shape[0]); img[a:b] = pick({s: v[:b - a] for s, v in q.items()}, np.where(shade[a:b] > 0, 3, 0))
if BLOCKS: f = pick(floors, shade); img[isle] = f[isle]; del f
else: f = pick(floors, shade[TOP:LAND]); img[TOP:LAND][isle[TOP:LAND]] = f[isle[TOP:LAND]]; del f
if 'lands' in plan:    # a dark line where the land ends without a face to show: its back and its ends
    e = np.zeros_like(isle); e[:, 1:] |= isle[:, :-1]; e[:, :-1] |= isle[:, 1:]; e[:-1] |= isle[1:]; e[:, 2:] |= isle[:, :-2]; e[:, :-2] |= isle[:, 2:]; e[:-2] |= isle[2:]; e &= ~isle; img[e] = (img[e] * .45).astype(np.uint8); del e
# the shade as a colour change, for the decks that are pictures and not floor: the ground's own ratio of shade to sun
dark = None if NIGHT else np.array(plan['dark']) if 'dark' in plan else (floors[3].reshape(-1, 3).mean(0) / floors[0].reshape(-1, 3).mean(0))
if BLOCKS and sk:                                        # the headland's bank and turf lip, in the shade that falls there
    e = load(f'{ground}/shore-{hour}.png')[sk[2], sk[3]]; m = e[..., 3] > 0; v = e[..., :3].copy()
    if dark is not None: h = shade[sk[0], sk[1]] > 0; v[h] = (v[h] * dark).astype(np.uint8)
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
    c = full(i['c']); a = c['img']; s = a[k[2], k[3]]; on = s[..., 3] > 0; dst = img[k[0], k[1]]; g = glow[k[0], k[1]]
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
for i, x, y, _ in sheets: draw(i, x, y)
if dark is not None:   # shade that falls on the quay's own coping
    band = slice(0, H) if BLOCKS else slice(TOP if 'lands' in plan else LAND - 90, wy); m = (shade[band] > 0); reg = img[band]; top = np.zeros((H, W), bool)
    for i, x, y, _ in sheets:
        j = cell(i['c'])['j']; k = clip(x - j['px'], y - j['py'], j['w'], j['h'])
        if k: top[k[0], k[1]] |= full(i['c'])['img'][k[2], k[3]][..., 3] > 0
    m &= top[band] & isle[band]; reg[m] = (reg[m] * dark).astype(np.uint8)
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
