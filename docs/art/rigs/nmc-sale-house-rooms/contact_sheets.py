"""The review sheets for the sale-house rooms, nearest neighbour only (Pillow).

    python3 docs/art/rigs/nmc-sale-house-rooms/contact_sheets.py

    review/sheet_rooms_1x.png   main's sage cottage room (Interior_sageCottage.png), then each house's eight facings at
                                1x, in sheet order; the centre-gable house's ell is laid in at its recorded offset
    review/sheet_rooms_4x.png   each house's kitchen, bathroom, bedroom and main room at 4x, each from the facing that
                                shows it nearest the camera (the room's box in the sidecar's roomsPx)
"""
import json, os
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..'))
SPR, OUT = os.path.join(HERE, 'sprites'), os.path.join(HERE, 'review')
BG, INK = (78, 88, 78, 255), (226, 226, 214, 255)
HOUSES = ['NmcRooms_ShoreLaneSaltbox.json', 'NmcRooms_CentreGable.json', 'NmcRooms_HipBungalow.json']


def cells_of(png, cols, cw, ch):
    im = Image.open(png).convert('RGBA')
    return [im.crop(((c % cols) * cw, (c // cols) * ch, (c % cols) * cw + cw, (c // cols) * ch + ch)) for c in range(8)]


def composite(side, c):
    """One facing of a house: every box laid at its offset from the first box's pivot, the farther drawn first."""
    boxes = side['boxes']; parts = []
    for b in boxes:
        cell = cells_of(os.path.join(SPR, b['sheet']), b['cols'], b['cellW'], b['cellH'])[c]
        ox, oy = b['cells'][c]['offsetPx']
        parts.append((oy, cell, ox - b['pivotPx'][0], oy - b['pivotPx'][1], b))
    x0 = min(p[2] for p in parts); y0 = min(p[3] for p in parts)
    x1 = max(p[2] + p[1].width for p in parts); y1 = max(p[3] + p[1].height for p in parts)
    im = Image.new('RGBA', (int(x1 - x0), int(y1 - y0)), (0, 0, 0, 0))
    for oy, cell, x, y, b in sorted(parts, key=lambda p: p[0]):
        im.alpha_composite(cell, (int(round(x - x0)), int(round(y - y0))))
    return im, (-x0, -y0)


def label(im, text):
    ImageDraw.Draw(im).text((6, 3), text, fill=INK)


def main():
    os.makedirs(OUT, exist_ok=True)
    rows = []
    ref = json.load(open(os.path.join(ROOT, 'Assets/_Project/Art/Sprites/Interiors/Interiors.json')))
    sage = [r for r in ref['rooms'] if r.get('key') == 'sageCottage'][0]
    rows.append(('existing: Interior_sageCottage (main)', cells_of(os.path.join(ROOT, 'Assets/_Project/Art/Sprites/Interiors/Rooms', sage['sheet']), sage['cols'], sage['cellW'], sage['cellH'])))
    for h in HOUSES:
        side = json.load(open(os.path.join(SPR, h)))
        rows.append((side['name'] + ' (' + ', '.join(b['sheet'] for b in side['boxes']) + ')', [composite(side, c)[0] for c in range(8)]))
    W = max(sum(i.width + 6 for i in r[1]) for r in rows) + 6
    H = sum(max(i.height for i in r[1]) + 22 for r in rows) + 6
    sheet = Image.new('RGBA', (W, H), BG); y = 6
    for name, ims in rows:
        ImageDraw.Draw(sheet).text((6, y), name, fill=INK); y += 16; x = 6
        for i in ims: sheet.alpha_composite(i, (x, y)); x += i.width + 6
        y += max(i.height for i in ims) + 6
    sheet.save(os.path.join(OUT, 'sheet_rooms_1x.png'))

    tiles = []
    for h in HOUSES:
        side = json.load(open(os.path.join(SPR, h)))
        for need in ['kitchen', 'bathroom', 'bedroom', 'main room']:
            b = next(b for b in side['boxes'] if any(q['need'] == need for q in b['rooms']))
            q = next(q for q in b['rooms'] if q['need'] == need)
            best = max(range(8), key=lambda c: (b['cells'][c]['roomsPx'][q['id']][3] - b['pivotPx'][1]) + 0.01 * (c % 2))
            cell = cells_of(os.path.join(SPR, b['sheet']), b['cols'], b['cellW'], b['cellH'])[best]
            x0, y0, x1, y1 = b['cells'][best]['roomsPx'][q['id']]
            box = (max(0, int(x0) - 6), max(0, int(y0) - 30), min(cell.width, int(x1) + 7), min(cell.height, int(y1) + 7))
            crop = cell.crop(box); bg = Image.new('RGBA', crop.size, BG); bg.alpha_composite(crop)
            t = bg.resize((crop.width * 4, crop.height * 4), Image.NEAREST)
            frame = Image.new('RGBA', (t.width, t.height + 16), BG); frame.alpha_composite(t, (0, 16))
            label(frame, '%s: %s (%s), cell %d' % (side['name'], q['name'], need, best)); tiles.append(frame)
    cols = 4; cw = max(t.width for t in tiles); rh = []
    for r in range(0, len(tiles), cols): rh.append(max(t.height for t in tiles[r:r + cols]))
    sheet = Image.new('RGBA', (cols * (cw + 8) + 8, sum(rh) + 8 * (len(rh) + 1)), BG); y = 8
    for r, hgt in zip(range(0, len(tiles), cols), rh):
        x = 8
        for t in tiles[r:r + cols]: sheet.alpha_composite(t, (x, y)); x += cw + 8
        y += hgt + 8
    sheet.save(os.path.join(OUT, 'sheet_rooms_4x.png'))
    print('wrote', sorted(os.listdir(OUT)))


if __name__ == '__main__':
    main()
