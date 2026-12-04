"""Bake the wharf angler's splash sheet (Assets/_Project/Art/Fishing/AnglerSplash.png).

Eight 48x48 cells in a row, pivot (24, 14) from the bottom-left, 32 px per metre: the same cell
layout as SplashBurst.png, so the flipbook, its rate and the churn's first open ring frame (5) all
hold. Drawn for the water as it is now:

- one art pixel per water art pixel (32 px/m), no outline, no scaling;
- two foam tones taken from the water's foam colour (Water.mat _FoamColor 0.92/0.97/1.0) dimmed to
  the shore foam's lit level, and a dim tone half-way to the shallow water colour, so a sprite lit by
  the scene's light reads like the shore foam under the same light;
- the rings are foam lace on the surface (a three-quarter squashed ellipse, broken by a hash of the
  pixel), and fade out frame by frame through alpha and a thinning lace, so the last ring sinks into
  the water instead of ending on a drawn line.

Deterministic: no randomness, the lace is a hash of (x, y, frame). Run:
    python -I tools/fx/angler_splash.py <out.png>
"""
import math
import sys

from PIL import Image

CELL = 48
FRAMES = 8
PIVOT_X = 24          # pixels from the left
PIVOT_Y_FROM_BOTTOM = 14
WATER_ROW = CELL - PIVOT_Y_FROM_BOTTOM  # rows from the top: the water line sits on this row's top edge
RING_SQUASH = 0.34    # the three-quarter view's ground squash for a ring on the water

FOAM_COLOUR = (0.92, 0.97, 1.00)      # Water.mat _FoamColor
SHALLOW_COLOUR = (0.16, 0.50, 0.72)   # Water.mat _ShallowColor
FOAM_LIT_LEVEL = 0.90                 # the shore foam's level against white under the same light
DIM_TOWARD_WATER = 0.45               # how far the dim foam tone goes toward the shallow water colour


def tone(rgb, a):
    return tuple(int(round(255 * c)) for c in rgb) + (int(round(255 * a)),)


BRIGHT_RGB = tuple(c * FOAM_LIT_LEVEL for c in FOAM_COLOUR)
DIM_RGB = tuple(b + (s - b) * DIM_TOWARD_WATER for b, s in zip(BRIGHT_RGB, SHALLOW_COLOUR))


def hash01(x, y, f):
    h = (x * 73856093) ^ (y * 19349663) ^ (f * 83492791)
    h &= 0xFFFFFFFF
    h ^= h >> 16
    h = (h * 0x85EBCA6B) & 0xFFFFFFFF
    h ^= h >> 13
    h = (h * 0xC2B2AE35) & 0xFFFFFFFF
    h ^= h >> 16
    return (h & 0xFFFFFF) / float(0x1000000)


