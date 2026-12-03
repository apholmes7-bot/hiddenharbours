"""Shore growth for the foot of the St Peters cliffs, the rock the ebb uncovers: rockweed drape, green weed and moss
cushions, mussel beds and barnacle crust. Source art for the local team to import; no scene, prefab or code here.

    python make_cliff_foot_growth.py [out_dir]        # default: ./out beside this script

Same scale and view as the shore floor it lies on (Assets/_Project/Art/Terrain/Ledge.png, Rockweed.png, Musselbed.png):
32 px a metre, plan view, one pixel a texel, point filtered, flat stepped tones with no ramps and no dither, and no
keyline (the terrain tiles have none; the growth has to sit IN the floor, not on it like a prop). Light comes from the
upper left, the project's key: a lit tone on the upper-left side of each frond, cushion and shell, a shade tone on the
lower-right side, and on the rock a one-texel shadow under the thicker growth.

Per kind there is one seamless 64x64 fill (2 m; it wraps on both axes, and its gaps are clear so the rock shows
through) to tile over a run of ledge, and four scatter decals, largest to smallest, to break the fill's edge and to dot
the rock beyond it. Every piece is one file, named by its stable id (CliffFootGrowth_<kind>_<piece>.png), pivoted at its
centre. CliffFootGrowth.json lists them with their sizes, coverage and palette.

The drawing is seeded from each piece's id (crc32), so a re-run writes the same bytes.

Every colour is one already in the repo; see PALETTE for where each comes from.
"""
import json
import math
import os
import random
import sys
import zlib

from PIL import Image

# ---- palette ---------------------------------------------------------------------------------------------------------
# Rockweed, olive: the Rockweed terrain tile's own frond ramp (Terrain/Rockweed.png) topped with the two lit olives of
# the hand-drawn seaweed sprites (Sprites/Shore/SeaweedClump.png).
ROCKWEED = ["#252920", "#343220", "#463d20", "#5e5122", "#7d6a3a", "#968049"]
# Green weed and moss: the art bible's kelp green as the crevice shade, the tide-pool rock's two moss greens
# (Sprites/Shore/TidePoolRock.png), and the art bible's lichen / moss as the lit cap (art-and-audio-bible.md 4.1).
MOSS = ["#243a2e", "#3f5e30", "#577a39", "#7fa87e"]
# Mussels, blue-black: the Musselbed terrain tile's shell ramp (Terrain/Musselbed.png) and, for the lit flank and the
# rare nacre glint, two blues of the mussel find (Sprites/Shore/Finds/Mussel.png).
MUSSEL = ["#1c2730", "#28303b", "#363b49", "#49536b", "#8b97ac"]
MUSSEL_BYSSUS = "#443927"      # the bed mud / byssus brown, Terrain/Musselbed.png
MUSSEL_DEAD = "#a29686"        # a dead, bleached valve: the terrain tiles' own shell speckle
# Barnacles, pale speckle: the terrain tiles' barnacle speckle (Ledge.png / Rockweed.png #a29686, #98928a), the tide-pool
# rock's two pale greys for the lit plates (#d9d2c0, #b8b09c), and Ledge.png's neutral dark grey for the shade side.
BARNACLE = ["#6f6e6b", "#98928a", "#a29686", "#b8b09c", "#d9d2c0"]

PALETTE = {
    "rockweed": ROCKWEED,
    "moss": MOSS,
    "mussel": MUSSEL + [MUSSEL_BYSSUS, MUSSEL_DEAD],
    "barnacle": BARNACLE,
}

PX_PER_M = 32
FILL = 64


def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


# ---- a small grid that can wrap ----------------------------------------------------------------------------------------
class Grid:
    """A W x H field of values (None = clear). With wrap it is a torus, which is how the fill tiles come out seamless:
    every write and every neighbour read is taken modulo the size, so the right edge continues into the left."""

    def __init__(self, w, h, wrap):
        self.w, self.h, self.wrap = w, h, wrap
        self.v = [[None] * w for _ in range(h)]

    def inside(self, x, y):
        return self.wrap or (0 <= x < self.w and 0 <= y < self.h)

    def get(self, x, y):
        if self.wrap:
            return self.v[y % self.h][x % self.w]
        if 0 <= x < self.w and 0 <= y < self.h:
            return self.v[y][x]
        return None

    def set(self, x, y, val):
        if self.wrap:
            self.v[y % self.h][x % self.w] = val
        elif 0 <= x < self.w and 0 <= y < self.h:
            self.v[y][x] = val

    def cells(self):
        for y in range(self.h):
            for x in range(self.w):
                yield x, y


