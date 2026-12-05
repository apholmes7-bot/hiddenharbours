"""Contact sheet for the St Peters tavern, beside the village's own general store, at 1x and at 4x nearest-neighbour.

    python make_contact_sheet.py            # reads ./out, writes out/contact_tavern_1x.png and out/contact_tavern_4x.png

Needs the LFS objects of the reference sheets (git lfs pull --include=<them>): Village_generalStore(.png, _emit.png),
StoreFront_Sign / _SignNight / _LampLeft / _LampRight, InteriorProp_table / _chair.

Row 1, day: LeBlanc's store, door-facing cell, dressed with its own store front at the offsets in
           Data/Resources/StoreFronts/StPetersGeneralStoreFront.asset | the tavern, door-facing cell, dressed with the
           name board, the store's two gooseneck lamps and the bench at the offsets in out/TavernFront.json.
Row 2, night: the same two, as a PREVIEW only: albedo multiplied by a flat cool night tint, each _emit texel lit to a
           flat warm window colour by its level. LeBlanc's has its committed night board; the tavern's board is tinted
           with its glow sprite (TavernFront_SignGlow) laid over it, as StoreFront shows a NightSprite. It is not the
           game's night shader (no bloom, no lamp light, no grade); it shows where the lit-window overlay and the
           glow fall. On the tavern, small cyan crosses mark the light points the game lights (the two board lamps
           and the lantern post); they are markers, not art.
Row 3: the board, its glow sprite on its own, the wall lamp with its light points marked, and the existing table and
       chair for scale.
Row 4: the new interior pieces: bar counter, back shelf, stool, bar stool, round table; and the outside bench, eight
       facings each.
Labels are drawn without anti-aliasing.
"""
import json
import os

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "../../.."))
OUT = os.path.join(HERE, "out")
VIL = os.path.join(REPO, "Assets/_Project/Art/Sprites/Buildings/Village")
SF = os.path.join(REPO, "Assets/_Project/Art/Sprites/Buildings/Shops/StoreFront")
PROPS = os.path.join(REPO, "Assets/_Project/Art/Sprites/Interiors/Props")
PPU = 32
BG = (58, 60, 64, 255)
LABEL = (200, 200, 196, 255)
NIGHT = (0.30, 0.34, 0.50)          # preview tint, flat
WARM = (255, 205, 130)              # preview window colour

# Store-front pieces, metres from the building transform (its ground-centre pivot), sprite pivots bottom centre.
STORE_FRONT = [("sign", 0.0, 0.08), ("lampL", -0.875, 0.486), ("lampR", 0.875, 0.486)]
MARK = (90, 220, 230, 255)          # light-point marker: not art


def load(p):
    return Image.open(p).convert("RGBA")


