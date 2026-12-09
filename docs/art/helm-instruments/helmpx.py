"""helmpx: the pixel primitives, palette and pictograms behind make_helm_instruments.py.

Every primitive here lands whole pixels on the grid in one flat colour, the way the UI rigs under
docs/art/rigs/ui/ draw (rowInset rounded rects, scanline circles and rings, the rigs' thickLine).
There is no anti-aliasing, no alpha blend, no gradient and no dither: a shaded part (a bezel, a
knob, a lever) is solved per pixel from a FIXED upper-left key and snapped to a step of its ramp,
as wheelRig.js does, so the light never orbits with a moving part.

The palette is closed. Canvas.save() refuses any pixel whose colour is not in PALETTE, and any
alpha other than 0 or 255. That guard is what keeps smooth ramps and blended edges out.
"""
import math

import numpy as np
from PIL import Image


def _hex(h):
    h = h.lstrip('#')
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16))


# ---- palette ---------------------------------------------------------------------------------
# Ramps copied from the finished UI rigs (named after the rig constants they come from), the band
# plate colours from HelmBandPlateRender.cs, and a few master-palette entries
# (Assets/_Project/Art/Palette/HiddenHarbours-Master.gpl).
GRAPH = [_hex(c) for c in ('#12171b', '#1b2228', '#28323a', '#3a4750', '#4f5e68', '#6b7c86')]
STEEL = [_hex(c) for c in ('#232a30', '#39434b', '#556069', '#7a8892', '#9db0b8')]
RUBBER = [_hex(c) for c in ('#0b0e11', '#11161a', '#1a2126', '#252e35', '#333f47')]
CHR = [_hex(c) for c in ('#1e242a', '#3a454d', '#647079', '#9fb0b6', '#cdd9db', '#eff6f6')]
RED = [_hex(c) for c in ('#2a0b08', '#6e1f16', '#b3372a', '#e0554a', '#ff6f5c', '#ffb2a6')]
GREEN = [_hex(c) for c in ('#0e3a22', '#1c6a3b', '#2f9e57', '#66d585')]
BRASS = [_hex(c) for c in ('#5f4715', '#8a6a22', '#b98f2f', '#dbb043', '#efc85a')]
CORK = [_hex(c) for c in ('#786a46', '#94855a', '#ac9c6c', '#c0b082', '#d2c393', '#e0d3a8')]
WOOD = [_hex(c) for c in ('#241a10', '#38271a', '#4d3722', '#63472c', '#7a5a3a', '#916c46')]
# Night backlight: the fleet's amber (depthRig.js NIGHT, capeRig.js AMBER).
AMB = [_hex(c) for c in ('#201604', '#2b1d04', '#4a3305', '#8a6a2c', '#c7942f', '#e6b53f', '#ffc247',
                         '#ffd77a', '#ffe0a0')]
# Day LCD: depthRig.js DAY (grey-green positive), shared with the watch.
LCD = [_hex(c) for c in ('#1c2119', '#3a4436', '#54604f', '#7f8a78', '#aeb6a6', '#cbd2c4')]
# Phosphor: radarRig.js DAY (green), as stepped tones.
PHO = [_hex(c) for c in ('#020a07', '#05130d', '#0b2a1b', '#1d5a3c', '#3f9068', '#6bf0a0', '#d6ffe6')]
# Colour video sounder echo scale (period eight-colour sounder): navy ground, then weak to strong.
SEA = [_hex(c) for c in ('#0b1620', '#16242e', '#1e3a4c', '#2f6079', '#4a8aa6')]
ECHO = {'blue': _hex('#2f6079'), 'cyan': _hex('#4a8aa6'), 'green': _hex('#2f9e57'),
        'yellow': _hex('#e8b23a'), 'orange': _hex('#e07b27'), 'red': _hex('#c0392b'),
        'brown': _hex('#6e1f16')}
