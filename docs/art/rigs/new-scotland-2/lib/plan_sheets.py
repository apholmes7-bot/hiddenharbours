"""python3 lib/plan_sheets.py   the plan as pictures to read: review/01 the two ways, 02 the map, 03 the climb and the soundings, 04 the day. Drawn from ground/plan.json and the height files only."""
import json, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); G = R + '/ground/'; OUT = R + '/review/'
P = json.load(open(G + 'plan.json')); O = json.load(open(R + '/../new-scotland-1/ground/plan.json'))
def font(n, b=1): return ImageFont.truetype('/usr/share/fonts/truetype/liberation/LiberationSans-%s.ttf' % ('Bold' if b else 'Regular'), n)
INK, PAPER, GREY, GOLD, RUST = (28, 34, 40), (240, 238, 230), (92, 100, 108), (226, 178, 74), (168, 84, 58)
def hread(f, lo, hi): return lo + (hi - lo) * np.asarray(Image.open(G + f)).astype('f8') / 65535
H = np.vstack([hread('NewScotlandUpper_HeightTex_plan.png', -48, 80), hread('NewScotland_HeightTex_plan.png', -24, 24)])   # 1680 x 1920, two texels a metre, top at y 560
def base():
    gy, gx = np.gradient(H); sh = np.clip(.86 + (gx * .5 + gy * .75) * .42, .42, 1.22); im = np.zeros(H.shape + (3,))
    st = [(-45, (30, 56, 82)), (-20, (44, 80, 102)), (-9, (70, 116, 132)), (-2.2, (118, 160, 162)), (0, (150, 158, 140)), (2.3, (150, 148, 130)), (4, (158, 162, 138)), (14, (142, 160, 118)), (25, (166, 168, 126)), (36, (184, 176, 142)), (50, (120, 142, 110))]
    for i in range(3): im[..., i] = np.interp(H, [s[0] for s in st], [s[1][i] for s in st])
    return Image.fromarray(np.clip(im * sh[..., None], 0, 255).astype('uint8'))
BASE = base(); T = lambda p, k=2: ((p[0] + 480) * k, (560 - p[1]) * k)
COL = {'warehouses': (150, 78, 60), 'tram': (40, 120, 80), 'offices': (230, 220, 190), 'yard': (70, 92, 120), 'works': (120, 96, 74), 'infill': (214, 200, 150), 'rows': (206, 190, 160), 'civic': (236, 206, 120), 'quarry': (110, 110, 116)}
def tree(g, poly, k):
    import random; r = random.Random(7); xs = [p[0] for p in poly]; ys = [p[1] for p in poly]; n = int((max(xs) - min(xs)) * (max(ys) - min(ys)) / 60)
    def ins(x, y):
        c = False; j = len(poly) - 1
        for i in range(len(poly)):
            a, b = poly[i], poly[j]
            if (a[1] > y) != (b[1] > y) and x < (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) + a[0]: c = not c
            j = i
        return c
    for _ in range(n):
        x, y = r.uniform(min(xs), max(xs)), r.uniform(min(ys), max(ys))
        if ins(x, y): X, Y = T((x, y), k); g.polygon([(X, Y - 5 * k / 2), (X - 2.4 * k / 2, Y + 1), (X + 2.4 * k / 2, Y + 1)], fill=(64, 88, 70))
