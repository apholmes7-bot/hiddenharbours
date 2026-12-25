#!/usr/bin/env python3
"""Sheet 05: the first picture, beside a piece of Finnigan's Landing at the same scale. first_sheet.py <day.png> <dusk.png> <other_day.png> <other_dusk.png> <out.png>
All four are at 32 px a metre and are cut to the same 120 m of width; the sheet shows them at one scale, by day above and at dusk below. Under the shorter one: one screen of the player, 25 x 14 m, at true size."""
import sys
from PIL import Image, ImageDraw, ImageFont
a, b, c, d = [Image.open(p).convert('RGB') for p in sys.argv[1:5]]; W = 1600; GAP = 16; w = (W - 3 * GAP) // 2
F = lambda s, k=1: ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf' % ('-Bold' if k else ''), s)
small = lambda i: i.resize((w, round(i.height * w / i.width)), Image.LANCZOS)
SCREEN = ((1330, 304, 'The trams pass at Halfway'), (1130, 5084, 'The tram\'s lower station, last light'))   # upper left corner in the picture, and what it is
rows = [(small(a), small(c), a), (small(b), small(d), b)]; H = 150 + sum(max(p.height for p in r[:2]) + 70 for r in rows); o = Image.new('RGB', (W, H), (238, 234, 224)); t = ImageDraw.Draw(o)
t.text((GAP, 18), 'The first picture: from the quay to the upper terraces', fill=(30, 40, 48), font=F(38)); t.text((GAP, 74), 'Left: New Scotland. Right: a piece of Finnigan\'s Landing. Both 120 m wide, one scale.', fill=(60, 70, 76), font=F(27, 0)); y = 126
for (l, r, big), name, (sx, sy, what) in zip(rows, ('by day', 'at dusk'), SCREEN):
    t.text((GAP, y), name, fill=(30, 40, 48), font=F(30)); y += 46; o.paste(l, (GAP, y)); o.paste(r, (2 * GAP + w, y)); q = y + r.height + 26
    t.text((2 * GAP + w, q), 'One screen of the player, true size:', fill=(60, 70, 76), font=F(27, 0)); t.text((2 * GAP + w, q + 36), what, fill=(30, 40, 48), font=F(30)); o.paste(big.crop((sx, sy, sx + w, sy + 448)), (2 * GAP + w, q + 86)); y += max(l.height, r.height) + 24
o = o.crop((0, 0, W, y)); assert y <= 4096, 'too high'; o.save(sys.argv[5], optimize=True); print(sys.argv[5], o.size)
