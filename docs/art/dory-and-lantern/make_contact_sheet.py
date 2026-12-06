"""Contact sheets for The Dory & Lantern: every facing of the shell and both levels at 1x, and detail crops at 4x.

    python3 docs/art/dory-and-lantern/make_contact_sheet.py [--board PATH]

Reads the sheets bake_dory_and_lantern.mjs wrote into ./out and writes ./out/contact_dory_and_lantern_1x.png and
_4x.png. The name board (TavernFront_Sign.png, draft 1663) and main's gooseneck lamps are laid over the street front
in the preview panel exactly where Shopfront_doryAndLantern.json places them; nothing is laid over the baked cells.
--board defaults to the board's path once 1663 is on main. Labels are for review only.
"""
import argparse
import json
import os

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
OUT = os.path.join(HERE, "out")
LAMPS = os.path.join(REPO, "Assets/_Project/Art/Sprites/Buildings/Shops/StoreFront")
BG = (96, 110, 96, 255)
INK = (236, 236, 226, 255)
GAP = 10
LABEL = 16


def cells(sheet, e):
    im = Image.open(os.path.join(OUT, sheet)).convert("RGBA")
    cw, ch, cols = e["cellW"], e["cellH"], e["cols"]
    return [im.crop(((k % cols) * cw, (k // cols) * ch, (k % cols + 1) * cw, (k // cols + 1) * ch)) for k in range(e["facings"])]


def grid(imgs, cols):
    cw, ch = imgs[0].size
    rows = (len(imgs) + cols - 1) // cols
    g = Image.new("RGBA", (cols * cw + (cols - 1) * GAP, rows * ch + (rows - 1) * GAP), BG)
    for k, im in enumerate(imgs):
        g.alpha_composite(im, ((k % cols) * (cw + GAP), (k // cols) * (ch + GAP)))
    return g


def front_with_board(shell_cells, side, board_path):
    """Cell 4 (the street front) with the board and its two lamps placed by the sidecar's StoreFrontDef offsets."""
    cell = shell_cells[side["board"]["cell"]].copy()
    px, py = side["pivotX"], side["pivotY"]

    def put(sprite, off):   # pivot bottom centre (0.5, 0), 32 px per metre, offsets from the building's ground point
        cell.alpha_composite(sprite, (round(px + off[0] * 32 - sprite.width * 0.5), round(py - off[1] * 32 - sprite.height)))

    put(Image.open(board_path).convert("RGBA"), side["board"]["offset"])
    put(Image.open(os.path.join(LAMPS, "StoreFront_LampLeft.png")).convert("RGBA"), side["lamps"][0]["offset"])
    put(Image.open(os.path.join(LAMPS, "StoreFront_LampRight.png")).convert("RGBA"), side["lamps"][1]["offset"])
    return cell


def stack(sections, font):
    w = max(im.width for _, im in sections)
    h = sum(LABEL + im.height + GAP for _, im in sections) + GAP
    sheet = Image.new("RGBA", (w + 2 * GAP, h), BG)
    d = ImageDraw.Draw(sheet)
    y = GAP
    for label, im in sections:
        d.text((GAP, y + 2), label, fill=INK, font=font)
        y += LABEL
        sheet.alpha_composite(im, (GAP, y))
        y += im.height + GAP
    return sheet


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--board", default=os.path.join(REPO, "docs/art/st-peters-tavern/out/TavernFront_Sign.png"))
    args = ap.parse_args()
    if not os.path.exists(args.board):
        raise SystemExit(f"the name board is not at {args.board} (it is draft 1663's TavernFront_Sign.png): pass --board")

    c = json.load(open(os.path.join(OUT, "doryAndLantern.contract.json")))
    side = json.load(open(os.path.join(OUT, "Shopfront_doryAndLantern.json")))
    shell = c["shells"][0]
    ground = next(e for e in c["levels"] if e["level"] == "ground")
    upper = next(e for e in c["levels"] if e["level"] == "upper")
    sc, gc, uc = cells(shell["sheet"], shell), cells(ground["sheet"], ground), cells(upper["sheet"], upper)
    front = front_with_board(sc, side, args.board)
    font = ImageFont.load_default()

    one = stack([
        ("Shopfront_doryAndLantern: the shell, cells 0-7 (cell i = +45 deg x i); cell 4 is the street front, cell 0 the back with the kitchen wing", grid(sc, 4)),
        ("ShopLevel_doryAndLantern_ground: bar room (front), snug = the back room, kitchen wing (back); the stair up on the bar room's east wall", grid(gc, 4)),
        ("ShopLevel_doryAndLantern_upper: the keeper's flat, sitting room and kitchen over the bar room, bedroom over the snug, the stair well", grid(uc, 4)),
        ("preview: cell 4 with the name board and its two gooseneck lamps where the sidecar places them (separate sprites in the game)", front),
    ], font)
    one.save(os.path.join(OUT, "contact_dory_and_lantern_1x.png"), optimize=True)

    bx, by = side["board"]["boardPx"]["x"], side["board"]["boardPx"]["y"]
    W, H = 160, 120
    crops = [
        ("the street front: board over the door, its lamps", front, (bx, by + 8)),
        ("the back: kitchen wing and its service door (cell 0)", sc[0], (340, 505)),
        ("bar room: bar, stools, stove, table (cell 4)", gc[4], (325, 360)),
        ("the snug, the back room: booth, table, rug (cell 2)", gc[2], (222, 300)),
        ("kitchen wing: ovens, pass, prep table, sink (cell 4)", gc[4], (330, 150)),
        ("the stair up from the bar room, the bar beyond (cell 2)", gc[2], (345, 340)),
        ("keeper's flat: table, chairs, stove, rug, stair rail (cell 4)", uc[4], (213, 255)),
        ("keeper's bedroom behind its partition door (cell 0)", uc[0], (213, 285)),
    ]
    tiles = []
    for label, im, (cx, cy) in crops:
        x0 = int(max(0, min(im.width - W, cx - W / 2)))
        y0 = int(max(0, min(im.height - H, cy - H / 2)))
        t = Image.new("RGBA", (W, H), BG)
        t.alpha_composite(im.crop((x0, y0, x0 + W, y0 + H)))
        t = t.resize((W * 4, H * 4), Image.NEAREST)
        tiles.append((label, t))
    cols = 2
    tw, th = W * 4, H * 4 + LABEL
    four = Image.new("RGBA", (cols * tw + (cols + 1) * GAP, ((len(tiles) + 1) // 2) * (th + GAP) + GAP), BG)
    d = ImageDraw.Draw(four)
    for k, (label, t) in enumerate(tiles):
        x, y = GAP + (k % cols) * (tw + GAP), GAP + (k // cols) * (th + GAP)
        d.text((x, y + 2), label, fill=INK, font=font)
        four.alpha_composite(t, (x, y + LABEL))
    four.save(os.path.join(OUT, "contact_dory_and_lantern_4x.png"), optimize=True)
    print(f"contact_dory_and_lantern_1x.png {one.size[0]}x{one.size[1]}, contact_dory_and_lantern_4x.png {four.size[0]}x{four.size[1]}")


if __name__ == "__main__":
    main()