def city(k=2, new=True, old=True, people=None, lamps=False):
    I = BASE.resize((960 * k, 840 * k), Image.LANCZOS) if k != 2 else BASE.copy(); g = ImageDraw.Draw(I)
    for w in P['woods'] + [w for w in O['woods'] if not w['id'].endswith(('_middle', '_north'))]: tree(g, w['poly'], k)
    for l in P['lawns']: g.polygon([T(p, k) for p in l['poly']], fill=(128, 168, 98))
    for l in P['allotments'] + P['gardens']: g.polygon([T(p, k) for p in l['poly']], fill=(150, 130, 92))
    def way(r, c): g.line([T(p, k) for p in r['pts']], fill=c, width=max(2, round(r['width'] * k)), joint='curve')
    for r in O['roads'] + O['lanes'] + O['paths']: way(r, (112, 114, 118))
    for r in P['paths']: way(r, (196, 184, 156))
    for r in P['corners']: way(r, (196, 184, 156) if r['surface'] == 'gravel' else (92, 95, 100))
    for r in P['roads'] + P['lanes']: way(r, (92, 95, 100))
    t = P['tram']; g.rectangle([T((t['street'][0], 402), k), T((t['street'][1], 104), k)], fill=(120, 122, 126)); g.line([T((t['x'], 401), k), T((t['x'], 118), k)], fill=(30, 60, 46), width=max(2, k))
    for b in P['benches']: g.line([T(b['wall'][0], k), T(b['wall'][1], k)], fill=(66, 68, 74), width=max(2, k))
    for s in P['stairs']:
        if s['kind'] == 'up': g.line([T(p, k) for p in s['pts']], fill=(236, 226, 200), width=max(2, round(s['width'] * k)))
        else: e = -1 if s['to'] == 'W' else 1; g.line([T(s['at'], k), T((s['at'][0] + e * (s['z'][1] - s['z'][0]) * 1.76, s['at'][1] - 1.5), k)], fill=(236, 226, 200), width=max(2, 2 * k))
    for l in O['lots']['list']: f = l['footprint']; g.rectangle([T(f[3], k), T(f[1], k)], fill=(170, 170, 172), outline=INK)
    for l in P['lots']['list']:
        f = l['footprint']; c = COL[l['group']]
        if l.get('arc'):
            up = [(l['at'][0] + u / 10 * 38, l['at'][1] + 16 * (1 - (u / 10) ** 2)) for u in range(-10, 11)]; g.polygon([T(p, k) for p in up] + [T((x, y + 7), k) for x, y in up[::-1]], fill=c, outline=INK)
        else: g.rectangle([T(f[3], k), T(f[1], k)], fill=c, outline=INK)
    s = P['slip']; x0, y0 = s['at']
    hull = [(-44, -3), (-42, -4.4), (28, -4.4), (40, -1.6), (43.5, .6), (40, 2), (28, 4.4), (-42, 4.4)]; g.polygon([T((x0 + u, y0 + u * s['axis'] + v), k) for u, v in hull], fill=(176, 66, 58), outline=INK)
    h = P['hammerhead']['at']; X, Y = T(h, k); g.line([T((h[0] - 32, h[1]), k), T((h[0] + 10, h[1]), k)], fill=(40, 90, 66), width=2 * k); g.rectangle([X - 4 * k, Y - 5 * k, X + 4 * k, Y], fill=(40, 90, 66), outline=INK)
    if lamps:
        for q in P['lamps']:
            for p in q['at']: X, Y = T(p, k); g.ellipse([X - 2, Y - 2, X + 2, Y + 2], fill=(255, 226, 120))
    return I
def wrap(g, xy, text, f, w, fill=INK, gap=6):
    x, y = xy; line = ''
    for word in text.split():
        if g.textlength(line + word, font=f) > w: g.text((x, y), line, font=f, fill=fill); y += f.size + gap; line = ''
        line += word + ' '
    g.text((x, y), line, font=f, fill=fill); return y + f.size + gap
def tag(g, p, text, f, fill=INK, to=None, anchor='mm'):
    if to: g.line([p, to], fill=INK, width=2); g.ellipse([to[0] - 4, to[1] - 4, to[0] + 4, to[1] + 4], fill=INK)
    b = g.textbbox(p, text, font=f, anchor=anchor); g.rounded_rectangle([b[0] - 8, b[1] - 5, b[2] + 8, b[3] + 6], 6, fill=PAPER, outline=INK); g.text(p, text, font=f, fill=fill, anchor=anchor)
