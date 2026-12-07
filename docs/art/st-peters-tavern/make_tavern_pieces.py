"""The St Peters tavern's hand-drawn pieces: the name board over the door, its night picture, and a wall lamp for the
taproom. Drawn the way the store front's pieces are (docs/art/store-front/make_store_front.py): 32 px a metre, point
filtered, flat stepped tones, no dither, each pivoted at its bottom centre.

    python make_tavern_pieces.py [out_dir] [--outline]   # default: ./out beside this script

TavernFront_Sign           the name board, THE DORY & LANTERN, fixed to the wall above the door hood; hidden inside
TavernFront_SignNight      the board as its two lamps light it after dark, drawn over the night like a lit pane
InteriorProp_wallLamp      a brass wall lamp on an iron bracket, eight facings in one row (cell i = +45 deg * i,
                           the interior props' turntable); its pivot is the floor point under the wall plate
InteriorProp_wallLamp_lit  the same eight facings with the wick burning, for the room after dark

The board's lamps are NOT redrawn: they are the store front's gooseneck lamps (StoreFront_LampLeft / _Right), hung
over the board's ends exactly as they hang over LeBlanc's.

Every colour below is one already in the repo: the board's wood and cream from the store front script, its red from
the house rig's red siding ramp (houseIsoRig.js BODY.red), the lamp's brass, iron, glass, flame and keyline from the
interior prop rig (interiorPropRig.js BRASS, IRON, GLASSD, FIRE, KEY).
"""
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "rigs", "_shared"))
import edge_step_png  # noqa: E402

# No keyline (ADR 0031) on the wall lamp: its views are drawn with the prop rig's KEY "K" as before, then every K
# pixel is stepped by the shared edge step (docs/art/rigs/_shared/edgeStep.js, through edge_step_png.py; needs node)
# to the fill beside it, one step darker. --outline keeps the old flat keyline for comparison.
OUTLINE = "--outline" in sys.argv

P = {
    # store front (make_store_front.py)
    "D": (52, 36, 28),      # outline, dark wood
    "w": (128, 86, 52),     # board frame wood
    "W": (166, 118, 72),    # frame wood light
    "v": (98, 64, 40),      # frame wood shade
    "c": (236, 226, 198),   # cream paint (lettering)
    "C": (212, 198, 164),   # cream paint shade
    # house rig BODY.red, steps 1 and 2
    "o": (103, 27, 20),     # board paint, oxblood  #671b14
    "O": (136, 39, 28),     # board paint light     #88271c
    # interior prop rig
    "K": (26, 28, 34),      # KEY keyline #1a1c22
    "i": (42, 45, 51),      # IRON[2] #2a2d33
    "I": (58, 62, 70),      # IRON[3] #3a3e46
    "J": (77, 82, 90),      # IRON[4] #4d525a
    "b": (121, 88, 25),     # BRASS[1] #795819
    "B": (151, 115, 38),    # BRASS[2] #977326
    "h": (178, 142, 59),    # BRASS[3] #b28e3b
    "H": (220, 193, 125),   # BRASS[5] #dcc17d
    "g": (125, 158, 166),   # GLASSD[0] #7d9ea6
    "G": (161, 194, 198),   # GLASSD[1] #a1c2c6
    "q": (207, 230, 232),   # GLASSD[2] #cfe6e8
    "f": (181, 84, 26),     # FIRE[1] #b5541a
    "F": (229, 148, 51),    # FIRE[2] #e59433
    "y": (246, 207, 106),   # FIRE[3] #f6cf6a
}


