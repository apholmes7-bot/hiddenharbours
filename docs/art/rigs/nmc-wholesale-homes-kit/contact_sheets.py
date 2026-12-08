"""Contact sheets for the wholesale and homes kit: the new sprites beside Nine Mile Creek buildings already in the repo,
at 1x and 4x, nearest neighbour only (no filtering, so a mixel or a smoothed edge shows as what it is).

    python3 docs/art/rigs/nmc-wholesale-homes-kit/contact_sheets.py [spritesDir] [outDir]

Defaults: spritesDir = sprites/ beside this file (bake.cjs's output), outDir = review/ beside this file.
Needs Pillow. Writes:
    sheet_exteriors_1x.png   the hall, the plant (cropped), a wharf shed cell, then the five new exteriors, on one ground line
    sheet_exteriors_4x.png   the same detail crops at 4x: the hall's wall and windows against each new facade and sign
    sheet_night_1x.png       a night preview: each exterior darkened (a flat multiply, standing in for the game's night)
                             with its night overlay drawn on top, as StoreFront draws a NightSprite
    sheet_cutaways_1x.png    the hall's and the plant's walk-in sprites beside the five new ones
    sheet_props_1x.png / sheet_props_4x.png   every shop fixture, the goods and their empty covers, the props
"""
import json, os, sys
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '../../../..'))
NMC = os.path.join(ROOT, 'Assets/_Project/Art/Sprites/Buildings/NineMileCreek')
SRC = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else os.path.join(HERE, 'sprites')
OUT = os.path.abspath(sys.argv[2]) if len(sys.argv) > 2 else os.path.join(HERE, 'review')
GROUND = (88, 96, 84, 255)          # a flat field colour behind the sprites (the grass mid-tone's neighbourhood)
LABEL = (226, 228, 214, 255)
NEW = ['NmcBoatGearWholesaler', 'NmcFishingGearWholesaler', 'NmcHouse_ShoreLaneSaltbox', 'NmcHouse_CentreGable', 'NmcHouse_HipBungalow']


def rgba(p):
    return Image.open(p).convert('RGBA')


def wharf_cell(name):
    """The wharf sheet's camera-facing cell: the one whose door anchor sits lowest on the screen."""
    side = json.load(open(os.path.join(NMC, name + '.json')))
    best = max(side['anchors'], key=lambda a: a['door']['y'])
    im = rgba(os.path.join(NMC, side['sheet'])); c = best['cell']
    return im.crop((c * side['cellW'], 0, (c + 1) * side['cellW'], side['cellH'])), (side['pivotX'], side['pivotY'])


def building(name, kind, folder):
    side = json.load(open(os.path.join(folder, name + '.json')))
    s = side['sprites'][kind]
    return rgba(os.path.join(folder, s['file'])), tuple(s['pivotPx'])


def row(items, scale=1, pad=16, top=24, label=True):
    """items: (image, pivot (x, y) in px from the top-left, caption); stood on one ground line at their pivots."""
    up = max(p[1] for _, p, _ in items) * scale
    down = max(im.height - p[1] for im, p, _ in items) * scale
    W = sum(im.width * scale + pad for im, _, _ in items) + pad
    H = top + up + down + pad
    sheet = Image.new('RGBA', (W, H), GROUND); d = ImageDraw.Draw(sheet); x = pad
    for im, p, cap in items:
        big = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
        sheet.alpha_composite(big, (x, top + up - p[1] * scale))
        if label: d.text((x, 4), cap, fill=LABEL)
        x += im.width * scale + pad
    d.line([(0, top + up), (W, top + up)], fill=(70, 78, 66, 255))
    return sheet


def grid(items, scale, cols, pad=12):
    """items: (image, caption) in a grid, bottom-aligned per row."""
    rows = [items[i:i + cols] for i in range(0, len(items), cols)]
    cw = max(im.width for im, _ in items) * scale + pad
    rh = [max(im.height for im, _ in r) * scale + 22 for r in rows]
    sheet = Image.new('RGBA', (cols * cw + pad, sum(rh) + pad), GROUND); d = ImageDraw.Draw(sheet); y = pad
    for r, h in zip(rows, rh):
        for k, (im, cap) in enumerate(r):
            big = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
            x = pad + k * cw; sheet.alpha_composite(big, (x, y + h - 10 - big.height)); d.text((x, y), cap, fill=LABEL)
        y += h
    return sheet