def title(g, t, s, w): g.text((36, 26), t, font=font(46), fill=INK); return wrap(g, (36, 86), s, font(27, 0), w - 72)
def sheet1():
    W, HH = 1600, 1120; I = Image.new('RGB', (W, HH), PAPER); g = ImageDraw.Draw(I); title(g, 'Two ways to use the room', 'Today New Scotland is the blue box. The room given runs north to the top edge and east to the right edge.', W); c = city(1)
    for n, (x0, name, words) in enumerate([(36, '1  One bigger region', '1,280 x 840 m. No door on the way up, but all of it is loaded at once: twice today\'s ground, and more than Finnigan\'s Landing, which is already hard to load. The east strip would be empty woods.'), (816, '2  A second region on top   (recommended)', 'Today\'s harbour stays as it is, 960 x 560 m. The upper city is its own 960 x 280 m, joined along the whole shared edge. Streets, stairs, the tram and the brook run straight over it. Each half loads alone, and the harbour can be built first. Behind it there is room for a runway of 890 m on level tops.')]):
        k = .56; y0 = 250; w, h = 1280 * k, 1120 * k; g.rectangle([x0, y0, x0 + w, y0 + h], fill=(206, 208, 200), outline=GREY); m = c.resize((int(960 * k), int(840 * k)), Image.LANCZOS); I.paste(m, (x0, int(y0 + h - 840 * k))); g.rectangle([x0, y0, x0 + w, y0 + h], outline=GREY, width=2)
        B = lambda a, b, cc, d, col, ww: g.rectangle([x0 + a * k, y0 + h - d * k, x0 + cc * k, y0 + h - b * k], outline=col, width=ww)
        if n == 0: B(0, 0, 1280, 840, RUST, 6); B(0, 0, 960, 560, (60, 120, 190), 4)
        else: B(0, 560, 960, 840, RUST, 6); B(0, 0, 960, 560, (60, 120, 190), 6)
        if n == 1:   # room for an airfield, in the rest of the room: marked, not drawn
            a = P['airfield']; V = lambda x, y: (x0 + (x - 4360) * k, y0 + h - (y + 1212) * k); R = lambda q, **o: g.rectangle([*V(q['x'][0], q['y'][1]), *V(q['x'][1], q['y'][0])], **o)
            for i in range(0, 1280, 24): [g.line([V(4360 + i, yy), V(4360 + min(i + 14, 1280), yy)], fill=INK, width=3) for yy in (a['region']['y'][0] + 6, a['region']['y'][1] - 4)]
            g.line([V(*p) for p in a['road']['pts']], fill=(120, 122, 126), width=4, joint='curve'); R(a['apron'], fill=(176, 178, 176)); R(a['runway'], fill=(92, 95, 100)); [g.line([V(x, -277), V(x + 26, -277)], fill=PAPER, width=2) for x in range(4770, 5590, 52)]
            [R(q, fill=PAPER, outline=INK) for q in [a['terminal'], a['freightShed']] + a['hangars']]; g.text(V(4384, -122), 'room for an airfield, if one is wanted', font=font(26), fill=INK, anchor='lt')
        g.text((x0, 196), name, font=font(34), fill=RUST if n else INK); wrap(g, (x0, y0 + h + 18), words, font(26, 0), 716)
    I.save(OUT + '01-two-ways.png', optimize=True)
def ferry(g, U, r=1):   # in her berth, bow to the west; the ramp behind her
    hull = [(-159, 40), (-154, 44.6), (-140, 47), (-115, 47), (-101, 44.6), (-96, 40), (-101, 35.4), (-115, 33), (-140, 33), (-154, 35.4)]
    a, b = U(-97, 42), U(-60, 38); g.rectangle([*a, *b], fill=(120, 122, 126), outline=INK); g.polygon([U(*p) for p in hull], fill=(214, 206, 186), outline=INK); a, b = U(-139, 45), U(-116, 35); g.rectangle([*a, *b], fill=(236, 230, 214), outline=INK)
