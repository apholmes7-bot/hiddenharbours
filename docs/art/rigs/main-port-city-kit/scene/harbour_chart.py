#!/usr/bin/env python3
"""The waterfront plan: the whole drawn waterfront with the eight mini regions it is cut into. harbour_chart.py <proofsDir>
Buildings, streets, floats and hulls are read from plan-port.cjs by port_map.py. One map pixel is half a metre."""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import port_map as M
from port_map import *
out = Path(sys.argv[1]); K = 2; X0, Y0, MW, MH = -14, -8, 770, 330; P = M.plan()
F = '/usr/share/fonts/truetype/dejavu/DejaVu%s.ttf'
font = lambda n, f='Sans': ImageFont.truetype(F % f, n)
im = Image.new('RGB', (MW * K, MH * K), sea); d = ImageDraw.Draw(im); m = M.Map(d, -X0, -Y0, K); m.water()
m.poly([(664, 340), (560, 340), (500, 330), (430, 330), (430, 300), (540, 300)], sea); m.poly([(452, 340), (466, 340), (484, 246), (540, 246), (520, 340)], channel); m.water()
edge = M.land(P); shore = [(760, -10), (760, 78)] + edge + [(-16, 254), (-16, -10)]
m.poly(shore, grass, 4, paper); m.poly([(-16, -10), (48, -10), (48, 2), (66, 14), (54, 34), (44, 60), (42, 206), (28, 230), (36, 243), (19, 250), (-16, 252)], '#66744f')
m.rect(411, 38, 757, QUAY - .5, stone); m.rect(STEP, 60, 757, LOW - .5, stone); m.rect(44, 203, 224, 237, stone)
m.streets(P); n = m.town(P); m.afloat(P); m.circle()
m.dashed([(470, 330), (484, 246), (540, 158), (620, 100)]); m.dashed([(484, 246), (380, 254), (250, 256)]); m.dashed([(484, 246), (480, 150), (480, 112)]); m.dashed([(420, 208), (330, 172), (180, 168)])
R = P['regions']
for b in R.values(): d.rectangle([m.at(b[0], max(b[1], Y0)), m.at(b[2], b[3])], outline=gold, width=3)
def badge(dr, x, y, t, r=15): dr.ellipse((x - r, y - r, x + r, y + r), fill=ink, outline=cream, width=2); dr.text((x, y), t, font=font(r, 'Sans-Bold'), fill=cream, anchor='mm')
AT = {'battery-wood': (12, 124), 'marinas': (258, 124), 'landing': (279, 124), 'fish-quay': (423, 124), 'long-quay': (729, 124), 'passenger-mole': (229, 250), 'fairway': (253, 148), 'turning-basin': (729, 150)}
for i, k in enumerate(R): badge(d, *m.at(*AT[k]), str(i + 1))
def label(x, y, s, n=15): d.text(m.at(x, y), s, font=font(n, 'SansCondensed-Bold'), fill=cream, stroke_width=3, stroke_fill=channel, anchor='mm')
for x, y, s in ((484, 292, '220 m TURNING CIRCLE'), (520, 316, 'TO THE MOUTH'), (330, 194, 'YACHT FAIRWAY'), (20, -2, 'BATTERY WOOD'), (680, 200, 'HARBOUR')): label(x, y, s)
W, H = MW * K + 60, 1206; page = Image.new('RGB', (W, H), cream); v = ImageDraw.Draw(page); T = lambda x, y, s, n=17, f='Sans', c=ink, **k: v.text((x, y), s, font=font(n, f), fill=c, **k)
T(32, 18, 'HARBOUR ATLAS    /    CAPITAL REGION', 15, 'SansCondensed-Bold'); T(28, 36, 'The waterfront', 54, 'Serif'); T(W - 32, 66, 'MINI REGIONS   /   02', 16, 'SansCondensed-Bold', anchor='ra'); v.line((30, 112, W - 30, 112), fill=ink, width=2); page.paste(im, (30, 128))
y = 128 + MH * K + 20; cw = (W - 60) // 4
TEXT = {'battery-wood': ('Battery Wood', ['Headland road, boardwalk, spruce', 'Bank down to the marina cove']), 'marinas': ('The marinas', ['22 small craft, 11 yachts to 37 m', 'Yachts of 50 and 75 m, bar, sea baths']), 'landing': ('The Landing', ['The first key scene: hotel, chapel,', 'Tide Exchange, landing steps, crane']), 'fish-quay': ('The Fish Quay', ['Three jetties, hulls to 38 m', 'Fish hall, ice house, net ground']),
        'long-quay': ('The Long Quay', ['Packet 60 m, tanker 110 m, 8 m water', 'Three cranes, box park, bunkers']), 'passenger-mole': ('The Passenger Mole', ['Liner 140 m, terminal, customs', '17 yachts stern-to, headland tip']), 'fairway': ('The Fairway', ['Yachts under way, race marks', 'Open water, mostly shared sea']), 'turning-basin': ('The Turning Basin', ['Ships and tugs swinging', 'Open water, mostly shared sea'])}
for i, k in enumerate(R):
    b = R[k]; x, yy = 30 + (i % 4) * cw, y + (i // 4) * 132; badge(v, x + 14, yy + 16, str(i + 1), 13); T(x + 36, yy, TEXT[k][0], 21, 'Serif'); T(x + 36, yy + 28, f'{b[2] - b[0]} × {b[3] - b[1]} m', 14)
    for j, s in enumerate(TEXT[k][1]): T(x + 36, yy + 52 + j * 21, s, 13)
y = H - 118; v.line((30, y, W - 30, y), fill=stone); T(30, y + 14, 'LOW-WATER DEPTH', 13, 'SansCondensed-Bold')
for i, (c_, s) in enumerate(((mid, '2.5 m'), (slate, '5.5 m'), (channel, '8 m'))): v.rectangle((170 + i * 100, y + 14, 190 + i * 100, y + 26), fill=c_); T(196 + i * 100, y + 12, s, 13)
v.rectangle((520, y + 17, 620, y + 23), fill=ink); v.rectangle((620, y + 17, 720, y + 23), outline=ink); T(730, y + 12, '100 m', 13); T(800, y + 12, 'Plain water has no depth set. North is up. Gold frames are the mini regions, one picture each by day and at dusk.', 13)
T(30, y + 44, 'Hulls that lie north and south are drawn at the depth the game’s camera gives them, 0.64 of their length. Hulls that lie east and west are at full length.', 13)
T(30, y + 68, f'The drawn waterfront is {P["w"]} × {P["h"]} m and holds {n} buildings. It sits in the 1,280 × 720 m region shown on plan 01, between the North River and the bridgehead.', 13)
out.mkdir(exist_ok=True); page.save(out / 'harbour-plan.png', optimize=True); print(page.size, n, 'buildings')
