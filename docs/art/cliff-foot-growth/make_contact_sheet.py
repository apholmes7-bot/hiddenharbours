"""Contact sheet for the cliff-foot growth, beside the shore floor it lies on, at 1x and at 4x nearest-neighbour.

    python make_contact_sheet.py            # reads ./out, writes out/contact_cliff_foot_growth_1x.png and _4x.png

Needs the LFS objects of the reference art (git lfs pull --include=<them>): Terrain/Ledge.png, Rockweed.png,
Musselbed.png, Talus.png, Sandstone.png and Terrain/Cliffs/Decals/Toe_S.png.

Row 0, existing: the Ledge, Rockweed, Musselbed and Talus terrain tiles (a 128 px crop of each, 4 m), the same scale.
Rows 1-4, one kind each: its 64 px fill tiled 2x2 over Ledge | the same fill tiled 2x2 on the neutral grey (shows the
           seam, if there were one, and the clear gaps) | its four decals on the grey | the same decals on Talus.
Row 5, in use: a strip of the Sandstone face tile with the Toe_S decal at its foot and Ledge beneath, dressed with the
           growth where it grows: barnacle crust high along the toe, rockweed draped below it, a mussel bed in the
           sheltered hollow, green weed at the seep. (A mock-up; the in-game shore is laid by the local team.)
Labels are drawn without anti-aliasing.
"""
import os

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "../../.."))
OUT = os.path.join(HERE, "out")
TER = os.path.join(REPO, "Assets/_Project/Art/Terrain")
BG = (58, 60, 64, 255)
LABEL = (200, 200, 196, 255)
KINDS = [("rockweed", ["drape", "clump", "tuft", "sprig"]), ("moss", ["mat", "cushion", "tuft", "fleck"]),
         ("mussel", ["bed", "cluster", "clump", "few"]), ("barnacle", ["crust", "patch", "spot", "speck"])]


def load(p):
    return Image.open(p).convert("RGBA")


def piece(kind, name):
    return load(os.path.join(OUT, f"CliffFootGrowth_{kind}_{name}.png"))


def tiled(tile, w, h, under=None):
    img = under.crop((0, 0, w, h)).copy() if under is not None else Image.new("RGBA", (w, h), BG)
    for y in range(0, h, tile.height):
        for x in range(0, w, tile.width):
            img.alpha_composite(tile, (x, y))
    return img


def floor(src, w, h):
    t = load(src)
    img = Image.new("RGBA", (w, h))
    for y in range(0, h, t.height):
        for x in range(0, w, t.width):
            img.paste(t, (x, y))
    return img


def main():
    font = ImageFont.load_default()
    pad, lab = 8, 12
    ledge, talus = load(os.path.join(TER, "Ledge.png")), load(os.path.join(TER, "Talus.png"))
    refs = [("Ledge (existing)", ledge), ("Rockweed (existing)", load(os.path.join(TER, "Rockweed.png"))),
            ("Musselbed (existing)", load(os.path.join(TER, "Musselbed.png"))), ("Talus (existing)", talus)]
    DW = 220
    W = pad + 4 * (128 + pad)
    W = max(W, pad + 128 + pad + 128 + pad + DW + pad)
    mock_w, mock_h = W - 2 * pad, 232
    H = pad + lab + 128 + pad + 4 * (lab + 128 + pad) + lab + mock_h + pad
    sheet = Image.new("RGBA", (W, H), BG)
    d = ImageDraw.Draw(sheet)
    d.fontmode = "1"
    y = pad
    for i, (n, t) in enumerate(refs):
        x = pad + i * (128 + pad)
        d.text((x, y), n, fill=LABEL, font=font)
        sheet.alpha_composite(t.crop((0, 0, 128, 128)), (x, y + lab))
    y += lab + 128 + pad
    for kind, decals in KINDS:
        fill = piece(kind, "fill")
        x = pad
        d.text((x, y), f"{kind} fill on Ledge", fill=LABEL, font=font)
        sheet.alpha_composite(tiled(fill, 128, 128, ledge), (x, y + lab)); x += 128 + pad
        d.text((x, y), "fill alone, 2x2", fill=LABEL, font=font)
        sheet.alpha_composite(tiled(fill, 128, 128), (x, y + lab)); x += 128 + pad
        d.text((x, y), "decals; on Talus", fill=LABEL, font=font)
        under = talus.crop((0, 64, DW, 128))
        sheet.alpha_composite(under, (x, y + lab + 64))
        dx = x
        for name in decals:
            im = piece(kind, name)
            sheet.alpha_composite(im, (dx, y + lab + (60 - im.height) // 2))
            sheet.alpha_composite(im, (dx, y + lab + 64 + (64 - im.height) // 2))
            dx += im.width + 6
        y += lab + 128 + pad

    # in use: the foot of the cliff at low tide
    d.text((pad, y), "in use (mock-up): Sandstone face, Toe_S, Ledge, growth at the foot", fill=LABEL, font=font)
    y += lab
    mock = floor(os.path.join(TER, "Ledge.png"), mock_w, mock_h)
    face = floor(os.path.join(TER, "Sandstone.png"), mock_w, 96)
    mock.alpha_composite(face, (0, 0))
    toe = load(os.path.join(TER, "Cliffs/Decals/Toe_S.png"))
    for tx in range(0, mock_w, toe.width):
        mock.alpha_composite(toe, (tx, 96 - 88))
    def put(kind, name, x, yy):
        mock.alpha_composite(piece(kind, name), (x, yy))
    rw = piece("rockweed", "fill")
    band = Image.new("RGBA", (mock_w, 64), (0, 0, 0, 0))
    for bx in range(64, 64 + 192, 64):
        band.alpha_composite(rw, (bx, 0))
    # barnacles high along the toe
    for i, (n, x, yy) in enumerate((("crust", 18, 132), ("patch", 70, 140), ("spot", 104, 134), ("crust", 300, 134), ("speck", 350, 146), ("patch", 360, 132), ("spot", 160, 138))):
        put("barnacle", n, x, yy)
    # rockweed draped below them, a run of fill with decals breaking its ends
    mock.alpha_composite(band, (0, 150))
    for n, x, yy in (("drape", 30, 146), ("clump", 250, 150), ("tuft", 290, 156), ("sprig", 22, 170), ("tuft", 260, 196)):
        put("rockweed", n, x, yy)
    # a mussel bed in the sheltered hollow, and stragglers
    for n, x, yy in (("bed", 300, 182), ("cluster", 336, 200), ("clump", 288, 208), ("few", 352, 176)):
        put("mussel", n, x, yy)
    # green weed at the seep on the left
    for n, x, yy in (("mat", 4, 190), ("cushion", 40, 204), ("tuft", 64, 194), ("fleck", 30, 186)):
        put("moss", n, x, yy)
    sheet.alpha_composite(mock, (pad, y))

    sheet.save(os.path.join(OUT, "contact_cliff_foot_growth_1x.png"))
    sheet.resize((W * 4, H * 4), Image.NEAREST).save(os.path.join(OUT, "contact_cliff_foot_growth_4x.png"))
    print("contact_cliff_foot_growth_1x.png", sheet.size, " _4x.png", (W * 4, H * 4))


if __name__ == "__main__":
    main()
