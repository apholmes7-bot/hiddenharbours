#!/usr/bin/env python3
"""What the city's art weighs, counted the way Finnigan's Landing was: RGBA32, one facing, no mips, each piece once; each different 8 px tile once, with light as one channel in the 32 px tiles that hold any.
memory.py <cells> <scene.json>   writes lists/memory.json. A count, not a measurement: nothing was loaded in the game."""
import glob, json, os, sys
import numpy as np
from PIL import Image
CELLS = sys.argv[1]; HERE = os.path.dirname(os.path.abspath(__file__)); L = os.path.join(HERE, '../lists/'); MB = 1024 * 1024
scene = json.load(open(sys.argv[2]))['items']; part = {}
BUILT = [q['id'] for q in json.load(open(L + 'parts.json'))['parts']]   # a piece belongs to the first part, in the order of building, that uses it
for i in sorted(json.load(open(L + 'placements.json'))['items'], key=lambda i: BUILT.index(i['part'])): part.setdefault(i['piece'], i['part'])
for k in json.load(open(L + 'wild.json'))['kinds']: part.setdefault(k, 'hill')   # what lies along the new brook comes with the ground
where = {r: {i['c'] for i in scene if (i['y'] >= 280) == (r == 'upper')} for r in ('harbour', 'upper')}
STAGE = {'n2_ship_1': 'spring', 'n2_ship_2': 'summer', 'n2_ship_3': 'autumn', 'n2_ship_4': 'launch day', 'n2_ship_afloat': 'afloat', 'n2_slip_keel': 'winter, the keel'}
hull = lambda n: next((v for k, v in STAGE.items() if n.startswith(k)), None)
def load(f): return np.asarray(Image.open(f).convert('RGBA'))
def count(n):
    a = load('%s/%s.png' % (CELLS, n)); H, W = [(v + 7) // 8 * 8 for v in a.shape[:2]]; b = np.zeros((H, W, 4), np.uint8); b[:a.shape[0], :a.shape[1]] = a
    t = b.reshape(H // 8, 8, W // 8, 8, 4).swapaxes(1, 2).reshape(-1, 256); t = {hash(r.tobytes()) for r in t[t.reshape(-1, 64, 4)[..., 3].any(1)]}; f = '%s/%s-glow.png' % (CELLS, n); li = 0
    if os.path.exists(f): m = load(f)[..., 3] > 0; H, W = [(v + 31) // 32 * 32 for v in m.shape]; q = np.zeros((H, W), bool); q[:m.shape[0], :m.shape[1]] = m; li = int(q.reshape(H // 32, 32, W // 32, 32).any((1, 3)).sum()) * 1024
    d = '%s/%s-dusk.png' % (CELLS, n); v = np.concatenate([a, load(d)], 2) if os.path.exists(d) else a; k = v.shape[2]; v = v.reshape(-1, k); v = v[v[:, 3] > 0].copy(); return {'whole': a.shape[0] * a.shape[1] * 4, 'tiles': t, 'light': li, 'colours': len(np.unique(v.view('V%d' % k)))}
def total(names, C, seen=None):
    seen = set() if seen is None else seen; n0 = len(seen)
    for n in names: seen |= C[n]['tiles']
    return {'pieces': len(names), 'whole': round(sum(C[n]['whole'] for n in names) / MB, 2), 'tiles': round((len(seen) - n0) * 256 / MB, 2), 'light': round(sum(C[n]['light'] for n in names) / MB, 2)}
if __name__ == '__main__':
    from multiprocessing import Pool
    names = sorted(os.path.basename(f)[:-5] for f in glob.glob(CELLS + '/n2_*.json')); old = sorted({c for r in where.values() for c in r if not c.startswith('n2_') and os.path.exists('%s/%s.png' % (CELLS, c))})
    with Pool(4) as p: C = dict(zip(names + old, p.map(count, names + old, 8)))
    mine = [n for n in names if not hull(n)]; order = [q['id'] for q in json.load(open(L + 'parts.json'))['parts'] if q['id'] != 'harbour'] + ['only for a season or a scene', 'spare: drawn, set down nowhere yet']; spare = set(open(os.path.join(HERE, 'spares.txt')).read().split()); seen = set(); G = {}
    for k in order: G[k] = total([n for n in mine if part.get(n, order[-1 if n in spare else -2]) == k], C, seen)
    G = {k: g for k, g in G.items() if g['pieces']}; all_ = total(mine, C); one = {r: {'new': total([n for n in mine if n in where[r]], C), 'from the kits other towns use, and today\'s harbour': total([n for n in old if n in where[r]], C)} for r in where}
    ship = {v: total([n for n in names if hull(n) == v], C) for v in STAGE.values() if any(hull(n) == v for n in names)}
    json.dump({'schema': 'new-scotland-2/memory@2', 'unit': 'MiB, RGBA32, no mips; whole = every piece as its own picture; tiles = each different 8 px tile once; light = one channel', 'parts': G, 'allNewArt': all_, 'eachRegionAlone': one, 'theHullOneStageAtATime': ship, 'colours': {'piecesWhoseDayAndDuskTogetherHave255ColoursOrFewer': sum(C[n]['colours'] <= 255 for n in names), 'of': len(names)}, 'finnigansLanding': {'ownNewArt': 34.1, 'allowed': 38, 'fromOtherKits': 10.68}}, open(L + 'memory.json', 'w'), indent=1)
    show = lambda k, g: print('%-46s %4d %8.2f %8.2f %6.2f' % (k, g['pieces'], g['whole'], g['tiles'], g['light']))
    for k, g in G.items(): show(k, g)
    show('all new art but the hull', all_); [show(r + ': ' + k[:32], g) for r, v in one.items() for k, g in v.items()]; [show('hull: ' + k, g) for k, g in ship.items()]
