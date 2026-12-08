"""Shore growth for the foot of the St Peters cliffs, the rock the ebb uncovers: rockweed drape, green weed and moss
cushions, mussel beds and barnacle crust. Source art for the local team to import; no scene, prefab or code here.

    python make_cliff_foot_growth.py [out_dir]        # default: ./out beside this script

Same scale and view as the shore floor it lies on (Assets/_Project/Art/Terrain/Ledge.png, Rockweed.png, Musselbed.png):
32 px a metre, plan view, one pixel a texel, point filtered, and no keyline (the terrain tiles have none; the growth has
to sit IN the floor, not on it like a prop). Light comes from the upper left, the project's key.

THE LOOK RULES (owner, 12-05). Flat stepped tones, no dither and no dots: texture is carried by flat shapes two pixels or
larger, never single pixels. So every piece is built from whole shapes (a frond, a cushion, a shell, a barnacle), each
lit on its upper-left side and shaded on its lower right in a few flat tones, and the script refuses to write a piece
in which any opaque texel lacks a 4-neighbour of its own colour, or any clear texel is a lone hole inside the growth.
No shape casts a one-texel shadow on the rock.

THE PIECES. Per kind, a set of 64x64 tiles (2 m) that lay a patch of any shape on a tilemap, and four scatter decals:
    fill                                    growth all over; wraps on both axes
    edge_n, edge_e, edge_s, edge_w          the patch's north / east / south / west edge runs through the tile
    outer_ne, outer_nw, outer_se, outer_sw  a convex corner of the patch (growth only toward the opposite corner)
    inner_ne, inner_nw, inner_se, inner_sw  a concave corner (growth everywhere but that corner)
They are marching-squares tiles: each tile is chosen by which of its four corners lie inside the patch (the manifest
records them), so a run never ends in a straight cut. The edges and corners are the fill itself with whole shapes taken
away beyond a ragged boundary, so every join between any two pieces is a join the fill makes with itself.

How the joins stay true. All pieces of a kind are drawn from one set of shapes laid on a 64 px torus. A shape is kept or
dropped whole, by where it lies: inside the tile, by the piece's boundary; across a tile edge, by a rule both tiles that
share that edge agree on (it depends only on that edge's two corners and a crossing point the whole kind shares); over
a tile corner, by whether that corner is inside. So a shape on a seam is drawn in both tiles or in neither.

The drawing is seeded from each kind and piece name (crc32), so a re-run writes the same bytes. Every colour is one
already in the repo; see the palette below for where each comes from.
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
# nacre where a shell is worn, two blues of the mussel find (Sprites/Shore/Finds/Mussel.png).
MUSSEL = ["#1c2730", "#28303b", "#363b49", "#49536b", "#8b97ac"]
MUSSEL_DEAD = "#a29686"        # a dead, bleached valve: the terrain tiles' own shell speckle colour
# Barnacles: a crust only a step paler than the rock it grows on, so it reads as part of the rock and not as a pale
# blotch on it. The rock grounds under them (Talus, Ledge, Shelf) sit near luminance 85 to 100; the crust's body is the
# Irish moss tile's pale stone grey (#8a837c, about 132), its shaded plates the Shingle tile's grey (#7d7b76), the lit
# plates the terrain tiles' own barnacle speckle (#98928a), and the openings the Irish moss tile's dark grey (#61615e).
# (The first cut used the tide-pool rock's near-white greys #d9d2c0 / #b8b09c: at 1x they read as clouds on the rock.)
BARNACLE = ["#61615e", "#7d7b76", "#8a837c", "#98928a"]

PALETTE = {
    "rockweed": ROCKWEED,
    "moss": MOSS,
    "mussel": MUSSEL + [MUSSEL_DEAD],
    "barnacle": BARNACLE,
}

PX_PER_M = 32
T = 64                                   # a tile: 2 m
LIGHT = (-0.55, -0.55, 0.63)             # upper left and above, plan view (y runs down the picture)
N4 = ((1, 0), (-1, 0), (0, 1), (0, -1))


def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


def seeded(name):
    return random.Random(zlib.crc32(name.encode()))


# ---- cleaning a set of texels: no lone texels, no lone holes ---------------------------------------------------------
def clean(px, bounds=None, fill_holes=False):
    """px: {(x, y): tone}. Every texel with no 4-neighbour of its tone takes the tone most of its neighbours have (ties:
    the darker, which is the lower index); a texel with no neighbour at all is removed. With fill_holes, a clear texel
    whose four neighbours are all opaque (inside bounds) is filled the same way. Repeats until nothing changes."""
    for _ in range(64):
        changed = False
        if fill_holes and bounds:
            w, h = bounds
            for y in range(1, h - 1):
                for x in range(1, w - 1):
                    if (x, y) in px:
                        continue
                    nb = [px.get((x + dx, y + dy)) for dx, dy in N4]
                    if all(t is not None for t in nb):
                        px[(x, y)] = max(set(nb), key=lambda t: (nb.count(t), -t))
                        changed = True
        for (x, y) in sorted(px, key=lambda p: (p[1], p[0])):
            t = px.get((x, y))
            if t is None:
                continue
            nb = [px.get((x + dx, y + dy)) for dx, dy in N4]
            if t in nb:
                continue
            nb = [n for n in nb if n is not None]
            if not nb:
                del px[(x, y)]
            else:
                px[(x, y)] = max(set(nb), key=lambda n: (nb.count(n), -n))
            changed = True
        if not changed:
            return px
    raise RuntimeError("clean() did not settle")


# ---- shapes -----------------------------------------------------------------------------------------------------------
class Shape:
    """A whole growth form: texels relative to its anchor, and the anchor's place on the torus."""

    def __init__(self, px, ax=0, ay=0):
        self.px = px
        self.ax, self.ay = ax, ay
        xs = [p[0] for p in px]
        ys = [p[1] for p in px]
        self.x0, self.x1, self.y0, self.y1 = min(xs), max(xs), min(ys), max(ys)


