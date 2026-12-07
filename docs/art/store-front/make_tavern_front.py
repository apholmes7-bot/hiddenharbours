"""The St Peters tavern's front: its hanging sign, its two lamps, its lit windows and its bench (2026-12-03).

Drawn at the village's pixel scale (32 px a metre), point filtered, flat stepped tones only (no ramps, no
dither: the owner's no-mixels rule), each pivoted at its bottom centre. Where each piece stands is the store
front data (Data/Resources/StoreFronts/StPetersTavernFront), measured against the tavern shell's south face.

    python make_tavern_front.py <shell_png> <out_dir>

<shell_png> is the baked shell sheet (Art/Sprites/Buildings/Shops/Shopfront_tavern.png): the lit windows are
read from its south-facing cell, pane for pane, so they register with the glass exactly.

TavernFront_Sign         an iron bracket on the face above the bay window, a gold shield hung from it: "TAVERN"
TavernFront_SignLit      the shield as the bracket lantern lights it, shown over the night while the tavern is open
TavernFront_Blank        a clear picture the size of the sign: the day face of the lit-only pieces
TavernFront_Lantern      the lantern hung at the bracket's tip, lit while the tavern is open
TavernFront_DoorLamp     a wall lantern beside the door, lit while the tavern is open
TavernFront_Windows      clear: the windows by day
TavernFront_WindowsLit   the ground-floor panes and the door glass lit warm, over the night while it is open
TavernFront_Bench        a plank bench on the front deck
"""
import os
import sys

from PIL import Image

P = {
    "D": (52, 36, 28),      # outline, dark wood
    "w": (128, 86, 52),     # wood
    "W": (166, 118, 72),    # wood light
    "v": (98, 64, 40),      # wood shade
    "j": (40, 42, 46),      # iron
    "J": (72, 76, 82),      # iron light
    "g": (196, 152, 62),    # shield gold
    "G": (226, 186, 92),    # shield gold light
    "h": (156, 116, 44),    # shield gold shade
    "i": (52, 36, 28),      # lettering ink
    "u": (240, 228, 188),   # lantern glass, unlit
    "U": (206, 196, 160),   # lantern glass shade, unlit
}

# The cell of the shell sheet that faces south (door to the camera), and that cell's size: the store front
# data measures every offset from this cell's ground-centre pivot.
SOUTH_CELL = 4
CELL_W, CELL_H = 564, 549

# The glass colours the shell rig paints, and the three warm steps each becomes when lit (flat, stepped).
GLASS_TO_LIT = {
    (66, 90, 97): (226, 170, 84),     # pane
    (168, 191, 196): (250, 214, 132), # pane glint
    (52, 73, 81): (176, 118, 58),     # pane shadow
}
# Only the ground floor is lit: nobody lives upstairs until the owner names a keeper.
LIT_BOX = (160, 400, 370, 452)   # cell px, x0 y0 x1 y1 (exclusive)


