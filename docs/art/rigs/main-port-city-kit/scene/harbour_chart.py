#!/usr/bin/env python3
"""The harbour plan: how the four harbour scenes and the first key scene lie along one shore. harbour_chart.py <proofsDir>
Buildings, floats and hulls are read from the scene plans and set down where the scenes have them. One map pixel is half a metre."""
import json, math, subprocess, sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
here = Path(__file__).parent; out = Path(sys.argv[1]); K = 2; X0, Y0, MW, MH = -62, -34, 756, 372
F = '/usr/share/fonts/truetype/dejavu/DejaVu%s.ttf'
font = lambda n, f='Sans': ImageFont.truetype(F % f, n)
ink, cream, paper, sea, shelf, slate, channel = '#19262b', '#dedfd4', '#cfc3a2', '#516566', '#687d79', '#394f5a', '#293e48'
grass, stone, roof, brick, street, wood, gold = '#849071', '#a09776', '#61686c', '#a05741', '#bfbfb2', '#8f7f6b', '#dcb94f'
mid = '#4e656e'
plan = {k: json.loads(subprocess.check_output(['node', str(here / 'plan.cjs'), k])) for k in ('marina', 'key', 'fish', 'quay', 'mole')}
# each scene's own corner on the shared ground: Quay Road runs straight through all of them; the mole lies 170 m off it
OX = {'marina': 0, 'key': 204, 'fish': 347, 'quay': 481, 'mole': -20}; OY = {'marina': -15.2, 'key': 0, 'fish': -16.2, 'quay': -17.6, 'mole': 135}
OY['key'] = 26.8 - plan['key']['land']
im = Image.new('RGB', (MW * K, MH * K), sea); d = ImageDraw.Draw(im); P = lambda x, y: ((x - X0) * K, (y - Y0) * K)
def poly(p, c, w=None, wc=None):
    q = [P(*a) for a in p]; d.polygon(q, fill=c)
    if w: d.line(q + [q[0]], fill=wc, width=w, joint='curve')
R = lambda x0, y0, x1, y1, c, **k: d.rectangle([P(x0, y0), P(x1, y1)], fill=c, **k)
ends = {'marina': 26.8, 'key': 26.8, 'fish': 31.8, 'fish2': 45.8, 'quay': 44.4}
# water by depth at the lowest tide
poly([(-20, 26), (72, 26), (72, 96), (-20, 96)], mid); poly([(72, 26), (347, 26), (347, 31), (481, 31), (481, 110), (330, 150), (156, 172), (-20, 172), (-20, 96), (72, 96)], slate)
poly([(455, 44), (690, 44), (690, 74), (560, 150), (500, 180), (420, 120)], channel); poly([(-20, 203), (300, 203), (330, 236), (-20, 236)], channel); c = (420, 212); d.ellipse([P(c[0] - 110, c[1] - 110), P(c[0] + 110, c[1] + 110)], fill=channel); poly([(395, 300), (470, 300), (520, 372), (440, 372)], channel)
# the land
shore = [(-62, -34), (694, -34), (694, 44.4), (481, 44.4), (481, 45.8), (455, 45.8), (455, 31.8), (347, 31.8), (347, 26.8), (0, 26.8), (-14, 34), (-24, 60), (-40, 110), (-24, 168), (-20, 170), (156, 170), (156, 204), (-20, 204), (-36, 214), (-62, 218)]
poly(shore, grass, 4, paper); R(0, 14, 347, 26.8, stone); R(347, 0, 694, 31.8, stone); R(455, 30, 694, 44.4, stone); R(-20, 170, 156, 204, stone)
R(-62, -4, 694, 4, street); d.line([P(-30, 0), P(-44, 60), P(-50, 110), P(-40, 170), P(-20, 187), P(40, 187)], fill=street, width=8 * K, joint='curve')
LEN = dict(liner=(140, 19.6), tanker=(110, 17), yacht245=(74.7, 12.8), packet=(60, 10), yacht165=(50.3, 9.4), exp120=(36.75, 8), trawler=(38, 9), schooner=(38, 7), my84=(25.5, 6.2), sloop88=(27, 6.5), skybridge=(27.4, 7), seiner=(28, 8), dragger=(25, 7), scalloper=(26, 7), tug=(22, 7), barge=(18, 7), convertible=(16.2, 5), lifeboat=(14.6, 4.6), carrier=(14, 5), landing=(18, 5.6), lobster=(12.8, 4.4), cape=(12.8, 4.2), cruiser=(10.2, 3.4), sloop=(9.4, 3.1), skiff=(6, 2.4), tender=(5.8, 2.3), dory=(4.5, 1.6), punt=(4.5, 1.5), dinghy=(4, 1.6))
ANG = dict(e=0, se=45, s=90, sw=135, w=180, nw=225, n=270, ne=315)
def hull(x, y, L, B, a, col):
    ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a)); q = []
    for u, v in ((.5, 0), (.4, .28), (.22, .46), (-.1, .5), (-.42, .44), (-.5, .3), (-.5, -.3), (-.42, -.44), (-.1, -.5), (.22, -.46), (.4, -.28)): lx, ly = u * L, v * B; q.append((x + lx * ca - ly * sa, y + (lx * sa + ly * ca) * .643))
    poly(q, col, 1, ink)
