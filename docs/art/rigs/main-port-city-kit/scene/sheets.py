#!/usr/bin/env python3
"""The proofs, from build.sh's pictures. sheets.py <workDir>/out <proofsDir> <plates|marked|scale|check|harbour|fleet|port|joins|windows|region|region-joins>
plates: each scene at 1x and at exactly 4x (nearest neighbour). marked: the dusk scene with a ring at every lamp's own pixel.
scale: the gate's front row at 2x with rulers in metres. check: what a program can tell about the plates.
harbour: the four harbour scenes at 1x and a detail window of each at exactly 4x. fleet: every size of hull side by side, on one scale.
port: the joined waterfront, each mini region at 1x, the whole at one sixth, and a window over each join at exactly 4x. After build.sh region it takes them from the region's pictures.
joins: strips drawn across every cut, compared pixel by pixel with the mini regions on both sides.
windows: every window build.sh has to lay for the region. region: the whole region at one tenth, each mini region at 1x, and a window of four of them at exactly 4x. region-joins: as joins."""
import json, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
Image.MAX_IMAGE_PIXELS = None
src, dst, what = sys.argv[1:4]
PLATES = [('gate-day', 'gate-block-day'), ('gate-dusk', 'gate-block-dusk'), ('key-day', 'key-scene-day'), ('key-dusk', 'key-scene-dusk')]
def font(n):
    for f in ('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',):
        try: return ImageFont.truetype(f, n)
        except OSError: pass
    return ImageFont.load_default()
GROUP = [('street lamp', (120, 235, 255), ('s_lamp', 'promenade_lamp', 'quay_concrete_lamps', 's_power')), ('building', (255, 150, 90), ('hotel', 'exchange', 'chapel', 'shed', 'latch', 'kettle', 'bolt', 'nmc_')), ('crane', (255, 235, 90), ('crane',)), ('boat', (150, 255, 150), ('tug', 'barge', 'cape', 'lobster', 'dragger', 'sloop', 'skiff', 'cruiser', 'tender', 'dory', 'punt')), ('float and quay', (190, 170, 255), ('marina', 'piece', 'landing')), ('stall and string', (255, 150, 230), ('m_', 's_')), ('vehicle', (235, 235, 235), ('v_',))]
def group(c):
    for i, (n, col, pre) in enumerate(GROUP):
        if c.startswith(pre): return i
    return 1
if what == 'plates':
    from concurrent.futures import ThreadPoolExecutor
    def one(p):
        i = Image.open(f'{src}/{p[0]}.png').convert('RGB'); i.save(f'{dst}/{p[1]}.png', optimize=True)
        i.resize((i.width * 4, i.height * 4), Image.NEAREST).save(f'{dst}/{p[1]}-4x.png', compress_level=9)
    with ThreadPoolExecutor(4) as ex: list(ex.map(one, PLATES))
elif what == 'harbour':
    from concurrent.futures import ThreadPoolExecutor
    WIN = dict(quay=(360, 1500), fish=(1000, 1060), mole=(2260, 1500), marina=(140, 2640)); NAME = dict(quay='long-quay', fish='fish-quay', mole='passenger-mole', marina='marinas')
    def one(a):
        k, h = a; i = Image.open(f'{src}/{k}-{h}.png').convert('RGB'); i.save(f'{dst}/harbour-{NAME[k]}-{h}.png', optimize=True); x, y = WIN[k]
        c = i.crop((x, y, x + 1200, y + 680)); f = f'{dst}/harbour-{NAME[k]}-{h}-detail-4x.png'; c.resize((4800, 2720), Image.NEAREST).save(f, compress_level=9)
        b = np.asarray(Image.open(f)); assert (b[::4, ::4] == np.asarray(c)).all() and (b[3::4, 3::4] == np.asarray(c)).all() and (np.asarray(Image.open(f'{dst}/harbour-{NAME[k]}-{h}.png')) == np.asarray(i)).all(); print(NAME[k], h, i.size)
    with ThreadPoolExecutor(4) as ex: list(ex.map(one, [(k, h) for k in WIN for h in ('day', 'dusk')]))