def canvas(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def put(img, x, y, key):
    if 0 <= x < img.width and 0 <= y < img.height and key in P:
        img.putpixel((x, y), P[key] + (255,))


def rect(img, x0, y0, x1, y1, key):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            put(img, x, y, key)


CAPS = {
    "T": ["#####", "..#..", "..#..", "..#..", "..#.."],
    "A": [".###.", "#...#", "#####", "#...#", "#...#"],
    "V": ["#...#", "#...#", "#...#", ".#.#.", "..#.."],
    "E": ["####", "#...", "###.", "#...", "####"],
    "R": ["####.", "#...#", "####.", "#..#.", "#...#"],
    "N": ["#...#", "##..#", "#.#.#", "#..##", "#...#"],
}


def write(img, text, x, y, key, gap=1):
    for ch in text:
        glyph = CAPS[ch]
        for gy, row in enumerate(glyph):
            for gx, cell in enumerate(row):
                if cell == "#":
                    put(img, x + gx, y + gy, key)
        x += len(glyph[0]) + gap


def text_width(text, gap=1):
    return sum(len(CAPS[ch][0]) for ch in text) + gap * (len(text) - 1)


SIGN_W, SIGN_H = 56, 34
SHIELD_X0, SHIELD_X1, SHIELD_Y0 = 8, 49, 9   # the shield's box inside the sign picture
SHIELD_H = 24


def shield_rows():
    """Per row of the shield, its (x0, x1): straight sides, then a taper to a point."""
    rows = []
    for r in range(SHIELD_H):
        inset = 0 if r < 13 else (r - 12) * 2
        rows.append((SHIELD_X0 + inset, SHIELD_X1 - inset))
    return rows


def sign():
    # The bracket: a plate on the wall at the left, an iron arm out across the face with a scroll under it,
    # and the shield hung from it by two short chains, face on, as a sign painter would show it.
    img = canvas(SIGN_W, SIGN_H)
    rect(img, 0, 0, 2, 7, "j"); rect(img, 1, 1, 1, 6, "J")          # wall plate
    rect(img, 3, 1, SIGN_W - 1, 2, "j"); rect(img, 3, 1, SIGN_W - 2, 1, "J")   # arm
    for x, y in ((3, 3), (4, 4), (5, 5), (6, 5), (7, 5), (8, 4), (9, 3)):      # scroll under the arm
        put(img, x, y, "j")
    for cx in (SHIELD_X0 + 6, SHIELD_X1 - 6):                                   # chains
        for y in range(3, SHIELD_Y0):
            put(img, cx, y, "j" if y % 2 else "J")
    rows = shield_rows()
    for r, (x0, x1) in enumerate(rows):
        y = SHIELD_Y0 + r
        rect(img, x0, y, x1, y, "D")
        if r == 0 or r == SHIELD_H - 1 or x1 - x0 < 3:
            continue
        rect(img, x0 + 1, y, x1 - 1, y, "g")
    # Flat stepped bevel: one light row along the top and one light column down the left edge, one shade
    # column down the right.
    for r, (x0, x1) in enumerate(rows[1:-1], start=1):
        y = SHIELD_Y0 + r
        if x1 - x0 < 3:
            continue
        put(img, x0 + 1, y, "G")
        put(img, x1 - 1, y, "h")
    rect(img, SHIELD_X0 + 1, SHIELD_Y0 + 1, SHIELD_X1 - 1, SHIELD_Y0 + 1, "G")
    tw = text_width("TAVERN")
    write(img, "TAVERN", (SHIELD_X0 + SHIELD_X1 + 1 - tw) // 2, SHIELD_Y0 + 6, "i")
    # A small painted star under the name.
    cx = (SHIELD_X0 + SHIELD_X1) // 2
    for x, y in ((cx, 15), (cx - 1, 16), (cx, 16), (cx + 1, 16), (cx, 17)):
        put(img, x, SHIELD_Y0 + y, "i")
    return img


def sign_lit():
    # The shield as the lantern at the bracket tip lights it: the picture's own pixels in two flat warm
    # steps, the half nearer the lantern one step brighter. No ramp, no dither.
    day = sign()
    img = canvas(SIGN_W, SIGN_H)
    near, far = (1.10, 0.95, 0.72), (0.88, 0.74, 0.56)
    for y in range(SIGN_H):
        for x in range(SIGN_W):
            r, g, b, a = day.getpixel((x, y))
            if a == 0:
                continue
            k = near if x >= SIGN_W // 2 else far
            img.putpixel((x, y), tuple(min(255, int(round(c * m))) for c, m in zip((r, g, b), k)) + (255,))
    return img


LANTERN = [
    "...jj...",
    "..jjjj..",
    ".jjjjjj.",
    ".juUuuj.",
    ".juUuuj.",
    ".juUuuj.",
    ".juUuuj.",
    ".jjjjjj.",
    "..jjjj..",
    "...jj...",
]

DOOR_LAMP = [
    "jjjj......",
    "jJj.......",
    "jJjjjjj...",
    "jJj..jjjj.",
    "jJj.jjjjjj",
    "jJj.juUuuj",
    "jJj.juUuuj",
    "jJj.juUuuj",
    "jjj.jjjjjj",
    ".....jjjj.",
]


def from_rows(rows):
    img = canvas(len(rows[0]), len(rows))
    for y, row in enumerate(rows):
        for x, key in enumerate(row):
            if key != ".":
                put(img, x, y, key)
    return img


def windows_lit(shell_png):
    sheet = Image.open(shell_png).convert("RGBA")
    cols = sheet.width // CELL_W
    cx, cy = (SOUTH_CELL % cols) * CELL_W, (SOUTH_CELL // cols) * CELL_H
    cell = sheet.crop((cx, cy, cx + CELL_W, cy + CELL_H))
    x0, y0, x1, y1 = LIT_BOX
    img = canvas(x1 - x0, y1 - y0)
    lit = 0
    for y in range(y0, y1):
        for x in range(x0, x1):
            p = cell.getpixel((x, y))
            if p[3] == 255 and p[:3] in GLASS_TO_LIT:
                img.putpixel((x - x0, y - y0), GLASS_TO_LIT[p[:3]] + (255,))
                lit += 1
    if lit < 200:
        raise SystemExit(f"only {lit} glass pixels found in the south cell: is SOUTH_CELL still the door face?")
    return img


def bench():
    w, h = 48, 16   # 1.5 m: room for two
    img = canvas(w, h)
    rect(img, 0, 3, w - 1, 6, "D")          # seat, seen from the front and a little above
    rect(img, 1, 3, w - 2, 4, "W")
    rect(img, 1, 5, w - 2, 5, "w")
    rect(img, 0, 0, w - 1, 1, "D")          # back rail
    rect(img, 1, 0, w - 2, 0, "w")
    for lx in (2, w - 4):
        rect(img, lx, 1, lx + 1, 2, "v")    # back posts
        rect(img, lx, 7, lx + 1, h - 1, "v")  # legs
        rect(img, lx, h - 1, lx + 1, h - 1, "D")
    return img


def main(shell_png, out):
    os.makedirs(out, exist_ok=True)
    lit_windows = windows_lit(shell_png)
    pieces = (
        ("TavernFront_Sign", sign()),
        ("TavernFront_SignLit", sign_lit()),
        ("TavernFront_Blank", canvas(SIGN_W, SIGN_H)),
        ("TavernFront_Lantern", from_rows(LANTERN)),
        ("TavernFront_DoorLamp", from_rows(DOOR_LAMP)),
        ("TavernFront_Windows", canvas(*lit_windows.size)),
        ("TavernFront_WindowsLit", lit_windows),
        ("TavernFront_Bench", bench()),
    )
    for name, img in pieces:
        img.save(os.path.join(out, name + ".png"))
        print(name, img.size)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else ".")