FLOAT = dict(float_bar=(24, 12), float_lido=(26, 15), float_stage=(15, 11), float_fuel=(18, 5), float_chips=(10, 7), float_oysters=(10, 7), float_coffee=(10, 7), float_ices=(10, 7))
SHED = dict(terminal=(60, 15), portcontrol=(12, 9), shed=(26, 13), bonded=(26, 13), customs=(26, 13), coldstore=(34, 16), bunkers=(33, 15), fishhall=(45, 13), icehouse=(9.2, 9), yachtclub=(26, 12), marinaoffice=(13.6, 7), boatshed=(23, 16), hotel=(24, 14), exchange=(20, 12), chapel=(14, 22), canneryLofts=(31, 18))
for k in ('marina', 'key', 'fish', 'quay', 'mole'):
    p, ox, oy = plan[k], OX[k], OY[k]; pos = {}
    for i in p['items']:
        n = i['c']
        if n in SHED or (n[0].islower() and any(q.isupper() for q in n)):
            w, dp = SHED.get(n, (9, 9)); x, y = i['x'] + ox, i['y'] + oy; R(x - w / 2, y - dp * .8, x + w / 2, y, roof if n in SHED else '#8a6256', outline=ink)
        elif n.startswith('box'): w = {'boxes_a': 19, 'boxes_b': 25, 'boxes_c': 12.5, 'boxes_d': 24.7}.get(n, 6); R(i['x'] + ox - w / 2, i['y'] + oy - 2.6, i['x'] + ox + w / 2, i['y'] + oy, '#b0713f', outline=ink)
        elif n.startswith(('tallcrane', 'crane')): x, y = i['x'] + ox, i['y'] + oy; R(x - 6, y - 6, x + 6, y + 3, None, outline=gold, width=3)
    for i in p['water']:
        n = i['c']; x = i.get('x'); on = i.get('on')
        if on: a = pos[on]; x, y = a[0] + i['dx'] / 32, a[1] + i['dy'] / 32
        else: x, y = i['x'] + ox, i['y'] + oy + (1.75 if k != 'mole' or i['y'] > 60 else 0)
        pos[i.get('id') or n] = (x, y)
        if n.startswith('pon_'):
            _, o, L, w = n.split('_'); L, w = float(L), int(''.join(q for q in w if q.isdigit())) / 10
            R(*((x - L / 2, y - w * .32, x + L / 2, y + w * .32) if o == 'ew' else (x - w / 2, y, x + w / 2, y + L * .643)), wood)
        elif n.startswith('marina_float'): R(x - 12, y + 4, x + 12, y + 6, wood); [R(x + s - .6, y + 6, x + s + .6, y + 11, wood) for s in (-11.4, -5.7, 0, 5.7, 11.4)]
        elif n.startswith('jetty'): w = 6 if 'steel' in n else 4; R(x - w / 2, y - 1.75, x + w / 2, y + 10, stone)
        elif n.startswith('brow'): R(x - .8, y, x + .8, y + 6, paper)
        elif n in FLOAT: w, dp = FLOAT[n]; R(x - w / 2, y - dp * .32, x + w / 2, y + dp * .32, brick if n != 'float_lido' else '#7fb3b3', outline=ink)
        else:
            q = n.split('_'); b = q[0].rstrip('bc') if q[0] not in LEN else q[0]
            if b in LEN: hull(x, y, *LEN[b], ANG.get(q[-1] if q[-1] in ANG else q[1], 0), cream if not i.get('wake') else paper)
d.ellipse([P(c[0] - 110, c[1] - 110), P(c[0] + 110, c[1] + 110)], outline=cream, width=1)
def dashed(p, step=20):
    for (x, y), (u, v) in zip(p, p[1:]):
        n = math.hypot(u - x, v - y)
        for i in range(0, int(n), step): a, b = i / n, min(1, (i + step / 2) / n); d.line([P(x + (u - x) * a, y + (v - y) * a), P(x + (u - x) * b, y + (v - y) * b)], fill=cream, width=2)