def yachts(g, U, s):   # room for yachts: the deck with the ship of 104 m, the water she turns in, the marina's rows, the path; marked, not drawn
    Y = P['yachts']; GO, DK = (238, 200, 104), (92, 72, 20); w = lambda m: max(1, round(m * s)); (ax, ay), (ex, ey) = Y['quay']['face']; L = Y['quay']['length']; u = ((ex - ax) / L, (ey - ay) / L); n = (-u[1], u[0]); at = lambda a, b: U(ax + u[0] * a + n[0] * b, ay + u[1] * a + n[1] * b); bar = lambda a, b, **o: g.polygon([at(a[0], b[0]), at(a[1], b[0]), at(a[1], b[1]), at(a[0], b[1])], **o)
    T = Y['turning']; (x0, y0), (x1, y1) = U(T['at'][0] - T['r'], T['at'][1] + T['r']), U(T['at'][0] + T['r'], T['at'][1] - T['r']); [g.arc([x0, y0, x1, y1], k, k + 7, fill=GO, width=3) for k in range(0, 360, 14)]
    g.line([U(*p) for p in Y['path']['pts']], fill=GO, width=w(2.4), joint='curve'); M = Y['marina']; bar(M['pontoon']['a'], M['pontoon']['off'], fill=GO); bar(M['link']['a'], M['link']['off'], fill=GO); q = M['screen']; g.rectangle([*U(q['x'][0], q['y'][1]), *U(q['x'][1], q['y'][0])], fill=GO); d = Y['quay']['deck']; bar((0, L), (-d, 0), fill=GO, outline=DK)
    for r in M['rows']:
        lo, hi = r['off']
        for i in range(r['n']):
            if r.get('lie'): a, e, m = r['a0'] + i * r['slot'], r['a0'] + (i + .94) * r['slot'], (lo + hi) / 2; g.polygon([at(a, lo + .6), at(a, hi - .6), at(a + (e - a) * .6, hi - .6), at(e, m), at(a + (e - a) * .6, lo + .6)], fill=PAPER)
            else: a = r['a0'] + (i + .5) * r['slot']; b = r['boats'] * .13; near, tip = (hi - .3, lo + .5) if hi == -d else (lo + .3, hi - .5); g.polygon([at(a - b, near), at(a + b, near), at(a + b, near + (tip - near) * .6), at(a, tip), at(a - b, near + (tip - near) * .6)], fill=PAPER)
    o = 1.2; g.polygon([at(L - a, b + o) for a, b in ((8, 7.6), (22, 14), (60, 15.2), (108, 14.8), (112, 12), (112, 3.2), (108, .4), (60, 0), (22, 1.2))], fill=PAPER, outline=DK); g.polygon([at(L - a, b + o) for a, b in ((44, 3), (96, 3), (96, 12.2), (44, 12.2))], outline=DK)
def landing(g, U, s):   # the helicopters' place on the west heath: a ring and an H; marked, not drawn
    x, y = P['landing']['at']; GO = (238, 200, 104); r = P['landing']['size'][0] / 2; a, b = U(x - r, y + r), U(x + r, y - r); g.line([U(*p) for p in P['landing']['path']['pts']], fill=GO, width=3); g.rectangle([*a, *b], fill=GO, outline=INK, width=2); (cx, cy) = U(x, y); g.text((cx, cy), 'H', font=font(24), fill=INK, anchor='mm')
def sheet2():
    k = 2; c = city(k); I = Image.new('RGB', (1600, 1674), PAPER); g0 = ImageDraw.Draw(I); y = title(g0, 'New Scotland, the city: the map', '%d buildings: today\'s %d in light grey, and %d new. Dashed: where the two regions join. Gold: room kept empty.' % (P['lots']['count']['all'], P['lots']['count']['today'], P['lots']['count']['new']), 1600)
    x0 = 160; m = c.crop((x0, 0, x0 + 1600 + 160, 1680)).resize((1600, int(1680 * 1600 / 1760)), Image.LANCZOS); I.paste(m, (0, y + 14)); g = ImageDraw.Draw(I); S = 1600 / 1760; U = lambda x, yy: ((T((x, yy))[0] - x0) * S, T((x, yy))[1] * S + y + 14); f = font(25)
    for x in range(-400, 480, 16): g.line([U(x, 280), U(x + 8, 280)], fill=PAPER, width=4)
    a, b = U(242.7, 74.9), U(267.7, 62.5); g.rectangle([*a, *b], fill=(120, 126, 124), outline=INK); [g.ellipse([p[0] - q, p[1] - q, p[0] + q, p[1] + q], fill=(172, 182, 171), outline=INK) for p, q in ((U(249.2, 69), 4.8), (U(261.9, 69.4), 3.8))]; a, b = U(269.3, 66.7), U(273.4, 62.5); g.rectangle([*a, *b], fill=(190, 178, 140), outline=INK)
    for q in P['keptEmpty']:
        x, x2, yy, y2 = q['box']; a, b = U(x, y2), U(x2, yy); g.rectangle([*a, *b], fill=(226, 190, 96), outline=INK, width=2); g.text(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2), q['letter'], font=font(28), fill=INK, anchor='mm')
    ferry(g, U); yachts(g, U, k * S); landing(g, U, k * S)
    tag(g, U(311, -248), 'room: home port of the big yachts, and a marina', f, to=U(312, -142)); tag(g, U(233, -122), 'turns here', f); tag(g, U(-204, 190), 'helicopters', f, to=U(-157, 153))
    tag(g, U(372, 546), 'beyond: room for an airfield', f)
    for t, p, to in [('the light', (-250, 60), (-338, 130)), ('ferry', (-196, 14), (-150, 38)), ('Main Street', (-20, 125), (40, 170)), ('cargo quay', (150, 10), None), ('oil store', (262, 14), (256, 58)), ('the great yard, a ship on the slip', (138, -44), (380, -72)), ('hammerhead crane', (388, -13), (437, -54)), ('dry dock', (282, -21), (346, -37)), ('warehouse row', (322, 160), (284, 112)), ('Office Street', (76, 184), (112, 162)), ('market hall', (174, 84), (142, 112)), ('time ball', (160, 186), (187, 162)),
                     ('works quarter', (398, 140), (370, 108)), ('the hill', (106, 254), (150, 250)), ('the tram', (196, 486), (196, 380)), ('tea room', (238, 268), (184, 262)), ('the Long Stair', (-30, 274), (57, 270)), ('High Street', (-150, 262), (-40, 292)), ('hospital', (-140, 334), (-94, 314)), ('the crescent', (115, 362), (139, 328)), ('church', (-40, 372), (12, 344)), ('school', (-80, 352), (-34, 334)), ('round church', (330, 366), (307, 336)), ('look-out', (120, 470), (160, 406)), ('allotments', (252, 446), None), ('quarry', (410, 398), (410, 340)), ('Quarry Road', (405, 230), (460, 220)), ('library, concert hall', (-10, 420), (80, 306)), ('sea walk', (-230, 300), (-226, 322)), ('the strait', (-345, 470), None)]:
        tag(g, U(*p), t, f, to=U(*to) if to else None)
    I.save(OUT + '02-map.png', optimize=True)
