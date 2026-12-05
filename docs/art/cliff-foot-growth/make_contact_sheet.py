"""Contact sheet for the cliff-foot growth, beside the shore floor it lies on, at 1x and at 4x nearest-neighbour.

    python make_contact_sheet.py            # reads ./out, writes out/contact_cliff_foot_growth_1x.png and _4x.png

Needs the LFS objects of the reference art (git lfs pull --include=<them>): Terrain/Ledge.png, Rockweed.png,
Musselbed.png, Talus.png, Sandstone.png and Terrain/Cliffs/Decals/Toe_S.png.

Row 0, existing: the Ledge, Rockweed, Musselbed and Talus terrain tiles (a 128 px crop of each, 4 m), the same scale.
Rows 1-4, one kind each: a patch laid from its tiles over Ledge (outer corners, edges, the fill and an inner corner:
           the marching-squares layout in PATCH) | its fill tiled 2x2 on the neutral grey (the seam, if there were one,
           and the clear gaps) | its four decals on the grey and on Talus.
Row 5, in use: a strip of the Sandstone face tile with the Toe_S decal at its foot and Ledge beneath, dressed with the
           growth where it grows: barnacle crust high along the toe, rockweed draped below it, a mussel bed in the
           sheltered hollow, green weed at the seep, each laid from its tiles with a few decals past the edges.
           (A mock-up; the in-game shore is laid by the local team.)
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
T = 64
KINDS = [("rockweed", ["drape", "clump", "tuft", "sprig"]), ("moss", ["mat", "cushion", "tuft", "fleck"]),
         ("mussel", ["bed", "cluster", "clump", "few"]), ("barnacle", ["crust", "patch", "spot", "speck"])]
PIECE = {(1, 1, 1, 1): "fill", (0, 0, 1, 1): "edge_n", (1, 0, 0, 1): "edge_e", (1, 1, 0, 0): "edge_s", (0, 1, 1, 0): "edge_w",
         (0, 0, 0, 1): "outer_ne", (0, 0, 1, 0): "outer_nw", (1, 0, 0, 0): "outer_se", (0, 1, 0, 0): "outer_sw",
         (1, 0, 1, 1): "inner_ne", (0, 1, 1, 1): "inner_nw", (1, 1, 0, 1): "inner_se", (1, 1, 1, 0): "inner_sw"}
# The patch's corners (1 = inside): a 4x3-tile patch with two outer corners, edges, the fill and an inner corner.
PATCH = ["00000",
         "01100",
         "01110",
         "00000"]


def load(p):
    return Image.open(p).convert("RGBA")


def piece(kind, name):
    return load(os.path.join(OUT, f"CliffFootGrowth_{kind}_{name}.png"))


def lay(img, kind, inside, ox, oy):
    """Lay a patch from the kind's tiles: inside = the set of (i, j) tile corners in the patch; corner (i, j) sits at
    (ox + 64 i, oy + 64 j). Every tile that touches an inside corner is chosen by its four corners."""
    tiles = {(i - a, j - b) for (i, j) in inside for a in (0, 1) for b in (0, 1)}
    for (i, j) in sorted(tiles, key=lambda t: (t[1], t[0])):
        k = tuple(int(c in inside) for c in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)))
        if k in PIECE:
            img.alpha_composite(piece(kind, PIECE[k]), (ox + i * T, oy + j * T))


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
    PW, PH = (len(PATCH[0]) - 1) * T, (len(PATCH) - 1) * T
    DW = 156
    W = pad + PW + pad + 128 + pad + DW + pad
    mock_w, mock_h = W - 2 * pad, 300
    H = pad + lab + 128 + pad + 4 * (lab + PH + pad) + lab + mock_h + pad
    sheet = Image.new("RGBA", (W, H), BG)
    d = ImageDraw.Draw(sheet)
    d.fontmode = "1"
    y = pad
    for i, (n, t) in enumerate(refs):
        x = pad + i * (128 + pad)
        d.text((x, y), n, fill=LABEL, font=font)
        sheet.alpha_composite(t.crop((0, 0, 128, 128)), (x, y + lab))
    y += lab + 128 + pad
    inside = {(i, j) for j, row in enumerate(PATCH) for i, c in enumerate(row) if c == "1"}
    for kind, decals in KINDS:
        x = pad
        d.text((x, y), f"{kind}: a patch from its tiles, on Ledge", fill=LABEL, font=font)
        patch = floor(os.path.join(TER, "Ledge.png"), PW, PH)
        lay(patch, kind, inside, 0, 0)
        sheet.alpha_composite(patch, (x, y + lab)); x += PW + pad
        d.text((x, y), "fill, 2x2", fill=LABEL, font=font)
        sheet.alpha_composite(tiled(piece(kind, "fill"), 128, 128), (x, y + lab)); x += 128 + pad
        d.text((x, y), "decals; on Talus", fill=LABEL, font=font)
        sheet.alpha_composite(talus.crop((0, 64, DW, 64 + PH - 64)), (x, y + lab + 64))
        dx = x
        for name in decals:
            im = piece(kind, name)
            sheet.alpha_composite(im, (dx, y + lab + (60 - im.height) // 2))
            sheet.alpha_composite(im, (dx, y + lab + 64 + (64 - im.height) // 2))
            dx += im.width + 4
        y += lab + PH + pad

    # in use: the foot of the cliff at low tide
    d.text((pad, y), "in use (mock-up): Sandstone face, Toe_S, Ledge, growth laid from its tiles at the foot", fill=LABEL, font=font)
    y += lab
    mock = floor(os.path.join(TER, "Ledge.png"), mock_w, mock_h)
    mock.alpha_composite(floor(os.path.join(TER, "Sandstone.png"), mock_w, 96), (0, 0))
    toe = load(os.path.join(TER, "Cliffs/Decals/Toe_S.png"))
    for tx in range(0, mock_w, toe.width):
        mock.alpha_composite(toe, (tx, 96 - 88))

    def put(kind, name, x, yy):
        mock.alpha_composite(piece(kind, name), (x, yy))

    # barnacles high along the toe: a band whose inside corners run along y = 128
    lay(mock, "barnacle", {(i, 0) for i in range(1, 7)}, -16, 128)
    put("barnacle", "patch", 440, 112); put("barnacle", "spot", 470, 130); put("barnacle", "speck", 12, 120)
    # rockweed draped below them
    lay(mock, "rockweed", {(i, 0) for i in range(1, 6)}, 24, 176)
    put("rockweed", "clump", 400, 160); put("rockweed", "tuft", 40, 168); put("rockweed", "sprig", 430, 196)
    # a mussel bed in the sheltered hollow on the right, and stragglers
    lay(mock, "mussel", {(0, 0), (1, 0)}, 380, 250)
    put("mussel", "cluster", 336, 236); put("mussel", "few", 520, 262); put("mussel", "clump", 350, 270)
    # green weed and moss at the seep on the left
    lay(mock, "moss", {(0, 0)}, 70, 250)
    put("moss", "cushion", 20, 240); put("moss", "tuft", 120, 268); put("moss", "fleck", 30, 274)
    sheet.alpha_composite(mock, (pad, y))

    sheet.save(os.path.join(OUT, "contact_cliff_foot_growth_1x.png"))
    sheet.resize((W * 4, H * 4), Image.NEAREST).save(os.path.join(OUT, "contact_cliff_foot_growth_4x.png"))
    print("contact_cliff_foot_growth_1x.png", sheet.size, " _4x.png", (W * 4, H * 4))


if __name__ == "__main__":
    main()