def blob(rng, rx, ry, angle, rough):
    """A rounded, bitten blob: an ellipse whose radius wanders a little with the angle."""
    k = [(rng.uniform(-rough, rough), rng.uniform(0, 2 * math.pi), m) for m in (2, 3, 5)]
    ca, sa = math.cos(angle), math.sin(angle)
    R = int(math.ceil(max(rx, ry) * (1 + rough * 3))) + 1
    out = set()
    for y in range(-R, R + 1):
        for x in range(-R, R + 1):
            u, v = (x * ca + y * sa) / rx, (-x * sa + y * ca) / ry
            th = math.atan2(v, u)
            lim = 1 + sum(a * math.sin(m * th + p) for a, p, m in k)
            if u * u + v * v <= lim * lim:
                out.add((x, y))
    return out


def dome(mask, thresholds, flat=1.0):
    """Light a blob as a low dome from the key and cut the light into flat tones: tone i for light below thresholds[i]
    (the last tone above all of them). flat < 1 flattens the dome (a sheet of weed rather than a cushion)."""
    dist = {}
    frontier = [p for p in mask if any((p[0] + dx, p[1] + dy) not in mask for dx, dy in N4)]
    for p in frontier:
        dist[p] = 1
    d = 1
    while frontier:
        nxt = []
        for (x, y) in frontier:
            for dx, dy in N4:
                q = (x + dx, y + dy)
                if q in mask and q not in dist:
                    dist[q] = d + 1
                    nxt.append(q)
        frontier, d = nxt, d + 1
    hgt = {p: math.sqrt(v) * flat for p, v in dist.items()}
    out = {}
    for (x, y) in mask:
        gx = hgt.get((x + 1, y), 0) - hgt.get((x - 1, y), 0)
        gy = hgt.get((x, y + 1), 0) - hgt.get((x, y - 1), 0)
        n = (-gx, -gy, 1.6)
        ln = math.sqrt(n[0] ** 2 + n[1] ** 2 + n[2] ** 2)
        lam = (n[0] * LIGHT[0] + n[1] * LIGHT[1] + n[2] * LIGHT[2]) / ln
        t = 0
        while t < len(thresholds) and lam >= thresholds[t]:
            t += 1
        out[(x, y)] = t
    return out