dashed([(480, 338), (430, 240), (330, 222), (180, 224)]); dashed([(430, 240), (500, 130), (580, 74)]); dashed([(330, 180), (240, 140), (170, 128), (60, 128)]); dashed([(430, 240), (420, 110), (420, 82)])
for x, y, g in [(154, 172, 1), (438, 300, 1), (498, 300, 0)]: q = P(x, y); d.ellipse((q[0] - 5, q[1] - 5, q[0] + 5, q[1] + 5), fill='#4b8963' if g else '#b96b51', outline=cream)
# the scenes' frames
for k, col in (('marina', gold), ('key', cream), ('fish', gold), ('quay', gold), ('mole', gold)):
    p = plan[k]; a, b = P(OX[k], max(OY[k], Y0 + 1)), P(OX[k] + p['w'], OY[k] + p['h']); d.rectangle([a, b], outline=col, width=3)
def badge(dr, x, y, t, r=15, col=brick): dr.ellipse((x - r, y - r, x + r, y + r), fill=col, outline=cream, width=2); dr.text((x, y), t, font=font(r, 'Sans-Bold'), fill=cream, anchor='mm')
for t, x, y in (('1', 193, 78), ('2', 214, 78), ('3', 357, 72), ('4', 666, 72), ('5', 146, 214)): badge(d, *P(x, y), t, col=ink if t == '2' else brick)
def label(x, y, s, n=15): d.text(P(x, y), s, font=font(n, 'SansCondensed-Bold'), fill=cream, stroke_width=3, stroke_fill=channel, anchor='mm')
for x, y, s in ((420, 262, '220 m TURNING CIRCLE'), (500, 332, 'TO THE MOUTH'), (270, 100, 'YACHT FAIRWAY'), (-28, -20, 'BATTERY WOOD'), (600, 200, 'HARBOUR')): label(x, y, s)
W, H = MW * K + 60, 1240; page = Image.new('RGB', (W, H), cream); v = ImageDraw.Draw(page); T = lambda x, y, s, n=17, f='Sans', c=ink, **k: v.text((x, y), s, font=font(n, f), fill=c, **k)
T(32, 18, 'HARBOUR ATLAS    /    CAPITAL REGION', 15, 'SansCondensed-Bold'); T(28, 36, 'The working harbour', 54, 'Serif'); T(W - 32, 66, 'PROPOSED   /   02', 16, 'SansCondensed-Bold', anchor='ra'); v.line((30, 112, W - 30, 112), fill=ink, width=2); page.paste(im, (30, 128))
y = 128 + MH * K + 22; cw = (W - 60) // 5
for i, (t, a, b) in enumerate([('The marinas', '204 × 111 m', ['22 small craft to 12 m, 2.5 m', '11 yachts to 37 m, 5.5 m', 'T-head for 50 m and 75 m, 5.5 m', 'Bar, food, sea baths, bandstand', 'Fuel float, boat yard and lift']), ('First key scene', '143 × 84 m', ['Hotel, chapel, Tide Exchange', 'Landing steps, the crane', 'Drawn already, unchanged']), ('The Fish Quay', '134 × 94 m', ['Three jetties, berths to 38 m, 5.5 m', 'Fish hall, ice house', 'Cold store, supply crane']), ('The Long Quay', '196 × 95 m', ['Packet berth, 60 m, 8 m', 'Tanker berth, 110 m, 8 m', 'Three cranes, box park, bunkers', 'Port control']), ('The Passenger Mole', '176 × 96 m', ['Liner berth, 140 m, 8 m', 'Terminal, customs, taxi rank', '17 yachts stern-to, to 50 m, 5.5 m', 'Shelters the marinas'])]):
    x = 30 + i * cw; badge(v, x + 14, y + 16, str(i + 1), 13, ink if i == 1 else brick); T(x + 36, y, t, 21, 'Serif'); T(x + 36, y + 28, a, 14)
    for j, s in enumerate(b): T(x + 36, y + 54 + j * 21, s, 13)
y = H - 118; v.line((30, y, W - 30, y), fill=stone); T(30, y + 14, 'LOW-WATER DEPTH', 13, 'SansCondensed-Bold')
for i, (c_, s) in enumerate(((mid, '2.5 m'), (slate, '5.5 m'), (channel, '8 m'))): v.rectangle((170 + i * 100, y + 14, 190 + i * 100, y + 26), fill=c_); T(196 + i * 100, y + 12, s, 13)
v.rectangle((520, y + 17, 620, y + 23), fill=ink); v.rectangle((620, y + 17, 720, y + 23), outline=ink); T(730, y + 12, '100 m', 13); T(820, y + 12, 'Plain water has no depth set. North is up. Gold frames are the new scenes.', 13)
T(30, y + 44, 'Hulls that lie north and south are drawn at the depth the game’s camera gives them, 0.64 of their length. Hulls that lie east and west are at full length.', 13)
T(30, y + 68, 'The shore here is 677 m of quay. The approved region is 960 m wide and leaves about 370 m between Battery Wood and the East River, so this plan needs a wider region: a decision for the owner.', 13)
out.mkdir(exist_ok=True); page.save(out / 'harbour-plan.png', optimize=True); print(page.size)
