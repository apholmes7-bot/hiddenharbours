"""The St Peters tavern's hand-drawn pieces: the name board over the door, the front's data sidecar, and a wall lamp for
the taproom. 32 px a metre, point filtered, flat stepped tones, no dither, no dark outline, and no single pixels: every
texel shares its colour with at least one of its four neighbours (the script refuses to write a piece that breaks it).

    python make_tavern_pieces.py [out_dir]        # default: ./out beside this script

TavernFront_Sign        the name board, THE DORY & LANTERN, fixed to the wall above the door hood; hidden while inside.
TavernFront_SignGlow    the board's glow sprite (owner's round 5 ruling, 12-05: lit signs glow in the game at night in
                        their own colours). Same size, rect and pivot as the board; clear everywhere but the cream
                        letters and the painted marks, which the two gooseneck lamps light, in their own flat colours.
                        No halo, no falloff, no light on the board or the wall: the game adds the bloom and the light.
TavernFront.json        the front's pieces and where they go: the board and its glow sprite, the two gooseneck lamps
                        over its ends, the bench; each lamp's light point, type and colour; the lit sign's data;
                        opening hours. Data for the StoreFrontDef the team creates.
InteriorProp_wallLamp   a brass wall lamp on an iron bracket, eight facings in one row (cell i = +45 deg * i, the
                        interior props' turntable); its pivot is the floor point under the wall plate. Drawn unlit:
                        the game lights it at the point InteriorProp_wallLamp.json records for each cell.

The board's lamps are NOT redrawn: they are the store front's gooseneck lamps (StoreFront_LampLeft / _Right), hung over
the board's ends exactly as they hang over LeBlanc's.

Every colour below is one already in the repo: the board's wood and cream from the store front script, its red from
the house rig's red siding ramp (houseIsoRig.js BODY.red), the lamp's brass, iron and glass from the interior prop rig
(interiorPropRig.js BRASS, IRON, GLASSD).
"""
import json
import os
import sys

from PIL import Image

P = {
    # store front (make_store_front.py)
    "w": (128, 86, 52),     # board frame wood
    "W": (166, 118, 72),    # frame wood light
    "v": (98, 64, 40),      # frame wood shade
    "c": (236, 226, 198),   # cream paint (lettering)
    "C": (212, 198, 164),   # cream paint shade
    # house rig BODY.red, steps 1 and 2
    "o": (103, 27, 20),     # board paint, oxblood  #671b14
    "O": (136, 39, 28),     # board paint light     #88271c
    # interior prop rig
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
}
# The bracket arm: the same irons as the plate, under their own letters so that mirroring a view (below) can tell the
# arm from the plate it meets.
P["a"], P["z"] = P["I"], P["i"]
GROUP = {**{k: "glass" for k in "qGg"}, **{k: "brass" for k in "HhBb"}, **{k: "plate" for k in "JIi"}, **{k: "arm" for k in "az"}}