def rockweed_plant(rng, small=False):
    """A holdfast in a crack and two to four fronds hanging seaward from it (down the picture), each a ribbon two to
    four texels wide in the dark olives of the Rockweed floor tile, lit along its left side and shaded along its right,
    with a few air bladders in the lit olives."""
    px = {q: 0 for q in ((0, 0), (1, 0), (0, 1), (1, 1), (-1, 0), (-1, 1))}   # the holdfast, under its fronds
    n = rng.choice([1, 2]) if small else rng.choice([2, 3, 3, 4])
    a0 = rng.uniform(-0.6, 0.6)
    for i in range(n):
        a = a0 + rng.uniform(-0.45, 0.45)
        length = rng.uniform(6, 9) if small else rng.uniform(15, 28)
        width = 4 if i == 0 and rng.random() < 0.3 else (3 if i < 2 else rng.choice([2, 3]))
        amp, freq, ph = rng.uniform(0.8, 3.0), rng.uniform(0.12, 0.26), rng.uniform(0, 6.3)
        d = (math.sin(a), math.cos(a))
        p = (-math.cos(a), math.sin(a))               # the side toward the light
        pts = []
        t = 0.0
        while t <= length:
            off = amp * math.sin(ph + t * freq) * min(1.0, t / 4)
            pts.append((d[0] * t + p[0] * off, d[1] * t + p[1] * off))
            t += 0.5
        xs, ys = [q[0] for q in pts], [q[1] for q in pts]
        for y in range(int(min(ys)) - 3, int(max(ys)) + 4):
            for x in range(int(min(xs)) - 3, int(max(xs)) + 4):
                best, side = 1e9, 0.0
                for (qx, qy) in pts:
                    dd = (x - qx) ** 2 + (y - qy) ** 2
                    if dd < best:
                        best, side = dd, (x - qx) * p[0] + (y - qy) * p[1]
                if math.sqrt(best) <= width / 2 + 0.05:
                    if width == 4:
                        tone = 4 if side > 0.9 else (3 if side > 0 else (2 if side > -0.9 else 1))
                    elif width == 3:
                        tone = 3 if side > 0.5 else (1 if side < -0.5 else 2)
                    else:
                        tone = 3 if side >= 0 else 1
                    if (x, y) not in px or px[(x, y)] in (0, 1, 2):
                        px[(x, y)] = tone
        for _ in range(rng.choice([0, 1, 1, 2])):       # air bladders along the frond
            j = int(len(pts) * rng.uniform(0.45, 0.9))
            bx, by = round(pts[j][0]), round(pts[j][1])
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    px[(bx + dx, by + dy)] = 5 if dx + dy < 0 else 3
    return clean(px)


def moss_cushion(rng):
    """A cushion of sea moss, or now and then a flatter sheet of gutweed: an uneven dome in three or four greens, the
    pale cap only on the bigger cushions' lit shoulder."""
    if rng.random() < 0.3:
        rx = rng.uniform(4.5, 8.0)
        mask = blob(rng, rx, rx * rng.uniform(0.5, 0.8), rng.uniform(0, math.pi), 0.16)
        return clean(dome(mask, (0.30, 0.55, 0.97), flat=0.55))
    rx = rng.uniform(2.8, 6.0)
    mask = blob(rng, rx, rx * rng.uniform(0.7, 1.15), rng.uniform(0, math.pi), 0.12)
    cap = 0.93 if rx >= 4.0 else 9.0
    return clean(dome(mask, (0.42, 0.72, cap)))