def cell(sheet, cols, cw, ch, i):
    return sheet.crop(((i % cols) * cw, (i // cols) * ch, (i % cols + 1) * cw, (i // cols + 1) * ch))


def door_cell(meta):
    ys = meta["doorY"] if "doorY" in meta else None
    return max(range(8), key=lambda i: ys[i]) if ys else 2


def night_of(albedo, emit):
    out = Image.new("RGBA", albedo.size, (0, 0, 0, 0))
    a, e, o = albedo.load(), emit.load() if emit else None, out.load()
    for y in range(albedo.height):
        for x in range(albedo.width):
            r, g, b, al = a[x, y]
            if not al:
                continue
            c = (int(r * NIGHT[0]), int(g * NIGHT[1]), int(b * NIGHT[2]))
            if e is not None:
                lev = e[x, y] % 32
                if lev:
                    t = lev / 31.0
                    c = tuple(int(round(c[k] * (1 - t) + WARM[k] * t)) for k in range(3))
            o[x, y] = c + (al,)
    return out


def tint(img):
    return night_of(img, None)


def dress(base, pivot, pieces, sprites):
    img = base.copy()
    for key, ox, oy in pieces:
        s = sprites[key]
        s, px, py = s if isinstance(s, tuple) else (s, s.width / 2, s.height)   # default pivot: bottom centre
        x = int(round(pivot[0] + ox * PPU - px))
        y = int(round(pivot[1] - oy * PPU - py))
        img.alpha_composite(s, (x, y))
    return img


def cross(img, x, y):
    x, y = int(x), int(y)
    for dx, dy in ((0, 0), (-2, 0), (-1, 0), (1, 0), (2, 0), (0, -2), (0, -1), (0, 1), (0, 2)):
        if 0 <= x + dx < img.width and 0 <= y + dy < img.height:
            img.putpixel((x + dx, y + dy), MARK)


def lamp_marked():
    lamp = load(os.path.join(OUT, "InteriorProp_wallLamp.png"))
    meta = json.load(open(os.path.join(OUT, "InteriorProp_wallLamp.json")))
    out = lamp.copy()
    for l in meta["light"]:
        cross(out, l["cell"] * meta["cellW"] + l["x"], l["y"])
    return lamp, out


def bbox_union(*imgs):
    boxes = [i.getbbox() for i in imgs if i.getbbox()]
    return (min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes))


def main():
    bj = json.load(open(os.path.join(VIL, "Buildings.json")))
    store = next(b for b in bj["buildings"] if b["key"] == "generalStore")
    tav = json.load(open(os.path.join(OUT, "Village_stPetersTavern.json")))
    sd = door_cell(store)
    td = 2   # the tavern's door-facing cell (largest door y; see the sidecar's anchors)
    front = json.load(open(os.path.join(OUT, "TavernFront.json")))
    key_of = {"front.sign": "sign", "front.sign_lamp_left": "lampL", "front.sign_lamp_right": "lampR", "front.bench": "bench"}
    TAVERN_FRONT = [(key_of[p["Id"]], p["Offset"][0], p["Offset"][1]) for p in front["pieces"]]

    s_alb = cell(load(os.path.join(VIL, "Village_generalStore.png")), 4, store["cellW"], store["cellH"], sd)
    s_emi = cell(Image.open(os.path.join(VIL, "Village_generalStore_emit.png")).convert("L"), 4, store["cellW"], store["cellH"], sd)
    t_alb = cell(load(os.path.join(OUT, "Village_stPetersTavern.png")), 4, tav["cellW"], tav["cellH"], td)
    t_emi = cell(Image.open(os.path.join(OUT, "Village_stPetersTavern_emit.png")).convert("L"), 4, tav["cellW"], tav["cellH"], td)

    lampL, lampR = load(os.path.join(SF, "StoreFront_LampLeft.png")), load(os.path.join(SF, "StoreFront_LampRight.png"))
    bench_sheet = load(os.path.join(OUT, "TavernFront_Bench.png"))
    bmeta = json.load(open(os.path.join(OUT, "TavernFront_Bench.json")))
    bench_front = bench_sheet.crop((0, 0, bmeta["cellW"], bmeta["cellH"]))      # cell 0: the bench square to the camera
    bench_piv = (bench_front, bmeta["pivotX"], bmeta["pivotY"])                 # its pivot is NOT its bottom row
    s_day_sp = {"sign": load(os.path.join(SF, "StoreFront_Sign.png")), "lampL": lampL, "lampR": lampR}
    s_ngt_sp = {"sign": load(os.path.join(SF, "StoreFront_SignNight.png")), "lampL": tint(lampL), "lampR": tint(lampR)}
    t_day_sp = {"sign": load(os.path.join(OUT, "TavernFront_Sign.png")), "lampL": lampL, "lampR": lampR, "bench": bench_piv}
    t_sign_glow = load(os.path.join(OUT, "TavernFront_SignGlow.png"))
    t_sign_night = tint(t_day_sp["sign"]); t_sign_night.alpha_composite(t_sign_glow)
    t_ngt_sp = {"sign": t_sign_night, "lampL": tint(lampL), "lampR": tint(lampR), "bench": (tint(bench_front), bmeta["pivotX"], bmeta["pivotY"])}

    sp, tp = (store["pivotX"], store["pivotY"]), (tav["pivotX"], tav["pivotY"])
    s_day = dress(s_alb, sp, STORE_FRONT, s_day_sp)
    s_ngt = dress(night_of(s_alb, s_emi), sp, STORE_FRONT, s_ngt_sp)
    t_day = dress(t_alb, tp, TAVERN_FRONT, t_day_sp)
    t_ngt = dress(night_of(t_alb, t_emi), tp, TAVERN_FRONT, t_ngt_sp)
    marks = [(tp[0] + l["metres"][0] * PPU, tp[1] - l["metres"][1] * PPU) for l in front["lamps"]["signLamps"]]
    post = next(a for a in tav["anchors"] if a["cell"] == td).get("lamp")
    if post:
        marks.append((post["x"], post["y"]))
    for mx, my in marks:
        cross(t_ngt, mx, my)

    # align both buildings on their ground pivot, crop to the union of what is drawn
    def placed(img, piv, ax, ay):
        c = Image.new("RGBA", (520, 520), (0, 0, 0, 0)); c.alpha_composite(img, (ax - int(piv[0]), ay - int(piv[1]))); return c
    AX, AY = 260, 340
    tiles = [placed(s_day, sp, AX, AY), placed(t_day, tp, AX, AY), placed(s_ngt, sp, AX, AY), placed(t_ngt, tp, AX, AY)]
    box = bbox_union(*tiles)
    box = (box[0] - 4, box[1] - 4, box[2] + 4, box[3] + 4)
    tiles = [t.crop(box) for t in tiles]
    tw, th = tiles[0].size

    font = ImageFont.load_default()
    pad, lab = 8, 12
    wl, wl_marked = lamp_marked()
    row3 = [("name board", load(os.path.join(OUT, "TavernFront_Sign.png"))), ("its glow sprite", t_sign_glow),
            ("wall lamp", wl), ("light points (markers)", wl_marked),
            ("existing table", load(os.path.join(PROPS, "InteriorProp_table.png"))), ("existing chair", load(os.path.join(PROPS, "InteriorProp_chair.png")))]
    row4 = [(n, load(os.path.join(OUT, f))) for n, f in (("bar counter", "InteriorProp_barCounter.png"), ("back shelf", "InteriorProp_backShelf.png"),
                                                         ("stool", "InteriorProp_stool.png"), ("bar stool (new)", "InteriorProp_barStool.png"),
                                                         ("round table", "InteriorProp_roundTable.png"),
                                                         ("outside bench (wharf bench, clean)", "TavernFront_Bench.png"))]

    def flow(items, width):
        rows, cur, x = [], [], 0
        for n, im in items:
            w = max(im.width, len(n) * 6)
            if cur and x + w > width:
                rows.append(cur); cur, x = [], 0
            cur.append((n, im, x)); x += w + pad
        if cur:
            rows.append(cur)
        return rows

    W = max(2 * tw + 3 * pad, 640)
    r3, r4 = flow(row3, W - 2 * pad), flow(row4, W - 2 * pad)
    H = pad + lab + th + pad + lab + th + pad
    for rows in (r3, r4):
        for r in rows:
            H += lab + max(im.height for _, im, _ in r) + pad
    sheet = Image.new("RGBA", (W, H), BG)
    d = ImageDraw.Draw(sheet)
    d.fontmode = "1"
    y = pad
    for (a, b), names in (((0, 1), ("general store (existing), day", "tavern, day")), ((2, 3), ("general store, night preview", "tavern, night preview"))):
        d.text((pad, y), names[0], fill=LABEL, font=font); d.text((2 * pad + tw, y), names[1], fill=LABEL, font=font)
        y += lab
        sheet.alpha_composite(tiles[a], (pad, y)); sheet.alpha_composite(tiles[b], (2 * pad + tw, y))
        y += th + pad
    for rows in (r3, r4):
        for r in rows:
            for n, im, x in r:
                d.text((pad + x, y), n, fill=LABEL, font=font)
                sheet.alpha_composite(im, (pad + x, y + lab))
            y += lab + max(im.height for _, im, _ in r) + pad
    sheet.save(os.path.join(OUT, "contact_tavern_1x.png"))
    sheet.resize((W * 4, H * 4), Image.NEAREST).save(os.path.join(OUT, "contact_tavern_4x.png"))
    print("contact_tavern_1x.png", sheet.size, " contact_tavern_4x.png", (W * 4, H * 4))


if __name__ == "__main__":
    main()