# Paper chart.
PAPER = [_hex(c) for c in ('#8a6f4e', '#b49a74', '#d8c39a', '#e9dcbc', '#f3ead2')]
WATER = [_hex(c) for c in ('#4a8aa6', '#7fb0c4', '#a9c7d4', '#cfe2e8')]
# Portable tank red (lobster-buoy red ramp, from the master pop down to shadow).
TANK = [_hex(c) for c in ('#3f120d', '#7c2a20', '#a8322a', '#c0392b', '#d9584a', '#ef8a7a')]
# Band plate (HelmBandPlateRender.cs) — the housing every band instrument sits in.
PLATE = {'panel_day': (40, 46, 52), 'panel_night': (20, 24, 28), 'rim_day': (22, 26, 30),
         'rim_night': (8, 10, 12), 'face_day': (62, 70, 78), 'face_night': (30, 30, 30)}
POP = {'orange': _hex('#e07b27'), 'yellow': _hex('#e8b23a'), 'teal': _hex('#2ba39a'),
       'warm': _hex('#f4d58d'), 'foam': _hex('#e8eef0'), 'mist': _hex('#a7b0b3'),
       'lampoff': _hex('#3a1712'), 'lampoff_g': _hex('#142a1c'), 'lampoff_a': _hex('#33270e'),
       'crack': _hex('#dfe8ea'), 'oil': _hex('#140f08'), 'lum': _hex('#b9f0c8')}

# The flush (Ritchie-style) compass's white gelcoat and its card, from compassRig.js WHT and LITEF.
WHT = [_hex(c) for c in ('#8f9a99', '#aab4b2', '#c6cfcb', '#dde4de', '#eef2ec', '#fbfdfa')]
LITEF = {'face': _hex('#e7ece3'), 'ring': _hex('#c2cabf'), 'ink': _hex('#1a2226'), 'dim': _hex('#5c6b6a'),
         'n': _hex('#c23a2b'), 'rose': _hex('#2a343a')}

# The wheel's own ramps (wheelRig.js): its rubber rim runs one step lighter than RUBBER, and the king
# spoke is marked in the fleet's cove gold.
RUBBER_W = RUBBER + [_hex('#42505a')]
GOLD = [_hex(c) for c in ('#7a5a1c', '#a8842a', '#e0b13a')]

PALETTE = set()
for _ramp in (GRAPH, STEEL, RUBBER, RUBBER_W, GOLD, CHR, RED, GREEN, BRASS, CORK, WOOD, AMB, LCD, PHO, SEA, PAPER,
              WATER, TANK, WHT, list(LITEF.values())):
    PALETTE.update(_ramp)
PALETTE.update(ECHO.values())
PALETTE.update(PLATE.values())
PALETTE.update(POP.values())

# Version-proof rounding. A position that should land exactly on a half pixel can come out a hair either side
# of it on another Python, numpy or C library (an ulp in a sine or an arctangent), and then rounds the other way.
# Every value is snapped to a 2^-20 grid before it is rounded to a pixel, so the same drawing comes out on any
# version.
SNAP = 1048576.0


def snap(v):
    return round(v * SNAP) / SNAP


def rsnap(v):
    """round(), after the snap."""
    return round(snap(v))


def snap_np(a):
    return np.round(np.asarray(a, dtype=np.float64) * SNAP) / SNAP


# The fixed key light: up and to the left (wheelRig.js LIGHT).
_L = (-0.60, -0.72)
_LN = math.hypot(*_L)
LIGHT = (_L[0] / _LN, _L[1] / _LN)


def step(ramp, t):
    """Snap t in [0, 1] to one step of a ramp (dark to light)."""
    t = 0.0 if t < 0 else 1.0 if t > 1 else t
    return ramp[min(len(ramp) - 1, int(snap(t * len(ramp))))]