def canvas(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def put(img, x, y, key):
    if 0 <= x < img.width and 0 <= y < img.height and key in P:
        img.putpixel((x, y), P[key] + (255,))


def rect(img, x0, y0, x1, y1, key):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            put(img, x, y, key)


def single_pixels(img, cell_w=None):
    """Opaque texels with no 4-neighbour of exactly their colour (inside their own cell)."""
    cw = cell_w or img.width
    px, out = img.load(), []
    for y in range(img.height):
        for x in range(img.width):
            c = px[x, y]
            if not c[3]:
                continue
            same = False
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < img.width and 0 <= ny < img.height and nx // cw == x // cw and px[nx, ny] == c:
                    same = True
                    break
            if not same:
                out.append((x, y))
    return out


# ---- the name board -------------------------------------------------------------------------------------------------
# Sign painter's capitals, 7 rows, in the hand of LeBlanc's board (its B and L): a stem one in from the left with a
# serif foot at each end. One art pixel per pixel. Every stroke runs through its four neighbours, so no letter has a
# lone pixel: the Y's arms come down as two short posts, the ampersand's tail kicks out in a pair.
HAND = {
    "T": ["#####", "#.#.#", "..#..", "..#..", "..#..", "..#..", ".###."],
    "H": ["##.##", ".#.#.", ".#.#.", ".###.", ".#.#.", ".#.#.", "##.##"],
    "E": ["#####", ".#..#", ".#...", ".###.", ".#...", ".#..#", "#####"],
    "D": ["####.", ".#..#", ".#..#", ".#..#", ".#..#", ".#..#", "####."],
    "O": [".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."],
    "R": ["####.", ".#..#", ".#..#", ".###.", ".#.#.", ".#..#", "##..#"],
    "Y": ["##.##", ".#.#.", ".#.#.", "..#..", "..#..", "..#..", ".###."],
    "&": [".##..", "#..#.", "#..#.", ".##..", "#.#.#", "#..##", ".###."],
    "L": ["###..", ".#...", ".#...", ".#...", ".#...", ".#..#", "#####"],
    "A": [".###.", "#...#", "#...#", "#####", "#...#", "#...#", "##.##"],
    "N": ["##..#", ".##.#", ".##.#", ".#.##", ".#.##", ".#..#", "##..#"],
}
NAME = "THE DORY & LANTERN"
LETTER_GAP, WORD_GAP = 1, 3
FRAME = 2                        # the frame, two texels all round: lit on its top and left, shaded on its bottom and right
DIAMOND = 3                      # the painted plus at each end of the field, as on LeBlanc's board
END_GAP = 3                      # clear field between a plus and the lettering
BOARD_H = 13                     # as LeBlanc's: the lamps hang over its ends at the same height


def text_width(text):
    w = 0
    for word in text.split(" "):
        w += sum(len(HAND[ch][0]) for ch in word) + LETTER_GAP * (len(word) - 1)
    return w + WORD_GAP * (len(text.split(" ")) - 1)


BOARD_W = 2 * (FRAME + 1 + DIAMOND + END_GAP) + text_width(NAME)


def write(img, text, x, y, key):
    for wi, word in enumerate(text.split(" ")):
        if wi:
            x += WORD_GAP - LETTER_GAP
        for ch in word:
            glyph = HAND[ch]
            for gy, row in enumerate(glyph):
                for gx, cell in enumerate(row):
                    if cell == "#":
                        put(img, x + gx, y + gy, key)
            x += len(glyph[0]) + LETTER_GAP


def sign():
    # Built as LeBlanc's board is (a frame of weathered wood lit along its top and shaded along its bottom, a painted
    # field with its own lit top row, a painted mark at each end), in the red of the house rig's red siding so the
    # tavern's board is its own. No dark border: the frame is two texels of wood, lit top and left, shaded bottom and
    # right, and it parts from the grey shingle by its warm brown and its lit and shaded edges.
    w, h = BOARD_W, BOARD_H
    img = canvas(w, h)
    rect(img, 0, 0, w - 1, h - 1, "w")
    rect(img, 0, 0, w - 1, 0, "W")
    rect(img, 0, 0, 0, h - 2, "W")
    rect(img, 0, h - 1, w - 1, h - 1, "v")
    rect(img, w - 1, 1, w - 1, h - 1, "v")
    rect(img, FRAME, FRAME, w - 1 - FRAME, h - 1 - FRAME, "o")
    rect(img, FRAME, FRAME, w - 1 - FRAME, FRAME, "O")
    tw = text_width(NAME)
    ty = FRAME + 1
    write(img, NAME, (w - tw) // 2, ty, "c")
    cy = ty + 3
    for cx in (FRAME + 1 + DIAMOND // 2, w - 1 - FRAME - 1 - DIAMOND // 2):
        put(img, cx, cy - 1, "C"); put(img, cx - 1, cy, "C"); put(img, cx, cy, "C"); put(img, cx + 1, cy, "C"); put(img, cx, cy + 1, "C")
    return img


# ---- the front's data ---------------------------------------------------------------------------------------------
PPU = 32
SIGN_OFFSET_Y = 0.5625           # the board's bottom on the hood's ridge, rows 295-307 of the door-facing cell
LAMP_OFFSET_Y = 0.9375           # the gooseneck lamps' feet one row over the board's top, under the gutter
LAMP_IN = 1.5                    # texels in from each end of the board, as LeBlanc's hang 2 in from the ends of theirs
LAMP_OFFSET_X = (BOARD_W / 2 - LAMP_IN) / PPU
BENCH_OFFSET = (2.3125, -2.59)   # on the ground in front of the foundation, under the right-hand window
# From StPetersGeneralStoreFront.asset: each lamp's light sits at the bulb on the end of its gooseneck.
LAMP_GLOW = {"left": (0.109, 0.016), "right": (-0.109, 0.016)}
GLOW = {"GlowColor": [1, 0.84, 0.58, 1], "GlowRangeMetres": 1.25, "GlowIntensity": 1}
# Lamp colour by type (round 5): the board's goosenecks are electric shop lamps, the same warm as the store's
# (GlowColor above); the wall lamp is an oil flame, LightPresets' 1800 K flame colour (Lantern / HungLantern).
SHOP_LAMP = {"type": "incandescent shop lamp (gooseneck)", "colour": "#ffd694"}
FLAME = {"type": "oil lamp, flame", "colour": "#ff7e00"}
GLOW_KEYS = ("c", "C")           # what glows on the board: the cream letters and the painted marks


def sign_glow(board):
    """The board's glow sprite: the board with every texel but the lamp-lit cream paint made clear."""
    keep = {P[k] for k in GLOW_KEYS}
    img = canvas(board.width, board.height)
    src, dst = board.load(), img.load()
    for y in range(board.height):
        for x in range(board.width):
            if src[x, y][3] and src[x, y][:3] in keep:
                dst[x, y] = src[x, y]
    return img


def front_json(lamp_sheet_meta):
    lamps = []
    pieces = [
        {"Id": "front.sign", "Sprite": "TavernFront_Sign.png (this folder)", "Offset": [0, SIGN_OFFSET_Y], "SortingOrder": 1061,
         "OnlyWhileOpen": 0, "HideWhileInside": 1, "Glows": 0, "NightSprite": "TavernFront_SignGlow.png (this folder)",
         "note": "NightSprite is the board's glow sprite: StoreFront shows it over the board from sunset to sunrise"},
    ]
    for side, sgn, sprite in (("left", -1, "StoreFront_LampLeft.png"), ("right", 1, "StoreFront_LampRight.png")):
        off = [round(sgn * LAMP_OFFSET_X, 4), LAMP_OFFSET_Y]
        g = LAMP_GLOW[side]
        pieces.append({"Id": f"front.sign_lamp_{side}", "Sprite": f"{sprite} (existing, Sprites/Buildings/Shops/StoreFront)", "Offset": off,
                       "SortingOrder": 1062, "OnlyWhileOpen": 0, "HideWhileInside": 1, "Glows": 1, "GlowOffset": list(g), **GLOW, "NightSprite": None})
        lamps.append({"piece": f"front.sign_lamp_{side}", "metres": [round(off[0] + g[0], 4), round(off[1] + g[1], 4)], **SHOP_LAMP})
    pieces.append({"Id": "front.bench", "Sprite": "TavernFront_Bench.png cell 0 (this folder)", "Offset": list(BENCH_OFFSET), "SortingOrder": 1080,
                   "OnlyWhileOpen": 0, "HideWhileInside": 0, "Glows": 0, "NightSprite": None})
    return {
        "note": "Data for the tavern's StoreFrontDef, which the local team creates in the editor (asset references need the GUIDs Unity assigns at import). "
                "Offsets are metres from the building's ground point (its sprite pivot), the StoreFrontDef convention. "
                "No ShopId: the tavern sells nothing yet.",
        "Id": "storefront.st_peters_tavern", "ShopId": None, "OpensHour": 12, "ClosesHour": 24,
        "board": {"sprite": "TavernFront_Sign.png", "w": BOARD_W, "h": BOARD_H, "text": NAME, "pivot": "bottom centre (0.5, 0)"},
        "litSigns": [{
            "id": "sign.st_peters_tavern", "piece": "front.sign", "kind": "painted board lit by its two gooseneck lamps",
            "glowSprite": "TavernFront_SignGlow.png", "w": BOARD_W, "h": BOARD_H, "pivot": "bottom centre (0.5, 0), as the board",
            "colours": ["#%02x%02x%02x" % P[k] for k in GLOW_KEYS],
            "castLight": {"colour": SHOP_LAMP["colour"], "radiusMetres": 1.0, "strength": 0.3,
                          "note": "small: the board only throws back its lamps' light; the lamps are the real light"},
            "on": "night",
            "onNote": "night, as the store's board (sunset to sunrise, StoreFront.ApplyNight); 'hours' would put it out at the 24:00 close",
        }],
        "pieces": pieces,
        "lamps": {
            "note": "Every light on the front, for the game to light: nothing is painted lit. metres = from the building's ground point; "
                    "the lantern post's lamp is per facing in Village_stPetersTavern.json (anchors[].lamp, cell px).",
            "signLamps": lamps,
            "lanternPost": "Village_stPetersTavern.json anchors[].lamp, its type and colour in lampLight (hung oil lantern, #ff7e00)",
        },
    }


# ---- the wall lamp --------------------------------------------------------------------------------------------------
# A brass oil lamp with a glass chimney, on an iron bracket screwed to the wall: about 0.24 m across and 0.42 m tall,
# hung with its font 1.6 m up. Five views are drawn; the other three are their mirrors. Cell i depicts +45 deg * i
# like every interior prop: cell 0 has the lamp standing out from the wall toward the camera, cell 2 sees it in
# profile with the wall to the right, cell 4 sees only the back of the plate (the wall stands between).
# No outline: glass, brass and iron part by tone, each lit on its left and on its top (the chimney's mouth and the
# font's shoulder are its top faces) and shaded on its right and underneath.
# Letters: q G g glass (mouth, lit, shade); H h B b brass (top, lit, mid, shade); J I i the wall plate (lit edge, face,
# shade); a z the bracket arm (top, underside). '.' clear.
VIEWS = {
    0: [
        "....qqq....",
        "....Ggg....",
        "....Ggg....",
        "....Ggg....",
        "...HHHHH...",
        "..hhBBBbb..",
        "..hhBBBbb..",
        "...bbbbb...",
        "....Jaa....",
        "....Jaa....",
        "....Jii....",
        "...JJiii...",
        "...Jiiii...",
        "....iii....",
    ],
    1: [
        "...qqq.....",
        "...Ggg.....",
        "...Ggg..JI.",
        "...Ggg..JI.",
        "..HHHHH.JI.",
        ".hhBBBbbJI.",
        ".hhBBBbbJI.",
        "..bbbbb.JI.",
        "...aaaaaJi.",
        "....zzzzJi.",
        "........ii.",
        "...........",
        "...........",
        "...........",
    ],
    2: [
        "..qqq......",
        "..Ggg......",
        "..Ggg......",
        "..Ggg....JJ",
        ".HHHHH...JI",
        "hhBBBbb..JI",
        "hhBBBbb..JI",
        ".bbbbb...JI",
        "..aaaaaaaJI",
        "...zzzzzzJi",
        ".........Ji",
        ".........ii",
        "...........",
        "...........",
    ],
    3: [
        "..qqq......",
        "..Ggg......",
        "..GggJJII..",
        "..GggJIII..",
        ".HHHHJIIi..",
        "hhBBBJIIi..",
        "hhBBBJIIi..",
        ".bbbbJIii..",
        "..aaaJIii..",
        ".....Jiii..",
        ".....iiii..",
        ".....iiii..",
        "......ii...",
        "...........",
    ],
    4: [
        "....qqq....",
        "....ggg....",
        "...JJIII...",
        "...JIIIi...",
        "...JIIIi...",
        "...JIIii...",
        "...JIIii...",
        "...JIiii...",
        "...JIiii...",
        "...JIiii...",
        "...Jiiii...",
        "...iiiii...",
        "....iii....",
        "...........",
    ],
}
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
    each row is reversed, then every run of one material (glass, brass, plate, arm) is reversed back: the silhouette
    and the order of the parts are mirrored, while each part still steps from lit on the left to shade on the right."""
    out = []
    for row in rows:
        r = row[::-1]
        res, run, grp = [], [], None
        for ch in r + ".":
            g = GROUP.get(ch)
            if g != grp and run:
                res.extend(reversed(run)); run = []
            if g is None:
                res.append(ch)
            else:
                run.append(ch)
            grp = g
        out.append("".join(res[:-1]))
    return out


def wall_lamp():
    sheet = canvas(CELL_W * 8, LAMP_H + LAMP_LIFT)
    lights = []
    for i in range(8):
        src, mirror = (i, False) if i <= 4 else (8 - i, True)
        rows = VIEWS[src]
        assert len(rows) == LAMP_H and all(len(r) == LAMP_W for r in rows), f"wall lamp view {src} is not {LAMP_W}x{LAMP_H}"
        if mirror:
            rows = mirror_keep_light(rows)
        plate = (LAMP_W - 1 - PLATE_COL[src]) if mirror else PLATE_COL[src]
        ox = i * CELL_W + PIVOT_X - plate
        gx = gy = n = 0
        for y, row in enumerate(rows):
            for x, key in enumerate(row):
                if key == ".":
                    continue
                put(sheet, ox + x, y, key)
                if GROUP.get(key) == "glass":
                    gx += x + 0.5; gy += y + 0.5; n += 1
        # the light point: the middle of the chimney (where the flame burns), in cell px from the cell's top-left. In
        # cell 4 only the chimney's mouth shows over the plate, so the flame is set two rows under it, as in cell 0.
        cx = ox - i * CELL_W + gx / n
        cy = gy / n if src != 4 else 2.0
        lights.append({"cell": i, "x": round(cx, 2), "y": round(cy, 2)})
    meta = {
        "note": "The wall lamp, drawn unlit: the game lights it. light = the flame point in cell px from the cell's TOP-LEFT. "
                "Pivot = the floor point under the wall plate; Unity wants (pivotX/cellW, (cellH-pivotY)/cellH) = (0.5, 0).",
        "sheet": "InteriorProp_wallLamp.png", "ppu": PPU, "facings": 8, "cols": 8, "rows": 1, "cellW": CELL_W, "cellH": LAMP_H + LAMP_LIFT,
        "pivotX": CELL_W / 2, "pivotY": LAMP_H + LAMP_LIFT, "fontHeightMetres": 1.6, "light": lights,
        **FLAME,
        "glow": {"color": [1, round(126 / 255, 4), 0, 1], "rangeMetres": 1.25, "intensity": 1,
                 "note": "colour = the flame (#ff7e00, LightPresets' 1800 K Lantern / HungLantern); range and intensity are the store lamps', a starting point"},
    }
    return sheet, meta


def check(name, img, cell_w=None):
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            a = px[x, y][3]
            assert a in (0, 255), f"{name}: partial alpha at {x},{y}"
            if a:
                assert px[x, y][:3] in P.values(), f"{name}: off-palette texel at {x},{y}"
    s = single_pixels(img, cell_w)
    assert not s, f"{name}: single pixels at {s[:12]}"


def main(out):
    os.makedirs(out, exist_ok=True)
    board = sign()
    lamp, lamp_meta = wall_lamp()
    glow = sign_glow(board)
    check("TavernFront_Sign", board)
    check("TavernFront_SignGlow", glow)
    check("InteriorProp_wallLamp", lamp, CELL_W)
    board.save(os.path.join(out, "TavernFront_Sign.png"))
    print("TavernFront_Sign", board.size, NAME)
    glow.save(os.path.join(out, "TavernFront_SignGlow.png"))
    print("TavernFront_SignGlow", glow.size, glow.getchannel('A').histogram()[255], "glowing texels")
    lamp.save(os.path.join(out, "InteriorProp_wallLamp.png"))
    print("InteriorProp_wallLamp", lamp.size)
    for name, data in (("TavernFront.json", front_json(lamp_meta)), ("InteriorProp_wallLamp.json", lamp_meta)):
        with open(os.path.join(out, name), "w") as f:
            json.dump(data, f, indent=2)
            f.write("\n")
        print(name)
    for stale in ("TavernFront_SignNight.png", "InteriorProp_wallLamp_lit.png"):
        p = os.path.join(out, stale)
        if os.path.exists(p):
            os.remove(p)
            print("removed", stale)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "out"))