elif what in ('port', 'joins'):
    import os, subprocess
    from concurrent.futures import ThreadPoolExecutor
    here = os.path.dirname(os.path.abspath(__file__)); R = json.loads(subprocess.check_output(['node', '-p', "JSON.stringify(require('./plan.cjs').port.regions)"], cwd=here)); M = 32
    px = lambda b: [round(v * M) for v in b]; pic = lambda n, h: Image.open(next(f for f in (f'{src}/port-{n}-{h}.png', f'{src}/region-{n}-{h}.png') if os.path.exists(f))).convert('RGB')
    def window(h, b, held={}):
        x0, y0, x1, y1 = b; o = Image.new('RGB', (x1 - x0, y1 - y0))
        for n, r in R.items():
            r = px(r)
            if r[0] < x1 and r[2] > x0 and r[1] < y1 and r[3] > y0: held.setdefault((n, h), pic(n, h)); o.paste(held[n, h], (r[0] - x0, r[1] - y0))
        return o
    CUTS = {'x64': (62, 0, 66, 136), 'x268': (266, 0, 270, 136), 'x411': (409, 0, 413, 136), 'x512': (510, 0, 514, 136), 'x240': (238, 136, 242, 264), 'x440': (438, 136, 442, 264), 'y136-west': (0, 134, 370, 138), 'y136-east': (370, 134, 741, 138)}
    if what == 'port':
        dst += '/waterfront'; os.makedirs(dst, exist_ok=True)
        JOIN = {'marinas-to-landing': (249, 38), 'landing-to-fish-quay': (392, 44), 'fish-quay-to-long-quay': (500, 50), 'wood-to-marinas': (45, 50)}
        def one(a):
            h, n = a
            if n in R: i = pic(n, h); i.save(f'{dst}/{list(R).index(n) + 1}-{n}-{h}.png', optimize=True); print(n, h, i.size)
            elif n == 'whole': window(h, px((0, 0, 741, 264)), {}).reduce(6).save(f'{dst}/whole-{h}.png', optimize=True)
            else: x, y = JOIN[n]; c = window(h, (x * M, y * M, x * M + 1200, y * M + 680), {}); c.resize((4800, 2720), Image.NEAREST).save(f'{dst}/join-{n}-{h}-4x.png', compress_level=9)
        with ThreadPoolExecutor(3) as ex: list(ex.map(one, [(h, n) for n in (*R, 'whole', *JOIN) for h in ('day', 'dusk')]))
    else:
        # build.sh draws each strip in one go across the cut, as port-cut-<name>-<hour>.png
        for h in ('day', 'dusk'):
            for n, b in CUTS.items():
                a, w = np.asarray(Image.open(f'{src}/port-cut-{n}-{h}.png').convert('RGB')), np.asarray(window(h, px(b))); bad = int((a != w).any(axis=-1).sum()); print(h, n, a.shape[1], 'x', a.shape[0], 'px, different:', bad); assert not bad