# ---- shape masks -------------------------------------------------------------------------------------------------------
def value_noise(rng, w, h, cell):
    """Smooth lattice noise in 0..1 that is periodic in both axes when cell divides the size; used only to cut ragged,
    natural edges (the result is thresholded, so it never reaches the picture as a ramp)."""
    nx, ny = max(1, w // cell), max(1, h // cell)
    lat = [[rng.random() for _ in range(nx)] for _ in range(ny)]

    def at(x, y):
        fx, fy = x / cell, y / cell
        ix, iy = int(math.floor(fx)), int(math.floor(fy))
        tx, ty = fx - ix, fy - iy
        tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
        a = lat[iy % ny][ix % nx]
        b = lat[iy % ny][(ix + 1) % nx]
        c = lat[(iy + 1) % ny][ix % nx]
        d = lat[(iy + 1) % ny][(ix + 1) % nx]
        return (a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty

    return at


def blob_mask(rng, w, h, wrap, fill_frac):
    """Where the growth may be. Three octaves of noise, cut at the quantile that gives fill_frac coverage of the canvas.
    A decal subtracts a falloff toward its rim, so it closes inside its own canvas with a clear margin but keeps a
    ragged, bitten edge rather than an ellipse's."""
    if wrap:
        return patch_mask(rng, w, h, fill_frac)
    else:
        m = min(w, h)
        octs = [value_noise(rng, w, h, max(3, c)) for c in (m // 2, m // 4, m // 8)]
    wts = (0.5, 0.32, 0.18)
    field = {}
    for y in range(h):
        for x in range(w):
            v = sum(wt * o(x, y) for wt, o in zip(wts, octs))
            if not wrap:
                dx = (x + 0.5 - w / 2) / (w / 2 - 1.0)
                dy = (y + 0.5 - h / 2) / (h / 2 - 1.0)
                r = math.sqrt(dx * dx + dy * dy)
                if r >= 1.0 or not margin_ok(w, h, wrap, x, y):
                    continue
                v -= 0.55 * r * r
            field[(x, y)] = v
    vals = sorted(field.values(), reverse=True)
    cut = vals[max(0, min(len(vals) - 1, int(w * h * fill_frac)))]
    keep = {k for k, v in field.items() if v > cut}
    # no lone texels or one-texel spurs: a cell stays only with at least two 4-neighbours in the mask
    def nb(x, y):
        return sum((((x + ox) % w, (y + oy) % h) if wrap else (x + ox, y + oy)) in keep
                   for ox, oy in ((-1, 0), (1, 0), (0, -1), (0, 1)))
    return {(x, y) for x, y in keep if nb(x, y) >= 2}


def patch_mask(rng, w, h, fill_frac):
    """The fill tiles' mask: separate patches on the torus. Patch centres are dealt out at least a patch apart, each
    patch a disc whose rim is bitten by noise; the union is cut at the quantile that gives fill_frac coverage. Distances
    are taken round the torus, so a patch over an edge carries on from the opposite one."""
    n8 = value_noise(rng, w, h, 8)
    n4 = value_noise(rng, w, h, 4)
    centres = []
    tries = 0
    while len(centres) < 6 and tries < 2000:
        tries += 1
        c = (rng.uniform(0, w), rng.uniform(0, h), rng.uniform(10.0, 17.0))
        if all(min(abs(c[0] - o[0]), w - abs(c[0] - o[0])) ** 2 + min(abs(c[1] - o[1]), h - abs(c[1] - o[1])) ** 2
               > (0.75 * (c[2] + o[2])) ** 2 for o in centres):
            centres.append(c)
    field = {}
    for y in range(h):
        for x in range(w):
            best = -9.0
            for cx, cy, r in centres:
                dx = min(abs(x + 0.5 - cx), w - abs(x + 0.5 - cx))
                dy = min(abs(y + 0.5 - cy), h - abs(y + 0.5 - cy))
                best = max(best, 1.0 - math.sqrt(dx * dx + dy * dy) / r)
            field[(x, y)] = best + 0.6 * (n8(x, y) - 0.5) + 0.3 * (n4(x, y) - 0.5)
    vals = sorted(field.values(), reverse=True)
    cut = vals[int(w * h * fill_frac)]
    keep = {k for k, v in field.items() if v > cut}
    return {(x, y) for x, y in keep
            if sum(((x + ox) % w, (y + oy) % h) in keep for ox, oy in ((-1, 0), (1, 0), (0, -1), (0, 1))) >= 2}


def margin_ok(w, h, wrap, x, y, m=1):
    return wrap or (m <= x < w - m and m <= y < h - m)


# ---- rockweed -----------------------------------------------------------------------------------------------------------
def rockweed(rng, w, h, wrap, holdfasts, reach):
    """Knotted wrack lying where the ebb left it: strands from a holdfast in the rock, drooping seaward (down the
    screen, away from the cliff) with a little sway, a fork now and then, and the paired air bladders. Two texels wide
    at the holdfast, one at the tip. Later strands lie over earlier ones; a strand partly under another takes its shade."""
    layer = Grid(w, h, wrap)   # (layer, part) where part is 'f' frond or 'b' bladder
    count = [0]

    def plot(x, y, part):
        if not margin_ok(w, h, wrap, x, y):
            return
        layer.set(x, y, (count[0], part))

    def strand(x, y, ang, length, depth):
        count[0] += 1
        fx, fy = x + 0.5, y + 0.5
        next_bladder = rng.randint(5, 8)
        sway, freq, phase = rng.uniform(0.25, 0.5), rng.uniform(0.18, 0.32), rng.uniform(0, 2 * math.pi)
        base = ang
        for i in range(length):
            base += rng.uniform(-0.06, 0.06)
            ang = base + sway * math.sin(i * freq + phase)          # a slow S as the ebb laid it down
            ang = max(math.radians(40), min(math.radians(140), ang))   # never climbs back up the rock
            fx += math.cos(ang)
            fy += math.sin(ang)
            px, py = int(math.floor(fx)), int(math.floor(fy))
            plot(px, py, "f")
            if i < length * 0.7:                       # thick near the holdfast: a second texel on the lit side
                plot(px - 1, py, "f")
            next_bladder -= 1
            if next_bladder <= 0 and i < length - 2:
                plot(px - 1, py, "b"); plot(px, py, "b"); plot(px - 1, py + 1, "b"); plot(px, py + 1, "b")
                next_bladder = rng.randint(6, 9)
            if depth < 2 and i > 3 and rng.random() < 0.06:
                strand(px, py, ang + rng.choice((-1, 1)) * rng.uniform(0.25, 0.45), int((length - i) * rng.uniform(0.5, 0.8)), depth + 1)
                count[0] += 1

    for hx, hy in holdfasts:
        for _ in range(rng.randint(3, 5)):
            strand(hx + rng.randint(-1, 1), hy, math.radians(90 + rng.uniform(-20, 20)), rng.randint(*reach), 0)

    T = [rgb(c) for c in ROCKWEED]
    out = Grid(w, h, wrap)
    for x, y in layer.cells():
        cur = layer.get(x, y)
        if cur is None:
            # one texel of shadow on the rock under a thick run of weed (the light is upper left)
            a, b = layer.get(x, y - 1), layer.get(x - 1, y - 1)
            if a is not None and b is not None and margin_ok(w, h, wrap, x, y):
                out.set(x, y, T[0])
            continue
        lv, part = cur

        def empty_or_under(nx, ny):
            n = layer.get(nx, ny)
            return n is None or n[0] < lv

        def over(nx, ny):
            n = layer.get(nx, ny)
            return n is not None and n[0] > lv

        # lit only where the frond's edge truly faces the upper left (open both to the left and above), shaded only
        # where it faces the lower right; a plain run of strand keeps the body tone, as in the Rockweed tile
        lit = empty_or_under(x - 1, y) and empty_or_under(x, y - 1)
        shade = empty_or_under(x + 1, y) and empty_or_under(x, y + 1)
        tone = 3
        if lit and not shade:
            tone = 4
        elif shade and not lit:
            tone = 2
        if part == "b":
            tone = 5 if (lit and not shade) else (3 if (shade and not lit) else 4)
        if over(x - 1, y) or over(x, y - 1) or over(x - 1, y - 1):     # a frond above it to the upper left shades it
            tone -= 2
        out.set(x, y, T[max(1, min(5, tone))])
    return out


# ---- moss and green weed ------------------------------------------------------------------------------------------------
def moss(rng, w, h, wrap, mask, bump_r):
    """Close green cushions (sea moss, and the gutweed that greens the seeps at a cliff foot): domes packed inside the
    mask, each lit on its upper-left shoulder and shaded on its lower right, with kelp-dark crevices where two meet."""
    hgt = Grid(w, h, wrap)
    who = Grid(w, h, wrap)
    cells = sorted(mask)
    rng.shuffle(cells)
    n = int(len(cells) / (math.pi * ((bump_r[0] + bump_r[1]) / 2) ** 2) * 2.2) + 1
    for k, (cx, cy) in enumerate(cells[:n]):
        r = rng.uniform(*bump_r)
        ir = int(math.ceil(r))
        for dy in range(-ir, ir + 1):
            for dx in range(-ir, ir + 1):
                x, y = cx + dx, cy + dy
                key = (x % w, y % h) if wrap else (x, y)
                if key not in mask:
                    continue
                d2 = dx * dx + dy * dy
                if d2 > r * r:
                    continue
                z = math.sqrt(r * r - d2)
                cur = hgt.get(x, y)
                if cur is None or z > cur:
                    hgt.set(x, y, z)
                    who.set(x, y, k)

    T = [rgb(c) for c in MOSS]
    out = Grid(w, h, wrap)
    for x, y in hgt.cells():
        z = hgt.get(x, y)
        if z is None:
            a = hgt.get(x, y - 1)
            b = hgt.get(x - 1, y - 1)
            if a is not None and b is not None and margin_ok(w, h, wrap, x, y):
                out.set(x, y, T[0])     # the cushion's shadow on the rock
            continue
        ul = hgt.get(x - 1, y - 1)
        dr = hgt.get(x + 1, y + 1)
        ul = 0.0 if ul is None else ul
        dr = 0.0 if dr is None else dr
        facing = dr - ul                # > 0: this texel faces the upper-left light
        seam = any(who.get(x + ox, y + oy) not in (None, who.get(x, y)) and (hgt.get(x + ox, y + oy) or 0) > z
                   for ox, oy in ((-1, 0), (0, -1), (-1, -1)))
        if seam:
            tone = 0
        elif facing > 0.9:
            tone = 3
        elif facing < -0.9:
            tone = 1
        else:
            tone = 2
        out.set(x, y, T[tone])
    return out


# ---- mussels ------------------------------------------------------------------------------------------------------------
# One mussel, about 6 cm, is two or three texels long. Each stamp is a shell drawn in the bed's ramp: 3 the lit flank
# on its upper-left side, 2 the body, 1 the turned-away flank, 0 the shade at its lower-right end. '.' is not shell.
SHELLS = [
    ["32.", ".21", "..0"],          # lying down-right
    ["320", ".10"],                 # lying right
    ["3.", "2.", "10"],             # lying down
    [".3", "32", "1."],             # lying down-left
    ["32", "10"],                   # end on, a small one
    ["3", "2", "0"],                # on edge
    ["32", "21"],
]


def mussels(rng, w, h, wrap, mask, clumpiness):
    """A bed packed in the cracks: shells set one by one, each where it does not overlap another, so every shell keeps
    its own lit flank and its own shade, at every angle; the gaps between them are the bed's deepest blue-black. They
    pack tightest at clump centres (the beds grow as clumps knit together). A little byssus and mud at the edge, and
    here and there a dead valve bleached pale."""
    T = [rgb(c) for c in MUSSEL]
    out = Grid(w, h, wrap)
    shell = Grid(w, h, wrap)
    cells = sorted(mask)
    for x, y in cells:
        out.set(x, y, T[0])
    dens = value_noise(rng, w, h, 8 if wrap else max(3, min(w, h) // 3))

    def key(x, y):
        return (x % w, y % h) if wrap else (x, y)

    order = cells[:]
    rng.shuffle(order)
    for _pass in range(3):
        for cx, cy in order:
            if rng.random() > clumpiness * (0.4 + dens(cx, cy)):
                continue
            st = rng.choice(SHELLS)
            pts = [(cx + sx, cy + sy, int(ch)) for sy, row in enumerate(st) for sx, ch in enumerate(row) if ch != "."]
            if all(key(x, y) in mask and shell.get(x, y) is None for x, y, _ in pts):
                for x, y, t in pts:
                    shell.set(x, y, 1)
                    out.set(x, y, T[t])
    for x, y in cells:
        if out.get(x, y) == T[3] and rng.random() < 0.04:
            out.set(x, y, T[4])                       # the rare glint off the top of a wet shell
    byssus, dead = rgb(MUSSEL_BYSSUS), rgb(MUSSEL_DEAD)
    for x, y in cells:
        edge = any(key(x + ox, y + oy) not in mask for ox, oy in ((-1, 0), (1, 0), (0, -1), (0, 1)))
        if edge and out.get(x, y) == T[0] and rng.random() < 0.5:
            out.set(x, y, byssus)
    for x, y in cells:
        if out.get(x, y) == T[0] and rng.random() < 0.02:
            out.set(x, y, dead)                       # a dead valve, on its own, in a gap
    shadow = [(x, y) for x, y in out.cells() if out.get(x, y) is None and margin_ok(w, h, wrap, x, y)
              and out.get(x - 1, y - 1) is not None and out.get(x, y - 1) is not None]
    for x, y in shadow:
        out.set(x, y, T[0])                           # the bed's own shadow on the rock, one texel, lower right
    return out


# ---- barnacles ----------------------------------------------------------------------------------------------------------
def barnacles(rng, w, h, wrap, mask, core):
    """A crust of acorn barnacles. Where they crowd (the core) they knit into a flat pale crust of old plates, lit
    along its upper-left rim and shaded along its lower right like any low lump on the rock, with the live ones'
    caps catching the light as single pale texels, each with its own shade texel to the lower right. Round the core
    they thin to a speckle on the bare rock: one texel a barnacle, its shade beside it, and never two caps touching."""
    T = [rgb(c) for c in BARNACLE]
    out = Grid(w, h, wrap)

    def key(x, y):
        return (x % w, y % h) if wrap else (x, y)

    for x, y in sorted(core):
        up = key(x - 1, y) in core and key(x, y - 1) in core
        dn = key(x + 1, y) in core and key(x, y + 1) in core
        out.set(x, y, T[3] if not up else (T[1] if not dn else T[2]))
    order = sorted(mask)
    rng.shuffle(order)
    cap = (T[4],)
    for x, y in order:
        incore = key(x, y) in core
        if rng.random() >= (0.16 if incore else 0.075):
            continue
        if any(out.get(x + ox, y + oy) in cap for ox in (-1, 0, 1) for oy in (-1, 0, 1)):
            continue
        out.set(x, y, T[4])
        if margin_ok(w, h, wrap, x + 1, y + 1):
            out.set(x + 1, y + 1, T[0])               # its shade side, on the crust or on the rock
    return out


# ---- pieces -------------------------------------------------------------------------------------------------------------
# (kind, piece, w, h, coverage of the canvas, what it is). The fills are 64x64 and wrap; the decals close inside their
# canvas. Sizes in texels; at 32 px a metre the largest decal is about 1.3 m across and the smallest 0.25 m.
PIECES = [
    ("rockweed", "fill",    64, 64, 0.0,  "seamless 2 m drape of knotted wrack over the ledge, rock showing between strands"),
    ("rockweed", "drape",   44, 34, 0.0,  "a big drape hanging seaward from a crack, five holdfasts"),
    ("rockweed", "clump",   30, 24, 0.0,  "a clump from two holdfasts"),
    ("rockweed", "tuft",    18, 16, 0.0,  "one holdfast's tuft"),
    ("rockweed", "sprig",   10, 10, 0.0,  "a single short sprig"),
    ("moss",     "fill",    64, 64, 0.62, "seamless 2 m of green cushions in patches, rock between"),
    ("moss",     "mat",     40, 28, 0.62, "a broad mat of cushions"),
    ("moss",     "cushion", 24, 18, 0.62, "a cushion clump"),
    ("moss",     "tuft",    14, 11, 0.62, "a small tuft"),
    ("moss",     "fleck",    8,  7, 0.62, "a fleck"),
    ("mussel",   "fill",    64, 64, 0.58, "seamless 2 m of bed in the cracks, rock between"),
    ("mussel",   "bed",     40, 28, 0.62, "a bed filling a hollow"),
    ("mussel",   "cluster", 24, 17, 0.62, "a cluster"),
    ("mussel",   "clump",   13, 10, 0.62, "a clump of a dozen"),
    ("mussel",   "few",      8,  7, 0.62, "two or three"),
    ("barnacle", "fill",    64, 64, 0.48, "seamless 2 m of crust in patches thinning to speckle"),
    ("barnacle", "crust",   40, 28, 0.66, "a crust with a crowded core"),
    ("barnacle", "patch",   24, 18, 0.66, "a patch"),
    ("barnacle", "spot",    14, 11, 0.66, "a spot"),
    ("barnacle", "speck",    9,  8, 0.66, "a few scattered"),
]


def draw(kind, piece, w, h, cover):
    pid = f"{kind}_{piece}"
    rng = random.Random(zlib.crc32(pid.encode()))
    wrap = piece == "fill"
    if kind == "rockweed":
        if wrap:
            holds = [(rng.randrange(w), rng.randrange(h)) for _ in range(22)]
            g = rockweed(rng, w, h, True, holds, (16, 28))
        else:
            nh = {"drape": 6, "clump": 3, "tuft": 1, "sprig": 1}[piece]
            reach = {"drape": (14, 26), "clump": (10, 18), "tuft": (7, 11), "sprig": (4, 6)}[piece]
            holds = [(int(w * (k + 0.5) / nh) + rng.randint(-2, 2), 2 + rng.randint(0, max(1, h // 8))) for k in range(nh)]
            g = rockweed(rng, w, h, False, holds, reach)
    elif kind == "moss":
        mask = blob_mask(rng, w, h, wrap, cover)
        g = moss(rng, w, h, wrap, mask, (1.6, 3.4) if w > 12 else (1.4, 2.2))
    elif kind == "mussel":
        mask = blob_mask(rng, w, h, wrap, cover)
        g = mussels(rng, w, h, wrap, mask, 0.5)
    else:
        mask = blob_mask(rng, w, h, wrap, cover)
        core_frac = 0.5 if w > 12 else 0.0
        core = blob_mask(random.Random(zlib.crc32((pid + ":core").encode())), w, h, wrap, cover * core_frac) & mask if core_frac else set()
        g = barnacles(rng, w, h, wrap, mask, core)
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for x, y in g.cells():
        c = g.get(x, y)
        if c is not None:
            img.putpixel((x, y), c + (255,))
    return img


def check_flat(img, allowed):
    """No mixels, no ramps: alpha is 0 or 255 and every opaque texel is one of the kind's palette entries."""
    ok = {rgb(c) for c in allowed}
    for r, g, b, a in img.get_flattened_data():
        assert a in (0, 255), "partial alpha"
        if a:
            assert (r, g, b) in ok, f"off-palette texel {(r, g, b)}"


def main(out):
    os.makedirs(out, exist_ok=True)
    manifest = {"kit": "cliffFootGrowth", "pxPerMetre": PX_PER_M, "view": "plan", "light": "upper-left",
                "filter": "point", "alpha": "1-bit", "pivot": "centre", "palette": PALETTE, "pieces": []}
    for kind, piece, w, h, cover, what in PIECES:
        img = draw(kind, piece, w, h, cover)
        check_flat(img, PALETTE[kind])
        name = f"CliffFootGrowth_{kind}_{piece}"
        img.save(os.path.join(out, name + ".png"))
        opaque = sum(1 for p in img.get_flattened_data() if p[3])
        used = sorted({"#%02x%02x%02x" % p[:3] for p in img.get_flattened_data() if p[3]})
        manifest["pieces"].append({
            "id": f"decor.cliff_foot_{kind}_{piece}", "file": name + ".png", "kind": kind, "piece": piece,
            "size": [w, h], "metres": [round(w / PX_PER_M, 3), round(h / PX_PER_M, 3)],
            "tileable": piece == "fill", "coverage": round(opaque / (w * h), 3), "colours": used, "what": what})
        print(f"{name:40s} {w:3d}x{h:<3d} cover {opaque / (w * h):.2f}  {len(used)} tones")
    with open(os.path.join(out, "CliffFootGrowth.json"), "w", newline="\n") as f:
        json.dump(manifest, f, indent=2)
        f.write("\n")


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "out"))
