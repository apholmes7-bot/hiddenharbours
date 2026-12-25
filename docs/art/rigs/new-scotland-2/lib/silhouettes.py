#!/usr/bin/env python3
"""Sheet 06: the two cities in black, at one scale, and one screen of each. silhouettes.py <cells> <other cells> <screen.png> <other screen.png> <out.png>
Every shape is the drawn piece itself, all one black, standing on one line; screens are 25 x 14 m cut from the finished pictures."""
import json, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
A, B, SA, SB, OUT = sys.argv[1:6]; W = 1600; GAP = 24; M = 6.4   # pixels to the metre on the sheet
F = lambda s, k=1: ImageFont.truetype('/usr/share/fonts/truetype/liberation/LiberationSans-%s.ttf' % ('Bold' if k else 'Regular'), s)
INK, PAPER = (28, 34, 40), (240, 238, 230)
US = [['n2_hammerhead', 'n2_ship_4', 'n2_plate_shop'], ['n2_church_spire', 'n2_row_church_c', 'n2_time_ball_up', 'n2_ware_4', 'n2_tram_green_full', 'n2_customs', 'n2_church_round', 'n2_row_upper_a', 'n2_concert_hall']]
THEM = [['tallcrane_a', 'liner_w'], ['terminal', 'yachtclub', 'sloop88_w', 'bolt'], ['hotel', 'latch', 'exchange', 'kettle', 'icehouse', 'chapel']]
missing = []
def shape(d, n):
    f = '%s/%s' % (d, n)
    if not os.path.exists(f + '.json'): missing.append(n); return None
    j = json.load(open(f + '.json')); im = np.asarray(Image.open(f + '.png').convert('RGBA'))[..., 3]
    if j.get('front') is not None and 'ship' not in n: im = im[:min(im.shape[0], int(j.get('front', im.shape[0])) + 2)]
    ys, xs = np.where(im > 0); im = im[ys.min():ys.max() + 1, xs.min():xs.max() + 1]; k = M / 32
    a = Image.fromarray(im).resize((max(1, round(im.shape[1] * k)), max(1, round(im.shape[0] * k))), Image.BOX).point(lambda v: 255 if v > (110 if n == 'n2_ship_4' else 48) else 0)   # a pole one point wide in five still shows
    if n != 'n2_ship_4': return a
    near = a.filter(ImageFilter.MaxFilter(5)); ImageDraw.floodfill(near, (a.width // 2, a.height // 2), 128); hull = a.copy(); ImageDraw.floodfill(hull, (a.width // 2, a.height // 2), 128); hull, near, a = [np.asarray(q) for q in (hull, near, a)]
    low = np.array([np.where(c == 128)[0].max() if (c == 128).any() else -1 for c in hull.T]); a = Image.fromarray(np.where((near == 128) & (np.arange(a.shape[0])[:, None] <= low[None]), a, 0).astype(np.uint8)); return a.crop(a.getbbox())   # the ship alone, without the chains and timbers that lie about her on the slip
def row(d, names):
    s = [q for q in (shape(d, n) for n in names) if q]; w = sum(q.width for q in s)
    gap = max(6, min(46, (W - 2 * GAP - w) // max(1, len(s) - 1))) if s else 0
    if s and w + 6 * (len(s) - 1) > W - 2 * GAP: f = (W - 2 * GAP - 6 * (len(s) - 1)) / w; print('row too wide by', round(1 / f, 2), names); s = s[:-1]; return row(d, names[:-1])
    h = max([q.height for q in s] + [20]); o = Image.new('RGB', (W, h + 12), PAPER); x = GAP + (W - 2 * GAP - sum(q.width for q in s) - gap * (len(s) - 1)) // 2
    for q in s: o.paste((0, 0, 0), (x, h - q.height), q); x += q.width + gap
    ImageDraw.Draw(o).rectangle([GAP, h, W - GAP, h + 3], fill=(0, 0, 0)); return o
parts = [('text', 'Two ports in black', 46), ('small', 'Every shape is a drawn piece, all at one scale. The ship lies aslant, as she does on the slip.', 28)]
for t, d, rows in (('New Scotland: gables and spire, a ship on the slip, crane, time ball', A, US), ('Finnigan\'s Landing: flat roofs, brick blocks, a liner and masts', B, THEM)):
    parts.append(('text', t, 34)); parts += [('img', row(d, r)) for r in rows]
parts.append(('text', 'One screen of each, as the player sees it', 34)); w = (W - 3 * GAP) // 2
a, b = [Image.open(p).convert('RGB') for p in (SA, SB)]; h = round(w * 14 / 25); pair = Image.new('RGB', (W, h), PAPER); pair.paste(a.resize((w, h), Image.LANCZOS), (GAP, 0)); pair.paste(b.resize((w, h), Image.LANCZOS), (2 * GAP + w, 0)); parts.append(('img', pair))
H = sum((p[2] + 20) if p[0] != 'img' else p[1].height + 26 for p in parts) + 40; o = Image.new('RGB', (W, H), PAPER); g = ImageDraw.Draw(o); y = 22
for p in parts:
    if p[0] == 'img': o.paste(p[1], (0, y)); y += p[1].height + 26
    else: g.text((GAP, y), p[1], fill=INK, font=F(p[2], p[0] == 'text')); y += p[2] + 20
o.crop((0, 0, W, y)).save(OUT, optimize=True); print(OUT, o.width, y, 'missing:', ' '.join(missing))
