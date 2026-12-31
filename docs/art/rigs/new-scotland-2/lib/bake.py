#!/usr/bin/env python3
"""Packs every piece of this kit into sheets for the game side. bake.py <cells> <outDir>
One sheet for each part of the city (lists/parts.json; the yard and the rows need two and more) and each layer: day, dusk, winter, glow, normal, height, and shadow. All layers of a part but the shadows lie the same way, so one place in the manifest serves
them all. No sheet is wider or higher than 4096. manifest.json: where each piece lies, its pivot (the middle of its front wall's foot), its true metres, its lamps, the range of its heights."""
import glob, json, os, sys
from multiprocessing import Pool
import numpy as np
from PIL import Image
CELLS, OUT = sys.argv[1:3]; HERE = os.path.dirname(os.path.abspath(__file__)); LISTS = os.path.join(HERE, '../lists/'); MAXW = 4096; PAD = 2; LAYERS = ('day', 'dusk', 'winter', 'glow', 'normal', 'height')
os.makedirs(OUT, exist_ok=True)
part = {}
BUILT = [q['id'] for q in json.load(open(LISTS + 'parts.json'))['parts']]   # a piece belongs to the first part, in the order of building, that uses it
for i in sorted(json.load(open(LISTS + 'placements.json'))['items'], key=lambda i: BUILT.index(i['part'])): part.setdefault(i['piece'], i['part'])
for k in json.load(open(LISTS + 'wild.json'))['kinds']: part.setdefault(k, 'hill')   # what lies along the new brook comes with the ground
names = sorted(os.path.basename(f)[:-5] for f in glob.glob(CELLS + '/n2_*.json')); cells = {n: json.load(open('%s/%s.json' % (CELLS, n))) for n in names}
def pack(sizes):   # shelves, the tallest first; the width that gives the squarest sheet
    best = None; order = sorted(sizes, key=lambda n: (-sizes[n][1], -sizes[n][0], n)); widest = max(s[0] for s in sizes.values()) + PAD; area = sum((w + PAD) * (h + PAD) for w, h in sizes.values())
    for k in (1, 1.1, 1.25, 1.45, 1.7, 2): 
        W = min(MAXW, max(widest, int((area ** .5) * k))); x = y = sh = 0; at = {}
        for n in order:
            w, h = sizes[n]
            if x + w > W: x = 0; y += sh + PAD; sh = 0
            at[n] = (x, y); x += w + PAD; sh = max(sh, h)
        H = y + sh
        if H <= 4096 and (best is None or W * H < best[0]): best = (W * H, W, H, at)
    if best: return best[1:]
    return None
def pages(names, sizes):   # as few sheets as will hold them, the big ones first
    out = []; rest = sorted(names, key=lambda n: (-sizes[n][0] * sizes[n][1], n))
    while rest:
        lo, hi = 1, len(rest)
        while lo < hi:
            mid = (lo + hi + 1) // 2
            if pack({n: sizes[n] for n in rest[:mid]}): lo = mid
            else: hi = mid - 1
        out.append(sorted(rest[:lo])); rest = rest[lo:]
    return out
SHIP = {n: 'yard' for n in names if n.startswith(('n2_ship_1', 'n2_ship_2', 'n2_ship_3', 'n2_ship_4', 'n2_ship_afloat', 'n2_slip', 'n2_staging', 'n2_launch', 'n2_hammerhead_e'))}; part.update(SHIP)
out = {'schema': 'new-scotland-2/bake@1', 'pixelsPerMetre': 32, 'layers': {'day': 'flat colour, no cast shadow', 'dusk': 'the evening, windows and lamps still dark; add glow for their light', 'winter': 'snow lying', 'glow': 'only what gives light, for adding', 'normal': 'x right, y up the screen, z to the viewer; 128 is nought',
       'height': 'millimetres above -10 m in red (high byte) and green (low byte), from the ground at the pivot', 'shadow': 'a mask on the ground, sheet of its own'}, 'sheets': {}}
jobs = []
for p in [q['id'] for q in json.load(open(LISTS + 'parts.json'))['parts']] + ['spare']:
    mine = [n for n in names if part.get(n, 'spare') == p]
    if mine: P = pages(mine, {n: (cells[n]['w'], cells[n]['h']) for n in mine}); jobs += [(p if len(P) == 1 else '%s-%d' % (p, k + 1), p, m) for k, m in enumerate(P)]
def bake(job):
    p, home, mine = job; total = 0
    W, H, at = pack({n: (cells[n]['w'], cells[n]['h']) for n in mine}); sh = {n: cells[n]['shadow'] for n in mine if cells[n].get('shadow')}; rec = {'part': home, 'size': [W, H], 'sheets': {}, 'pieces': {}}
    for L in LAYERS:
        o = np.zeros((H, W, 4), np.uint8); used = False
        for n in mine:
            f = '%s/%s%s.png' % (CELLS, n, '' if L == 'day' else '-' + L)
            if not os.path.exists(f): continue
            a = np.asarray(Image.open(f).convert('RGBA')); x, y = at[n]; o[y:y + a.shape[0], x:x + a.shape[1]] = a; used = True
        if used: fn = '%s-%s.png' % (p, L); Image.fromarray(o).save(OUT + '/' + fn, optimize=True); rec['sheets'][L] = fn; total += os.path.getsize(OUT + '/' + fn)
    if sh:
        sW, sH, sat = pack({n: (s['w'], s['h']) for n, s in sh.items()}); o = np.zeros((sH, sW), np.uint8)
        for n in sh: a = np.asarray(Image.open('%s/%s-shadow.png' % (CELLS, n))); a = a[..., 3] if a.ndim == 3 and a.shape[2] == 4 else a[..., 0] if a.ndim == 3 else a; x, y = sat[n]; o[y:y + a.shape[0], x:x + a.shape[1]] = a
        fn = p + '-shadow.png'; Image.fromarray(o).save(OUT + '/' + fn, optimize=True); rec['sheets']['shadow'] = fn; total += os.path.getsize(OUT + '/' + fn)
    for n in mine:
        c = cells[n]; q = {'at': [*at[n], c['w'], c['h']], 'pivot': [c['px'], c['py']], 'metres': c.get('metres'), 'lamps': [[l['x'], l['y'], round(l.get('z', 0), 2), l.get('kind', '')] for l in c.get('lamps') or []], 'from': c.get('rig')}
        if c.get('maps'): q['heights'] = c['maps']['range']
        if n in sh: q['shadow'] = {'at': [*sat[n], sh[n]['w'], sh[n]['h']], 'pivot': [sh[n]['px'], sh[n]['py']]}
        q['has'] = [L for L in LAYERS if os.path.exists('%s/%s%s.png' % (CELLS, n, '' if L == 'day' else '-' + L))]; rec['pieces'][n] = q
    return p, rec, total, '%s: %d pieces, %d x %d' % (p, len(mine), W, H)
total = 0
with Pool(4) as pool:
    for p, rec, t, line in pool.imap(bake, jobs): out['sheets'][p] = rec; total += t; print(line)
s = json.dumps(out, separators=(',', ':')); open(OUT + '/manifest.json', 'w').write(s.replace('"n2_', '\n"n2_')); print('%.1f MB in all' % (total / 1e6))