def sheet3():
    W = 1600; I = Image.new('RGB', (W, 1500), PAPER); g = ImageDraw.Draw(I); title(g, 'The climb, and the water that meets it', 'Up the tram\'s street from the quay to the top: every street lies level on its own granite wall. Heights in metres above the middle of the tide.', W)
    X = lambda y: 90 + (y - 0) * 3.45; Y = lambda z: 760 - z * 9.2; prof = [(0, 3.4), (100, 4)] + [tuple(p) for p in P['tram']['profile'][1:]]
    g.rectangle([X(-24), Y(0), X(0), Y(-8)], fill=(70, 116, 132)); g.polygon([(X(0), Y(-8))] + [(X(a), Y(b)) for a, b in prof] + [(X(430), Y(42)), (X(430), Y(-8))], fill=(150, 152, 156)); g.line([(X(a), Y(b)) for a, b in prof], fill=INK, width=5)
    for a, z, n in [(100, 4, 'shore road'), (151, 9, 'Office Street'), (186.5, 12.4, 'Rope Row'), (214.5, 15.2, 'Middle Row'), (243, 18.8, 'Long Row'), (260.5, 20.8, 'Halfway: the cars pass'), (291.5, 25.2, 'High Street'), (323, 29.8, 'Church Street'), (355, 34.5, 'Upper Row'), (387, 39.2, 'Top Row'), (402, 41, 'top station')]:
        x, yy = X(a), Y(z); below = n in ('Halfway: the cars pass', 'Middle Row', 'Rope Row', 'High Street', 'Upper Row'); up = 150 if n == 'top station' else 62
        g.line([(x, yy), (x + 46, yy + 40) if below else (x - 60, yy - up)], fill=PAPER if below else GREY, width=2); g.ellipse([x - 6, yy - 6, x + 6, yy + 6], fill=RUST); g.text((x + 50, yy + 34) if below else (x - 64, yy - up - 2), '%s  %.1f' % (n, z), font=font(24), fill=INK, anchor='lt' if below else 'rb')
    g.text((X(4), Y(-3.4)), 'steepest 1 in %.1f, a stair walk on both sides' % (1 / P['tram']['slope']['steepest']), font=font(26), fill=INK); g.text((X(300), Y(-3.4)), 'Quarry Road, for lorries: 1 in %.1f' % (1 / P['roads'][0]['slope']['steepest']), font=font(26), fill=INK)
    g.text((36, 890), 'Soundings along the west edge, where the strait begins', font=font(34), fill=INK); X2 = lambda w: 120 + (w + 700) * 4.2; Y2 = lambda z: 960 + -z * 11; edge = [(-700, -20)] + [tuple(e) for e in P['strait']['edge']]; g.rectangle([X2(-700), Y2(0), X2(-362), Y2(-40)], fill=(70, 116, 132)); g.polygon([(X2(a), Y2(b)) for a, b in edge] + [(X2(-362), Y2(-40)), (X2(-700), Y2(-40))], fill=(120, 112, 96))
    g.rectangle([X2(-362) + 1, Y2(0), W, Y2(-40) + 2], fill=PAPER); col = H[:, 0]; pts = [(X2(559.75 - j / 2 - 932), Y2(col[j])) for j in range(0, 660, 4) if 559.75 - j / 2 - 932 >= -700]; [g.ellipse([a - 3, b - 3, a + 3, b + 3], fill=GOLD) for a, b in pts]
    for w, z in [(-652, -20), (-572, -19.02), (-522, -21.93), (-452, -26.51), (-372, -33.23)]: g.text((X2(w), Y2(z) - 18), '%.0f m' % -z, font=font(26), fill=PAPER, anchor='mb'); g.text((X2(w), Y2(-40) + 6), 'y %d' % w, font=font(22, 0), fill=INK, anchor='mt')
    wrap(g, (36, 1452), 'Brown: the strait\'s own bed on x 4360. Gold: the edge of the new ground. They agree to a millimetre.', font(24, 0), 1500); I.save(OUT + '03-climb-and-soundings.png', optimize=True)