elif what in ('windows', 'region', 'region-joins'):
    import os, subprocess
    from concurrent.futures import ThreadPoolExecutor
    here = os.path.dirname(os.path.abspath(__file__)); R = json.loads(subprocess.check_output(['node', '-p', "JSON.stringify(require('./plan.cjs').region.regions)"], cwd=here)); M = 32; ALL = list(R)
    CUTS = {'x0': (-2, 0, 2, 136), 'x-76': (-78, 0, -74, 100), 'y0-marinas': (160, -2, 268, 2), 'y0-landing': (268, -2, 296, 2), 'y0-long-quay': (600, -2, 741, 2), 'x784': (782, -92, 786, 0), 'x944': (942, -92, 946, 0),
            'x64': (62, 0, 66, 136), 'x268': (266, 0, 270, 136), 'x411': (409, 0, 413, 136), 'x512': (510, 0, 514, 136), 'x240': (238, 136, 242, 264), 'x440': (438, 136, 442, 264), 'y136-west': (0, 134, 370, 138), 'y136-east': (370, 134, 741, 138)}
    TILES = {f't{j}{i}': (-220 + i * 160, -262 + j * 120, -60 + i * 160, -142 + j * 120) for j in range(6) for i in range(8)}
    NEAR = {'north-bridge': (-90, -203), 'east-bridge': (868, -65), 'old-streets': (192, -68), 'rocky-point': (323, 376)}      # 37.5 x 21.25 m of each, shown at exactly 4x
    pic = lambda n, h: np.asarray(Image.open(f'{src}/region-{n}-{h}.png').convert('RGB'))
    if what == 'windows': sys.stdout.write(''.join(f'{n}\0{" ".join(map(str, b))}\0{h}\0' for n, b in [*R.items(), *(('cut-' + n, b) for n, b in CUTS.items()), *TILES.items()] for h in ('day', 'dusk')))
    elif what == 'region':
        os.makedirs(dst + '/region', exist_ok=True)
        def one(a):
            n, h = a
            if n == 'whole':
                o = Image.new('RGB', (4096, 2304))
                for t, b in TILES.items(): o.paste(Image.open(f'{src}/region-{t}-{h}.png').convert('RGB').reduce(10), ((b[0] + 220) * M // 10, (b[1] + 262) * M // 10))
                o.save(f'{dst}/region/whole-{h}.png', optimize=True)
            elif n[5:] in NEAR:
                n = n[5:]; x, y = ((v - w) * M for v, w in zip(NEAR[n], R[n])); c = Image.open(f'{src}/region-{n}-{h}.png').convert('RGB').crop((x, y, x + 1200, y + 680)); c.resize((4800, 2720), Image.NEAREST).save(f'{dst}/region/{n}-{h}-4x.png', compress_level=9)
            else: k = ALL.index(n) + 1; Image.open(f'{src}/region-{n}-{h}.png').convert('RGB').save(f'{dst}/{"waterfront" if k < 9 else "region"}/{k}-{n}-{h}.png', optimize=True); print(n, h)
        with ThreadPoolExecutor(3) as ex: list(ex.map(one, [(n, h) for n in (*ALL, 'whole', *('near-' + n for n in NEAR)) for h in ('day', 'dusk')]))
    else:
        # each strip was drawn in one go across the cut; where a mini region covers it, the two must be the same
        for h in ('day', 'dusk'):
            for n, b in CUTS.items():
                a = pic('cut-' + n, h); seen = np.zeros(a.shape[:2], bool); bad = 0
                for r, q in R.items():
                    x0, y0, x1, y1 = max(b[0], q[0]), max(b[1], q[1]), min(b[2], q[2]), min(b[3], q[3])
                    if x1 <= x0 or y1 <= y0: continue
                    s, t = (slice((y0 - b[1]) * M, (y1 - b[1]) * M), slice((x0 - b[0]) * M, (x1 - b[0]) * M)), (slice((y0 - q[1]) * M, (y1 - q[1]) * M), slice((x0 - q[0]) * M, (x1 - q[0]) * M)); bad += int((a[s] != pic(r, h)[t]).any(axis=-1).sum()); seen[s] = True
                print(h, n, a.shape[1], 'x', a.shape[0], 'px, both sides covered:', bool(seen.all()), 'different:', bad); assert not bad
elif what == 'fleet':
    cells = src + '/../cells'; F = [[('liner_e', 'Visiting liner', 140)], [('tanker_e', 'Gas tanker', 110)], [('yacht245_e', 'Yacht 245', 74.7), ('packet_w', 'Coastal packet', 60)], [('yacht165_w', 'Yacht 165', 50.3), ('exp120_e', 'Expedition Yacht 120', 36.75), ('sloop88_e', 'Sloop 88', 27)], [('seiner_e', 'Seiner', 0), ('tug_e', 'Harbour tug', 0), ('lobster_e', 'Lobster boat', 0), ('v_box_trailer_e', 'Box trailer', 0), ('p_by_captain', '1.8 m figure', 0)]]
    def cell(n): j = json.load(open(f'{cells}/{n}.json')); return Image.open(f'{cells}/{n}.png').convert('RGBA'), j
    rows = [[(*cell(n), t, L) for n, t, L in r] for r in F]; gap = 70; W = max(sum(c[0].width + gap for c in r) for r in rows) + gap; H = sum(max(c[0].height for c in r) + 110 for r in rows) + 90
    o = Image.new('RGB', (W, H), (58, 92, 100)); d = ImageDraw.Draw(o); f = font(30); g = font(24); y = 30; d.text((gap, 24), 'The fleet on one scale. 32 px to the metre along the hull. Hulls marked new were drawn for this port; the rest are the game’s own.', font=f, fill=(230, 234, 236)); y = 80
    for r in rows:
        h = max(c[0].height for c in r); x = gap
        for im, j, t, L in r:
            o.paste(im, (x, y + h - im.height), im); a = np.asarray(im)[..., 3] > 0; on = np.where(a.any(axis=0))[0]; b = y + h + 16; new = j['name'].startswith(('liner', 'yacht'))
            if L: d.line((x + on[0], b, x + on[-1], b), fill=(255, 236, 150), width=3); [d.line((q, b - 9, q, b + 9), fill=(255, 236, 150), width=3) for q in (x + on[0], x + on[-1])]
            d.text((x + on[0], b + 12), t + (f', {L:g} m' if L else '') + (', new' if new else ''), font=f, fill=(230, 234, 236)); x += max(im.width, 230) + gap
        y += h + 110
    o.save(f'{dst}/harbour-fleet-scale.png', optimize=True); print(o.size)
elif what == 'marked':
    i = Image.open(f'{src}/key-dusk.png').convert('RGB'); d = ImageDraw.Draw(i); L = json.load(open(f'{src}/key-dusk-lamps.json')); n = [0] * len(GROUP)
    for l in L:
        g = group(l['cell']); n[g] += 1; x, y = l['x'], l['y']
        for r, c in ((8, (12, 16, 26)), (7, GROUP[g][1]), (6, GROUP[g][1]), (5, (12, 16, 26))): d.ellipse((x - r, y - r, x + r, y + r), outline=c)
    f = font(22); x = 20; d.rectangle((0, i.height - 50, i.width, i.height), fill=(12, 16, 26))
    for (nm, c, _), k in zip(GROUP, n):
        if not k: continue
        d.ellipse((x, i.height - 34, x + 16, i.height - 18), outline=c, width=2); t = f'{nm} {k}'; d.text((x + 24, i.height - 40), t, font=f, fill=(220, 224, 230)); x += 60 + int(d.textlength(t, font=f))
    i.save(f'{dst}/key-scene-dusk-lamps.png', optimize=True); print(sum(n), 'lamps', n)
elif what == 'scale':
    C = 24.5; Z = 2; box = (0, 600, 1984, 1190); i = Image.open(f'{src}/gate-day.png').convert('RGB').crop(box); foot = round(31.6 * 32) - box[1]; i = i.resize((i.width * Z, i.height * Z), Image.NEAREST); o = Image.new('RGB', (i.width, i.height + 150), (18, 24, 34)); o.paste(i, (0, 0)); d = ImageDraw.Draw(o); f = font(24); g = font(20)
    def bar(x, z0, z1, t, base=foot, side=1):
        a, b = (base - z0 * C) * Z, (base - z1 * C) * Z; X = x * Z
        for w, c in ((7, (12, 16, 26)), (3, (255, 236, 150))): d.line((X, a, X, b), fill=c, width=w); d.line((X - 9, a, X + 9, a), fill=c, width=w); d.line((X - 9, b, X + 9, b), fill=c, width=w)
        tw = d.textlength(t, font=g); q = X + 12 if side > 0 else X - 12 - tw; d.rectangle((q - 4, (a + b) / 2 - 14, q + tw + 4, (a + b) / 2 + 14), fill=(12, 16, 26)); d.text((q, (a + b) / 2 - 12), t, font=g, fill=(255, 240, 180))
    for x, nm, fl in ((20, 'Latch & Keg', (4.25, 3.05)), (330, 'Kettle Stores', (4.2, 2.7)), (892, 'Bolt House', (4.2, 2.85)), (1212, 'Post Office (Nine Mile Creek)', (4.6,))):
        z = 0
        for h in fl: bar(x + (0 if x != 892 else -6), z, z + h, f'{h:.2f} m', side=1 if x != 892 else -1); z += h
    for x, w in ((291, 2.33), (485, 2.33), (662, 2.33)): bar(x - 24, .15, .15 + w, 'door 2.33', side=-1)
    for n, X, Y in (('p_theresa_sweep', 13.4, 33.3), ('p_odile_parcel', 43.6, 33.5), ('p_hector_paper', 38.9, 33.6)): bar(X * 32 + 24, 0, 1.8, '1.80 m', base=round(Y * 32) - box[1])
    d.text((16, i.height + 14), 'The gate block, front row, at 2x. 1 m = 32 px along the ground, 24.5 px up a wall. Bars are true metres laid on the picture.', font=f, fill=(225, 230, 236))
    d.text((16, i.height + 50), 'Latch & Keg, Kettle Stores and Bolt House are the port\'s. The Post Office and the Chandlery are Nine Mile Creek\'s own, drawn by their own kits and unchanged.', font=f, fill=(225, 230, 236))
    d.text((16, i.height + 86), 'Stake truck 8.0 m, pickup with traps 5.4 m, both from the road fleet. People are rig 12 at their own heights; the bars beside them are 1.80 m.', font=f, fill=(225, 230, 236)); o.save(f'{dst}/gate-block-scale.png', optimize=True)
else:
    def lum(a): return a[..., 0] * .2126 + a[..., 1] * .7152 + a[..., 2] * .0722
    for a, b in PLATES:
        i = np.asarray(Image.open(f'{dst}/{b}.png').convert('RGB'))
        assert (i == np.asarray(Image.open(f'{src}/{a}.png').convert('RGB'))).all(), b
        k = np.asarray(Image.open(f'{dst}/{b}-4x.png').convert('RGB')); assert k.shape[0] == i.shape[0] * 4 and all((k[y::4, x::4] == i).all() for y in range(4) for x in range(4)), b; print(b, i.shape[1], 'x', i.shape[0], '; 4x is exact')
    g = np.asarray(Image.open(f'{src}/key-dusk-glow.png').convert('RGBA')); on = g[..., 3] > 0; l = lum(g.astype(float)) * on; from_top = np.argsort(-l, axis=None)[:1]; print('glow pixels', int(on.sum()), 'brightest', g[np.unravel_index(from_top[0], l.shape)].tolist(), 'at', [int(v) for v in np.unravel_index(from_top[0], l.shape)[::-1]])
    c, n = np.unique(g[on][:, :3], axis=0, return_counts=True); order = np.argsort(-lum(c.astype(float)))[:8]; print('brightest colours (count):', [(c[o].tolist(), int(n[o])) for o in order])
    col = np.asarray(Image.open(f'{src}/key-dusk-colour.png').convert('RGB')).astype(float); print('colour picture alone: 99.9th percentile of brightness', round(float(np.percentile(lum(col), 99.9)), 1), 'of 255; the clock', round(float(lum(np.array([255., 246, 224]))), 1))