def canvas(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def put(img, x, y, key):
    if 0 <= x < img.width and 0 <= y < img.height and key in P:
        img.putpixel((x, y), P[key] + (255,))


def rect(img, x0, y0, x1, y1, key):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            put(img, x, y, key)


def text_width(text, font, gap):
    return sum(len(font[ch][0]) for ch in text) + gap * (len(text) - 1)


def write(img, text, font, x, y, key, gap=1):
    for ch in text:
        glyph = font[ch]
        for gy, row in enumerate(glyph):
            for gx, cell in enumerate(row):
                if cell == "#":
                    put(img, x + gx, y + gy, key)
        x += len(glyph[0]) + gap


# Sign painter's capitals, 7 rows, in the hand of LeBlanc's board (its B and L): a stem one in from the left with a
# serif foot at each end, a little uneven on purpose (the T's dropped serifs, the R's kicked leg).
HAND = {
    "T": ["#####", "#.#.#", "..#..", "..#..", "..#..", "..#..", ".###."],
    "A": [".###.", "#...#", "#...#", "#####", "#...#", "#...#", "##.##"],
    "V": ["##.##", "#...#", "#...#", ".#.#.", ".#.#.", ".#.#.", "..#.."],
    "E": ["#####", ".#..#", ".#...", ".###.", ".#...", ".#..#", "#####"],
    "R": ["####.", ".#..#", ".#..#", ".###.", ".#.#.", ".#..#", "##..#"],
    "N": ["##..#", ".##.#", ".##.#", ".#.##", ".#.##", ".#..#", "##..#"],
    # Added for the owner's name (2026-12-03), "The Dory & Lantern", in the same hand: H and Y take A's and V's split
    # feet, D and L take E's and R's inset stem, the ampersand is the painter's loop with its kicked tail.
    "H": ["##.##", "#...#", "#...#", "#####", "#...#", "#...#", "##.##"],
    "D": ["####.", ".#..#", ".#..#", ".#..#", ".#..#", ".#..#", "####."],
    "O": [".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."],
    "Y": ["##.##", "#...#", ".#.#.", "..#..", "..#..", "..#..", ".###."],
    "L": ["###..", ".#...", ".#...", ".#...", ".#...", ".#..#", "#####"],
    "&": [".##..", "#..#.", "#.#..", ".#...", "#.#.#", "#..#.", ".##.#"],
    " ": ["..", "..", "..", "..", "..", "..", ".."],
}

# The owner's name for the tavern (2026-12-03). It is also TavernDef.DisplayName (tavern.st_peters.asset); the board is
# painted from these words, so the two say the same thing.
NAME = "THE DORY & LANTERN"
# One line, in the board's one size of letter: the clear band under the eave has no room for a second line with the
# gooseneck lamps above it, but the wall has the width. The board keeps LeBlanc's 13 rows and its diamond at each end;
# it is as wide as the name plus the old margin from the frame to the letters.
NAME_MARGIN = 9
BOARD_H = 13
BOARD_W = 2 * NAME_MARGIN + sum(len(HAND[ch][0]) for ch in NAME) + (len(NAME) - 1)


def sign():
    # Built exactly as LeBlanc's board is (outline, a frame of weathered wood lit along its top and shaded along its
    # bottom, a painted field with its own lit top row, a painted diamond at each end), in the red of the house rig's
    # red siding instead of the island green, so the tavern's board is its own and not the store's. 13 rows, so the
    # store's gooseneck lamps hang over its ends at the same height they hang over LeBlanc's.
    w, h = BOARD_W, BOARD_H
    img = canvas(w, h)
    rect(img, 0, 0, w - 1, h - 1, "D")
    rect(img, 1, 1, w - 2, h - 2, "w")
    rect(img, 1, 1, w - 2, 1, "W")
    rect(img, 1, h - 2, w - 2, h - 2, "v")
    rect(img, 2, 2, w - 3, h - 3, "o")
    rect(img, 2, 2, w - 3, 2, "O")
    tw = text_width(NAME, HAND, 1)
    write(img, NAME, HAND, (w - tw) // 2, 3, "c")
    for cx in (5, w - 6):
        put(img, cx, 4, "C"); put(img, cx - 1, 5, "C"); put(img, cx, 5, "c"); put(img, cx + 1, 5, "C"); put(img, cx, 6, "C")
    # No keyline (ADR 0031), as LeBlanc's board now: the dark-wood outline is stepped into the frame beside it.
    return img if OUTLINE else edge_step_png.step(img, [P["D"]], ring="all")


def sign_night():
    # The store front's night law, unchanged: each lamp throws a warm pool down from its bulb (over the board's ends),
    # fading toward the middle, over a dim warm floor so the whole name still reads. It is computed per texel but then
    # snapped to the board's own handful of flat tones, banded, so the lit board steps rather than ramps (no smooth
    # gradient, no dither): four light levels.
    day = sign()
    w, h = day.size
    img = canvas(w, h)
    bulbs = ((5.5, -1.0), (w - 5.5, -1.0))
    levels = (0.55, 0.75, 0.95, 1.1)
    for y in range(h):
        for x in range(w):
            r, g, b, a = day.getpixel((x, y))
            if a == 0:
                continue
            lit = 0.45
            for bx, by in bulbs:
                d2 = ((x + 0.5 - bx) / 1.0) ** 2 + ((y + 0.5 - by) * 1.6) ** 2
                lit += 0.95 / (1.0 + d2 / 200.0)
            lit = min(lit, 1.1)
            lit = min(levels, key=lambda L: abs(L - lit))
            warm = (1.0, 0.86, 0.62)
            img.putpixel((x, y), tuple(min(255, int(round(c * lit * k))) for c, k in zip((r, g, b), warm)) + (255,))
    return img


# ---- the wall lamp --------------------------------------------------------------------------------------------------
# A brass oil lamp with a glass chimney, on an iron bracket screwed to the wall: about 0.24 m across and 0.42 m tall,
# hung with its font 1.6 m up. Five views are drawn; the other three are their mirrors. Cell i depicts +45 deg * i
# like every interior prop: cell 0 has the lamp standing out from the wall toward the camera, cell 2 sees it in
# profile with the wall to the right, cell 4 sees only the back of the plate (the wall stands between).
# '.' clear; the lit sheet swaps the glass for flame and warm glass (see LIT below).
VIEWS = {
    0: [
        "....KKK....",
        "...KqGgK...",
        "...KGygK...",
        "...KGFgK...",
        "..KKhHhKK..",
        ".KhHHhhbBK.",
        ".KBhhhbbBK.",
        "..KbbBbbK..",
        "...KIJIK...",
        "...KiIiK...",
        "....KiK....",
        "...KJIIK...",
        "...KiiiK...",
        "....KKK....",
    ],
    1: [
        "...KKK.....",
        "..KqGgK....",
        "..KGygK..K.",
        "..KGFgK.KJK",
        ".KKhHhKKKIK",
        "KhHHhbBKKIK",
        "KBhhbbBKKIK",
        ".KbbBbK.KiK",
        "..KIJKKKKiK",
        "...KIIIIKiK",
        "....KKKKKiK",
        "........KiK",
        ".........K.",
        "...........",
    ],
    2: [
        "..KKK......",
        ".KqGgK.....",
        ".KGygK...KK",
        ".KGFgK...KJ",
        "KKhHhKK..KI",
        "KhHHhbBK.KI",
        "KBhhbbBK.KI",
        ".KbbBbK..KI",
        "..KIJKKKKKI",
        "...KIIIIIKi",
        "....KKKKKKi",
        ".........Ki",
        ".........KK",
        "...........",
    ],
    3: [
        "..KKK......",
        ".KqGgK.....",
        ".KGygKKK...",
        ".KGFKJIIK..",
        "KKhHKIIIK..",
        "KhHHKIIiK..",
        "KBhhKIIiK..",
        ".KbbKIiiK..",
        "..KIKIiiK..",
        "...KKIiiK..",
        "....KiiiK..",
        "....KiiiK..",
        ".....KKK...",
        "...........",
    ],
    4: [
        "....KKK....",
        "...KqGgK...",
        "...KKKKK...",
        "...KJIIK...",
        "...KIIiK...",
        "...KIIiK...",
        "...KIIiK...",
        "...KIiiK...",
        "...KIiiK...",
        "...KIiiK...",
        "...KiiiK...",
        "...KiiiK...",
        "....KKK....",
        "...........",
    ],
}
# A burning wick: the glass warms through, the flame shows, the brass catches the light on its upper edge.
LIT = {"q": "y", "G": "F", "g": "f", "F": "y", "H": "y", "h": "H"}
# Wick out: the views are drawn with the flame in the chimney; unlit, the chimney is clear glass and the wick a dull
# iron stub.
UNLIT = {"y": "G", "F": "J"}
LAMP_W, LAMP_H = 11, 14
# The column of the wall plate in each drawn view. Every cell puts that column on the sprite's pivot, so the lamp
# turns about the point where it is fixed to the wall and never slides along it as the room turns.
PLATE_COL = {0: 5, 1: 9, 2: 10, 3: 6, 4: 5}
CELL_W = 2 * LAMP_W - 1           # room for the plate to sit mid-cell with the lamp out to either side
PIVOT_X = LAMP_W - 1              # the plate column, in the cell
# The lamp's font hangs 1.6 m up; the sprite's pivot is the floor point under the wall plate, so the cell carries the
# drawing at the top and clear rows under it down to the floor, the way a wall-hung vanity's cell does. 1.6 m of
# height under the 3/4 camera (elev 40 deg) projects to 1.6 * 32 * cos 40 = 39 px.
LAMP_LIFT = 39


def mirror_keep_light(rows):
    """Mirror a view's shape but not its light. Flipping a drawing moves its lit side to the right, against the key. So
    each row is reversed, then every run of painted texels between keylines is reversed back: the outline and the
    silhouette are mirrored, while the tones still step from lit on the left to shade on the right."""
    out = []
    for row in rows:
        r = row[::-1]
        res, run = [], []
        for ch in r + "K":
            if ch in "K.":
                res.extend(reversed(run)); run = []
                res.append(ch)
            else:
                run.append(ch)
        out.append("".join(res[:-1]))
    return out


def wall_lamp_sheet(lit):
    sheet = canvas(CELL_W * 8, LAMP_H + LAMP_LIFT)
    for i in range(8):
        src, mirror = (i, False) if i <= 4 else (8 - i, True)
        rows = VIEWS[src]
        assert len(rows) == LAMP_H and all(len(r) == LAMP_W for r in rows), f"wall lamp view {src} is not {LAMP_W}x{LAMP_H}"
        if mirror:
            rows = mirror_keep_light(rows)
        plate = (LAMP_W - 1 - PLATE_COL[src]) if mirror else PLATE_COL[src]
        ox = i * CELL_W + PIVOT_X - plate
        for y, row in enumerate(rows):
            for x, key in enumerate(row):
                if key == ".":
                    continue
                key = LIT.get(key, key) if lit else UNLIT.get(key, key)
                put(sheet, ox + x, y, key)
    # The cells sit CELL_W apart with the lamp at most LAMP_W wide, so the helper's 2 px look-round never reaches a
    # neighbouring facing and the whole sheet can be stepped at once.
    return sheet if OUTLINE else edge_step_png.step(sheet, [P["K"]], ring="all")


def main(out):
    os.makedirs(out, exist_ok=True)
    for name, img in (("TavernFront_Sign", sign()), ("TavernFront_SignNight", sign_night()),
                      ("InteriorProp_wallLamp", wall_lamp_sheet(False)), ("InteriorProp_wallLamp_lit", wall_lamp_sheet(True))):
        img.save(os.path.join(out, name + ".png"))
        print(name, img.size)


if __name__ == "__main__":
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    main(args[0] if args else os.path.join(os.path.dirname(os.path.abspath(__file__)), "out"))