# today's street lamps that stay
GONE = {tuple(q['at']) for q in json.load(open(R + '/lists/placements.json'))['goes'] if q['piece'] == 's_lamp_post'}
OLD = [l['at'] for l in json.load(open(R + '/../new-scotland-1/scenes/lamps.json'))['lamps'] if l['kind'] == 'street lamp' and tuple(l['at']) not in GONE]
def sheet4():
    W = 1600; I = Image.new('RGB', (W, 1640), PAPER); g = ImageDraw.Draw(I); title(g, 'Who is where, through one day', 'Each dot is a person the plan names. The yard\'s whistle and the ferry move the crowd; the lamps climb the hill a street at a time.', W); c = city(2); hrs = [(6.8, 'ten to seven: the crews come down'), (12, 'noon: the time ball falls'), (17.4, 'twenty past five: the ferry is in'), (19.4, 'half past seven: lamps on')]
    for i, (h, n) in enumerate(hrs):
        m = c.copy()
        if h < 7 or h > 17.23: ferry(ImageDraw.Draw(m), lambda x, y: T((x, y)))   # berthed at 17:14, she sleeps here and leaves at 07:00
        if h > 18: m = Image.blend(m, Image.new('RGB', m.size, (20, 26, 44)), .62)
        gg = ImageDraw.Draw(m)
        if h > 18:
            for p in OLD: X, Y = T(p); gg.ellipse([X - 4, Y - 4, X + 4, Y + 4], fill=(255, 222, 120))
            for q in P['lamps']:
                if q['on'] <= 5:
                    for p in q['at']: X, Y = T(p); gg.ellipse([X - 4, Y - 4, X + 4, Y + 4], fill=(255, 222, 120))
        for w in P['day']:
            if w['h'][0] <= h <= w['h'][1]:
                for j in range(w['n']):
                    a = j * 2.4; r = 1.6 * (j ** .5) + .5; X, Y = T((w['at'][0] + r * np.cos(a) * 1.7, w['at'][1] + r * np.sin(a))); gg.ellipse([X - 5, Y - 5, X + 5, Y + 5], fill=(236, 96, 60), outline=(40, 20, 16))
        m = m.crop((640, 190, 1900, 1290)).resize((756, 660), Image.LANCZOS); x, y = 36 + (i % 2) * 772, 216 + (i // 2) * 712; I.paste(m, (x, y + 40)); g.text((x, y), n, font=font(30), fill=INK)
    I.save(OUT + '04-one-day.png', optimize=True)
if __name__ == '__main__': os.makedirs(OUT, exist_ok=True); sheet1(); sheet2(); sheet3(); sheet4()