class Cell:
    def __init__(self, sheet, index):
        self.sheet = sheet
        self.ox = index * CELL
        self.f = index

    def put(self, x, y, rgb, a):
        if a <= 0 or not (0 <= x < CELL and 0 <= y < CELL):
            return
        px = (self.ox + x, y)
        old = self.sheet.getpixel(px)
        if old[3] >= int(round(255 * a)):
            return  # keep the stronger mark: no blending inside the sheet
        self.sheet.putpixel(px, tone(rgb, a))

    def ring(self, rx, alpha, lace, rgb=BRIGHT_RGB, dim_back=True):
        """A ring of foam lace on the water, centred on the water point. lace = share of its pixels kept."""
        if rx <= 0:
            return
        ry = max(1.0, rx * RING_SQUASH)
        steps = int(math.ceil(2 * math.pi * rx * 1.5))
        seen = set()
        for i in range(steps):
            t = 2 * math.pi * i / steps
            x = PIVOT_X + int(math.floor(rx * math.cos(t) + 0.5)) - 1 + (1 if math.cos(t) > 0 else 0)
            y = WATER_ROW + int(math.floor(-ry * math.sin(t) + 0.5)) - 1
            if (x, y) in seen:
                continue
            seen.add((x, y))
            if hash01(x, y, self.f) > lace:
                continue
            back = math.sin(t) > 0  # the far half of the ring
            c = DIM_RGB if (back and dim_back) else rgb
            self.put(x, y, c, alpha * (0.8 if back else 1.0))

    def blob(self, w, h, alpha, lift=0):
        """A lump of churned foam on the water point, w x h pixels, bright on top, dim at the waterline."""
        x0 = PIVOT_X - w // 2
        for j in range(h):
            y = WATER_ROW - 1 - lift - j
            for i in range(w):
                edge = i == 0 or i == w - 1
                if edge and j == h - 1:
                    continue  # round the top corners
                c = BRIGHT_RGB if j >= h // 2 else DIM_RGB
                self.put(x0 + i, y, c, alpha * (0.85 if edge else 1.0))

    def column(self, height, width, alpha, top_gap=0):
        """The water thrown up: a narrow column, its lit side bright, the rest dim and see-through."""
        x0 = PIVOT_X - width // 2
        for j in range(top_gap, height):
            y = WATER_ROW - 1 - j
            for i in range(width):
                c = BRIGHT_RGB if i == 0 or j == height - 1 else DIM_RGB
                a = alpha * (1.0 if c is BRIGHT_RGB else 0.7)
                self.put(x0 + i, y, c, a)

    def drop(self, dx, dy, alpha):
        self.put(PIVOT_X + dx, WATER_ROW - 1 - dy, BRIGHT_RGB, alpha)


def bake(path):
    sheet = Image.new("RGBA", (CELL * FRAMES, CELL), (0, 0, 0, 0))
    c = [Cell(sheet, i) for i in range(FRAMES)]

    # 0: the touch. A short flat burst on the water, drops starting up.
    c[0].blob(5, 1, 0.95)
    c[0].drop(-1, 2, 0.9)
    c[0].drop(1, 3, 0.9)
    c[0].drop(0, 4, 0.8)

    # 1: the crown. A low column, a tight ring, drops flying out.
    c[1].column(7, 3, 0.9)
    c[1].blob(5, 1, 0.9)
    c[1].ring(5, 0.85, 1.0)
    c[1].drop(-4, 5, 0.85)
    c[1].drop(4, 6, 0.85)
    c[1].drop(0, 9, 0.9)

    # 2: the column at its height, its top drop parted.
    c[2].column(12, 3, 0.85)
    c[2].drop(0, 14, 0.9)
    c[2].drop(-1, 16, 0.7)
    c[2].ring(7, 0.85, 0.95)
    c[2].drop(-6, 4, 0.8)
    c[2].drop(6, 5, 0.8)

    # 3: falling back. A shorter column, drops coming down, the ring opening.
    c[3].column(6, 3, 0.75)
    c[3].drop(0, 9, 0.75)
    c[3].drop(-7, 2, 0.7)
    c[3].drop(7, 1, 0.7)
    c[3].blob(6, 1, 0.85)
    c[3].ring(9, 0.8, 0.92)

    # 4: back in. A lump of foam on the water point inside a wider ring.
    c[4].blob(5, 2, 0.8)
    c[4].ring(11, 0.7, 0.88)
    c[4].ring(5, 0.5, 0.65, rgb=DIM_RGB)

    # 5..7: the open rings (the churn plays these), fading into the surface.
    c[5].blob(3, 1, 0.5)
    c[5].ring(13, 0.55, 0.78)
    c[5].ring(7, 0.35, 0.5, rgb=DIM_RGB)
    c[6].ring(15, 0.4, 0.62)
    c[6].ring(9, 0.22, 0.38, rgb=DIM_RGB)
    c[7].ring(17, 0.25, 0.45, rgb=DIM_RGB)

    sheet.save(path)


if __name__ == "__main__":
    bake(sys.argv[1] if len(sys.argv) > 1 else "Assets/_Project/Art/Fishing/AnglerSplash.png")