def night_of(day, overlay):
    """A stand-in for the game's night: the day sprite multiplied flat to a dark blue, the overlay drawn over it."""
    px = day.load(); dark = day.copy(); q = dark.load()
    for y in range(day.height):
        for x in range(day.width):
            r, g, b, a = px[x, y]
            if a: q[x, y] = (int(r * 0.26), int(g * 0.3), int(b * 0.42), a)
    dark.alpha_composite(overlay)
    return dark


def main():
    os.makedirs(OUT, exist_ok=True)
    hall, hp = building('NmcCommunityHall', 'exterior', NMC)
    plant, pp = building('NmcFishPlant', 'exterior', NMC)
    pc = plant.crop((pp[0] - 260, 0, pp[0] + 260, plant.height)); pcp = (260, pp[1])
    shed, sp = wharf_cell('NmcWharf_shed_alma')
    olds = [(hall, hp, 'existing: community hall'), (pc, pcp, 'existing: fish plant (crop)'), (shed, sp, 'existing: wharf shed (alma)')]
    news = [building(n, 'exterior', SRC) + (n.replace('Nmc', ''),) for n in NEW]
    row(olds + news).save(os.path.join(OUT, 'sheet_exteriors_1x.png'))

    # 4x detail: the hall's facade beside the facades and signs of the new work (the same pixel at the same size)
    def crop(im, box): return im.crop(box)
    det = [(crop(hall, (hp[0] - 70, hp[1] - 150, hp[0] + 40, hp[1] - 20)), 'hall: wall, window, door')]
    for n in NEW:
        im, p = building(n, 'exterior', SRC)
        det.append((crop(im, (max(0, p[0] - 110), max(0, p[1] - 150), min(im.width, p[0] + 10), min(im.height, p[1] + 10))), n.replace('Nmc', '') + ' (west half)'))
        det.append((crop(im, (max(0, p[0] - 10), max(0, p[1] - 150), min(im.width, p[0] + 110), min(im.height, p[1] + 10))), n.replace('Nmc', '') + ' (east half)'))
    grid(det, 4, 4).save(os.path.join(OUT, 'sheet_exteriors_4x.png'))

    nights = [(night_of(hall, Image.new('RGBA', hall.size)), hp, 'hall (no overlay in repo)')]
    for n in NEW:
        day, p = building(n, 'exterior', SRC); ov, _ = building(n, 'night', SRC)
        nights.append((night_of(day, ov), p, n.replace('Nmc', '') + ' night'))
        if os.path.exists(os.path.join(SRC, n + '_nightLamps.png')):
            ol, _ = building(n, 'nightLamps', SRC); nights.append((night_of(day, ol), p, n.replace('Nmc', '') + ' shut'))
    row(nights).save(os.path.join(OUT, 'sheet_night_1x.png'))

    hc, hcp = building('NmcCommunityHall', 'cutaway', NMC); fc, fcp = building('NmcFishPlant', 'cutaway', NMC)
    fcc = fc.crop((fcp[0] - 260, 0, fcp[0] + 260, fc.height))
    cuts = [(hc, hcp, 'existing: hall walk-in'), (fcc, (260, fcp[1]), 'existing: plant walk-in (crop)')] + [building(n, 'cutaway', SRC) + (n.replace('Nmc', '') + ' walk-in',) for n in NEW]
    row(cuts).save(os.path.join(OUT, 'sheet_cutaways_1x.png'))

    props = json.load(open(os.path.join(SRC, 'NmcWholesaleHomesProps.json')))['sprites']
    items = [(rgba(os.path.join(SRC, s['file'])), s['sprite'].replace('Nmc', '')) for s in props]
    shelf = os.path.join(ROOT, 'Assets/_Project/Art/Sprites/Buildings/Shops/ShelfGoods/ShelfGondolaGoods.png')
    if os.path.exists(shelf): items.insert(0, (rgba(shelf), 'existing: gondola goods'))
    grid(items, 1, 8).save(os.path.join(OUT, 'sheet_props_1x.png'))
    grid(items, 4, 4).save(os.path.join(OUT, 'sheet_props_4x.png'))
    print('wrote', sorted(f for f in os.listdir(OUT) if f.startswith('sheet_')))


if __name__ == '__main__':
    main()