def mussel_shell(rng):
    """One mussel: a long teardrop, narrow at the hinge, lying any way round; lit flank, two body tones, shaded side.
    Some shells are worn at the hinge to the pale blue nacre (a two-texel patch); a few are dead, bleached valves."""
    L = rng.uniform(3.4, 5.0)
    W = rng.uniform(1.9, 2.5)
    a = rng.uniform(0, 2 * math.pi)
    ca, sa = math.cos(a), math.sin(a)
    mask = set()
    R = int(L) + 2
    for y in range(-R, R + 1):
        for x in range(-R, R + 1):
            u, v = x * ca + y * sa, -x * sa + y * ca
            w = W * (0.55 + 0.45 * (u / L + 1) / 2)
            if (u / L) ** 2 + (v / w) ** 2 <= 1:
                mask.add((x, y))
    if rng.random() < 0.02:
        return clean({p: 5 for p in mask})
    px = clean(dome(mask, (0.38, 0.62, 0.86)))
    if rng.random() < 0.3:
        for p in sorted(px, key=lambda p: (p[0] + p[1], p[1])):
            q = (p[0] + 1, p[1])
            if q in px and px[p] >= 2 and px[q] >= 2:
                px[p] = px[q] = 4
                break
    return clean(px)


BARNACLE_FORMS = [
    # L lit plate, M plate, S shaded plate, A the opening; every tone a shape of two or more texels
    ["LL.", "LSS", ".SS"],
    [".LL.", "LLMS", "LMMS", ".SS."],
    [".LLL.", "LLMMS", "LMAAS", "LMMSS", ".SSS."],
    [".LLL..", "LLMMMS", "LMAAMS", "LMAAMS", "LMMMSS", ".SSSS."],
]
BARNACLE_TONE = {"A": 0, "S": 1, "M": 2, "L": 3}