def lit(nx, ny):
    """Lambert-ish term in [0, 1] for an outward normal (nx, ny) under the fixed key."""
    return 0.5 + 0.5 * (nx * LIGHT[0] + ny * LIGHT[1])


# ---- canvas ----------------------------------------------------------------------------------
class Canvas:
    def __init__(self, w, h, fill=None):
        self.w, self.h = int(w), int(h)
        self.a = np.zeros((self.h, self.w, 4), dtype=np.uint8)
        if fill is not None:
            self.rect(0, 0, self.w, self.h, fill)

    # -- pixels
    def px(self, x, y, c):
        x, y = int(rsnap(x)), int(rsnap(y))
        if 0 <= x < self.w and 0 <= y < self.h:
            if c is None:
                self.a[y, x] = (0, 0, 0, 0)
            else:
                self.a[y, x, :3] = c
                self.a[y, x, 3] = 255

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h and self.a[y, x, 3]:
            return tuple(int(v) for v in self.a[y, x, :3])
        return None

    def rect(self, x, y, w, h, c):
        x0, y0 = max(0, int(x)), max(0, int(y))
        x1, y1 = min(self.w, int(x) + int(w)), min(self.h, int(y) + int(h))
        if x1 <= x0 or y1 <= y0:
            return
        if c is None:
            self.a[y0:y1, x0:x1] = 0
        else:
            self.a[y0:y1, x0:x1, :3] = c
            self.a[y0:y1, x0:x1, 3] = 255

    # -- the rigs' shapes
    @staticmethod
    def row_inset(v, h, r):
        if v < r:
            dy = r - v
            return r - int(math.floor(math.sqrt(max(0, r * r - dy * dy))))
        if v >= h - r:
            dy = v - (h - r) + 1
            return r - int(math.floor(math.sqrt(max(0, r * r - dy * dy))))
        return 0

    def rrect(self, x, y, w, h, r, c):
        r = max(0, min(r, min(w, h) // 2))
        for v in range(h):
            i = self.row_inset(v, h, r)
            self.rect(x + i, y + v, w - 2 * i, 1, c)

    def rrect_mask(self, x, y, w, h, r):
        """Yield (px, py) inside a rounded rect (for per-pixel shading)."""
        r = max(0, min(r, min(w, h) // 2))
        for v in range(h):
            i = self.row_inset(v, h, r)
            for u in range(i, w - i):
                yield x + u, y + v

    def circle(self, cx, cy, r, c):
        cx, cy = int(rsnap(cx)), int(rsnap(cy))
        for dy in range(-r, r + 1):
            dx = int(math.floor(math.sqrt(max(0, r * r - dy * dy))))
            self.rect(cx - dx, cy + dy, 2 * dx + 1, 1, c)

    def ring(self, cx, cy, ro, ri, c):
        cx, cy = int(rsnap(cx)), int(rsnap(cy))
        for dy in range(-ro, ro + 1):
            xo = int(math.floor(math.sqrt(max(0, ro * ro - dy * dy))))
            if abs(dy) < ri:
                xi = int(math.floor(math.sqrt(max(0, ri * ri - dy * dy))))
                self.rect(cx - xo, cy + dy, xo - xi, 1, c)
                self.rect(cx + xi + 1, cy + dy, xo - xi, 1, c)
            else:
                self.rect(cx - xo, cy + dy, 2 * xo + 1, 1, c)

    def disc_pixels(self, cx, cy, r):
        for dy in range(-r, r + 1):
            dx = int(math.floor(math.sqrt(max(0, r * r - dy * dy))))
            for x in range(cx - dx, cx + dx + 1):
                yield x, cy + dy

    def shaded_disc(self, cx, cy, r, ramp, convex=True, ri=-1, lo=0.0, hi=1.0):
        """A disc (or ring when ri >= 0) whose every pixel is snapped to a ramp step from the fixed key.
        convex: a raised part (lit upper-left). Otherwise a bowl (lit lower-right).
        A tone that would land on a lone pixel takes its neighbours' tone instead: the steps are flat
        shapes, never single dots."""
        tone = {}
        for x, y in self.disc_pixels(cx, cy, r):
            dx, dy = x - cx, y - cy
            d = snap(math.hypot(dx, dy))
            if ri >= 0 and d <= ri + 0.5 and int(math.floor(math.sqrt(max(0, ri * ri - dy * dy)))) >= abs(dx):
                continue
            if d < 0.5:
                nx, ny = 0.0, 0.0
            else:
                nx, ny = dx / d, dy / d
            t = lit(nx, ny) if convex else 1.0 - lit(nx, ny)
            tone[(x, y)] = step(ramp, lo + (hi - lo) * t)
        for _ in range(2):
            for (x, y), c in list(tone.items()):
                nb = [tone[(x + i, y + j)] for i in (-1, 0, 1) for j in (-1, 0, 1)
                      if (i or j) and (x + i, y + j) in tone]
                if nb and c not in nb:
                    tone[(x, y)] = max(set(nb), key=nb.count)
        for (x, y), c in tone.items():
            self.px(x, y, c)

    def stroke(self, x0, y0, x1, y1, w, c):
        """thickLine with no holes: the same band, stamped at half-pixel offsets across it as well, so a
        stroke two or more pixels wide that lies on a diagonal is solid instead of a ladder of one-pixel
        holes. A one-pixel line, and any stroke square to the grid, comes out exactly as thickLine."""
        dx, dy = x1 - x0, y1 - y0
        L = max(1.0, math.hypot(dx, dy))
        n = int(math.ceil(snap(L)))
        px_, py_ = -dy / L, dx / L
        hw = (w - 1) / 2.0
        js = []
        j = -hw
        while j <= hw + 1e-9:
            js.append(j)
            j += 0.5
        for i in range(n + 1):
            t = i / n
            X, Y = x0 + dx * t, y0 + dy * t
            for jj in js:
                self.px(_jsround(X + px_ * jj), _jsround(Y + py_ * jj), c)

    def thick_line(self, x0, y0, x1, y1, w, c):
        """The rigs' thickLine, verbatim."""
        dx, dy = x1 - x0, y1 - y0
        L = max(1.0, math.hypot(dx, dy))
        n = int(math.ceil(snap(L)))
        px_, py_ = -dy / L, dx / L
        hw = (w - 1) / 2.0
        js = []
        j = -hw
        while j <= hw + 1e-9:
            js.append(j)
            j += 1
        for i in range(n + 1):
            t = i / n
            X, Y = x0 + dx * t, y0 + dy * t
            for jj in js:
                self.px(_jsround(X + px_ * jj), _jsround(Y + py_ * jj), c)

    def poly(self, pts, c):
        """Scanline fill of a polygon, pixel-centre sampling (even-odd)."""
        ys = [p[1] for p in pts]
        y0, y1 = int(math.floor(snap(min(ys)))), int(math.ceil(snap(max(ys))))
        n = len(pts)
        for y in range(y0, y1 + 1):
            yc = y + 0.5
            xs = []
            for i in range(n):
                ax, ay = pts[i]
                bx, by = pts[(i + 1) % n]
                if (ay <= yc < by) or (by <= yc < ay):
                    xs.append(snap(ax + (yc - ay) * (bx - ax) / (by - ay)))
            xs.sort()
            for k in range(0, len(xs) - 1, 2):
                xa = int(math.ceil(xs[k] - 0.5))
                xb = int(math.floor(xs[k + 1] - 0.5))
                if xb >= xa:
                    self.rect(xa, y, xb - xa + 1, 1, c)

    def annulus_arc(self, cx, cy, ro, ri, a0, a1, c):
        """Pixels between radii ri..ro whose bearing (0 = up, clockwise, degrees) lies in [a0, a1]."""
        for x, y in self.disc_pixels(cx, cy, ro):
            dx, dy = x - cx, y - cy
            d = math.hypot(dx, dy)
            if d < ri - 0.5:
                continue
            b = snap(math.degrees(math.atan2(dx, -dy)))
            if _in_arc(b, a0, a1):
                self.px(x, y, c)

    def blit(self, other, x, y):
        """Opaque-pixel copy (binary alpha)."""
        x, y = int(x), int(y)
        sx0, sy0 = max(0, -x), max(0, -y)
        sx1, sy1 = min(other.w, self.w - x), min(other.h, self.h - y)
        if sx1 <= sx0 or sy1 <= sy0:
            return
        src = other.a[sy0:sy1, sx0:sx1]
        dst = self.a[y + sy0:y + sy1, x + sx0:x + sx1]
        m = src[:, :, 3] > 0
        dst[m] = src[m]

    def copy(self):
        c = Canvas(self.w, self.h)
        c.a = self.a.copy()
        return c

    def remap(self, mapping):
        """Swap colours (a night or dead variant of the same drawing)."""
        out = self.copy()
        masks = [(np.all(self.a[:, :, :3] == np.array(src, dtype=np.uint8), axis=2) & (self.a[:, :, 3] > 0), dst)
                 for src, dst in mapping.items()]   # every mask from the original: no chained swaps
        for m, dst in masks:
            out.a[m, :3] = dst
        return out

    def colours(self):
        m = self.a[:, :, 3] > 0
        return {tuple(int(v) for v in c) for c in np.unique(self.a[m][:, :3], axis=0)} if m.any() else set()

    def despeckle(self):
        """Give every lone pixel (no neighbour of its own colour, eight ways round) the colour most of
        its neighbours have, transparency included. The look rules allow no single-pixel dots: a
        tone is a flat shape two pixels or more. Returns how many pixels changed."""
        a = self.a
        op = a[:, :, 3] > 0
        rgb = a[:, :, :3].astype(np.int64)
        key = np.where(op, (rgb[:, :, 0] << 16) | (rgb[:, :, 1] << 8) | rgb[:, :, 2], -1)
        H, W = key.shape
        k = np.pad(key, 1, constant_values=-1)
        same = np.zeros((H, W), bool)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                if dx or dy:
                    same |= k[1 + dy:1 + dy + H, 1 + dx:1 + dx + W] == key
        lone = op & ~same
        ys, xs = np.nonzero(lone)
        for y, x in zip(ys.tolist(), xs.tolist()):
            nb = [int(k[1 + y + dy, 1 + x + dx]) for dy in (-1, 0, 1) for dx in (-1, 0, 1) if dx or dy]
            v = max(set(nb), key=nb.count)
            if v < 0:
                a[y, x] = (0, 0, 0, 0)
            else:
                a[y, x] = ((v >> 16) & 255, (v >> 8) & 255, v & 255, 255)
        return len(ys) + self.unchecker()

    def unchecker(self):
        """A pixel at the centre of a checker field (its four diagonals its own colour, its four sides
        one other opaque colour) is dither, not a line: it takes the sides' colour. A diagonal stroke is
        left as a line. Repeats until no field is left. Returns how many pixels changed."""
        a = self.a
        changed = 0
        while True:
            op = a[:, :, 3] > 0
            rgb = a[:, :, :3].astype(np.int64)
            key = np.where(op, (rgb[:, :, 0] << 16) | (rgb[:, :, 1] << 8) | rgb[:, :, 2], -1)
            H, W = key.shape
            k = np.pad(key, 1, constant_values=-2)

            def at(dy, dx):
                return k[1 + dy:1 + dy + H, 1 + dx:1 + dx + W]
            side = at(-1, 0)
            field = (op & (side >= 0) & (side != key) & (at(1, 0) == side) & (at(0, -1) == side) & (at(0, 1) == side)
                     & (at(-1, -1) == key) & (at(-1, 1) == key) & (at(1, -1) == key) & (at(1, 1) == key))
            ys, xs = np.nonzero(field)
            if not len(ys):
                return changed
            # one pass changes only pixels no two of which touch, so a field is undone from its centres out
            done = set()
            for y, x in zip(ys.tolist(), xs.tolist()):
                if any((y + dy, x + dx) in done for dy in (-1, 0, 1) for dx in (-1, 0, 1)):
                    continue
                v = int(side[y, x])
                a[y, x] = ((v >> 16) & 255, (v >> 8) & 255, v & 255, 255)
                done.add((y, x))
            changed += len(done)

    def check(self, name=''):
        al = np.unique(self.a[:, :, 3])
        bad_a = [int(v) for v in al if v not in (0, 255)]
        if bad_a:
            raise ValueError(f'{name}: alpha other than 0/255: {bad_a}')
        bad = self.colours() - PALETTE
        if bad:
            raise ValueError(f'{name}: colours outside the closed palette: {sorted(bad)[:8]}')

    def image(self):
        return Image.fromarray(self.a, 'RGBA')

    def save(self, path, name=None):
        self.check(name or path)
        self.image().save(path, optimize=True)


def _jsround(v):
    """JavaScript Math.round (halves go up), so needles land where the rigs put them."""
    return int(math.floor(snap(v) + 0.5))


def _in_arc(b, a0, a1):
    b = (b - a0) % 360.0
    return b <= (a1 - a0) % 360.0 + 1e-9 if (a1 - a0) % 360.0 else abs(b) < 1e-9


def dirv(deg):
    """Screen direction for a bearing (0 = up, clockwise)."""
    r = math.radians(deg)
    return math.sin(r), -math.cos(r)


# ---- pictograms ------------------------------------------------------------------------------
# One colour each, drawn at one pixel; read as ISO-style panel symbols, never as words.
ICONS = {
    'fuel': [
        '.#####...',
        '.#...#.#.',
        '.#...#..#',
        '.#####..#',
        '.#####.##',
        '.#####.#.',
        '.#####.#.',
        '.#####...',
        '#######..',
    ],
    'temp': [
        '...#.....',
        '..#.##...',
        '..#.#....',
        '..#.##...',
        '..###....',
        '.#####...',
        '.#####...',
        '.##..##..',
        '#..##..##',
    ],
    'oil': [
        '.........',
        '.....##..',
        '##...##..',
        '..#######',
        '...######',
        '...######',
        '#..######',
        '#........',
        '.........',
    ],
    'charge': [
        '.........',
        '.##...##.',
        '#########',
        '#.......#',
        '#.#...#.#',
        '####.####',
        '#.#.....#',
        '#.......#',
        '#########',
    ],
    'glow': [
        '.........',
        '.........',
        '..#...#..',
        '.#.#.#.#.',
        '#...#...#',
        '#.......#',
        '#.......#',
        '.........',
        '.........',
    ],
    'bilge': [
        '....#....',
        '...###...',
        '....#....',
        '#.......#',
        '#########',
        '.#######.',
        '..#####..',
        '.##..##..',
        '#..##..##',
    ],
    'anchor': [
        '....#....',
        '...#.#...',
        '....#....',
        '..#####..',
        '....#....',
        '#...#...#',
        '##..#..##',
        '.#..#..#.',
        '..#####..',
    ],
    'spot': [
        '......#..',
        '.##..#...',
        '####.....',
        '#####.###',
        '####.....',
        '.##..#...',
        '..#...#..',
        '.###.....',
        '.........',
    ],
    'nav': [
        '....#....',
        '.#..#..#.',
        '..#...#..',
        '...###...',
        '##.###.##',
        '...###...',
        '..#####..',
        '...###...',
        '.........',
    ],
    'inst': [
        '..#####..',
        '.#.....#.',
        '#.......#',
        '#..#....#',
        '#...#...#',
        '#....#..#',
        '#...###.#',
        '.#.....#.',
        '..#####..',
    ],
    'deck': [
        '.........',
        '.#######.',
        '..#####..',
        '.........',
        '.#..#..#.',
        '#...#...#',
        '.........',
        '#########',
        '.........',
    ],
    'cabin': [
        '....#....',
        '...###...',
        '..#####..',
        '.#######.',
        '#########',
        '.#.....#.',
        '.#.##..#.',
        '.#.##..#.',
        '.#######.',
    ],
    'horn': [
        '.......##',
        '......###',
        '.###.####',
        '.########',
        '.########',
        '.###.####',
        '......###',
        '.......##',
        '.........',
    ],
    'wipe': [
        '..#####..',
        '.#.....#.',
        '#...#...#',
        '#..#....#',
        '#.#.....#',
        '##......#',
        '#########',
        '.........',
        '.........',
    ],
    'vhf': [
        '#...#...#',
        '.#..#..#.',
        '#.#.#.#.#',
        '.#.###.#.',
        '...###...',
        '....#....',
        '....#....',
        '....#....',
        '..#####..',
    ],
    'hauler': [
        '..#####..',
        '.##...##.',
        '##.###.##',
        '#.##.##.#',
        '#.#.#.#.#',
        '#.##.##.#',
        '##.###.##',
        '.##...##.',
        '..#####..',
    ],
    'winch': [
        '.........',
        '#.......#',
        '#.#####.#',
        '#.#####.#',
        '#.#####.#',
        '#.......#',
        '##.....##',
        '#########',
        '.........',
    ],
    'engine': [
        '..####...',
        '...##....',
        '.######..',
        '##.....##',
        '#......##',
        '##.....##',
        '.#.....#.',
        '.#######.',
        '.........',
    ],
    'speed': [
        '.........',
        '.........',
        '.....##..',
        '.....##..',
        '##.######',
        '...#####.',
        '##..###..',
        '.........',
        '.........',
    ],
    'wind': [
        '#.......#',
        '##.....##',
        '.#..#..#.',
        '....#....',
        '....#....',
        '....#....',
        '....#....',
        '...###...',
        '.........',
    ],
    'cups': [   # the anemometer's rotor from above: three cups on a Y of arms round the hub
        '...###...',
        '...###...',
        '....#....',
        '....#....',
        '...###...',
        '..#...#..',
        '.#.....#.',
        '###...###',
        '###...###',
    ],
    'water': [
        '....#....',
        '...###...',
        '..#####..',
        '.#######.',
        '.#######.',
        '#########',
        '#########',
        '.#######.',
        '..#####..',
    ],
    'fix': [
        '#.......#',
        '.#.....#.',
        '..#...#..',
        '...#.#...',
        '....#....',
        '...#.#...',
        '..#...#..',
        '.#.....#.',
        '#.......#',
    ],
    'flag': [
        '.#.......',
        '.####....',
        '.######..',
        '.####....',
        '.#.......',
        '.#.......',
        '.#.......',
        '.#.......',
        '###......',
    ],
    'boat': [
        '....#....',
        '...###...',
        '...###...',
        '..#####..',
        '..#####..',
        '..#####..',
        '..#####..',
        '..#####..',
        '...###...',
    ],
    'auto': [
        '..#####..',
        '.#..#..#.',
        '#...#...#',
        '#..###..#',
        '#####.###',
        '#..###..#',
        '#...#...#',
        '.#..#.##.',
        '..####.#.',
    ],
    'up': [
        '....#....',
        '...###...',
        '..#####..',
        '.###.###.',
        '###...###',
    ],
    'down': [
        '###...###',
        '.###.###.',
        '..#####..',
        '...###...',
        '....#....',
    ],
    'stop': [
        '.........',
        '#########',
        '#########',
        '.........',
        '.........',
    ],
    'left': ['..#', '.##', '###', '.##', '..#'],
    'right': ['#..', '##.', '###', '##.', '#..'],
    'plus': ['.#.', '###', '.#.'],
    'minus': ['...', '###', '...'],
    'mark': [
        '#...#',
        '.#.#.',
        '..#..',
        '.#.#.',
        '#...#',
    ],
    'range1': ['.....', '.....', '.....', '.....', '#####'],
    'range2': ['.....', '.....', '#####', '.....', '#####'],
    'range3': ['#####', '.....', '#####', '.....', '#####'],
    'power': [
        '...#...',
        '.#.#.#.',
        '#..#..#',
        '#.....#',
        '#.....#',
        '.#...#.',
        '..###..',
    ],
    'speaker': [
        '...##',
        '..###',
        '#####',
        '#####',
        '#####',
        '..###',
        '...##',
    ],
    'sea': ['.##..##', '#..##..', '.......', '.##..##', '#..##..'],
    'gain': ['......#', '....###', '..#####', '#######'],
    'sixteen': [  # the distress-and-calling detent: a ring with a dot, not a number
        '.###.',
        '#...#',
        '#.#.#',
        '#...#',
        '.###.',
    ],
}


# Scale numerals for the gauges: square strokes only (no diagonal steps, so no checker cells), every
# glyph one connected shape. Only what a gauge scale needs: the digits 0 to 6 (the tach's thousands) and
# E and F (the fuel gauge's ends). 4x7 on the large faces, 3x5 on the small twin faces.
SCALE_FONT = {
    '4x7': {
        '0': ['####', '#..#', '#..#', '#..#', '#..#', '#..#', '####'],
        '1': ['.##.', '..#.', '..#.', '..#.', '..#.', '..#.', '.###'],
        '2': ['####', '...#', '...#', '####', '#...', '#...', '####'],
        '3': ['####', '...#', '...#', '.###', '...#', '...#', '####'],
        '4': ['#..#', '#..#', '#..#', '####', '...#', '...#', '...#'],
        '5': ['####', '#...', '#...', '####', '...#', '...#', '####'],
        '6': ['####', '#...', '#...', '####', '#..#', '#..#', '####'],
        'E': ['####', '#...', '#...', '###.', '#...', '#...', '####'],
        'F': ['####', '#...', '#...', '###.', '#...', '#...', '#...'],
    },
    '3x5': {
        '0': ['###', '#.#', '#.#', '#.#', '###'],
        '1': ['##.', '.#.', '.#.', '.#.', '###'],
        '2': ['###', '..#', '###', '#..', '###'],
        '3': ['###', '..#', '###', '..#', '###'],
        '4': ['#.#', '#.#', '###', '..#', '..#'],
        '5': ['###', '#..', '###', '..#', '###'],
        '6': ['###', '#..', '###', '#.#', '###'],
        'E': ['###', '#..', '###', '#..', '###'],
        'F': ['###', '#..', '###', '#..', '#..'],
    },
}


def label_size(text, font):
    g = SCALE_FONT[font]
    w = sum(len(g[ch][0]) for ch in text) + (len(text) - 1)
    return w, len(next(iter(g.values())))


def label(cv, text, x, y, c, font):
    """Draw text in a scale font with its top-left at (x, y), one pixel between glyphs."""
    g = SCALE_FONT[font]
    for ch in text:
        for r, row in enumerate(g[ch]):
            for k, b in enumerate(row):
                if b == '#':
                    cv.px(x + k, y + r, c)
        x += len(g[ch][0]) + 1


def icon(cv, name, x, y, c, centre=False):
    g = ICONS[name]
    if centre:
        x -= len(g[0]) // 2
        y -= len(g) // 2
    for r, row in enumerate(g):
        for k, ch in enumerate(row):
            if ch == '#':
                cv.px(x + k, y + r, c)


def icon_size(name):
    g = ICONS[name]
    return len(g[0]), len(g)
