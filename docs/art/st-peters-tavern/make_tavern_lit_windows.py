"""The tavern's lit windows, cut from its own baked emit channel (no hand painting).

    python make_tavern_lit_windows.py [out_dir]     # default: Assets/_Project/Art/Sprites/Buildings/Tavern

Reads Village_stPetersTavern.png / _emit.png / .json (bake_tavern.mjs) beside the sheets and writes, at the shell
cell's own size (so they slice with the shell's pivot and stand exactly over it):

TavernFront_WindowsLit        the ground floor's panes, the door's glass and the lamppost's lantern: every texel of
                              cell 2 (ExteriorFacing) whose emit is lit, at or below SPLIT_ROW. Lit while the bar is
                              open after dusk (StoreFrontPiece.OnlyWhileOpen).
TavernFront_UpperWindowsLit   the upper storey's panes (above SPLIT_ROW): the keeper's flat, lit from dusk until he
                              goes to bed (StoreFrontPiece.NightUntilHour).

Each lit texel is the one warm lamplight colour the round-4 picture used, so day and night pictures stay one family.
"""
import json, os, sys
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "../../.."))
SHEETS = os.path.join(REPO, "Assets/_Project/Art/Sprites/Buildings/Tavern")
OUT = sys.argv[1] if len(sys.argv) > 1 else SHEETS
FACING_CELL = 2                  # StPetersTavern.ExteriorFacing
LIT = (238, 196, 122, 255)       # the round-4 lit-pane colour
# The emit bands of cell 2 (rows from the cell's top): the upper panes at 356..381, the ground panes and door glass
# at 423..450, the lamppost's lantern at 498..501. The wall between the two storeys (the hood and the name board) has
# no glass, so any row in 382..422 splits them; the middle is used.
SPLIT_ROW = 400
# Round 5: the ground floor's east window is the backroom's delivery door now (make_tavern_rooms.py draws it over the
# window), so its panes are left dark: the columns of make_tavern_rooms.WINDOW_PATCH.
DELIVERY_COLUMNS = (393, 429)


def main():
    side = json.load(open(os.path.join(SHEETS, "Village_stPetersTavern.json")))
    cw, ch, cols = side["cellW"], side["cellH"], side["cols"]
    ox, oy = (FACING_CELL % cols) * cw, (FACING_CELL // cols) * ch
    emit = Image.open(os.path.join(SHEETS, "Village_stPetersTavern_emit.png")).convert("L")
    cell = emit.crop((ox, oy, ox + cw, oy + ch))
    ground = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    upper = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    counts = [0, 0]
    for y in range(ch):
        for x in range(cw):
            if not cell.getpixel((x, y)):
                continue
            if y < SPLIT_ROW:
                upper.putpixel((x, y), LIT); counts[1] += 1
            elif not DELIVERY_COLUMNS[0] <= x < DELIVERY_COLUMNS[1]:
                ground.putpixel((x, y), LIT); counts[0] += 1
    if not counts[0] or not counts[1]:
        raise SystemExit(f"expected lit texels on both storeys, found ground {counts[0]}, upper {counts[1]}")
    os.makedirs(OUT, exist_ok=True)
    ground.save(os.path.join(OUT, "TavernFront_WindowsLit.png"))
    upper.save(os.path.join(OUT, "TavernFront_UpperWindowsLit.png"))
    print(f"ground {counts[0]} texels, upper {counts[1]} texels, cell {cw}x{ch}")


if __name__ == "__main__":
    main()