def barnacle(rng):
    """An acorn barnacle, three to six texels across: lit plates up and left, shaded down and right, a dark opening on
    the bigger ones. Or an old scar where one has gone, a flat disc in the shaded plates' grey."""
    if rng.random() < 0.3:
        rx = rng.uniform(2.2, 4.6)
        return clean({p: 1 for p in blob(rng, rx, rx * rng.uniform(0.6, 1.0), rng.uniform(0, math.pi), 0.14)})
    form = BARNACLE_FORMS[rng.choices(range(4), weights=(3, 4, 3, 1))[0]]
    if rng.random() < 0.5:
        form = ["".join(r[i] for r in form) for i in range(len(form[0]))]   # transposed: still lit from the upper left
    px = {}
    for y, row in enumerate(form):
        for x, c in enumerate(row):
            if c != ".":
                px[(x - len(row) // 2, y - len(form) // 2)] = BARNACLE_TONE[c]
    return clean(px)


MAKERS = {"rockweed": rockweed_plant, "moss": moss_cushion, "mussel": mussel_shell, "barnacle": barnacle}
# Shapes are dealt out at least this far apart (texels, on the torus), further where the cover thins; mussels and moss
# crowd and overlap, barnacles sit close, rockweed hangs from holdfasts a hand apart.
SPACING = {"rockweed": 7.0, "moss": 3.8, "mussel": 2.7, "barnacle": 3.3}
THIN = {"rockweed": 0.4, "moss": 0.8, "mussel": 0.8, "barnacle": 0.6}
# Below this much of the drift noise nothing settles at all: the barnacles keep to clusters with bare rock between.
GATE = {"rockweed": 0.0, "moss": 0.15, "mussel": 0.1, "barnacle": 0.38}


def value_noise(rng, size, cell):
    """Smooth lattice noise in 0..1, periodic over size (cell divides it): it thins the cover in drifts."""
    n = size // cell
    lat = [[rng.random() for _ in range(n)] for _ in range(n)]

    def at(x, y):
        fx, fy = (x % size) / cell, (y % size) / cell
        ix, iy = int(fx), int(fy)
        tx, ty = fx - ix, fy - iy
        tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
        a, b = lat[iy % n][ix % n], lat[iy % n][(ix + 1) % n]
        c, d = lat[(iy + 1) % n][ix % n], lat[(iy + 1) % n][(ix + 1) % n]
        return (a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty

    return at


def torus_shapes(kind):
    """The kind's one set of shapes on the 64 px torus, in drawing order."""
    rng = seeded(f"{kind}_torus")
    noise = value_noise(rng, T, 16)
    pts = []
    for _ in range(9000):
        x, y = rng.uniform(0, T), rng.uniform(0, T)
        if noise(x, y) < GATE[kind]:
            continue
        need = SPACING[kind] * (1 + THIN[kind] * (1 - noise(x, y)))
        ok = True
        for (px, py) in pts:
            dx = min(abs(px - x), T - abs(px - x))
            dy = min(abs(py - y), T - abs(py - y))
            if dx * dx + dy * dy < need * need:
                ok = False
                break
        if ok:
            pts.append((x, y))
    shapes = [Shape(MAKERS[kind](rng), int(x), int(y)) for (x, y) in pts]
    if kind == "barnacle":                      # the scars lie under the living barnacles
        shapes.sort(key=lambda s: 0 if set(s.px.values()) == {1} else 1)
    elif kind == "rockweed":                    # fronds from lower holdfasts lie over the ones above them
        shapes.sort(key=lambda s: s.ay)
    return shapes


# ---- the patch boundary -----------------------------------------------------------------------------------------------
def depth_fn(rng):
    """How far in from a tile's side the patch boundary runs, as it wanders along that side: 19 to 43 texels, periodic
    over the tile so consecutive edge tiles meet."""
    terms = [(7.0, rng.uniform(0, 6.3), 1), (3.5, rng.uniform(0, 6.3), 2), (1.5, rng.uniform(0, 6.3), 3)]
    return lambda t: 31 + sum(a * math.sin(2 * math.pi * m * t / T + p) for a, p, m in terms)


ROUND = 10     # the radius that rounds a corner of the patch (inside the tile only; it never reaches a tile's side)

# (NW, NE, SE, SW): 1 = that corner of the tile is inside the patch
PIECE_CORNERS = {
    "fill": (1, 1, 1, 1),
    "edge_n": (0, 0, 1, 1), "edge_e": (1, 0, 0, 1), "edge_s": (1, 1, 0, 0), "edge_w": (0, 1, 1, 0),
    "outer_ne": (0, 0, 0, 1), "outer_nw": (0, 0, 1, 0), "outer_se": (1, 0, 0, 0), "outer_sw": (0, 1, 0, 0),
    "inner_ne": (1, 0, 1, 1), "inner_nw": (0, 1, 1, 1), "inner_se": (1, 1, 0, 1), "inner_sw": (1, 1, 1, 0),
}


class Boundary:
    def __init__(self, kind):
        rng = seeded(f"{kind}_boundary")
        self.dN, self.dE, self.dS, self.dW = (depth_fn(rng) for _ in range(4))

    # signed: positive inside the half the patch keeps
    def n(self, x, y): return y - self.dN(x)
    def s(self, x, y): return (T - self.dS(x)) - y
    def e(self, x, y): return (T - self.dE(y)) - x
    def w(self, x, y): return x - self.dW(y)

    def inside(self, piece, x, y):
        """The piece's rule for a shape that lies wholly inside the tile, judged at its anchor."""
        if piece == "fill":
            return True
        kind, side = piece.split("_")
        a = {"n": self.n, "s": self.s, "e": self.e, "w": self.w}
        if kind == "edge":
            return a[side](x, y) > 0
        p, q = a[side[0]](x, y), a[side[1]](x, y)
        r = ROUND
        if kind == "outer":
            if p <= 0 or q <= 0:
                return False
            return not (p < r and q < r and (r - p) ** 2 + (r - q) ** 2 > r * r)
        if p > 0 or q > 0:
            return True
        return -p < r and -q < r and (r + p) ** 2 + (r + q) ** 2 > r * r

    def across_side(self, corners, side, t):
        """The rule for a shape lying across one side of the tile, at t along it. It depends only on that side's two
        corners and the kind's crossing point, so the tile on the other side of it decides the same."""
        NW, NE, SE, SW = corners
        a, b = {"l": (NW, SW), "r": (NE, SE), "t": (NW, NE), "b": (SW, SE)}[side]
        if a == b:
            return bool(a)
        if side in ("l", "r"):                 # a side running north-south: a, b = its north and south corners
            return t > self.dN(0) if b else t < T - self.dS(0)
        return t < T - self.dE(0) if a else t > self.dW(0)   # west-east: a, b = its west and east corners


def compose(piece, shapes, bnd):
    corners = PIECE_CORNERS[piece]
    NW, NE, SE, SW = corners
    px = {}
    for s in shapes:
        memo = {}
        for (dx, dy), tone in s.px.items():
            ux, uy = s.ax + dx, s.ay + dy
            sx, sy = ux // T, uy // T
            if (sx, sy) not in memo:
                cx, cy = s.ax - T * sx, s.ay - T * sy          # this copy's anchor, in the tile
                L, R = cx + s.x0 < 0, cx + s.x1 >= T
                U, D = cy + s.y0 < 0, cy + s.y1 >= T
                if (L or R) and (U or D):
                    memo[(sx, sy)] = bool({(1, 1): NW, (0, 1): NE, (0, 0): SE, (1, 0): SW}[(int(L), int(U))])
                elif L or R:
                    memo[(sx, sy)] = bnd.across_side(corners, "l" if L else "r", cy)
                elif U or D:
                    memo[(sx, sy)] = bnd.across_side(corners, "t" if U else "b", cx)
                else:
                    memo[(sx, sy)] = bnd.inside(piece, cx, cy)
            if memo[(sx, sy)]:
                px[(ux - T * sx, uy - T * sy)] = tone
    return px


# ---- decals -----------------------------------------------------------------------------------------------------------
DECALS = [
    ("rockweed", "drape",   44, 34, 0.80, "a big drape hanging seaward from a crack"),
    ("rockweed", "clump",   30, 24, 0.75, "a clump from a few holdfasts"),
    ("rockweed", "tuft",    18, 16, 0.70, "one holdfast's tuft"),
    ("rockweed", "sprig",   10, 12, 0.60, "a single short sprig"),
    ("moss",     "mat",     40, 28, 0.80, "a broad mat of cushions"),
    ("moss",     "cushion", 24, 18, 0.75, "a cushion clump"),
    ("moss",     "tuft",    14, 11, 0.70, "a small tuft"),
    ("moss",     "fleck",    8,  7, 0.60, "a single cushion"),
    ("mussel",   "bed",     40, 28, 0.80, "a bed filling a hollow"),
    ("mussel",   "cluster", 24, 17, 0.75, "a cluster"),
    ("mussel",   "clump",   13, 10, 0.70, "a clump of a few"),
    ("mussel",   "few",      9,  8, 0.60, "two or three"),
    # Barnacle decals are low strips of crust along the rock, not ovals (see barnacle_band): wide and a few texels tall.
    ("barnacle", "crust",   40, 14, 0.80, "a broken strip of crust along the rock"),
    ("barnacle", "patch",   26, 12, 0.75, "a short strip of crust"),
    ("barnacle", "spot",    14, 10, 0.70, "a few barnacles in a row"),
    ("barnacle", "speck",    9,  8, 0.60, "two or three barnacles"),
]

# The crust strip: barnacles packed along a wandering centre line on a body of the shaded plates' grey, so the strip is
# one crust with a bumpy edge made of whole barnacles, broken by bare rock in the longer strips.
BAND_FORMS = [
    # the smaller barnacles of BARNACLE_FORMS: a crust is mostly young, crowded shells
    ["LL.", "LSS", ".SS"],
    [".LL.", "LLMS", "LMMS", ".SS."],
    [".LLL.", "LLMMS", "LMAAS", "LMMSS", ".SSS."],
]
BAND_SPACING = 2.6          # texels between barnacle anchors in a strip: they touch and crowd
BAND_GAPS = {"crust": 1, "patch": 0, "spot": 0, "speck": 0}   # breaks of bare rock along the strip


def barnacle_band(piece, w, h, reach):
    """A strip of barnacle crust across the canvas: its thickness swells and thins along it and tapers at the ends,
    its centre line wanders a texel or two, and the longer strips are broken by bare rock. Inside, a body of the shaded
    plates' grey; over it, crowded barnacles (lit plate up-left, shaded down-right, an opening on the bigger ones),
    which also make the strip's edge, so it is never a smooth oval."""
    rng = seeded(f"barnacle_{piece}_band")
    p1, p2, p3 = (rng.uniform(0, 2 * math.pi) for _ in range(3))
    half_max = h / 2 - 1.0
    gaps = [rng.uniform(0.25, 0.75) * w for _ in range(BAND_GAPS[piece])]

    def centre(x):
        return h / 2 - 0.5 + 0.9 * math.sin(2 * math.pi * x / w * 1.3 + p1)

    def half(x):
        u = (x + 0.5) / w
        taper = max(0.0, math.sin(math.pi * u)) ** 0.35
        swell = 0.85 + 0.15 * math.sin(2 * math.pi * u * 2.2 + p2) * math.sin(2 * math.pi * u * 0.9 + p3)
        t = half_max * taper * swell * (reach / 0.8)
        for g in gaps:
            if abs(x - g) < 2.0:
                return 0.0
        return t

    def in_band(x, y):
        return abs(y + 0.5 - centre(x)) <= half(x)

    px = {}
    for y in range(h):                                   # the body: the band drawn in by a texel all round
        for x in range(w):
            if all(in_band(x + dx, y + dy) for dx, dy in N4 + ((0, 0),)):
                px[(x, y)] = BARNACLE_TONE["S"]
    pts = []
    for _ in range(3000):
        x, y = rng.uniform(0, w), rng.uniform(0, h)
        if not in_band(int(x), int(y)) or any((qx - x) ** 2 + (qy - y) ** 2 < BAND_SPACING ** 2 for qx, qy in pts):
            continue
        form = BAND_FORMS[rng.choices(range(len(BAND_FORMS)), weights=(5, 4, 1))[0]]
        if rng.random() < 0.5:
            form = ["".join(r[i] for r in form) for i in range(len(form[0]))]
        cells = {}
        for fy, row in enumerate(form):
            for fx, c in enumerate(row):
                if c != ".":
                    cells[(int(x) + fx - len(row) // 2, int(y) + fy - len(form) // 2)] = BARNACLE_TONE[c]
        if any(not (0 <= cx < w and 0 <= cy < h) for cx, cy in cells):
            continue
        pts.append((x, y))
        px.update(cells)
    return px


def decal(kind, piece, w, h, reach):
    """A loose patch of the kind's shapes inside a bitten oval that closes within the canvas (barnacles: a strip)."""
    if kind == "barnacle":
        return barnacle_band(piece, w, h, reach)
    rng = seeded(f"{kind}_{piece}")
    k = [(rng.uniform(-0.18, 0.18), rng.uniform(0, 6.3), m) for m in (2, 3, 4)]
    cx, cy = w / 2, h / 2

    def in_oval(x, y):
        u, v = (x + 0.5 - cx) / (w / 2), (y + 0.5 - cy) / (h / 2)
        th = math.atan2(v, u)
        return math.sqrt(u * u + v * v) <= reach * (1 + sum(a * math.sin(m * th + p) for a, p, m in k))

    spacing = SPACING[kind] * (0.9 if min(w, h) > 12 else 0.7)
    small = kind == "rockweed" and min(w, h) <= 18
    maker = (lambda r: rockweed_plant(r, small=True)) if small else MAKERS[kind]
    pts, shapes = [], []
    for _ in range(4000):
        x, y = rng.uniform(0, w), rng.uniform(0, h)
        if not in_oval(x, y) or any((px - x) ** 2 + (py - y) ** 2 < spacing ** 2 for px, py in pts):
            continue
        s = Shape(maker(rng), int(x), int(y))
        if s.ax + s.x0 < 0 or s.ay + s.y0 < 0 or s.ax + s.x1 >= w or s.ay + s.y1 >= h:
            continue
        pts.append((x, y))
        shapes.append(s)
    if not shapes:                                       # the smallest canvases: one shape, centred
        for _ in range(200):
            s = Shape(maker(rng), w // 2, h // 2)
            if s.ax + s.x0 >= 0 and s.ay + s.y0 >= 0 and s.ax + s.x1 < w and s.ay + s.y1 < h:
                shapes.append(s)
                break
    if kind == "rockweed":
        shapes.sort(key=lambda s: s.ay)
    px = {}
    for s in shapes:
        for (dx, dy), t in s.px.items():
            px[(s.ax + dx, s.ay + dy)] = t
    return px


# ---- writing ------------------------------------------------------------------------------------------------------------
def to_image(px, w, h, kind):
    pal = [rgb(c) for c in PALETTE[kind]]
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for (x, y), t in px.items():
        if 0 <= x < w and 0 <= y < h:
            img.putpixel((x, y), pal[t] + (255,))
    return img


def verify(img, allowed, name):
    """No mixels, no ramps, no dots: alpha 0 or 255, every opaque texel a palette entry with a 4-neighbour of its own
    colour, and no lone clear texel walled in by growth."""
    w, h = img.size
    pal = {rgb(c) for c in allowed}
    a = img.load()
    for y in range(h):
        for x in range(w):
            r, g, b, al = a[x, y]
            assert al in (0, 255), f"{name}: partial alpha at {x},{y}"
            nb = [a[x + dx, y + dy] for dx, dy in N4 if 0 <= x + dx < w and 0 <= y + dy < h]
            if al:
                assert (r, g, b) in pal, f"{name}: off-palette texel at {x},{y}"
                assert any(n == a[x, y] for n in nb), f"{name}: single texel at {x},{y}"
            elif len(nb) == 4:
                assert not all(n[3] for n in nb), f"{name}: lone hole at {x},{y}"


def write(out, manifest, kind, piece, px, w, h, tile, corners, what):
    img = to_image(px, w, h, kind)
    name = f"CliffFootGrowth_{kind}_{piece}"
    verify(img, PALETTE[kind], name)
    img.save(os.path.join(out, name + ".png"))
    flat = list(img.get_flattened_data())
    opaque = sum(1 for p in flat if p[3])
    used = sorted({"#%02x%02x%02x" % p[:3] for p in flat if p[3]})
    entry = {"id": f"decor.cliff_foot_{kind}_{piece}", "file": name + ".png", "kind": kind, "piece": piece,
             "size": [w, h], "metres": [round(w / PX_PER_M, 3), round(h / PX_PER_M, 3)], "tile": tile}
    if corners:
        entry["corners"] = list(corners)
    entry.update({"coverage": round(opaque / (w * h), 3), "colours": used, "what": what})
    manifest["pieces"].append(entry)
    print(f"{name:40s} {w:3d}x{h:<3d} cover {opaque / (w * h):.2f}  {len(used)} tones")


def main(out):
    os.makedirs(out, exist_ok=True)
    manifest = {"kit": "cliffFootGrowth", "pxPerMetre": PX_PER_M, "view": "plan", "light": "upper-left",
                "filter": "point", "alpha": "1-bit", "pivot": "centre", "palette": PALETTE,
                "tiles": "marching squares: pick each tile by which of its corners [NW, NE, SE, SW] lie inside the patch "
                         "(1 = inside); a tile with no corner inside is bare rock. Diagonal pairs (NW+SE or NE+SW only) "
                         "have no piece: lay the patch so they do not occur.",
                "pieces": []}
    for kind in ("rockweed", "moss", "mussel", "barnacle"):
        shapes, bnd = torus_shapes(kind), Boundary(kind)
        for piece in PIECE_CORNERS:
            px = clean(compose(piece, shapes, bnd), (T, T), fill_holes=True)
            write(out, manifest, kind, piece, px, T, T, True, PIECE_CORNERS[piece],
                  "seamless 2 m of cover; wraps on both axes" if piece == "fill" else
                  f"the patch's {piece.replace('_', ' ')}: the fill with whole shapes taken away beyond a ragged boundary")
    for kind, piece, w, h, reach, what in DECALS:
        px = clean(decal(kind, piece, w, h, reach), (w, h), fill_holes=True)
        write(out, manifest, kind, piece, px, w, h, False, None, what)
    with open(os.path.join(out, "CliffFootGrowth.json"), "w", newline="\n") as f:
        json.dump(manifest, f, indent=2)
        f.write("\n")


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "out"))
