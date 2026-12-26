"""Draws the helm instruments the band was missing, or showed as stand-ins, as SOURCE pixel art.

Run from anywhere (Python 3.10+, Pillow, numpy):

    python -I docs/art/helm-instruments/make_helm_instruments.py

It writes, under this folder:
    sheets/<piece>_body.png       one row of cells: day | night (lit) | off | broken
    sheets/<piece>_overlay.png    the glass over the moving parts, same four cells (glint, crack)
    sheets/<piece>_<part>.png     a moving part as a frame strip: row 0 day, row 1 night
    pieces/<piece>.json           one entity per file: id, sizes, cells, frames, pivots, drive, hits
and, from contact.py, the contact sheets under contact/.

Rules the drawing keeps (the owner's look rules for the helm):
    * One pixel size. Everything is drawn at 1 rig px; nothing is scaled, nothing is rotated as a
      raster. A needle, a card, a knob or a lever is DRAWN AT EACH ANGLE onto the grid (as the rigs
      do: wheelRig.js "drawn at angle, not rotated"), and the frames are that drawing, pre-made.
    * Flat stepped tones only, from a closed palette (helmpx.PALETTE). No smooth ramps, no dither,
      no partial alpha. Canvas.save() refuses anything else.
    * No words and no written read-outs. Instruments read by needle, card, lamp, bar, position and
      picture. Pictograms are ISO-style panel symbols.
    * Light from the upper left, fixed.
    * Housings are the band's own (HelmBandPlateRender.Blank: inset 4/8, radius 6, rim 2), every
      piece is 144 tall like the band, and widths come from the band's set (64, 88, 112, 120).

Nothing here is random: every irregular shape (a rocky bottom, a crack) comes from a fixed seed.
"""
import json
import math
import os
import sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

from helmpx import (AMB, BRASS, CHR, ECHO, GRAPH, GREEN, LCD, LITEF, PAPER, PHO, PLATE, POP, RED,  # noqa: E402
                    GOLD, RUBBER, RUBBER_W, SEA, STEEL, TANK, WATER, WHT, Canvas, dirv, icon, label, label_size,
                    lit, rsnap, snap, snap_np, step)

H = 144
INSET_X, INSET_Y, RADIUS, RIM = 4, 8, 6, 2
STATES = ('day', 'night', 'off', 'broken')
SHEETS = os.path.join(HERE, 'sheets')
PIECES = os.path.join(HERE, 'pieces')
MAX_SHEET_W = 2048     # Unity's default import Max Size: a wider sheet would be resampled on import


# =============================================================================================
# shared parts
# =============================================================================================
def lcg(seed):
    """A tiny deterministic generator (no global randomness)."""
    s = [seed & 0x7FFFFFFF or 1]

    def nxt():
        s[0] = (s[0] * 1103515245 + 12345) & 0x7FFFFFFF
        return s[0] / 0x7FFFFFFF
    return nxt


def housing(cv, night):
    """HelmBandPlateRender.Blank, so a piece drops into the band beside the plates it replaces."""
    w, h = cv.w - 2 * INSET_X, cv.h - 2 * INSET_Y
    # The rim is the panel tone, one step darker than the face: no near-black keyline round the piece.
    cv.rrect(INSET_X, INSET_Y, w, h, RADIUS, PLATE['panel_night' if night else 'panel_day'])
    cv.rrect(INSET_X + RIM, INSET_Y + RIM, w - 2 * RIM, h - 2 * RIM, RADIUS - 1,
             PLATE['face_night' if night else 'face_day'])


def case(cv, x, y, w, h, r, night, ramp=GRAPH):
    """An instrument case, told from the plate by tone alone: a lit top and left edge, the body, a
    shadowed foot band. No keyline."""
    k = -1 if night else 0
    lit = ramp[min(len(ramp) - 1, 4 + k)]
    cv.rrect(x, y, w, h, r, ramp[max(0, 2 + k)])
    # the lit edges run straight between the rounded corners, so no lone pixel is left at a corner
    cv.rect(x + r, y, w - 2 * r, 1, lit)
    cv.rect(x, y + r, 1, h - 2 * r, lit)
    cv.rect(x + r, y + h - 3, w - 2 * r, 2, ramp[max(0, 1 + k)])


def recess(cv, x, y, w, h, r, fill, night=False, ramp=GRAPH):
    """A window sunk into a case, told by tone: a lit lip on the bottom and right, and a shadowed lip
    on the top and left only when the window is darker than the case. No keyline."""
    k = -1 if night else 0
    cv.rrect(x, y, w, h, r, fill)
    lit = ramp[min(len(ramp) - 1, 3 + k)]
    cv.rect(x + r, y + h, w - 2 * r, 1, lit)
    cv.rect(x + w, y + r, 1, h - 2 * r, lit)
    if luma(fill) < luma(ramp[max(0, 2 + k)]):
        shade = ramp[max(0, 1 + k)]
        cv.rect(x + r, y - 1, w - 2 * r, 1, shade)
        cv.rect(x - 1, y + r, 1, h - 2 * r, shade)


def luma(c):
    return 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]


def screw(cv, cx, cy, r=2, ramp=CHR):
    """A slotted head: no keyline, a two-pixel catch-light upper left, the slot a tone down."""
    # drawn as a 4x4 head pixel by pixel so every tone is a run of two or more (no lone pixel)
    cv.rect(cx - 1, cy - 2, 2, 1, ramp[3])
    cv.rect(cx - 2, cy - 1, 4, 1, ramp[2])
    cv.rect(cx - 2, cy, 4, 1, ramp[1])
    cv.rect(cx - 1, cy + 1, 2, 1, ramp[2])


def bezel(cv, cx, cy, ro, ri, night, ramp=CHR):
    """A round raised bezel: a ring stepped from the fixed key. No keyline inside or out."""
    hi = 0.72 if night else 0.9
    # lo 0.2: the shaded side's darkest step is the ramp's second, never its near-black first (that read as
    # a dark edge at the band's k = 2)
    cv.shaded_disc(cx, cy, ro, ramp, convex=True, ri=ri, lo=0.2, hi=hi)


def lens(cv, cx, cy, r, colour_off, glint):
    """An unlit lamp lens in its chrome ring (no keyline)."""
    cv.shaded_disc(cx, cy, r + 1, CHR, convex=True, ri=r, lo=0.2, hi=0.9)
    cv.circle(cx, cy, r, colour_off)
    cv.px(cx - r // 2, cy - r // 2, glint)
    cv.px(cx - r // 2 + 1, cy - r // 2, glint)


LAMP = {  # colour family: (unlit lens, unlit symbol, unlit glint, lit lens, lit symbol, lit glint)
    'red': (RED[1], RED[0], RED[2], RED[3], RED[0], RED[5]),
    'amber': (AMB[2], AMB[1], AMB[3], AMB[6], AMB[1], AMB[8]),
    'green': (GREEN[1], GREEN[0], GREEN[2], GREEN[3], GREEN[0], POP['lum']),
    'white': (GRAPH[2], GRAPH[1], GRAPH[3], CHR[4], GRAPH[1], CHR[5]),
}


def lamp_lit(r, family, sym=None):
    """A lit lens (an overlay cell, (2r+1) square): the lens glows, the symbol is the dark mask."""
    cv = Canvas(2 * r + 1, 2 * r + 1)
    _, _, _, lens_on, sym_on, glint_on = LAMP[family]
    cv.circle(r, r, r, lens_on)
    cv.ring(r, r, r, r - 1, step([lens_on, glint_on], 0.0))
    if sym:
        icon(cv, sym, r, r, sym_on, centre=True)
    cv.px(r - r // 2, r - r // 2, glint_on)
    cv.px(r - r // 2 + 1, r - r // 2, glint_on)
    return cv


def lamp_unlit(cv, cx, cy, r, family, sym=None):
    off, sym_off, glint, *_ = LAMP[family]
    lens(cv, cx, cy, r, off, glint)
    if sym:
        icon(cv, sym, cx, cy, sym_off, centre=True)


def crack(cv, x0, y0, x1, y1, seed, colour=POP['crack'], shadow=None, branches=2):
    """A jagged crack across glass, stepped one pixel at a time (fixed seed)."""
    rnd = lcg(seed)
    pts = [(x0, y0)]
    n = 6
    for i in range(1, n):
        t = i / n
        pts.append((x0 + (x1 - x0) * t + (rnd() - 0.5) * 6, y0 + (y1 - y0) * t + (rnd() - 0.5) * 6))
    pts.append((x1, y1))
    # (no offset shadow line: where the crack runs diagonal it would leave lone shadow pixels)
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        cv.thick_line(ax, ay, bx, by, 1, colour)
    for b in range(branches):
        ax, ay = pts[1 + int(rnd() * (len(pts) - 2))]
        a = rnd() * 360
        dx, dy = dirv(a)
        L = 4 + rnd() * 6
        cv.thick_line(ax, ay, ax + dx * L, ay + dy * L, 1, colour)


def knob(cv, cx, cy, r, ang, night, pointer=True, ramp=RUBBER, knurl=True, ptr_col=None):
    """A round knob drawn AT its angle with the light fixed: shaded cap, knurls and pointer turn,
    the highlight does not."""
    cv.shaded_disc(cx, cy, r, ramp, convex=True, lo=0.25, hi=0.95 if not night else 0.7)
    if knurl and r >= 8:
        # knurls as short radial flats, two pixels long, turning with the knob (never single dots)
        for k in range(8):
            a = ang + 22.5 + k * 45
            dx, dy = dirv(a)
            cv.thick_line(cx + dx * (r - 3.0), cy + dy * (r - 3.0), cx + dx * (r - 0.6), cy + dy * (r - 0.6), 1,
                          ramp[1])
    cv.shaded_disc(cx, cy, max(1, r - 3), ramp, convex=True, lo=0.45, hi=1.0 if not night else 0.8)
    if pointer:
        dx, dy = dirv(ang)
        col = ptr_col or (AMB[7] if night else CHR[5])
        cv.stroke(cx + dx * 2, cy + dy * 2, cx + dx * (r - 1), cy + dy * (r - 1), 2 if r >= 7 else 1, col)


# =============================================================================================
# round gauges (tach, fuel, temp, oil, speed, wind speed, hydraulic, rudder)
# =============================================================================================
# the needle: three pixels wide (two or more across it at any angle, at the band's 1080p scale), orange by day;
# at night a red-orange, so it stands apart from the amber ticks and numerals instead of matching them
NEEDLE = {'day': POP['orange'], 'night': RED[4]}


class Gauge:
    def __init__(self, cx, cy, R, a0, a1, majors, minors, zones=(), sym=None, sym_dy=None,
                 thick_ends=(), frames=33, needle_len=None, tail=5, needle_w=3, bezel_zones=(), labels=(),
                 label_font='4x7'):
        self.cx, self.cy, self.R = cx, cy, R
        self.bezel_zones = bezel_zones   # (t0, t1, 'green'|'amber'|'red'): paint on the bezel over the scale
        self.labels, self.label_font = labels, label_font   # (t, text): numerals inside the major ticks
        self.a0, self.a1 = a0, a1
        self.majors, self.minors = majors, minors
        self.zones = zones           # (t0, t1, 'red'|'green'|'amber')
        self.sym = sym
        self.sym_dy = sym_dy if sym_dy is not None else int(R * 0.42)
        self.thick_ends = thick_ends  # ticks (t) drawn heavy: the E and F ends, a hot mark
        self.frames = frames
        self.face_r = R - 5
        self.needle_len = needle_len or (self.face_r - 4)
        self.tail = tail
        self.needle_w = needle_w

    def angle(self, t):
        return self.a0 + (self.a1 - self.a0) * t

    def face(self, cv, night, dead=False):
        cx, cy, R = self.cx, self.cy, self.R
        bezel(cv, cx, cy, R, R - 3, night)
        # paint, not light: the same in the off and broken states, a step darker at night like the chrome
        paint = {'green': GREEN[1] if night else GREEN[2], 'amber': AMB[4] if night else POP['yellow'],
                 'red': RED[2] if night else RED[3]}
        for t0, t1, z in self.bezel_zones:
            cv.annulus_arc(cx, cy, R - 1, R - 2, self.angle(t0), self.angle(t1), paint[z])
        face = AMB[0] if night else RUBBER[1]
        if dead:
            face = RUBBER[1]
        cv.circle(cx, cy, R - 3, face)
        maj = AMB[7] if night else CHR[5]
        mnr = AMB[5] if night else CHR[3]
        if dead:
            maj, mnr = CHR[3], CHR[2]
        ro = self.face_r - 1
        zone_col = {'red': RED[4] if night else RED[3], 'green': GREEN[3] if night else GREEN[2],
                    'amber': AMB[6], 'blue': WATER[0]}
        for t0, t1, z in self.zones:
            cv.annulus_arc(cx, cy, ro, ro - 2, self.angle(t0), self.angle(t1), zone_col[z])
        n = self.majors * self.minors
        for i in range(n + 1):
            t = i / n
            a = self.angle(t)
            dx, dy = dirv(a)
            major = i % self.minors == 0
            heavy = any(abs(t - e) < 1e-6 for e in self.thick_ends)
            ri = ro - (6 if heavy else 5 if major else 3)
            if self.R < 22:
                ri = ro - (4 if (heavy or major) else 2)
            cv.stroke(cx + dx * ri, cy + dy * ri, cx + dx * ro, cy + dy * ro, 2 if heavy else 1,
                      maj if (major or heavy) else mnr)
        # numerals inside the major ticks, in the major ticks' colour, each set in from its tick by its own
        # extent along the radius so a wide glyph at the side sits as far in as a tall one at the top
        major_in = ro - (4 if self.R < 22 else 5)
        for t, text in self.labels:
            dx, dy = dirv(self.angle(t))
            gw, gh = label_size(text, self.label_font)
            r = major_in - 2 - (abs(dx) * gw + abs(dy) * gh) / 2.0
            label(cv, text, int(rsnap(cx + 0.5 + dx * r - gw / 2.0)), int(rsnap(cy + 0.5 + dy * r - gh / 2.0)), maj,
                  self.label_font)
        if self.sym:
            icon(cv, self.sym, cx, cy + self.sym_dy, AMB[6] if night and not dead else CHR[3], centre=True)

    def needle_cell(self):
        s = 2 * self.face_r + 1
        return s, (self.cx - self.face_r, self.cy - self.face_r)

    def needle(self, t, night, cv=None, ox=None, oy=None, bent=0.0):
        s, (ax, ay) = self.needle_cell()
        if cv is None:
            cv = Canvas(s, s)
            ox, oy = self.face_r, self.face_r
        a = self.angle(t)
        dx, dy = dirv(a)
        L = self.needle_len
        tip = (ox + dx * L, oy + dy * L)
        if bent:
            mid = (ox + dx * L * 0.6, oy + dy * L * 0.6)
            bx, by = dirv(a + bent)
            tip = (mid[0] + bx * L * 0.4, mid[1] + by * L * 0.4)
            cv.stroke(mid[0], mid[1], tip[0], tip[1], self.needle_w, NEEDLE['night' if night else 'day'])
            tip = mid
        col = NEEDLE['night' if night else 'day']
        cv.stroke(ox - dx * self.tail, oy - dy * self.tail, tip[0], tip[1], self.needle_w, col)
        hub = max(2, self.R // 12)
        cv.circle(ox, oy, hub, CHR[3] if not night else CHR[2])
        if hub >= 3:
            cv.rect(ox - 1, oy - 1, 2, 1, CHR[5] if not night else CHR[3])
        return cv

    def glint(self, cv, night):
        """Glass glint, upper left on the glass, two short stepped strokes. Left off a face with numerals:
        there it sits in the tick band and reads as a stray tick."""
        if night or self.labels:
            return
        r = self.face_r - 3
        for a, L in ((-50, 5), (-38, 2)):
            dx, dy = dirv(a)
            cv.stroke(self.cx + dx * (r - L), self.cy + dy * (r - L), self.cx + dx * r, self.cy + dy * r,
                      1, GRAPH[3])


# =============================================================================================
# the piece record
# =============================================================================================
class Piece:
    def __init__(self, key, name, w, h=H, card=False):
        self.key, self.name, self.w, self.h = key, name, w, h
        self.card = card
        self.body = {s: Canvas(w, h) for s in STATES}
        self.overlay = {s: Canvas(w, h) for s in STATES}
        self.parts = []
        self.hits = {}
        self.meta = {}

    def part(self, name, frames_day, frames_night, at, drive, value, **extra):
        cw, ch = frames_day[0].w, frames_day[0].h
        self.parts.append(dict(name=name, day=frames_day, night=frames_night or frames_day, at=list(at),
                               cell=[cw, ch], drive=drive, value=value, **extra))

    def hit(self, name, x, y, w, h):
        if w < 24 or h < 24:
            raise ValueError(f'{self.key}.{name}: hit {w}x{h} under the 24 px floor')
        self.hits[name] = {'x': x, 'y': y, 'w': w, 'h': h}


def sheet_row(cells):
    w, h = cells[0].w, cells[0].h
    out = Canvas(w * len(cells), h)
    for i, c in enumerate(cells):
        out.blit(c, i * w, 0)
    return out


def sheet_rows(rows):
    w, h = rows[0][0].w, rows[0][0].h
    n = max(len(r) for r in rows)
    out = Canvas(w * n, h * len(rows))
    for j, r in enumerate(rows):
        for i, c in enumerate(r):
            out.blit(c, i * w, j * h)
    return out


def write_piece(p):
    # no lone pixels and no checker fields anywhere: every cell and frame is despeckled before it is laid
    # out, again until nothing changes (clearing a checker can leave its corners alone)
    seen = set()
    for cv in [*p.body.values(), *p.overlay.values()] + [f for x in p.parts for f in x['day'] + x['night']]:
        if id(cv) not in seen:
            seen.add(id(cv))
            for _ in range(6):
                if not cv.despeckle():
                    break
    os.makedirs(SHEETS, exist_ok=True)
    os.makedirs(PIECES, exist_ok=True)
    rec = {
        'schema': 'hh.helm-piece/1',
        'id': f'helm_piece.{p.key}',
        'name': p.name,
        'size': [p.w, p.h],
        'scale': 'drawn at 1 rig px; shown at the band\'s whole-number scale k (1 from 720p to 1440p, 2 at 4K); '
                 'never resampled by a fraction, never rotated as a raster',
        'kind': 'card' if p.card else 'band piece (housing = HelmBandPlateRender.Blank, transparent outside it)',
        'stack': 'body, then each part in the order listed, then overlay',
        'frame_at': 'frame i of state row r (0 day, 1 night) is the cell at x = (i % columns) * cell.w, '
                    'y = (r * lines_per_state + i // columns) * cell.h',
        'body': {'sheet': f'sheets/{p.key}_body.png', 'cell': [p.w, p.h], 'cells': list(STATES)},
        'overlay': {'sheet': f'sheets/{p.key}_overlay.png', 'cell': [p.w, p.h], 'cells': list(STATES)},
        'parts': [],
        'hits': p.hits,
    }
    sheet_row([p.body[s] for s in STATES]).save(os.path.join(SHEETS, f'{p.key}_body.png'), p.key + ' body')
    sheet_row([p.overlay[s] for s in STATES]).save(os.path.join(SHEETS, f'{p.key}_overlay.png'), p.key + ' overlay')
    for part in p.parts:
        fn = f'{p.key}_{part["name"]}.png'
        same = part['night'] is part['day']
        states = [part['day']] if same else [part['day'], part['night']]
        cw = part['day'][0].w
        n = len(part['day'])
        cols = max(1, min(n, MAX_SHEET_W // cw))     # wrap a long strip so no sheet passes 2048 px
        lines = (n + cols - 1) // cols
        rows = [frames[k:k + cols] for frames in states for k in range(0, n, cols)]
        sheet_rows(rows).save(os.path.join(SHEETS, fn), fn)
        prec = {k: v for k, v in part.items() if k not in ('day', 'night')}
        prec['sheet'] = f'sheets/{fn}'
        prec['frames'] = n
        prec['columns'] = cols
        prec['lines_per_state'] = lines
        prec['rows'] = ['day and night (an emissive picture: the same both ways)'] if same else ['day', 'night']
        rec['parts'].append(prec)
    rec.update(p.meta)
    with open(os.path.join(PIECES, f'{p.key}.json'), 'w', newline='\n') as f:
        json.dump(rec, f, indent=2)
        f.write('\n')
    return rec


# =============================================================================================
# 1. engine and tank gauges
# =============================================================================================
def gauge_piece(key, name, w, g, value, extra_meta, lamp=None):
    """One round gauge in a band housing. lamp = (cx, cy, r, family, sym) for a warning lamp."""
    p = Piece(key, name, w)
    for s in STATES:
        night = s == 'night'
        housing(p.body[s], night)
        g.face(p.body[s], night, dead=(s in ('off', 'broken')))
        if lamp:
            lamp_unlit(p.body[s], lamp[0], lamp[1], lamp[2], lamp[3], lamp[4])
    g.glint(p.overlay['day'], False)
    g.glint(p.overlay['off'], False)
    stuck = 0.62
    g.needle(stuck, False, p.overlay['broken'], g.cx, g.cy, bent=38)
    crack(p.overlay['broken'], g.cx - g.face_r + 4, g.cy - 6, g.cx + g.face_r - 6, g.cy + g.face_r - 8, seed=len(key) * 97,
          shadow=GRAPH[2])
    s, at = g.needle_cell()
    frames_d = [g.needle(i / (g.frames - 1), False) for i in range(g.frames)]
    frames_n = [g.needle(i / (g.frames - 1), True) for i in range(g.frames)]
    p.part('needle', frames_d, frames_n, at, 'frame strip: frame = round(value01 * (frames - 1)); '
           'the needle is drawn at each angle on the grid (the rigs redraw it per repaint; this is that, pre-made)',
           value, pivot=[g.face_r, g.face_r], sweep_deg=[g.a0, g.a1],
           procedural={'pivot_in_piece': [g.cx, g.cy], 'length': g.needle_len, 'tail': g.tail, 'width': g.needle_w,
                       'colour_day': '#%02x%02x%02x' % tuple(NEEDLE['day'][:3]),
                       'colour_night': '#%02x%02x%02x' % tuple(NEEDLE['night'][:3]), 'line': 'the kit\'s stroke'},
           off_frame=0, broken='drawn into the broken overlay (bent, stuck); show no needle frame')
    if lamp:
        cxl, cyl, rl, fam, sym = lamp
        p.part('lamp', [lamp_lit(rl, fam, sym)], None, (cxl - rl, cyl - rl),
               'overlay: draw while lit; blink by toggling', extra_meta.get('lamp_value', 'warning'))
    p.meta.update(extra_meta)
    return p


def make_tach():
    g = Gauge(56, 70, 48, -120, 120, majors=6, minors=2, zones=((5 / 6.0, 1.0, 'red'),), sym='engine',
              thick_ends=(0.0,), frames=49, labels=[(i / 6.0, str(i)) for i in range(7)])
    p = gauge_piece('tach', 'Tachometer (engine revs)', 112, g, 'rpm 0..1 (HelmBandController feeds it today)', {
        'replaces': 'the tach crop of the dash chrome (numerals and the word RPM; on the Cape X100)',
        'reads': 'needle against the numerals 0 to 6 (thousands of rpm) on seven major ticks, red zone from 5 to 6, '
                 'engine symbol on the face'})
    return p


def make_tach_twin():
    """Two engines on one face pair (twin outboards, twin diesels): port above, starboard below."""
    p = Piece('tach_twin', 'Twin tachometers (port and starboard engines)', 88)
    gs = [Gauge(44, cy, 29, -120, 120, majors=6, minors=1, zones=((5 / 6.0, 1.0, 'red'),), thick_ends=(0.0,), frames=33,
                tail=3, labels=[(i / 6.0, str(i)) for i in range(7)], label_font='3x5') for cy in (41, 101)]
    for s in STATES:
        night = s == 'night'
        housing(p.body[s], night)
        for g in gs:
            g.face(p.body[s], night, dead=(s in ('off', 'broken')))
        # port and starboard: a red dot left, a green dot right of the two faces (position and colour)
        p.body[s].circle(11, 41, 2, RED[3])
        p.body[s].circle(77, 101, 2, GREEN[2])
    for g in gs:
        g.glint(p.overlay['day'], False)
        g.glint(p.overlay['off'], False)
    gs[1].needle(0.3, False, p.overlay['broken'], gs[1].cx, gs[1].cy, bent=50)
    crack(p.overlay['broken'], 22, 84, 66, 124, seed=771, shadow=GRAPH[2])
    for i, g in enumerate(gs):
        s, at = g.needle_cell()
        p.part('needle_' + ('port' if i == 0 else 'stbd'),
               [g.needle(k / (g.frames - 1), False) for k in range(g.frames)],
               [g.needle(k / (g.frames - 1), True) for k in range(g.frames)], at,
               'frame strip: frame = round(value01 * (frames - 1))', 'rpm 0..1, ' + ('port' if i == 0 else 'starboard'),
               pivot=[g.face_r, g.face_r], sweep_deg=[g.a0, g.a1])
    p.meta['reads'] = 'two needles; the port engine is the upper face (red dot), starboard the lower (green dot)'
    return p


def make_fuel():
    g = Gauge(44, 60, 36, -50, 50, majors=4, minors=2, zones=((0.0, 0.18, 'red'),), sym='fuel', sym_dy=15,
              thick_ends=(0.0, 1.0), frames=25, tail=6, labels=[(0.0, 'E'), (1.0, 'F')])
    p = gauge_piece('fuel', 'Fuel gauge with low-fuel lamp', 88, g, 'fuel 0..1 from the real tank (TryReadFuel)', {
        'replaces': 'the fuel crop of the dash chrome (letters E, F and FUEL)',
        'reads': 'needle over a 100 degree arc, E and F at its ends: red band and heavy tick at empty, heavy tick at '
                 'full; the amber '
                 'lamp below (pump symbol) lights below an eighth and blinks with the band\'s blink phase',
        'lamp_value': 'low fuel (fuel < 0.13, the rigs\' telltale), blink with the shared blink phase'},
        lamp=(44, 114, 8, 'amber', 'fuel'))
    return p


def make_temp_oil():
    p = Piece('temp_oil', 'Engine water temperature and oil pressure', 64)
    gt = Gauge(32, 42, 25, -60, 60, majors=4, minors=1, zones=((0.8, 1.0, 'red'),), sym='temp', sym_dy=12,
               thick_ends=(0.8,), frames=17, tail=4)
    go = Gauge(32, 102, 25, -60, 60, majors=4, minors=1, zones=((0.0, 0.2, 'red'),), sym='oil', sym_dy=12,
               thick_ends=(0.2,), frames=17, tail=4)
    for s in STATES:
        night = s == 'night'
        housing(p.body[s], night)
        gt.face(p.body[s], night, dead=(s in ('off', 'broken')))
        go.face(p.body[s], night, dead=(s in ('off', 'broken')))
    for g in (gt, go):
        g.glint(p.overlay['day'], False)
        g.glint(p.overlay['off'], False)
    gt.needle(1.0, False, p.overlay['broken'], gt.cx, gt.cy)
    crack(p.overlay['broken'], 12, 30, 52, 58, seed=314, shadow=GRAPH[2])
    for nm, g, val in (('needle_temp', gt, 'water temperature 0..1 (cold .. hot; red from 0.8)'),
                       ('needle_oil', go, 'oil pressure 0..1 (red below 0.2)')):
        s, at = g.needle_cell()
        p.part(nm, [g.needle(k / (g.frames - 1), False) for k in range(g.frames)],
               [g.needle(k / (g.frames - 1), True) for k in range(g.frames)], at,
               'frame strip: frame = round(value01 * (frames - 1))', val, pivot=[g.face_r, g.face_r],
               sweep_deg=[g.a0, g.a1], off_frame=0)
    p.meta['reads'] = ('two small faces: the thermometer face (top) is hot when the needle reaches the red band on the '
                       'right; the oil-can face (bottom) is low when it sits in the red band on the left')
    p.meta['source_note'] = ('Core has no temperature or oil model yet (WorkingHelm Engine flag is logic only): '
                             'until one lands, the host holds temp at 0.5 and oil at 0.6 while running, 0 when off')
    return p


def make_speed():
    g = Gauge(44, 70, 36, -120, 120, majors=4, minors=5, sym='speed', sym_dy=15, thick_ends=(0.0,), frames=41)
    return gauge_piece('speed', 'Speed log (knotmeter)', 88, g, 'speed 0..1 of the face (0..20 kn suggested; '
                       'BoatKinematics.SpeedOverGround)', {
                           'reads': 'needle against four majors with minors between; boat-and-wake symbol on the face'})


def make_wind_speed():
    g = Gauge(44, 70, 36, -120, 120, majors=6, minors=2, sym='cups', sym_dy=15, thick_ends=(0.0,), frames=41,
              bezel_zones=((0.0, 0.45, 'green'), (0.45, 0.75, 'amber'), (0.75, 1.0, 'red')))
    return gauge_piece('wind_speed', 'Wind speed (anemometer dial)', 88, g, 'apparent wind speed 0..1 of the face '
                       '(0..60 kn suggested; HelmWindReading.ApparentKn)', {
                           'reads': 'needle; the anemometer\'s cup rotor on the face and a painted arc on the bezel, '
                                    'green, then yellow, then red from gale, tell it from the speed log (plain chrome '
                                    'bezel, boat-and-wake symbol) at a glance. A wordless partner for the wind dial '
                                    'piece, whose two-drum window prints knots'})


# =============================================================================================
# 2. lamps, gear, tanks
# =============================================================================================
WARN = (('oil', 'red'), ('temp', 'red'), ('charge', 'red'), ('glow', 'amber'), ('bilge', 'red'), ('fuel', 'amber'))


def make_lamps():
    p = Piece('warn_lamps', 'Engine and boat warning lamps', 64)
    pos = [(20, 34), (44, 34), (20, 72), (44, 72), (20, 110), (44, 110)]
    for s in STATES:
        night = s == 'night'
        housing(p.body[s], night)
        cv = p.body[s]
        case(cv, 8, 14, 48, 116, 4, night)
        for (cx, cy), (sym, fam) in zip(pos, WARN):
            lamp_unlit(cv, cx, cy, 9, fam, sym)
    crack(p.overlay['broken'], 12, 60, 50, 84, seed=55, shadow=GRAPH[1])
    frames = [lamp_lit(9, fam, sym) for sym, fam in WARN]
    p.part('lit', frames, None, (0, 0), 'overlay per lamp: draw frame i at lamps[i].at while that lamp is lit; '
           'the host blinks a warning by toggling it with the shared blink phase', 'one boolean per lamp',
           lamps=[{'symbol': sym, 'colour': fam, 'at': [cx - 9, cy - 9], 'frame': i,
                   'means': {'oil': 'low oil pressure (diesel) / oil-injection fault (two-stroke outboard)',
                             'temp': 'engine overheat', 'charge': 'not charging', 'glow': 'glow plugs heating (diesel)',
                             'bilge': 'high bilge water', 'fuel': 'low fuel'}[sym]}
                  for i, ((cx, cy), (sym, fam)) in enumerate(zip(pos, WARN))])
    p.meta['reads'] = 'six lenses, each a panel symbol; lit = the fault. Red for engine-stopping faults, amber for notices'
    p.meta['source_note'] = ('only low fuel has a live source today (TryReadFuel); glow, charge, oil, temp and bilge '
                             'wait on the engine/electrical/bilge models (WorkingHelm flags are logic only)')
    return p


def make_gear():
    """Replaces the gear LETTER (F/N/R in text) beside the lever window: three lamps, shape and place."""
    p = Piece('gear', 'Gear indicator (ahead, neutral, astern)', 24)
    rows = [(30, 'up', 'green'), (61, 'stop', 'amber'), (92, 'down', 'red')]
    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        cv.rrect(1, 22, 22, 100, 4, PLATE['panel_night' if night else 'panel_day'])
        cv.rrect(2, 23, 20, 98, 3, PLATE['face_night' if night else 'face_day'])
        for y, sym, fam in rows:
            off, sym_off, glint, *_ = LAMP[fam]
            cv.rrect(4, y, 16, 22, 3, off)
            icon(cv, sym, 12, y + 11, sym_off, centre=True)
    crack(p.overlay['broken'], 4, 40, 20, 100, seed=9, shadow=None, branches=1)
    lit_frames = []
    for y, sym, fam in rows:
        c = Canvas(14, 20)
        _, _, _, on, sym_on, gl = LAMP[fam]
        c.rrect(0, 0, 14, 20, 2, on)
        icon(c, sym, 7, 10, sym_on, centre=True)
        c.px(2, 2, gl)
        c.px(3, 2, gl)
        lit_frames.append(c)
    p.part('lit', lit_frames, None, (5, 0), 'overlay: frame 0 at y 31 (ahead), 1 at y 62 (neutral), 2 at y 93 '
           '(astern); exactly one lit while the engine runs', 'gear = sign of drive (as the letter plate today)',
           frame_y=[31, 62, 93])
    p.meta['replaces'] = 'HelmBandPlateRender.GearLetter (the letters F, N, R at s3 in the drive piece\'s 24 px column)'
    p.meta['fits'] = 'the drive piece\'s gear column: x 96..120 of the 120 px drive piece (HelmBandGeometry.GearX/GearW)'
    p.meta['reads'] = 'the lit lamp\'s place (top, middle, bottom) and its symbol (up chevron, bar, down chevron); colour third'
    return p


def make_tanks():
    p = Piece('tanks', 'Tank levels (fuel port, fuel starboard, fresh water)', 64)
    xs = [8, 26, 44]
    syms = ['fuel', 'fuel', 'water']
    y0, seg_h, n = 16, 5, 16
    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        housing(cv, night)
        for x, sym in zip(xs, syms):
            cv.rect(x, y0, 12, n * seg_h + 3, GRAPH[1] if not night else RUBBER[1])
            cv.rect(x + 1, y0 + 1, 10, n * seg_h + 1, GRAPH[1] if not night else RUBBER[1])
            for k in range(n):
                cv.rect(x + 2, y0 + 2 + k * seg_h, 8, seg_h - 1, GRAPH[2] if not night else RUBBER[2])
            icon(cv, sym, x + 6, y0 + n * seg_h + 12, AMB[6] if night else CHR[3], centre=True)
        cv.circle(14, 124, 2, RED[3])
        cv.circle(32, 124, 2, GREEN[2])
    crack(p.overlay['broken'], 10, 30, 54, 70, seed=21, shadow=GRAPH[1])
    for i, (x, sym) in enumerate(zip(xs, syms)):
        frames_d, frames_n = [], []
        for lvl in range(n + 1):
            for night, out in ((False, frames_d), (True, frames_n)):
                c = Canvas(8, n * seg_h)
                for k in range(lvl):
                    yy = (n - 1 - k) * seg_h
                    if sym == 'water':
                        col = WATER[1] if not night else WATER[0]
                    else:
                        col = (RED[3] if k < 3 else AMB[5]) if not night else (RED[4] if k < 3 else AMB[6])
                    c.rect(0, yy, 8, seg_h - 1, col)
                    if k < 3 and sym != 'water':
                        c.rect(0, yy, 2, 2, GRAPH[2] if not night else RUBBER[2])  # the low segments are notched
                out.append(c)
        p.part(f'bar_{i}', frames_d, frames_n, (x + 2, y0 + 2),
               'frame strip: frame = round(level01 * 16) (0 = empty: no segment lit)',
               ['fuel, port tank', 'fuel, starboard tank', 'fresh water'][i])
    p.meta['reads'] = ('three lamp bars; the lowest three fuel segments are red and notched (shape as well as colour); '
                       'port under the red dot, starboard under the green')
    p.meta['source_note'] = 'only the one real fuel tank is modelled: until split tanks exist feed bars 0 and 1 the same'
    return p


# =============================================================================================
# 3. switches
# =============================================================================================
SWITCH_ICONS = ['anchor', 'spot', 'nav', 'inst', 'deck', 'cabin', 'bilge', 'horn', 'wipe', 'vhf', 'hauler', 'glow']
SOCK_W, SOCK_H = 44, 24
SOCKETS = [(10 + c * 48, 16 + r * 29) for r in range(4) for c in range(2)]


def rocker(sym, on, night, capped=False):
    """A lit rocker 42x22 in its socket. The paddle tilts: OFF presses the lower end in (dark), ON presses
    the upper end in, so the lit lens and the bright bevel move — a shape cue, not colour alone."""
    c = Canvas(SOCK_W - 2, SOCK_H - 2)
    w, h = c.w, c.h
    c.rrect(0, 0, w, h, 3, RUBBER[2] if not night else RUBBER[1])
    # lens (left square)
    lx, ly, ls = 2, 3, 16
    if capped:
        c.rrect(lx, ly, ls, ls, 2, RUBBER[2])
    else:
        if on:
            # by day a lit lens is a dim neutral tone (washed out by the sun, a step under the white lamp);
            # at night the fleet's amber backlight; red is kept for the warning lamps' alarms
            lens_c, sym_c = (AMB[6], AMB[1]) if night else (WHT[1], GRAPH[1])
        else:
            lens_c, sym_c = (AMB[2], AMB[5]) if night else (RUBBER[2], CHR[3])
        c.rrect(lx, ly, ls, ls, 2, lens_c)
        icon(c, sym, lx + ls // 2, ly + ls // 2, sym_c, centre=True)
    # paddle (right): two halves, the pressed half dark
    px0, pw = 21, 19
    up_c = RUBBER[4] if not night else RUBBER[3]
    dn_c = RUBBER[1]
    top, bot = (dn_c, up_c) if on else (up_c, dn_c)
    c.rect(px0, 2, pw, 9, top)
    c.rect(px0, 11, pw, 9, bot)
    hi = RUBBER[4] if not night else RUBBER[3]
    if on:
        c.rect(px0, 11, pw, 1, hi)       # the raised lower half catches the light on its top edge
    else:
        c.rect(px0, 2, pw, 1, CHR[2] if not night else RUBBER[4])
    # one grip ridge on the raised half: a flat band two pixels tall, a tone below the paddle
    ry = 15 if on else 6
    c.rect(px0 + 4, ry, pw - 8, 2, RUBBER[3] if not night else RUBBER[2])
    if capped:
        c.rect(px0, 2, pw, 18, RUBBER[2])
        c.rect(px0, 2, pw, 1, RUBBER[3])
    return c


def make_switches():
    p = Piece('switches', 'Switch bank (eight lit rockers, pictogram lenses)', 112)
    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        housing(cv, night)
        case(cv, 7, 12, 98, 120, 4, night)
        for x, y in SOCKETS:
            # the socket, sunk: a lit lip bottom and right, the dark well top and left (no keyline)
            cv.rrect(x, y, SOCK_W, SOCK_H, 3, RUBBER[1])
            lip = GRAPH[3] if not night else GRAPH[2]
            cv.rect(x + 3, y + SOCK_H - 1, SOCK_W - 6, 1, lip)
            cv.rect(x + SOCK_W - 1, y + 3, 1, SOCK_H - 6, lip)
        screw(cv, 12, 128)
        screw(cv, 100, 128)
    crack(p.overlay['broken'], 14, 40, 98, 96, seed=4242, colour=GRAPH[4], shadow=RUBBER[0])
    frames_d, frames_n, index = [], [], {}
    for sym in SWITCH_ICONS:
        for on in (False, True):
            index[f'{sym}:{"on" if on else "off"}'] = len(frames_d)
            frames_d.append(rocker(sym, on, False))
            frames_n.append(rocker(sym, on, True))
    index['cap'] = len(frames_d)
    frames_d.append(rocker('anchor', False, False, capped=True))
    frames_n.append(rocker('anchor', False, True, capped=True))
    p.part('rocker', frames_d, frames_n, (0, 0), 'compose: draw frame index[name:state] at sockets[i] + (1, 1); a '
           'fitted-but-unwired switch draws "cap" (the brief\'s blank cap)', 'one boolean per switch',
           index=index, sockets=[[x, y] for x, y in SOCKETS],
           suggested={'pilot (Cape, Novi, wheelhouse)': ['anchor', 'spot', 'nav', 'inst', 'deck', 'cabin', 'bilge', 'horn'],
                      'skiff (console, sport, RIB)': ['anchor', 'spot', 'nav', 'horn', 'bilge', 'cap', 'cap', 'cap'],
                      'lobster (Novi)': ['anchor', 'spot', 'nav', 'inst', 'deck', 'hauler', 'bilge', 'horn']},
           means={'anchor': 'windlass / anchor (ANCH, live)', 'spot': 'spotlight (SPOT)', 'nav': 'navigation lights (NAV)',
                  'inst': 'instrument panel light (INST)', 'deck': 'deck floods (DECK)', 'cabin': 'cabin lights (CABIN)',
                  'bilge': 'bilge pump', 'horn': 'horn', 'wipe': 'wiper', 'vhf': 'radio power', 'hauler': 'hauler / PTO',
                  'glow': 'glow plugs (diesel pre-heat)'})
    for i, (x, y) in enumerate(SOCKETS):
        p.hit(f'sw{i}', x, y, SOCK_W, SOCK_H)
    p.meta['replaces'] = 'the switch crops of the dash chrome (DECK, SPOT, BILGE, WIPE, NAV, CABIN, ANCH, INST printed as s1 words)'
    p.meta['reads'] = 'the lens symbol says what it is; the paddle tilt and the lit lens say on or off'
    return p


# =============================================================================================
# 4. depth sounder: the bottom TYPE as a picture
# =============================================================================================
SCR_X, SCR_Y, SCR_W, SCR_H = 12, 16, 74, 84
ZERO_Y = 3            # transmission line rows inside the screen
STRIP_W = 148         # one seamless loop (two screen widths)


def bottom_profile(kind):
    """Row offset of the bottom's top edge for x in 0..STRIP_W-1 (seamless loop, fixed seed)."""
    out = []
    if kind == 'rock':
        rnd = lcg(1337)
        h, x = 0, 0
        steps = []
        while x < STRIP_W:
            run = 1 + int(rnd() * 3)
            h = max(-6, min(6, h + int(rsnap((rnd() - 0.5) * 7))))
            steps += [h] * run
            x += run
        steps = steps[:STRIP_W]
        # close the loop: ease the last 12 columns back to the first value
        for i in range(12):
            k = STRIP_W - 12 + i
            steps[k] = int(rsnap(steps[k] + (steps[0] - steps[k]) * (i + 1) / 12))
        # a boulder or two
        for bx in (30, 96):
            for d in range(-3, 4):
                steps[(bx + d) % STRIP_W] -= 4 - abs(d)
        out = steps
    elif kind == 'sand':
        for x in range(STRIP_W):
            v = 2.0 * math.sin(2 * math.pi * x / STRIP_W) + 1.0 * math.sin(2 * math.pi * x / 9.25)
            out.append(int(rsnap(v)))
    else:  # mud
        for x in range(STRIP_W):
            v = 2.5 * math.sin(2 * math.pi * x / STRIP_W + 1.0) + 0.6 * math.sin(2 * math.pi * x / 37.0)
            out.append(int(rsnap(v)))
    return out


ECHO_BANDS = {
    # (colour, rows) from the bottom's top edge downward: strong to weak
    'rock': [('red', 4), ('brown', 2), ('orange', 2), ('yellow', 2), ('green', 2), ('cyan', 2), ('blue', 3)],
    'sand': [('orange', 2), ('yellow', 2), ('green', 2), ('cyan', 2)],
    'mud': [('yellow', 2), ('green', 2), ('cyan', 3), ('blue', 9)],
}
# every band is two rows or more, so no colour is ever a lone pixel at a step in the bottom
SECOND = {
    'rock': [('orange', 2), ('green', 2), ('blue', 2)],
    'sand': [('cyan', 2), ('blue', 2)],
    'mud': [],
}
STRIP_TOP = 8         # the nominal bottom sits on this row of the strip
STRIP_H = 40


def echo_strip(kind, second=False):
    prof = bottom_profile(kind)
    bands = SECOND[kind] if second else ECHO_BANDS[kind]
    c = Canvas(STRIP_W, STRIP_H)
    if not bands:
        return c
    for x in range(STRIP_W):
        y = STRIP_TOP + prof[x]
        for col, n in bands:
            for _ in range(n):
                c.px(x, y, ECHO[col])
                y += 1
    if kind == 'mud' and not second:
        # the soft bottom's layers: two faint lines beneath, following the surface loosely
        for x in range(STRIP_W):
            yl = STRIP_TOP + prof[x] + 8 + int(rsnap(math.sin(2 * math.pi * x / 74.0)))
            c.px(x, yl, ECHO['green'])
            yl2 = STRIP_TOP + prof[x] + 14 + int(rsnap(math.sin(2 * math.pi * x / 49.33 + 2)))
            c.px(x, yl2, ECHO['cyan'])
    return c


def compose_screen(kind, depth_px, phase=0):
    """The screen picture alone (for the frame-strip drive and the contact sheets)."""
    c = Canvas(SCR_W, SCR_H)
    for v in [(0, SEA[0])]:
        c.rect(0, 0, SCR_W, SCR_H, v[1])
    _screen_scale(c)
    for which, mul in ((False, 1), (True, 2)):
        strip = echo_strip(kind, which)
        y = ZERO_Y + depth_px * mul - STRIP_TOP
        for xx in range(SCR_W):
            sx = (xx + phase) % STRIP_W
            for yy in range(STRIP_H):
                col = strip.get(sx, yy)
                if col and 0 <= y + yy < SCR_H:
                    c.px(xx, y + yy, col)
    return c


def _screen_scale(c):
    # transmission (zero) line, then the depth scale ticks down the left edge: no numbers
    c.rect(0, ZERO_Y - 1, SCR_W, 1, ECHO['red'])
    c.rect(0, ZERO_Y, SCR_W, 1, ECHO['orange'])
    for yy in range(ZERO_Y, SCR_H, 5):
        major = (yy - ZERO_Y) % 20 == 0
        c.rect(0, yy, 4 if major else 2, 1, SEA[4] if major else SEA[3])


def make_sounder():
    p = Piece('sounder', 'Depth sounder: colour video echogram (depth AND bottom type)', 112)
    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        housing(cv, night)
        case(cv, 7, 11, 98, 122, 4, night)
        recess(cv, SCR_X, SCR_Y, SCR_W, SCR_H, 2, SEA[0] if s != 'off' else RUBBER[0], night=night)
        if s in ('day', 'night', 'broken'):
            scr = Canvas(SCR_W, SCR_H, SEA[0])
            if s != 'broken':
                _screen_scale(scr)
            cv.blit(scr, SCR_X, SCR_Y)
        # right column: three range lamps, then the shallow alarm
        for i, sym in enumerate(('range1', 'range2', 'range3')):
            lamp_unlit(cv, 96, 24 + i * 16, 5, 'green', None)
            icon(cv, sym, 96, 24 + i * 16, LAMP['green'][1], centre=True)
        lamp_unlit(cv, 96, 80, 6, 'red', None)
        icon(cv, 'down', 96, 80, RED[0], centre=True)
        # knobs: range (with its three detent dots) and gain
        for cx, ang in ((34, -40), (64, 20)):
            knob(cv, cx, 117, 8, ang, night)
        for a in (-45, 0, 45):
            dx, dy = dirv(a)
            cv.px(34 + dx * 11, 117 + dy * 11, AMB[6] if night else CHR[4])
        screw(cv, 12, 126)
        screw(cv, 100, 126)
    # off: dark glass with a glint; broken: dead screen, one collapsed bright line, cracked
    for s in ('day', 'off'):
        ov = p.overlay[s]
        ov.thick_line(SCR_X + 3, SCR_Y + 3, SCR_X + 12, SCR_Y + 3, 1, SEA[2] if s == 'day' else GRAPH[3])
    ov = p.overlay['broken']
    ov.rect(SCR_X + 2, SCR_Y + 42, SCR_W - 4, 1, PHO[6])
    crack(ov, SCR_X + 6, SCR_Y + 10, SCR_X + SCR_W - 6, SCR_Y + SCR_H - 12, seed=808, shadow=SEA[1])
    # the knob pointers turn with range: frames for the range knob
    rk = []
    for ang in (-45, 0, 45):
        c = Canvas(19, 19)
        knob(c, 9, 9, 8, ang, False)
        rk.append(c)
    rkn = []
    for ang in (-45, 0, 45):
        c = Canvas(19, 19)
        knob(c, 9, 9, 8, ang, True)
        rkn.append(c)
    p.part('range_knob', rk, rkn, (25, 108), 'frame = range index 0..2 (shallow, medium, deep)', 'sounder range')
    p.part('range_lamp', [lamp_lit(5, 'green', r) for r in ('range1', 'range2', 'range3')], None, (91, 19),
           'overlay: frame = range index, drawn at (91, 19 + 16 * range) over its unlit lamp', 'sounder range',
           frame_y=[19, 35, 51])
    p.part('alarm_lamp', [lamp_lit(6, 'red', 'down')], None, (90, 74), 'overlay: lit while the shallow alarm is armed '
           'and tripped; blink with the shared blink phase', 'DepthSounder shallow alarm')
    # the echogram: three bottom types, as scrolling strips under a mask (and pre-composed frames)
    for kind in ('rock', 'sand', 'mud'):
        p.part(f'echo_{kind}', [echo_strip(kind)], None, (SCR_X, SCR_Y),
               'mask: draw this strip inside the screen rect, x = screen.x - (scroll % 148) (and again 148 to the right), '
               'y = screen.y + 3 + depth_px - 8; advance scroll one column per sounding',
               f'bottom type = {kind} (IBottomMap.BottomAt / KeelDepthReading.Bottom); depth_px = depth / range * 78',
               screen=[SCR_X, SCR_Y, SCR_W, SCR_H], strip_top=STRIP_TOP)
        if SECOND[kind]:
            p.part(f'echo2_{kind}', [echo_strip(kind, True)], None, (SCR_X, SCR_Y),
                   'mask, as the first echo but at y = screen.y + 3 + 2 * depth_px - 8 (the second bounce: hard '
                   'ground returns it strongly, sand faintly, mud not at all)', f'bottom type = {kind}')
    frames = []
    index = {}
    for kind in ('rock', 'sand', 'mud'):
        for d in (12, 24, 36, 48, 60):
            index[f'{kind}:{d}'] = len(frames)
            frames.append(compose_screen(kind, d, phase=0))
    p.part('screen', frames, None, (SCR_X, SCR_Y), 'frame strip alternative to the mask: frame = index[type:depth_px] '
           '(five depth steps per type); no scroll', 'bottom type and depth', index=index)
    p.hit('range', 22, 105, 24, 24)
    p.hit('gain', 52, 105, 24, 24)
    p.hit('card', SCR_X, SCR_Y, SCR_W, SCR_H)
    p.meta['replaces'] = ('the band\'s sounder housing (the word SOUNDER, digits and M/FT) and, as a period piece, the '
                          'raised digital LCD card\'s job on the band')
    p.meta['reads'] = ('depth: how far down the screen the bottom echo sits, against the left-edge ticks, with the lit '
                       'range lamp (1, 2 or 3 bars) and the range knob\'s pointer giving the scale. Bottom type, by '
                       'shape first: ROCK is a ragged, stepped top with boulders, a thick red-brown echo and a strong '
                       'second echo at twice the depth; SAND is a flat line with small even ripples, a thin orange and '
                       'yellow echo with no red and a faint second echo; MUD is smooth, has no red at all, a long soft blue tail and two '
                       'layer lines beneath it, and no second echo')
    p.meta['period'] = 'an eight-colour CRT video sounder of the mid 1980s'
    return p


# =============================================================================================
# 5. Loran-C
# =============================================================================================
def make_loran():
    p = Piece('loran', 'Loran-C receiver (wordless read: steer bar, closing bar, fix lamp, memory pips)', 120)
    WX, WY, WW, WH = 11, 15, 98, 50
    cdi_x0, cdi_y = 24, 21
    seg_w, seg_gap, nseg = 5, 2, 11
    bar_x0, bar_y = 30, 36
    pip_x0, pip_y = 22, 54
    keys = [(36 + c * 26, 72 + r * 26) for r in range(2) for c in range(3)]
    key_syms = ['left', 'right', 'flag', 'minus', 'plus', 'mark']

    def cdi_seg(i, colour, c, ox=0, oy=0):
        x = ox + cdi_x0 + i * (seg_w + seg_gap)
        if i == nseg // 2:
            c.rect(x, oy + cdi_y - 2, seg_w, 11, colour)
        else:
            c.rect(x, oy + cdi_y, seg_w, 7, colour)

    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        housing(cv, night)
        case(cv, 7, 11, 106, 122, 4, night, ramp=STEEL)
        recess(cv, WX, WY, WW, WH, 2, RUBBER[0], night=night, ramp=STEEL)
        unlit = AMB[1] if s not in ('off',) else RUBBER[1]
        for i in range(nseg):
            cdi_seg(i, unlit, cv, 0, 0)
        icon(cv, 'left', 14, cdi_y + 1, unlit)
        icon(cv, 'right', 103, cdi_y + 1, unlit)
        for k in range(8):
            cv.rect(bar_x0 + k * 9, bar_y, 7, 7, unlit)
        icon(cv, 'flag', 15, bar_y - 1, unlit)
        for k in range(10):
            cv.rect(pip_x0 + k * 8, pip_y, 5, 5, unlit)
        # signal lamp (the fix) and keypad
        lamp_unlit(cv, 21, 86, 8, 'green', 'fix')
        cv.rect(14, 104, 14, 1, STEEL[0])
        lamp_unlit(cv, 21, 116, 4, 'amber', None)
        for (kx, ky), sym in zip(keys, key_syms):
            cv.rrect(kx, ky, 24, 24, 3, STEEL[2] if not night else STEEL[1])
            cv.rect(kx + 3, ky, 18, 1, STEEL[3] if not night else STEEL[2])
            cv.rect(kx + 3, ky + 23, 18, 1, STEEL[1] if not night else STEEL[0])
            cv.rect(kx + 23, ky + 3, 1, 18, STEEL[1] if not night else STEEL[0])
            col = (RED[3] if sym == 'flag' else CHR[5]) if not night else AMB[6]
            icon(cv, sym, kx + 12, ky + 12, col, centre=True)
    p.overlay['day'].thick_line(WX + 3, WY + 2, WX + 14, WY + 2, 1, GRAPH[3])
    p.overlay['off'].thick_line(WX + 3, WY + 2, WX + 14, WY + 2, 1, GRAPH[3])
    crack(p.overlay['broken'], WX + 4, WY + 6, WX + WW - 8, WY + WH - 6, seed=1977, shadow=RUBBER[1])
    LIT = AMB[6]
    # the steer bar (cross-track): 12 frames, 0 = no fix (dark), 1..11 = segment lit
    cdi = [Canvas(WW, 14)]
    for i in range(nseg):
        c = Canvas(WW, 14)
        cdi_seg(i, LIT, c, -WX, -(cdi_y - 3))
        if i < nseg // 2:
            icon(c, 'left', 14 - WX, 4, LIT)
        elif i > nseg // 2:
            icon(c, 'right', 103 - WX, 4, LIT)
        cdi.append(c)
    p.part('steer_bar', cdi, None, (WX, cdi_y - 3), 'frame 0 = no steer (no waypoint, no fix); frame 1 + k for '
           'k = 0..10, k = 5 + clamp(round(offtrack / step), -5, 5) — the lit segment is where the track is; '
           'steer toward it. The arrow at that end lights too', 'LoranSteer bearing relative to heading, or the '
           'cross-track to the stored numbers')
    bars = []
    for n in range(9):
        c = Canvas(8 * 9, 7)
        for k in range(n):
            c.rect(k * 9, 0, 7, 7, LIT)
        bars.append(c)
    p.part('closing_bar', bars, None, (bar_x0, bar_y), 'frame = blocks lit 0..8; 8 = far, 1 = arriving, 0 = there '
           '(suggest blocks = clamp(ceil(log2(distance_m / 50)), 0, 8))', 'LoranSteer distance')
    pips = []
    for state in ('stored', 'selected'):
        c = Canvas(5, 7)
        if state == 'stored':
            c.rect(0, 2, 5, 5, AMB[3])
        else:
            c.rect(0, 2, 5, 5, LIT)
            c.rect(1, 0, 3, 1, LIT)
        pips.append(c)
    p.part('memory_pip', pips, None, (pip_x0, pip_y - 2), 'overlay at x = 22 + 8 * slot: frame 0 = a stored set of '
           'numbers, frame 1 = the selected one (raised tick above); dark = empty', 'LoranWaypointStore slots 1..10',
           slot_x=[pip_x0 + 8 * k for k in range(10)])
    p.part('fix_lamp', [lamp_lit(8, 'green', 'fix'), lamp_lit(8, 'amber', 'fix')], None, (13, 78),
           'frame 0 steady = good fix; frame 1 blinking (shared blink phase) = numbers not to be trusted; none = no '
           'chain heard', 'LoranSignal Good / Blink / NoSignal')
    p.part('power_lamp', [lamp_lit(4, 'amber', None)], None, (17, 112), 'overlay while powered', 'power')
    for i, ((kx, ky), sym) in enumerate(zip(keys, key_syms)):
        p.hit(['prev', 'next', 'save', 'less', 'more', 'clear'][i], kx, ky, 24, 24)
    p.meta['reads'] = ('Loran-C without numbers. The real set shows two time differences in digits; the skipper '
                       'only ever uses them to get back to the same water. So this one shows the getting-back: a '
                       'STEER BAR of eleven segments (the lit one is where the stored numbers lie, port or starboard '
                       'of the bow; centre = on track), a CLOSING BAR of eight blocks that empties as you arrive, ten '
                       'MEMORY PIPS (which stored set is selected, which hold numbers), and the FIX LAMP: steady green '
                       'good, blinking amber doubtful, dark no chain. Keys: previous, next, save here (red flag), '
                       'nudge less/more, clear — pictograms only')
    p.meta['period'] = 'a grey early-1980s Loran-C box with orange gas-discharge segments'
    p.meta['fits'] = 'helm.cape_islander only has the slot today (HelmConsoleDef.SupportsLoran); the piece fits any band'
    return p


# =============================================================================================
# 6. chart plotter (period mono LCD) and paper chart
# =============================================================================================
PL_X, PL_Y, PL_W, PL_H = 12, 14, 96, 80
NIGHT_LCD = {LCD[5]: AMB[1], LCD[4]: AMB[2], LCD[3]: AMB[3], LCD[2]: AMB[4], LCD[1]: AMB[6], LCD[0]: AMB[7]}


def own_boat(deg):
    """Own-ship symbol drawn at its heading (9x9): a dart, filled."""
    c = Canvas(9, 9)
    pts = []
    for a, r in ((0, 4.4), (140, 4.0), (180, 1.6), (220, 4.0)):
        dx, dy = dirv(deg + a)
        pts.append((4.5 + dx * r, 4.5 + dy * r))
    c.poly(pts, LCD[0])
    return c


def sample_chart():
    """An illustrative chart (NOT game data: the host draws the real one from NavChartSource)."""
    c = Canvas(PL_W, PL_H, LCD[5])
    rnd = lcg(4040)
    # a coast down the left and a headland, then an island
    edge = []
    x = 18
    for y in range(PL_H):
        x = max(8, min(40, x + int(rsnap((rnd() - 0.48) * 3))))
        edge.append(x + (14 if 30 < y < 44 else 0))
    for y in range(PL_H):
        c.rect(0, y, edge[y], 1, LCD[2])
        c.px(edge[y], y, LCD[0])
        c.px(edge[y] - 1, y, LCD[0])
    c.circle(72, 22, 6, LCD[2])
    c.ring(72, 22, 6, 5, LCD[0])
    # a depth contour, dashed (two-pixel dashes, never single dots)
    for y in range(0, PL_H - 1, 4):
        c.rect(edge[y] + 12, y, 1, 2, LCD[1])
    # route (dashed) to a waypoint, the track (dots) behind the boat
    for t in range(0, 40, 4):
        c.rect(58 + t // 2, 64 - t, 2, 1, LCD[0])
    icon(c, 'flag', 78, 18, LCD[0])
    for k in range(0, 18, 4):
        c.rect(56 - k // 3, 66 + k, 1, 2, LCD[0])
    c.blit(own_boat(30), 54, 60)
    return c


def make_plotter():
    p = Piece('plotter', 'Chart plotter (early-1990s monochrome LCD)', 120)
    keys = [(9 + i * 26, 102) for i in range(4)]
    key_syms = ['plus', 'minus', 'flag', 'mark']
    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        housing(cv, night)
        case(cv, 7, 10, 106, 124, 4, night)
        if s == 'off':
            recess(cv, PL_X, PL_Y, PL_W, PL_H, 2, LCD[3], night=night)
        elif s == 'broken':
            recess(cv, PL_X, PL_Y, PL_W, PL_H, 2, LCD[4], night=night)
        else:
            recess(cv, PL_X, PL_Y, PL_W, PL_H, 2, AMB[1] if night else LCD[5], night=night)
        for (kx, ky), sym in zip(keys, key_syms):
            # a raised key: shadow side bottom and right a tone down, lit top edge (no keyline)
            cv.rrect(kx, ky, 24, 24, 3, RUBBER[3] if not night else RUBBER[2])
            cv.rect(kx + 3, ky, 18, 1, RUBBER[4] if not night else RUBBER[3])
            cv.rect(kx + 3, ky + 23, 18, 1, RUBBER[2] if not night else RUBBER[1])
            cv.rect(kx + 23, ky + 3, 1, 18, RUBBER[2] if not night else RUBBER[1])
            col = (RED[3] if sym == 'flag' else CHR[4]) if not night else AMB[6]
            icon(cv, sym, kx + 12, ky + 12, col, centre=True)
    p.overlay['day'].thick_line(PL_X + 3, PL_Y + 3, PL_X + 16, PL_Y + 3, 1, LCD[4])
    ov = p.overlay['broken']
    # an LCD bleed (a black blot spreading from the crack) and the crack
    ov.circle(PL_X + 70, PL_Y + 30, 9, LCD[0])
    ov.circle(PL_X + 62, PL_Y + 36, 6, LCD[0])
    ov.circle(PL_X + 76, PL_Y + 40, 4, LCD[1])
    crack(ov, PL_X + 66, PL_Y + 34, PL_X + 10, PL_Y + PL_H - 8, seed=1990, colour=CHR[5], shadow=LCD[1])
    # symbol sheet: own boat at 16 headings, waypoint flag, mark, cursor, scale pips
    boats = [own_boat(k * 22.5) for k in range(16)]
    p.part('own_boat', boats, [b.remap(NIGHT_LCD) for b in boats], (0, 0),
           'stamp at the own-ship position, frame = round(heading / 22.5) % 16 (pivot 4,4)', 'own position and heading',
           pivot=[4, 4])
    syms = []
    for nm in ('flag', 'mark'):
        c = Canvas(9, 9)
        icon(c, nm, 4, 4, LCD[0], centre=True)
        syms.append(c)
    cur = Canvas(9, 9)
    cur.rect(4, 0, 1, 3, LCD[0])
    cur.rect(4, 6, 1, 3, LCD[0])
    cur.rect(0, 4, 3, 1, LCD[0])
    cur.rect(6, 4, 3, 1, LCD[0])
    syms.append(cur)
    p.part('marks', syms, [c.remap(NIGHT_LCD) for c in syms], (0, 0), 'stamps: 0 waypoint flag, 1 mark, 2 cursor '
           '(pivot 4,4 for 1 and 2; the flag\'s pole foot at 1,8)', 'NavLocker waypoints and marks')
    pips = []
    for n in range(7):
        c = Canvas(PL_W - 8, 4)
        for k in range(6):
            c.rect(k * 15, 1, 12, 2, LCD[0] if k < n else LCD[4])
        pips.append(c)
    p.part('range_pips', pips, [c.remap(NIGHT_LCD) for c in pips], (PL_X + 4, PL_Y + PL_H - 6),
           'frame = range step 1..6 (more pips = wider view); frame 0 = all dark', 'NavRig RANGE_STEPS index')
    sc = sample_chart()
    p.part('sample_chart', [sc], [sc.remap(NIGHT_LCD)], (PL_X, PL_Y),
           'ILLUSTRATION ONLY (contact sheets): the host keeps drawing the real chart from NavChartSource, with these '
           'four tones', 'none',
           tones={'water': '#cbd2c4', 'land': '#54604f', 'coast, route, symbols': '#1c2119',
                  'contour (dashed)': '#3a4436'},
           tones_night={'water': '#2b1d04', 'land': '#c7942f', 'coast, route, symbols': '#ffd77a',
                        'contour (dashed)': '#ffc247'})
    for i, ((kx, ky), sym) in enumerate(zip(keys, key_syms)):
        p.hit(['zoom_in', 'zoom_out', 'mark', 'cursor'][i], kx, ky, 24, 24)
    p.hit('card', PL_X, PL_Y, PL_W, PL_H)
    p.meta['reads'] = ('a picture screen: coast, contour, route and the own-boat dart; the range is the row of pips '
                       'along the bottom (no scale numbers), the keys carry pictograms (in, out, mark, cursor). '
                       'No position digits, no labels: a skipper reads where the dart sits against the coast')
    p.meta['replaces'] = 'the band\'s plotter housing (the word PLOTTER); the raised chartplotter card keeps its own art'
    p.meta['period'] = 'an early-1990s monochrome LCD plotter, amber backlight at night (the fleet\'s night idiom)'
    return p


def pencil(cv, a, b):
    """A pencil lying from a (eraser) to b (point), filled as a quad with a shadowed lower edge."""
    (ax, ay), (bx, by) = a, b
    L = math.hypot(bx - ax, by - ay)
    ux, uy = (bx - ax) / L, (by - ay) / L
    nx, ny = -uy, ux                         # the lower edge's side (down-right of the shaft)
    def at(t, o):
        return (ax + ux * t + nx * o, ay + uy * t + ny * o)
    body = L - 6
    cv.poly([at(4, -1.6), at(body, -1.6), at(body, 1.6), at(4, 1.6)], POP['yellow'])
    cv.poly([at(4, 0.4), at(body, 0.4), at(body, 1.6), at(4, 1.6)], BRASS[1])
    cv.poly([at(body, -1.6), at(L, 0), at(body, 1.6)], PAPER[1])          # sharpened wood
    cv.poly([at(L - 2.5, -0.6), at(L, 0), at(L - 2.5, 0.6)], GRAPH[1])    # the lead
    cv.poly([at(2, -1.6), at(4, -1.6), at(4, 1.6), at(2, 1.6)], CHR[3])   # ferrule
    cv.poly([at(0, -1.6), at(2, -1.6), at(2, 1.6), at(0, 1.6)], RED[3])   # eraser


# the paper chart's dividers stand on the pencilled course (52,118)->(92,44) past the rose, legs on two points
# of it; the night chart lamp's pool is centred on them, small, in two steps
DIVIDERS = {'aft': (76, 74), 'fore': (82, 63), 'hinge': (90, 74), 'handle': (94, 76),
            'pool': (82, 69), 'pool_inner': (10.0, 8.0), 'pool_outer': (14.0, 11.0)}


def make_paper_chart():
    p = Piece('paper_chart', 'Paper chart in a vinyl case (the plotter\'s cheap, period alternative)', 112)
    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        housing(cv, night)
        if s == 'off':      # stowed: folded and pushed to the back of the shelf
            cv.rect(20, 50, 72, 44, PAPER[1])
            cv.rect(21, 51, 70, 42, PAPER[3])
            cv.rect(21, 72, 70, 1, PAPER[1])
            cv.rect(56, 51, 1, 42, PAPER[1])
            continue
        x0, y0, w, hh = 9, 13, 94, 118
        cv.rect(x0, y0, w, hh, PAPER[0])
        cv.rect(x0 + 1, y0 + 1, w - 2, hh - 2, PAPER[4])
        # land (left and top-right), the coast, a shoal band, a contour, and a rose
        rnd = lcg(77)
        xe = 30
        for y in range(y0 + 1, y0 + hh - 1):
            xe = max(18, min(44, xe + int(rsnap((rnd() - 0.5) * 3))))
            cv.rect(x0 + 1, y, xe - x0, 1, PAPER[2])
            cv.rect(xe + 1, y, 5, 1, WATER[3])
            cv.px(xe, y, PAPER[0])
            if (y // 2) % 2 == 0:
                cv.px(xe + 9, y, WATER[0])
        cv.circle(84, 30, 10, PAPER[2])
        cv.ring(84, 30, 10, 9, PAPER[0])
        rc = (74, 92)
        cv.ring(rc[0], rc[1], 13, 12, WATER[0])
        for k in range(32):
            dx, dy = dirv(k * 11.25)
            L = 5 if k % 8 == 0 else 3 if k % 4 == 0 else 1
            cv.thick_line(rc[0] + dx * (12 - L), rc[1] + dy * (12 - L), rc[0] + dx * 12, rc[1] + dy * 12, 1, WATER[0])
        cv.poly([(rc[0], rc[1] - 11), (rc[0] + 3, rc[1]), (rc[0] - 3, rc[1])], RED[2])
        # the pencilled course and a fix
        cv.thick_line(52, 118, 92, 44, 1, GRAPH[3])
        cv.ring(66, 92, 3, 2, GRAPH[2])
        # the pencil lying on the case; the dividers standing on the course past the rose, stepping off a run
        pencil(cv, (24, 126), (62, 105))
        dh = DIVIDERS['hinge']
        cv.thick_line(dh[0], dh[1], *DIVIDERS['aft'], 1, STEEL[4])
        cv.thick_line(dh[0], dh[1], *DIVIDERS['fore'], 1, STEEL[3])
        cv.thick_line(dh[0], dh[1], *DIVIDERS['handle'], 1, STEEL[2])     # the knurled head above the hinge
        cv.circle(dh[0], dh[1], 1, STEEL[2])
        if night:
            # the chart lamp: the paper keeps its own tones a step dimmer; only the lamp's small pool, on the
            # dividers and the run of course they span, goes red (blue tints go dark under red light: they absorb
            # it). Two flat steps of a deep red; the pencil, the dividers and the rose's ink stay dark inside it.
            dim = {PAPER[4]: PAPER[1], PAPER[3]: PAPER[1], PAPER[2]: PAPER[0], PAPER[1]: PAPER[0],
                   WATER[3]: WATER[1], WATER[2]: WATER[0], WATER[1]: WATER[0], POP['yellow']: BRASS[1],
                   STEEL[4]: STEEL[2], STEEL[3]: STEEL[1], STEEL[2]: STEEL[1], CHR[3]: CHR[2], RED[3]: RED[1],
                   RED[2]: RED[1]}
            ink = {GRAPH[3]: RED[0], GRAPH[2]: RED[0], GRAPH[1]: RED[0], STEEL[4]: RED[0], STEEL[3]: RED[0],
                   STEEL[2]: RED[0], RED[2]: RED[0], RED[3]: RED[0], BRASS[1]: RED[0], CHR[3]: RED[0]}
            red = {**ink, PAPER[4]: RED[3], PAPER[3]: RED[3], PAPER[2]: RED[2], PAPER[1]: RED[2],
                   PAPER[0]: RED[1], WATER[3]: RED[2], WATER[2]: RED[1], WATER[1]: RED[1],
                   WATER[0]: RED[1], POP['yellow']: RED[2]}
            rim = {**ink, PAPER[4]: RED[2], PAPER[3]: RED[2], PAPER[2]: RED[1], PAPER[1]: RED[1],
                   PAPER[0]: RED[1], WATER[3]: RED[1], WATER[2]: RED[1], WATER[1]: RED[0],
                   WATER[0]: RED[0], POP['yellow']: RED[1]}
            dimmed, rimmed, reddened = cv.remap(dim), cv.remap(rim), cv.remap(red)
            ys, xs = np.mgrid[0:cv.h, 0:cv.w]
            inside = (xs >= x0 + 1) & (xs < x0 + w - 1) & (ys >= y0 + 1) & (ys < y0 + hh - 1)
            (pcx, pcy), (irx, iry), (orx, ory) = DIVIDERS['pool'], DIVIDERS['pool_inner'], DIVIDERS['pool_outer']
            outer = inside & (((xs + 0.5 - pcx) / orx) ** 2 + ((ys + 0.5 - pcy) / ory) ** 2 <= 1.0)
            inner = inside & (((xs + 0.5 - pcx) / irx) ** 2 + ((ys + 0.5 - pcy) / iry) ** 2 <= 1.0)
            dimmed.a[outer] = rimmed.a[outer]
            dimmed.a[inner] = reddened.a[inner]
            p.body[s] = dimmed
            housing_only = Canvas(cv.w, cv.h)
            housing(housing_only, True)
            mask = p.body[s].a[:, :, 3] == 0
            p.body[s].a[mask] = housing_only.a[mask]
        # vinyl glints (day): short stepped strokes
    for s in ('day', 'broken'):
        ov = p.overlay[s]
        ov.thick_line(14, 20, 30, 16, 1, POP['foam'])
        ov.thick_line(16, 22, 22, 21, 1, POP['foam'])
    ov = p.overlay['broken']
    ov.poly([(83, 13), (103, 13), (103, 40)], PLATE['face_day'])     # torn corner
    ov.ring(40, 62, 12, 11, PAPER[1])                                   # a soaked patch with its tide line
    ov.ring(40, 62, 10, 9, PAPER[2])
    ov.ring(44, 58, 5, 4, PAPER[2])
    p.meta['reads'] = 'land, shoal, contour, a rose and the pencilled course; no words, no live position (it is paper)'
    p.meta['moving_parts'] = 'none: the host may stamp the plotter\'s flag or mark sprites as pencil marks if wanted'
    return p


# =============================================================================================
# 7. radar (period CRT under a daylight hood)
# =============================================================================================
RD_C = (54, 58)
RD_R = 33
NIGHT_PHO = {PHO[0]: AMB[0], PHO[1]: AMB[0], PHO[2]: AMB[1], PHO[3]: AMB[2], PHO[4]: AMB[4], PHO[5]: AMB[6],
             PHO[6]: AMB[8]}


def radar_screen(c, cx, cy):
    c.circle(cx, cy, RD_R, PHO[1])
    for r in (11, 22):
        c.ring(cx, cy, r, r - 1, PHO[2])
    c.ring(cx, cy, RD_R, RD_R - 1, PHO[3])
    for k in range(36):
        dx, dy = dirv(k * 10)
        L = 3 if k % 3 == 0 else 1
        c.thick_line(cx + dx * (RD_R - L), cy + dy * (RD_R - L), cx + dx * (RD_R - 1), cy + dy * (RD_R - 1), 1, PHO[3])
    c.thick_line(cx, cy, cx, cy - RD_R + 1, 1, PHO[5])   # heading flash, head-up


def sweep_frame(k, n):
    s = 2 * RD_R + 1
    c = Canvas(s, s)
    cx = cy = RD_R
    a = k * 360.0 / n
    trail = 360.0 / n
    # stepped afterglow: two wedges behind the line, then the line
    for x, y in c.disc_pixels(cx, cy, RD_R - 1):
        dx, dy = x - cx, y - cy
        if dx == 0 and dy == 0:
            continue
        b = math.degrees(math.atan2(dx, -dy))
        lag = (a - b) % 360.0
        if lag <= trail:
            c.px(x, y, PHO[3])
        elif lag <= 2 * trail:
            c.px(x, y, PHO[2])
    dx, dy = dirv(a)
    c.thick_line(cx, cy, cx + dx * (RD_R - 1), cy + dy * (RD_R - 1), 1, PHO[6])
    return c


def make_radar():
    p = Piece('radar', 'Radar: round CRT under a rubber daylight hood', 112)
    cx, cy = RD_C
    knobs = [(26, 118), (54, 118), (82, 118)]
    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        housing(cv, night)
        case(cv, 7, 11, 98, 122, 4, night)
        # the hood: a thick rubber cone round the tube, heavier at the top (it shades the glass)
        cv.shaded_disc(cx, cy, RD_R + 7, RUBBER, convex=False, ri=RD_R + 1, lo=0.1, hi=0.8)
        cv.rect(cx - RD_R - 5, cy - RD_R - 7, 2 * RD_R + 11, 3, RUBBER[2] if not night else RUBBER[1])
        if s in ('off', 'broken'):
            cv.circle(cx, cy, RD_R, RUBBER[1])
            cv.ring(cx, cy, 22, 21, RUBBER[2])
        else:
            radar_screen(cv, cx, cy)
            if night:
                cv.a[:] = cv.remap(NIGHT_PHO).a
        for kx, ky in knobs:
            knob(cv, kx, ky, 7, -30, night)
        icon(cv, 'gain', 26, 106, CHR[3] if not night else AMB[5], centre=True)
        icon(cv, 'sea', 54, 106, CHR[3] if not night else AMB[5], centre=True)
        icon(cv, 'range3', 82, 106, CHR[3] if not night else AMB[5], centre=True)
        lamp_unlit(cv, 98, 22, 3, 'green', None)
    p.overlay['off'].thick_line(cx - 20, cy - 22, cx - 8, cy - 28, 1, GRAPH[3])
    ov = p.overlay['broken']
    crack(ov, cx - 26, cy - 10, cx + 24, cy + 18, seed=1985, shadow=RUBBER[0])
    crack(ov, cx - 4, cy - 28, cx + 8, cy + 26, seed=86, shadow=RUBBER[0], branches=1)
    n = 48
    sw = [sweep_frame(k, n) for k in range(n)]
    p.part('sweep', sw, [f.remap(NIGHT_PHO) for f in sw], (cx - RD_R, cy - RD_R),
           'frame strip: frame = floor(bearing / 7.5) of the sweep; the stepped afterglow trails it', 'sweep bearing',
           note='draw it before the echoes so a fresh echo shows over the trail')
    blips = []
    for b in (PHO[6], PHO[5], PHO[4], PHO[3]):
        c = Canvas(5, 5)
        c.rect(1, 0, 3, 5, b)
        c.rect(0, 1, 5, 3, b)
        if b == PHO[6]:
            c.rect(1, 1, 3, 3, PHO[5])
            c.px(2, 2, PHO[6])
        blips.append(c)
    p.part('echo', blips, [b.remap(NIGHT_PHO) for b in blips], (0, 0), 'stamp at a contact: frame 0 as the sweep '
           'passes, then 1, 2, 3 as it decays over the turn (pivot 2,2)', 'RadarContacts and the land echo',
           land_tones=['#6bf0a0', '#3f9068', '#1d5a3c'], land_tones_night=['#ffc247', '#c7942f', '#4a3305'])
    rng = []
    rngn = []
    for k in range(6):
        for night, out in ((False, rng), (True, rngn)):
            c = Canvas(15, 15)
            knob(c, 7, 7, 7, -75 + k * 30, night)
            out.append(c)
    p.part('range_knob', rng, rngn, (75, 111), 'frame = range step 0..5 (the knob\'s pointer is the range read)',
           'RadarRig range scale index')
    p.part('power_lamp', [lamp_lit(3, 'green', None)], None, (95, 19), 'overlay while transmitting', 'radar on')
    p.hit('gain', 14, 106, 24, 24)
    p.hit('sea', 42, 106, 24, 24)
    p.hit('range', 70, 106, 24, 24)
    p.hit('card', cx - RD_R, cy - RD_R, 2 * RD_R + 1, 2 * RD_R + 1)
    p.meta['reads'] = ('head-up PPI: heading flash straight up, two range rings, echoes as stepped phosphor blobs that '
                       'fade over a turn. The range is the range knob\'s pointer (six detents), never a number')
    p.meta['replaces'] = ('the band\'s radar housing (the word RADAR). The raised radar card (text bar, readout table, '
                          'smooth round echoes) is the dated, text-heavy piece: this is its period, wordless face')
    p.meta['period'] = 'a mid-1980s small-craft radar: round CRT, rubber viewing hood, green phosphor; amber at night'
    return p


# =============================================================================================
# 8. compass (wordless card)
# =============================================================================================
CP_C = (56, 72)
CP_R = 42           # bezel 48, well 43, card 42: the bowl fills the 112 px housing's face, as the gauges do


def compass_card(heading, night=False, dark=False, white=False):
    s = 2 * CP_R + 1
    c = Canvas(s, s)
    cx = cy = CP_R
    if white:   # the flush Ritchie-style card (compassRig.js LITEF), its numerals and letters left out
        face, maj, mnr, north, rose = LITEF['face'], LITEF['ink'], LITEF['dim'], LITEF['n'], LITEF['ring']
        if night:
            face, maj, mnr, north, rose = RED[1], RED[0], RED[0], RED[4], RED[0]
        if dark:
            face, maj, mnr, north, rose = WHT[0], GRAPH[2], GRAPH[4], RED[1], WHT[1]
    else:
        face, maj, mnr, north, rose = RUBBER[1], CHR[5], CHR[3], RED[3], GRAPH[3]
        if night:
            face, maj, mnr, north, rose = RED[0], RED[4], RED[2], RED[5], RED[1]
        if dark:
            face, maj, mnr, north, rose = RUBBER[0], GRAPH[3], GRAPH[2], RED[1], GRAPH[1]
    c.circle(cx, cy, CP_R, face)
    for k in range(72):
        b = k * 5 - heading
        dx, dy = dirv(b)
        if k % 18 == 0:
            L, w = 9, 2
        elif k % 9 == 0:
            L, w = 7, 2
        elif k % 2 == 0:
            # every 10 degrees: a 2x2 block on the rim, the same shape at every heading, so the ring does
            # not shimmer as the card turns (a one-pixel diagonal re-steps every frame). The two either
            # side of a 45 degree tick are left out: 5 degrees off it they touch it and make a cluster.
            if k % 9 in (1, 8):
                continue
            r = CP_R - 2.5
            c.rect(int(rsnap(cx - 0.5 + dx * r)), int(rsnap(cy - 0.5 + dy * r)), 2, 2, mnr)
            continue
        else:
            continue          # no 5 degree marks: at 32 px they would be single dots round the rim
        col = maj
        c.stroke(cx + dx * (CP_R - 1 - L), cy + dy * (CP_R - 1 - L), cx + dx * (CP_R - 1), cy + dy * (CP_R - 1), w, col)
    # the rose: three thin legs, and north as a whole red arrow from the middle. It stays inside the ticks and
    # clear of the lubber line, so it is one shape at every heading (out at the rim it ran into both and read
    # as a hook).
    def spot(b, along, across):
        (dx, dy), (px_, py_) = dirv(b), dirv(b + 90)
        return (cx + dx * along + px_ * across, cy + dy * along + py_ * across)
    for q in range(1, 4):
        b = q * 90 - heading
        c.poly([spot(b, 24, 0), spot(b, 0, 4), spot(b, -2, 0), spot(b, 0, -4)], rose)
    c.poly([spot(-heading, 0, -2), spot(-heading, 0, 2), spot(-heading, 14, 2), spot(-heading, 14, -2)], north)
    c.poly([spot(-heading, 30, 0), spot(-heading, 13, 8), spot(-heading, 13, -8)], north)
    c.circle(cx, cy, 3, mnr if not white else maj)
    # fixed: the lubber line at the top, drawn into every frame so it is always over the card
    # The ground round it is kept clear: a tick beside the line made a letter of the two (a J, a U).
    for y in range(1, 12):
        half = min(5, int(math.sqrt(CP_R * CP_R - (CP_R - y) * (CP_R - y))))
        c.rect(cx - half, y, 2 * half + 1, 1, face)
    for y in range(1, 10):
        half = 4 - (y - 1) // 2
        c.rect(cx - half, y, 2 * half + 1, 1, RED[3] if not night else RED[5])
    return c


def make_compass(white=False):
    key = 'compass_white' if white else 'compass'
    name = ('Compass, white Ritchie-style card without numerals (open boats: skiffs, RIBs, runabouts, sloops)' if white
            else 'Compass, black card, wordless (wheelhouses: Novi, Cape, sport fishers, draggers, ships)')
    p = Piece(key, name, 112)
    cx, cy = CP_C
    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        housing(cv, night)
        if white:   # gelcoat bezel, lit top half, as compassRig.js paintFlush
            cv.shaded_disc(cx, cy, 48, WHT, convex=True, ri=43, lo=0.0, hi=0.45 if night else 1.0)
            well = RED[1] if night else WHT[0]
        else:
            bezel(cv, cx, cy, 48, 43, night)
            well = RUBBER[1] if night else RUBBER[2]
        # the well the card floats in: one mid tone between bezel and card, never a near-black keyline
        cv.circle(cx, cy, 43, well)
        for k in range(4):
            dx, dy = dirv(45 + k * 90)
            screw(cv, int(rsnap(cx + dx * 45.5)), int(rsnap(cy + dy * 45.5)), 2)
    glint = WHT[5] if white else GRAPH[3]
    for s in ('day', 'off'):
        ov = p.overlay[s]
        ov.thick_line(cx - 25, cy - 23, cx - 16, cy - 32, 1, glint)
        ov.rect(cx - 29, cy - 18, 1, 2, glint)
    ov = p.overlay['broken']
    # a bubble in the fluid, top right (a dark rim and a bright catch-light, so it reads on either card),
    # and a cracked dome
    ov.ring(cx + 16, cy - 16, 6, 5, GRAPH[3])
    ov.px(cx + 13, cy - 19, CHR[5])
    ov.px(cx + 14, cy - 19, CHR[5])
    crack(ov, cx - 35, cy + 8, cx + 30, cy + 22, seed=360, colour=POP['crack'] if not white else GRAPH[3],
          shadow=RUBBER[0] if not white else WHT[1])
    n = 72
    p.part('card', [compass_card(k * 5, white=white) for k in range(n)],
           [compass_card(k * 5, night=True, white=white) for k in range(n)],
           (cx - CP_R, cy - CP_R), 'frame strip: frame = round(heading / 5) % 72. The card is drawn at each heading '
           'on the grid (not a rotated raster); the red lubber line is in every frame', 'heading 0..359 (IActiveBoatService)',
           off_frames='use the night row with the dark card: rows are day, night; the off (unlit at night) card is the '
           'third sheet', procedural={'card_radius': CP_R})
    dark = [compass_card(k * 5, dark=True, white=white) for k in range(n)]
    p.part('card_unlit', dark, None, (cx - CP_R, cy - CP_R), 'as card, for the off state (no panel light at night)',
           'heading')
    p.meta['replaces'] = (('the flush Ritchie card, whose 1 px numerals and letters break up at band size: same '
                           'white gelcoat and card colours, ticks and a filled north arrow instead of text') if white
                          else 'the band compass piece\'s blank plate (HelmBandPieceKind.Compass draws no compass)')
    # the owner's ruling of 12-05: the white card on open boats, the black card in wheelhouses
    p.meta['carried_by'] = ('the open boats: the console and twin skiffs and RIBs, the runabouts and the sloops'
                            if white else 'the wheelhouses: the Novi lobster boats, the Cape Islander, the sport '
                            'fishers\' lower helm, the draggers and the ships\' bridge')
    p.meta['reads'] = 'the heading is the card under the red lubber line: the red arrow from the middle is north, long ticks the cardinals'
    return p


# =============================================================================================
# 9. autopilot control head
# =============================================================================================
AP_KNOB = (40, 92)


def ap_knob(ang, night):
    c = Canvas(47, 47)
    knob(c, 23, 23, 17, ang, night, ramp=RUBBER)
    return c


def rudder_needle(t, night):
    c = Canvas(84, 32)
    ox, oy = 42, 34
    a = t * 60.0
    dx, dy = dirv(a)
    c.stroke(ox, oy, ox + dx * 30, oy + dy * 30, 3, AMB[8] if night else CHR[5])   # 3 wide, as the gauges' needles
    return c


def make_autopilot():
    p = Piece('autopilot', 'Autopilot control head (course knob, mode lamp, mode lever, rudder angle)', 112)
    kx, ky = AP_KNOB
    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        housing(cv, night)
        case(cv, 7, 11, 98, 122, 4, night)
        # rudder angle window (top): port half red with triangle marks, starboard half green with square marks
        recess(cv, 14, 15, 84, 32, 2, RUBBER[1] if not night else AMB[0], night=night)
        ox, oy = 56, 49
        cv.annulus_arc(ox, oy, 30, 28, -60, -1, RED[3] if not night else RED[4])
        cv.annulus_arc(ox, oy, 30, 28, 1, 60, GREEN[2] if not night else GREEN[3])
        for k in range(-3, 4):
            a = k * 20
            dx, dy = dirv(a)
            col = CHR[5] if not night else AMB[7]
            if k == 0:
                cv.stroke(ox + dx * 22, oy + dy * 22, ox + dx * 30, oy + dy * 30, 2, col)
            elif k < 0:
                tx, ty = ox + dx * 25, oy + dy * 25
                cv.poly([(tx - 2, ty + 2), (tx + 2, ty + 2), (tx, ty - 2)], col)
            else:
                tx, ty = int(rsnap(ox + dx * 25)), int(rsnap(oy + dy * 25))
                cv.rect(tx - 1, ty - 1, 3, 3, col)
        # course knob skirt: 36 ticks, the knob itself is a part
        cv.circle(kx, ky, 27, GRAPH[1] if not night else RUBBER[1])
        for k in range(36):
            dx, dy = dirv(k * 10)
            L = 4 if k % 9 == 0 else 2
            cv.thick_line(kx + dx * (26 - L), ky + dy * (26 - L), kx + dx * 25, ky + dy * 25, 1,
                          (CHR[5] if k % 9 == 0 else CHR[3]) if not night else (AMB[7] if k % 9 == 0 else AMB[4]))
        # mode lamp and the mode lever's gate
        lamp_unlit(cv, 88, 66, 8, 'green', 'auto')
        cv.rrect(80, 84, 16, 34, 3, GRAPH[1] if not night else RUBBER[1])
        cv.rect(87, 88, 2, 26, RUBBER[1] if not night else RUBBER[0])
        cv.rect(75, 89, 2, 2, CHR[4] if not night else AMB[6])        # gate mark: up = auto
        cv.rect(75, 111, 2, 2, CHR[3] if not night else AMB[4])       # down = standby
        screw(cv, 12, 128)
        screw(cv, 100, 128)
    # overlays
    p.overlay['day'].thick_line(18, 18, 30, 18, 1, GRAPH[3])
    ov = p.overlay['broken']
    crack(ov, 16, 20, 96, 44, seed=2001, shadow=RUBBER[0])
    p.overlay['broken'].blit(rudder_needle(0.8, False), 14, 15)  # stuck hard over
    # parts
    p.part('course_knob', [ap_knob(k * 10, False) for k in range(36)], [ap_knob(k * 10, True) for k in range(36)],
           (kx - 23, ky - 23), 'frame = round(set_heading / 10) % 36; the knob is drawn at each angle (pointer and '
           'knurls turn, the light stays)', 'the set course (heading-hold target)')
    rn = 15
    p.part('rudder_needle', [rudder_needle(-1 + 2 * k / (rn - 1), False) for k in range(rn)],
           [rudder_needle(-1 + 2 * k / (rn - 1), True) for k in range(rn)], (14, 15),
           'frame = round((rudder01 + 1) / 2 * 14), rudder01 = rudder angle / max (-1 port .. +1 starboard)',
           'the rudder angle (BoatController steer)')
    lev = []
    for up in (True, False):
        c = Canvas(14, 32)
        y = 2 if up else 16
        c.rect(6, 12 if up else 12, 2, 8, CHR[2])
        c.shaded_disc(7, y + 6, 5, CHR, convex=True, lo=0.2, hi=1.0)
        lev.append(c)
    p.part('mode_lever', lev, None, (81, 85), 'frame 0 = up (auto), frame 1 = down (standby)', 'autopilot engaged')
    p.part('mode_lamp', [lamp_lit(8, 'green', 'auto'), lamp_lit(8, 'amber', 'auto')], None, (80, 58),
           'frame 0 steady while holding; frame 1 pulsing (shared blink phase) while suspended or warning; none when '
           'off. A hand-back is off plus the chime', 'AutopilotStateChanged and the slice-2 status seam')
    p.hit('knob', kx - 24, ky - 24, 48, 48)
    p.hit('mode', 76, 84, 24, 34)
    p.meta['reads'] = ('set course by the knob\'s pointer against its skirt ticks; mode by the lever (up = auto) and the '
                       'lamp (steady green = holding, pulsing amber = warning); the rudder by the needle, port half red '
                       'with triangle marks, starboard half green with square marks')
    p.meta['carried_by'] = ('every hull without an outboard, as the paid add-on (instrument.autopilot, 6000, '
                            'AutopilotOffered); not on outboard hulls')
    p.meta['period'] = 'a 1980s hydraulic autopilot head: one big course knob, a lamp and a lever'
    return p


# =============================================================================================
# 10. VHF radiotelephone
# =============================================================================================
VHF_CH = (78, 44)


def ch_knob(k, night):
    c = Canvas(31, 31)
    knob(c, 15, 15, 13, -150 + k * (300.0 / 11), night)
    return c


def mic(on_hook, night):
    c = Canvas(20, 38)
    if on_hook:
        c.rrect(4, 2, 12, 22, 4, RUBBER[3] if not night else RUBBER[2])
        c.rect(5, 4, 2, 15, RUBBER[4] if not night else RUBBER[3])
        for k in range(2):
            c.rect(8, 6 + k * 5, 5, 2, RUBBER[1])
        c.rect(15, 9, 2, 6, RUBBER[2])
        y0 = 25
    else:
        y0 = 4
    # the coiled cord hangs from the mic (or from the radio's foot when the mic is lifted)
    for y in range(y0, 36, 3):
        c.thick_line(5, y, 14, y + 2, 1, RUBBER[2] if not night else RUBBER[1])
    return c


def make_vhf():
    p = Piece('vhf', 'VHF radiotelephone (rotary channel set, wordless)', 112)
    cx, cy = VHF_CH
    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        housing(cv, night)
        case(cv, 7, 11, 98, 84, 4, night, ramp=RUBBER)
        # speaker grille
        recess(cv, 14, 18, 34, 46, 2, RUBBER[1], night=night, ramp=RUBBER)
        for k in range(10):
            cv.rect(16, 21 + k * 4, 30, 2, RUBBER[0])
        icon(cv, 'speaker', 31, 74, CHR[3] if not night else AMB[5], centre=True)
        # channel detents: 12 dots round the big knob, the calling channel as a ring
        for k in range(12):
            a = -150 + k * (300.0 / 11)
            dx, dy = dirv(a)
            if k == 9:
                icon(cv, 'sixteen', int(rsnap(cx + dx * 19)), int(rsnap(cy + dy * 19)), RED[3] if not night else RED[4],
                     centre=True)
            else:
                tx, ty = int(rsnap(cx + dx * 18)), int(rsnap(cy + dy * 18))
                cv.rect(tx - 1, ty - 1, 2, 2, CHR[4] if not night else AMB[6])
        # tx and rx lamps
        lamp_unlit(cv, 58, 82, 3, 'red', None)
        lamp_unlit(cv, 70, 82, 3, 'green', None)
        # volume and squelch knobs, power lamp
        knob(cv, 88, 82, 6, 30, night)
        lamp_unlit(cv, 96, 20, 3, 'amber', None)
        # the hook and the mic's hanging place beneath the set
        cv.rrect(20, 98, 10, 6, 2, CHR[1])
        cv.rect(24, 96, 2, 3, CHR[2])
    p.overlay['day'].thick_line(16, 20, 26, 20, 1, RUBBER[3])
    ov = p.overlay['broken']
    crack(ov, 14, 30, 100, 80, seed=156, colour=GRAPH[4], shadow=RUBBER[0])
    ov.rect(18, 118, 4, 1, RUBBER[0])           # the cord hanging cut, its copper showing
    ov.rect(22, 118, 2, 1, BRASS[3])
    p.part('channel_knob', [ch_knob(k, False) for k in range(12)], [ch_knob(k, True) for k in range(12)],
           (cx - 15, cy - 15), 'frame = channel detent 0..11; detent 9 is the calling and distress channel (the red ring)',
           'the set channel (no radio model yet)')
    p.part('mic', [mic(True, False), mic(False, False)], [mic(True, True), mic(False, True)], (15, 96),
           'frame 0 = on its hook, frame 1 = lifted (in hand)', 'talking')
    p.part('lamps', [lamp_lit(3, 'red', None), lamp_lit(3, 'green', None), lamp_lit(3, 'amber', None)], None, (0, 0),
           'overlays: 0 transmit at (55,79), 1 receiving at (67,79), 2 power at (93,17)', 'radio state',
           at_each=[[55, 79], [67, 79], [93, 17]])
    p.hit('channel', cx - 18, cy - 18, 36, 36)
    p.hit('volume', 76, 70, 24, 24)
    p.hit('mic', 14, 96, 24, 38)
    p.meta['reads'] = ('the channel is the big knob\'s pointer against twelve detents (the red ring is the calling '
                       'channel); red lamp = transmitting, green = a station on the air; the mic on or off its hook')
    p.meta['period'] = 'a crystal-set 12-channel VHF of the late 1970s and 80s, still bolted into workboats in the 90s'
    p.meta['source_note'] = 'there is no radio model in Core; the piece is drawn for when one is chartered (helms-pass §2.2: P3)'
    return p


# =============================================================================================
# 11. hauler and trawl winch controls
# =============================================================================================
# The pot hauler's valve handle, redrawn (round 2): the handle comes straight out of the valve block
# toward the skipper and swings up (pay out) or down (haul) about its boss, so face-on its ball rides up
# and down while the shaft shows foreshortened between boss and ball. Drawn at nine angles with the
# lever's light, no keyline: up, the eye sees the shaft's shaded underside; down, its lit top.
HV_W, HV_H = 28, 104         # the handle cell (the lever column), at (lx - 14, 22) in the piece
HV_BX, HV_BY = 14, 50        # the boss in the cell (piece 32, 72)
HV_L, HV_R, HV_SR = 44.0, 8.0, 3.0      # boss to ball centre, ball radius, shaft radius
HV_SWING, HV_CAMD, HV_N = 32.0, 300.0, 9


def handle_at(sig):
    """Screen position of the ball centre and its perspective scale for drive sig (-1 haul .. +1 pay out)."""
    e = math.radians(sig * HV_SWING)
    k = HV_CAMD / (HV_CAMD - HV_L * math.cos(e))
    return HV_BX, HV_BY - HV_L * math.sin(e) * k, k


def handle_frame(sig, night):
    c = Canvas(HV_W, HV_H)
    bx, by, k = handle_at(sig)
    # the shaft: three flat strips across its width, lit left, mid, shaded right; its tone steps with
    # which face the eye sees (the lit top when the handle points down, the underside when up)
    base = 2 if sig > 0.5 else 3 if sig > -0.5 else 4
    if night:
        base -= 1
    tones = [CHR[base + 1], CHR[base], CHR[max(1, base - 1)]]     # never the near-black step: no keyline
    y0, y1 = HV_BY, int(rsnap(by))
    if abs(y1 - y0) >= 2:
        lo, hi = min(y0, y1), max(y0, y1)
        for y in range(lo, hi + 1):
            t = (y - y0) / (y1 - y0)
            w = int(rsnap(2 * HV_SR * (1 + (k - 1) * t)))
            w = max(6, w - w % 3)
            x0 = bx - w // 2
            sw = w // 3
            for i, col in enumerate(tones):
                c.rect(x0 + i * sw, y, sw, 1, col)
    c.shaded_disc(bx, int(rsnap(by)), int(rsnap(HV_R * k)), RED, convex=True, lo=0.2, hi=0.75 if night else 1.0)
    return c


def oil_leak(ov, x, y0, y1, pool_x0, pool_w):
    """A hydraulic leak: a run two pixels wide down from a fitting, a sheen beside it, a pool. Dark amber,
    never near-black, and no single pixel."""
    ov.rect(x, y0, 2, y1 - y0, BRASS[0])
    ov.rect(x - 2, y0 + 6, 2, (y1 - y0) // 3, BRASS[1])
    ov.rect(x, y1 + 4, 2, 2, BRASS[0])
    ov.rect(pool_x0, 128, pool_w, 2, BRASS[0])
    ov.rect(pool_x0 + 2, 128, 4, 2, BRASS[1])


def make_hauler(twin=False):
    key = 'winch' if twin else 'hauler'
    w = 112 if twin else 88
    p = Piece(key, 'Trawl winch control (port and starboard warps)' if twin else 'Pot hauler control (hydraulic valve)', w)
    gx = w - 26
    g = Gauge(gx, 36, 18, -120, 120, majors=4, minors=1, zones=((0.85, 1.0, 'red'),), thick_ends=(0.0,), frames=21,
              tail=3)
    levers = [26, 54] if twin else [32]
    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        housing(cv, night)
        # each valve: a cast block on the panel (its hoses run behind the panel), a rubber boot round the
        # boss the handle swings on. The winch has one per warp, in the hauler's hand
        for lx in levers:
            case(cv, lx - 13, 52, 26, 40, 3, night, ramp=STEEL)
            for sx, sy in ((lx - 9, 56), (lx + 9, 56), (lx - 9, 88), (lx + 9, 88)):
                screw(cv, sx, sy, 2, STEEL)
            cv.shaded_disc(lx, 72, 9, RUBBER, convex=True, lo=0.25, hi=0.8 if not night else 0.6)
            cv.shaded_disc(lx, 72, 5, STEEL, convex=True, lo=0.2, hi=0.9 if not night else 0.65)
            icon(cv, 'up', lx, 27, CHR[4] if not night else AMB[6], centre=True)
            icon(cv, 'down', lx, 120, CHR[4] if not night else AMB[6], centre=True)
        if twin:
            cv.circle(26, 132, 2, RED[3])
            cv.circle(54, 132, 2, GREEN[2])
        g.face(cv, night, dead=s in ('off', 'broken'))
        lamp_unlit(cv, gx, 76, 8, 'amber', 'winch' if twin else 'hauler')
        icon(cv, 'oil', gx, 100, CHR[3] if not night else AMB[5], centre=True)
    g.glint(p.overlay['day'], False)
    ov = p.overlay['broken']
    lx0 = levers[0]                          # a hydraulic leak: one wet run down the block, a drip, a pool
    if twin:
        oil_leak(ov, lx0 + 7, 60, 116, lx0 + 1, 13)
    else:
        oil_leak(ov, lx0 + 7, 92, 118, lx0 + 1, 13)        # from under the block
    crack(ov, gx - 14, 30, gx + 12, 46, seed=3, shadow=GRAPH[2], branches=1)
    sigs = [-1 + 2 * j / (HV_N - 1) for j in range(HV_N)]
    for i, lx in enumerate(levers):
        name = ('lever_port' if i == 0 else 'lever_stbd') if twin else 'lever'
        p.part(name, [handle_frame(v, False) for v in sigs], [handle_frame(v, True) for v in sigs],
               (lx - HV_BX, 22), 'frame = round((drive + 1) / 2 * 8): 0 = handle down (haul), 4 = level (stop), '
               '8 = handle up (pay out). The handle comes out of the valve toward the skipper and is drawn at each '
               'angle; the in-between frames are its travel from one detent to the next',
               ('the warp winch drive, ' + ('port' if i == 0 else 'starboard') + ' (-1 haul .. +1 pay out)') if twin
               else 'hauler drive (-1/0/1)')
        p.hit(name, lx - 14, 22, 28, 104)
    s_, at = g.needle_cell()
    p.part('needle', [g.needle(k / (g.frames - 1), False) for k in range(g.frames)],
           [g.needle(k / (g.frames - 1), True) for k in range(g.frames)], at,
           'frame strip: frame = round(load01 * 20)', 'hydraulic pressure (the load on the line)', pivot=[g.face_r, g.face_r])
    p.part('pto_lamp', [lamp_lit(8, 'amber', 'winch' if twin else 'hauler')], None, (gx - 8, 68),
           'overlay while the hydraulic pump is engaged', 'PTO engaged')
    p.meta['reads'] = (('one handle per warp, in the hauler\'s hand: the ball up = pay out, level over the boss = '
                        'stop, down = haul; the chevrons say which way is which; the gauge is the strain on the line, '
                        'the amber lamp the pump engaged') if twin else
                       ('the handle\'s ball up = pay out, level over the boss = stop, down = haul; the chevrons say '
                        'which way is which; the gauge is the strain on the line, the amber lamp the pump engaged'))
    p.meta['carried_by'] = ('the draggers and stern trawlers (trawl warps)' if twin else
                            'boats that haul pots: the Novi lobster boats, and the Cape Islander in place of its radar '
                            'once a hauler can be driven (the owner\'s ruling of 12-05)')
    p.meta['replaces'] = 'the first pass\'s slot lever' + ('s' if twin else '') + ', which read as a slider'
    p.meta['source_note'] = 'the haul itself is a deck station (fishing-methods.md); this is its helm-side control'
    return p


# =============================================================================================
# 12. drive: twin levers, telegraph
# =============================================================================================
def short_lever(drive, night):
    """A binnacle lever seen from the helm, drawn at its throw: the knob rides up (ahead) or down (astern),
    the shaft foreshortens. Chrome shaft and a black knob, like LeverRig 'chrome'."""
    c = Canvas(40, 112)
    base_y = 104
    ky = int(rsnap(58 - drive * 40))
    sx = 20
    top = ky + 6
    c.rect(sx - 3, top, 6, base_y - top, CHR[2] if not night else CHR[1])
    c.rect(sx - 3, top, 2, base_y - top, CHR[4] if not night else CHR[3])
    c.rect(sx + 2, top, 1, base_y - top, CHR[1])
    c.shaded_disc(sx, ky, 10, RUBBER, convex=True, lo=0.25, hi=1.0 if not night else 0.8)
    c.px(sx - 4, ky - 5, RUBBER[4] if not night else RUBBER[3])
    c.px(sx - 3, ky - 5, RUBBER[4] if not night else RUBBER[3])
    return c


def gear_symbol(c, x, y, sym, col):
    """The small gear-lamp symbols (10x12 lens): up triangle, bar, down triangle."""
    if sym == 'stop':
        c.rect(x + 2, y + 5, 6, 2, col)
    elif sym == 'up':
        c.poly([(x + 5, y + 2), (x + 9, y + 9), (x + 1, y + 9)], col)
    else:
        c.poly([(x + 1, y + 3), (x + 9, y + 3), (x + 5, y + 10)], col)


def make_twin_levers():
    p = Piece('twin_levers', 'Twin binnacle levers (two engines), with gear lamps', 120)
    xs = [10, 64]
    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        housing(cv, night)
        case(cv, 8, 112, 104, 22, 4, night, ramp=CHR if not night else GRAPH)
        for lx in xs:
            cv.rect(lx + 16, 16, 8, 100, RUBBER[1])
            cv.rect(lx + 24, 16, 1, 100, GRAPH[4] if not night else GRAPH[3])   # the slot's lit far lip
            for k, (sym, fam) in enumerate((('up', 'green'), ('stop', 'amber'), ('down', 'red'))):
                y = 30 + k * 28
                off, so, gl, *_ = LAMP[fam]
                cv.rrect(lx + 30, y, 12, 14, 2, off)
                gear_symbol(cv, lx + 31, y + 1, sym, so)
        cv.circle(18, 126, 2, RED[3])
        cv.circle(72 + 30, 126, 2, GREEN[2])
    crack(p.overlay['broken'], 20, 40, 100, 90, seed=11, colour=GRAPH[4], shadow=RUBBER[0])
    n = 9
    for i, lx in enumerate(xs):
        nm = 'lever_port' if i == 0 else 'lever_stbd'
        p.part(nm, [short_lever(-1 + 2 * k / (n - 1), False) for k in range(n)],
               [short_lever(-1 + 2 * k / (n - 1), True) for k in range(n)], (lx, 4),
               'frame = round((drive + 1) / 2 * 8): 0 full astern, 4 neutral, 8 full ahead (LeverRig\'s nine-step strip)',
               ('port' if i == 0 else 'starboard') + ' engine drive -1..+1')
        p.hit(nm, lx + 6, 10, 28, 100)
    lit = []
    for sym, fam in (('up', 'green'), ('stop', 'amber'), ('down', 'red')):
        c = Canvas(10, 12)
        _, _, _, on, so, gl = LAMP[fam]
        c.rect(0, 0, 10, 12, on)
        gear_symbol(c, 0, 0, sym, so)
        lit.append(c)
    p.part('gear_lamp', lit, None, (0, 0), 'overlay: frame 0 ahead at y 31, 1 neutral at y 59, 2 astern at y 87, at x '
           '41 (port) or 95 (starboard)', 'gear per engine', frame_y=[31, 59, 87], frame_x=[41, 95])
    p.meta['reads'] = 'two levers, port left (red dot) and starboard right (green dot); each one\'s lit lamp shows its gear by place and symbol'
    p.meta['carried_by'] = 'twin-engine hulls: sport_skiff_twin, zodiac_hurricane, the sport fishers, motor_yacht_84'
    return p


def make_telegraph():
    p = Piece('telegraph', 'Engine order telegraph (bridge)', 88)
    det_y = [24 + i * 15 for i in range(7)]
    orders = [('up', 3, 'green'), ('up', 2, 'green'), ('up', 1, 'green'), ('stop', 1, 'white'),
              ('down', 1, 'red'), ('down', 2, 'red'), ('down', 3, 'red')]

    def chevrons(c, x, y, sym, n, col):
        for k in range(n):
            xx = x + 2 + k * 6
            if sym == 'up':
                c.poly([(xx + 2.5, y + 2), (xx + 5, y + 7), (xx, y + 7)], col)
            elif sym == 'down':
                c.poly([(xx, y + 3), (xx + 5, y + 3), (xx + 2.5, y + 8)], col)
            else:
                c.rect(x + 4, y + 4, 12, 3, col)

    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        housing(cv, night)
        case(cv, 7, 11, 74, 122, 4, night)
        cv.rect(40, 18, 8, 108, RUBBER[1])
        cv.rect(48, 18, 1, 108, GRAPH[4] if not night else GRAPH[3])     # the slot's lit far lip
        for y, (sym, n, fam) in zip(det_y, orders):
            for x in (14, 54):
                off, so, gl, *_ = LAMP[fam]
                cv.rect(x, y - 5, 20, 11, off)
                chevrons(cv, x, y - 5, sym, n, so)
            cv.rect(36, y, 3, 1, CHR[3] if not night else AMB[5])
    crack(p.overlay['broken'], 14, 30, 74, 110, seed=60, colour=GRAPH[4], shadow=RUBBER[0])
    handles = []
    handles_n = []
    for y in det_y:
        for night, out in ((False, handles), (True, handles_n)):
            c = Canvas(20, H)
            c.rrect(0, y - 6, 20, 12, 3, BRASS[2] if not night else BRASS[1])
            c.rect(19, y - 3, 1, 6, BRASS[1] if not night else BRASS[0])
            c.rect(2, y - 5, 16, 2, BRASS[4] if not night else BRASS[2])
            c.rect(2, y + 3, 16, 1, BRASS[1] if not night else BRASS[0])
            out.append(c)
    p.part('handle', handles, handles_n, (34, 0), 'frame = order 0..6 (0 full ahead .. 3 stop .. 6 full astern)',
           'the ordered speed (drive mapped to seven detents)')
    lit = []
    for sym, n, fam in orders:
        c = Canvas(18, 9)
        _, _, _, on, so, gl = LAMP[fam]
        c.rect(0, 0, 18, 9, on)
        chevrons(c, -1, -1, sym, n, so)
        lit.append(c)
    p.part('order_lamp', lit, None, (0, 0), 'overlay: frame = order, at (15, det_y[order] - 4) for the order and at '
           '(55, det_y - 4) for the engine room\'s answer (blinks until it matches)', 'order and answer',
           det_y=det_y, x_order=15, x_answer=55)
    p.hit('handle', 32, 16, 24, 112)
    p.meta['reads'] = ('the handle\'s place on the slot is the order; the lit window beside it says the same with '
                       'chevrons (one, two, three up for ahead, a bar for stop, down for astern); the answer column '
                       'blinks until the engine room matches')
    p.meta['carried_by'] = 'the ship\'s bridge: coastal_packet, tanker, expedition_yacht_120'
    return p


# =============================================================================================
# 13. portable fuel tank (the tiller hulls) and the heavier punt tiller
# =============================================================================================
def tank_needle(t, night):
    c = Canvas(21, 21)
    a = -60 + 120 * t
    dx, dy = dirv(a)
    c.stroke(10, 13, 10 + dx * 9, 13 + dy * 9, 3, POP['lum'] if night else RUBBER[0])   # 3 wide, as the gauges' needles
    c.circle(10, 13, 1, RUBBER[0])
    return c


def ellipse(cv, cx, cy, a, b, col):
    for y in range(-b, b + 1):
        for x in range(-a, a + 1):
            if (x / (a + 0.5)) ** 2 + (y / (b + 0.5)) ** 2 <= 1.0:
                cv.px(cx + x, cy + y, col)


def make_portable_tank():
    p = Piece('portable_tank', 'Portable outboard fuel tank (gauge in the cap)', 112, card=True)
    gx, gy = 40, 44
    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        k = 1 if night else 0
        # the tank body: rounded, ribbed, lit from the upper left, sitting on the boards
        lit_c, mid_c = TANK[max(0, 3 - k)], TANK[max(0, 2 - k)]
        cv.rrect(14, 52, 86, 80, 10, lit_c)
        below = np.all(cv.a[59:132, 14:100, :3] == np.array(lit_c, dtype=np.uint8), axis=2)
        cv.a[59:132, 14:100, :3][below] = mid_c          # the lit top band, then the body, one outline shape
        cv.rect(99, 62, 1, 60, TANK[max(0, 1 - k)])      # shade side, straight between the corners
        cv.rect(19, 54, 40, 2, TANK[max(0, 5 - k)])
        cv.rect(16, 64, 2, 52, TANK[max(0, 4 - k)])
        for y in (78, 96, 114):
            cv.rect(20, y, 74, 1, TANK[max(0, 1 - k)])
            cv.rect(20, y + 1, 74, 1, TANK[max(0, 4 - k)])
        cv.rect(16, 126, 82, 4, TANK[0])
        # the filler cap with its gauge (a little dial behind a window)
        cv.shaded_disc(gx, gy, 15, RUBBER, convex=True, lo=0.25, hi=0.95 if not night else 0.7)
        cv.circle(gx, gy + 3, 9, POP['foam'] if not night else GRAPH[2])
        for i in range(5):
            dx, dy = dirv(-60 + i * 30)
            col = RED[3] if i == 0 else (RUBBER[1] if i % 2 == 0 else GRAPH[3])   # empty end marked red
            cv.thick_line(gx + dx * 6.6, gy + 3 + dy * 6.6, gx + dx * 8.4, gy + 3 + dy * 8.4, 1, col)
        # the carry handle and the hose with its primer bulb
        cv.rrect(64, 40, 26, 16, 5, RUBBER[3] if not night else RUBBER[2])
        cv.rect(69, 55, 16, 1, RUBBER[2] if not night else RUBBER[1])
        cv.rect(89, 45, 1, 6, RUBBER[2] if not night else RUBBER[1])
        cv.rrect(70, 46, 14, 6, 2, TANK[max(0, 3 - k)])       # the tank's top seen through the handle
        if s != 'off':
            cv.circle(96, 60, 4, CHR[2] if not night else CHR[1])
            cv.rect(94, 58, 2, 1, CHR[4] if not night else CHR[2])
            cv.stroke(99, 62, 104, 70, 3, RUBBER[1])
            ellipse(cv, 104, 80, 4, 8, RUBBER[3] if not night else RUBBER[2])
            cv.rect(102, 75, 2, 7, RUBBER[4] if not night else RUBBER[3])
            cv.stroke(104, 89, 106, 112, 3, RUBBER[1])
            cv.stroke(106, 112, 109, 143, 3, RUBBER[1])
        else:   # disconnected: the hose lies loose on the boards
            cv.circle(96, 60, 4, CHR[1])
            cv.stroke(70, 136, 104, 132, 3, RUBBER[1])
            cv.circle(80, 135, 5, RUBBER[3])
    ov = p.overlay['broken']
    crack(ov, gx - 8, gy - 2, gx + 8, gy + 10, seed=6, colour=CHR[5], shadow=None, branches=1)
    ov.circle(30, 118, 6, TANK[1])         # a dent
    ov.circle(29, 117, 4, TANK[2])
    ov.rect(97, 64, 1, 9, POP['yellow'])        # fuel weeping from the fitting down the tank's side
    ov.rect(98, 66, 1, 3, POP['yellow'])
    ov.rect(97, 76, 1, 2, POP['yellow'])
    n = 9
    p.part('needle', [tank_needle(k / (n - 1), False) for k in range(n)], [tank_needle(k / (n - 1), True) for k in range(n)],
           (gx - 10, gy - 10), 'frame = round(fuel01 * 8)', 'fuel 0..1 (TryReadFuel)', pivot=[10, 13])
    p.meta['reads'] = 'the needle in the cap window, red mark at empty; luminous needle at night (no backlight on a tank)'
    p.meta['states_note'] = 'off = the hose unplugged (no feed); broken = cracked window, a dent and a weeping fitting'
    p.meta['carried_by'] = 'dory_outboard, punt, punt_upgraded: beside the tiller card, at x1 (x2 at 4K)'
    return p


# The tillers keep TillerRig's masses (the outboard tiller card: 120x244, clamp pivot 60,214): the grip end
# cap, a twist grip with volume, the start/stop button, the trim rocker, the throttle band, the gear rocker
# (chevrons, no letters), the telltale pod, the ribbed boot on the arm, the kill switch and its cord, the
# clamp collar and the cowl. Each is drawn once, upright, at four times the size, then sampled at every lean
# (the point at each pixel's centre, turned back into the upright drawing), so each part keeps its flat tone
# and its edges step cleanly at the lean. Nothing is a rotated raster. The round parts take their light from
# the fixed key at each lean. The punt's tiller is the heavier one: a wider grip and arm, a steel ferrule,
# a bigger collar with two bolts and a bigger cowl.
TPY0 = 214                       # TillerRig's pivot y; the drawing's x is measured from its centre line (60)
TILLER_LEANS = [-45 + k * 11.25 for k in range(9)]
TSS = 4                          # the upright drawing is made at four times the size, then sampled
_TLW, _TLH, _TLPX, _TLPY = 176, 252, 88, 222      # the upright drawing's box, and the pivot in it
_TOW, _TOH, _TOPX, _TOPY = 400, 270, 200, 232      # the box each lean is sampled into, and the pivot in it
THROTTLE_SEGS = 8

TILLERS = {
    'dory': dict(grip=(24, 32, 154, 16), cap=(20, 18, 16, 7), button=(50, 10), trim=(-21, 66, 10, 26),
                 band=(11, 60, 10, 90), rocker=(-13, 84, 22, 34), pod=(21, 150, 15), lamps=(-10, 1),
                 arm=(14, 162, 196), ferrule=None, ribs=(172, 192, 5), kill=(-26, 170, 17, 15, 4),
                 collar=(15, 189, 16), bolts=(0,), cowl=(30, 200, 32, 12), vents=1),
    'punt': dict(grip=(29, 28, 156, 19), cap=(25, 14, 18, 8), button=(48, 12), trim=(-26, 64, 12, 30),
                 band=(13, 58, 12, 94), rocker=(-14, 86, 26, 38), pod=(27, 152, 16), lamps=(-14, -3, 8),
                 arm=(19, 164, 196), ferrule=(164, 7), ribs=(176, 192, 5), kill=(-34, 172, 19, 17, 5),
                 collar=(21, 186, 20), bolts=(-9, 9), cowl=(40, 196, 42, 15), vents=2),
}


def _tl_seg_colour(j):
    return GREEN[3] if j < 5 else AMB[5] if j < 7 else RED[3]


class _Upright:
    """The tiller drawn upright at TSS times the size; x is measured from the centre line, y is TillerRig's."""

    def __init__(self, lean):
        self.c = Canvas(_TLW * TSS, _TLH * TSS)
        a = math.radians(lean)
        self.ca, self.sa = math.cos(a), math.sin(a)

    def _x(self, u):
        return snap((u + _TLPX) * TSS)

    def _y(self, y):
        return snap((y - TPY0 + _TLPY) * TSS)

    def rr(self, u, y, w, h, r, col):
        self.c.rrect(self._x(u), self._y(y), w * TSS, h * TSS, r * TSS, col)

    def disc(self, u, y, r, col):
        self.c.circle(self._x(u), self._y(y), int(rsnap(r * TSS)), col)

    def poly(self, pts, col):
        self.c.poly([(self._x(u), self._y(y)) for u, y in pts], col)

    def stroke(self, pts, w, col):
        for (u0, y0), (u1, y1) in zip(pts, pts[1:]):
            self.c.stroke(self._x(u0), self._y(y0), self._x(u1), self._y(y1), w * TSS, col)

    def off(self, dx, dy):
        """A screen-space offset (the key light's side) in the upright drawing at this lean."""
        return dx * self.ca + dy * self.sa, -dx * self.sa + dy * self.ca

    def cylinder(self, u0, y0, w, h, r, ramp, lo=1, ribs=None):
        """A round part along the tiller's axis, lit from the fixed key at this lean: each column of the
        upright drawing takes one step of the ramp (bands two pixels wide or more once sampled)."""
        hw = w / 2.0
        for col in range(w * TSS):
            uu = (col + 0.5) / TSS                      # 0..w across the part
            s = (uu - hw) / hw
            nz = math.sqrt(max(0.0, 1 - s * s))
            b = s * self.ca * _LX + s * self.sa * _LY + nz * _LZ
            t = min(1.0, max(0.0, (b + 0.30) / 1.55))
            k = max(lo, min(len(ramp) - 1, int(snap(t * len(ramp)))))
            # the rounded ends: the inset of this column at radius r
            d = min(uu, w - uu)
            ins = r - math.sqrt(max(0.0, r * r - (r - d) ** 2)) if d < r else 0.0
            ya, yb = y0 + ins, y0 + h - ins
            X = self._x(u0) + col
            self.c.rect(X, int(rsnap(self._y(ya))), 1, int(rsnap(self._y(yb))) - int(rsnap(self._y(ya))), ramp[k])
            for (r0, r1) in (ribs or ()):
                ra, rb = max(r0, ya), min(r1, yb)
                if rb > ra:
                    self.c.rect(X, int(rsnap(self._y(ra))), 1, int(rsnap(self._y(rb))) - int(rsnap(self._y(ra))),
                                ramp[max(0, k - 1)])


def _tiller_upright(kind, lean, night, broken=False, lit_segs=0, lamps_lit=False):
    T = TILLERS[kind]
    U = _Upright(lean)
    n = 1 if night else 0
    # at night the metal drops a step; the rubber grip keeps its tones, so the handle still reads first
    G = [GRAPH[max(0, i - n)] for i in range(len(GRAPH))]
    R = list(RUBBER_W)
    S = [STEEL[max(0, i - n)] for i in range(len(STEEL))]

    # the cowl: the powerhead the tiller swings, with its vent band(s) and lip
    cw, cy, ch, cr = T['cowl']
    U.rr(-cw, cy, 2 * cw, ch, cr, G[2])
    for v in range(T['vents']):
        vy = cy + 3 + v * 11
        U.rr(-cw + 4, vy, 2 * cw - 8, 8, 4, G[3])
        for i in range(-(cw // 12), cw // 12):
            U.rr(i * 12 + 3, vy + 3, 7, 3, 1, G[1])
    U.rr(-cw + 6, cy + ch - 5, 2 * cw - 12, 3, 1, G[1])
    # the clamp collar and swivel bracket on the steering axis
    hw, coy, coh = T['collar']
    U.rr(-hw, coy, 2 * hw, coh, 4, G[4])
    U.rr(-hw - 2, coy + 2, 4, coh - 4, 1, G[3])
    U.rr(hw - 2, coy + 2, 4, coh - 4, 1, G[3])
    U.rr(-hw + 3, coy + 1, 2 * hw - 6, 3, 1, G[5])
    for bu in T['bolts']:
        U.disc(bu, coy + coh // 2 + 1, 4, G[5])
        U.disc(bu, coy + coh // 2 + 1, 2, G[2])
    # the arm, with a ribbed rubber boot (and on the punt a steel ferrule where it meets the grip)
    aw, ay0, ay1 = T['arm']
    r0, r1, rs = T['ribs']
    U.cylinder(-aw, ay0, 2 * aw, ay1 - ay0, min(9, aw), G, lo=1,
               ribs=[(y, y + 2) for y in range(r0, r1, rs)])
    if T['ferrule']:
        fy, fh = T['ferrule']
        U.cylinder(-aw - 1, fy, 2 * aw + 2, fh, 2, S, lo=1)
    # the kill switch on the arm's left, its red button, and the cord coiled down to the collar
    ku, ky, kw, kh, kr = T['kill']
    U.rr(ku, ky, kw, kh, 3, G[2])
    U.rr(ku + 2, ky + 1, kw - 4, 3, 1, G[3])
    bx, by = ku + kw // 2, ky + kh // 2 + 1
    U.disc(bx, by, kr, RED[2] if not night else RED[1])
    ox, oy = U.off(-1.2, -1.2)
    U.disc(bx + ox, by + oy, max(2, kr - 2), RED[3] if not night else RED[2])
    cord_top = ky + kh
    U.stroke([(bx, cord_top), (bx - 5, cord_top + 4), (bx + 1, cord_top + 8), (bx - 5, cord_top + 12),
              (ku + 3, coy + coh - 2)], 2, RED[1] if not night else RED[0])
    U.disc(ku + 3, coy + coh - 2, 3, RED[1] if not night else RED[0])
    # the telltale pod at the foot of the grip
    pw, py, ph = T['pod']
    U.rr(-pw, py, 2 * pw, ph, 4, G[1])
    U.rr(-pw + 1, py + 1, 2 * pw - 2, 2, 1, G[3])
    lamp_us = T['lamps']
    lamp_cols = [GREEN[3], POP['teal'], GREEN[3]]
    for i, lu in enumerate(lamp_us):
        U.disc(lu, py + ph // 2 + 1, 3, lamp_cols[i] if lamps_lit else G[0])
    # the twist grip: rubber with volume, ribbed where the hand sits
    gw, gy0, gy1, gr = T['grip']
    U.cylinder(-gw, gy0, 2 * gw, gy1 - gy0, gr, R, lo=1,
               ribs=[(y, y + 2) for y in range(gy1 - 30, gy1 - 3, 7)])
    # the trim rocker on the left flank
    tu, ty, tw, th = T['trim']
    U.rr(tu, ty, tw, th, 3, S[0])
    U.rr(tu, ty, tw, th // 2, 3, S[3])
    U.rr(tu, ty + th - th // 2, tw, th // 2, 3, S[1])
    # the throttle band on the right shoulder: segments in a moulded channel (the lit ones are stamps too)
    bu, by0, bw, bh = T['band']
    U.rr(bu - 2, by0 - 3, bw + 4, bh + 6, 4, R[1])
    seg_h = (bh - 2) // THROTTLE_SEGS
    for j in range(THROTTLE_SEGS):
        sy = by0 + bh - (j + 1) * seg_h
        U.rr(bu, sy, bw, seg_h - 2, 1, _tl_seg_colour(j) if j < lit_segs else R[2])
    # the gear rocker in the centre column: ahead above, astern below, chevrons and no letters
    ru, ry, rw, rh = T['rocker']
    U.rr(ru - 3, ry - 3, rw + 6, rh + 6, 5, R[0])
    half = (rh - 2) // 2
    redd = RED[1] if not night else RED[0]
    U.rr(ru + 1, ry + 1, rw - 2, half, 3, redd)
    U.rr(ru + 1, ry + rh - half - 1, rw - 2, half, 3, redd)
    U.rr(ru, ry + rh // 2 - 1, rw, 2, 0, S[2])
    mu, chev = ru + rw / 2.0, RED[3] if not night else RED[2]
    ya, yb = ry + 1 + half / 2.0, ry + rh - 1 - half / 2.0
    U.stroke([(mu - 5, ya + 2.5), (mu, ya - 2.5), (mu + 5, ya + 2.5)], 2, chev)
    U.stroke([(mu - 5, yb - 2.5), (mu, yb + 2.5), (mu + 5, yb - 2.5)], 2, chev)
    # the start/stop button at the top of the grip: a red dome in a moulded dish, a pale stop square
    bcy, brad = T['button']
    U.disc(0, bcy, brad + 3, R[3])
    ox, oy = U.off(-1.5, -1.5)
    U.disc(ox, bcy + oy, brad + 2, R[4])
    U.disc(0, bcy, brad + 1, RED[2] if not night else RED[1])
    ox, oy = U.off(-2.5, -2.5)
    U.disc(ox, bcy + oy, max(3, brad - 4), RED[3] if not night else RED[2])
    q = 3 if brad < 12 else 4
    U.rr(-q, bcy - q, 2 * q, 2 * q, 0, RED[5] if not night else RED[4])
    # the grip's end cap
    eu, ey, eh, er = T['cap']
    U.rr(-eu, ey, 2 * eu, eh, er, R[2])
    ox, oy = U.off(-1.0, -1.0)
    U.rr(-eu + 5 + ox, ey + 4 + oy, 2 * eu - 10, 5, 2, R[4])
    if broken:
        # the arm split across the boot, and a crack up the grip
        U.poly([(-aw - 1, ay0 + 14), (aw + 1, ay0 + 8), (aw + 1, ay0 + 11), (-aw - 1, ay0 + 17)], POP['crack'])
        U.stroke([(gw - 8, gy1 - 40), (gw - 14, gy1 - 52), (gw - 10, gy1 - 62), (gw - 16, gy1 - 76)], 2,
                 POP['crack'])
    return U


def _tiller_sample(U):
    """The upright drawing sampled at this lean: each output pixel takes the colour of the upright point under
    its centre, turned back about the pivot."""
    ys, xs = np.mgrid[0:_TOH, 0:_TOW]
    X = xs + 0.5 - _TOPX
    Y = ys + 0.5 - _TOPY
    u = X * U.ca + Y * U.sa
    v = -X * U.sa + Y * U.ca
    lx = np.floor(snap_np((u + _TLPX) * TSS)).astype(int)
    ly = np.floor(snap_np((v + _TLPY) * TSS)).astype(int)
    ok = (lx >= 0) & (lx < _TLW * TSS) & (ly >= 0) & (ly < _TLH * TSS)
    out = Canvas(_TOW, _TOH)
    out.a[ok] = U.c.a[ly[ok], lx[ok]]
    out.uv = (u, v)
    return out


def _bbox(cv):
    ys, xs = np.nonzero(cv.a[:, :, 3])
    return int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1


def _stamps(base, lit_cv, groups):
    """The pixels lighting changes (the lit throttle segments and lamps), split into stamps by the upright
    point under each pixel: groups(u, v) gives each changed pixel's stamp index. Each stamp is cut to its box."""
    d = np.any(base.a != lit_cv.a, axis=2)
    u, v = lit_cv.uv
    g = np.where(d, groups(u, v), -1)
    out = {}
    for k in sorted(set(np.unique(g).tolist()) - {-1}):
        m = g == k
        ys, xs = np.nonzero(m)
        x0, y0, x1, y1 = int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1
        st = Canvas(x1 - x0, y1 - y0)
        mm = m[y0:y1, x0:x1]
        st.a[mm] = lit_cv.a[y0:y1, x0:x1][mm]
        out[k] = (st, x0, y0)
    return out


def _pad(cv, w, h):
    out = Canvas(w, h)
    out.blit(cv, 0, 0)
    return out


def make_tiller(kind='punt'):
    T = TILLERS[kind]
    day, night, broke, crops = [], [], [], []
    seg_st, lamp_st = [], []
    bu, by0, bw, bh = T['band']
    seg_h = (bh - 2) // THROTTLE_SEGS

    def groups(u, v):
        # a changed pixel inside the throttle channel is that segment's (0 lowest); any other is a lamp's
        y = v + TPY0
        j = np.clip(np.floor((by0 + bh - y) / seg_h), 0, THROTTLE_SEGS - 1).astype(int)
        inband = (u >= bu - 3) & (u <= bu + bw + 3) & (y >= by0 - 4) & (y <= by0 + bh + 4)
        return np.where(inband, j, THROTTLE_SEGS)

    for ln in TILLER_LEANS:
        d = _tiller_sample(_tiller_upright(kind, ln, False))
        lit_all = _tiller_sample(_tiller_upright(kind, ln, False, lit_segs=THROTTLE_SEGS, lamps_lit=True))
        st = _stamps(d, lit_all, groups)
        if len(st) != THROTTLE_SEGS + 1:
            raise ValueError(f'{kind} tiller at {ln}: {len(st)} stamps, not {THROTTLE_SEGS + 1}')
        seg_st.extend(st[j] for j in range(THROTTLE_SEGS))
        lamp_st.append(st[THROTTLE_SEGS])
        nt = _tiller_sample(_tiller_upright(kind, ln, True))
        br = _tiller_sample(_tiller_upright(kind, ln, False, broken=True))
        for cv in (d, nt, br):
            for _ in range(6):
                if not cv.despeckle():
                    break
        x0, y0, x1, y1 = _bbox(d)
        for cv in (nt, br):
            a, b, c2, e = _bbox(cv)
            x0, y0, x1, y1 = min(x0, a), min(y0, b), max(x1, c2), max(y1, e)
        crops.append((x0, y0, x1, y1))
        day.append(d)
        night.append(nt)
        broke.append(br)
    cw = max(c[2] - c[0] for c in crops)
    chh = max(c[3] - c[1] for c in crops)

    def cut(cv, c):
        out = Canvas(cw, chh)
        out.a[:c[3] - c[1], :c[2] - c[0]] = cv.a[c[1]:c[3], c[0]:c[2]]
        return out

    pivots = [[_TOPX - c[0], _TOPY - c[1]] for c in crops]
    heavy = 'heavier punt tiller' if kind == 'punt' else 'dory outboard tiller'
    p = Piece(f'{kind}_tiller', f'The {heavy}, drawn at each lean (card, cell {cw}x{chh}, a pivot per frame)',
              cw, chh, card=True)
    for s in STATES:
        p.body[s] = Canvas(cw, chh)   # everything leans, so the body is empty: the frames are the picture
    lean_drive = ('frame = lean_step = round((swing / 45 + 1) * 4): 0 is 45 deg one way, 4 upright, 8 the other (the '
                  'handle swings opposite the turn, as HelmOverlayHost does today). Place frame i so that its '
                  'pivot_each[i] lands on the clamp pivot on screen; draw the frame INSTEAD of rotating the card')
    p.part('arm', [cut(f, c) for f, c in zip(day, crops)], [cut(f, c) for f, c in zip(night, crops)], (0, 0),
           lean_drive, 'steer (the throttle segments and run lamps are stamped over it)', leans_deg=TILLER_LEANS,
           pivot_each=pivots)
    p.part('arm_broken', [cut(f, c) for f, c in zip(broke, crops)], None, (0, 0),
           'the broken state: the same lean frames with a split arm, engine stopped; same pivot_each as arm',
           'steer', pivot_each=pivots)
    sw = max(s[0].w for s in seg_st)
    sh = max(s[0].h for s in seg_st)
    at_seg = []
    for i, (st, sx, sy) in enumerate(seg_st):
        c = crops[i // THROTTLE_SEGS]
        at_seg.append([sx - c[0], sy - c[1]])
    p.part('throttle_seg', [_pad(s[0], sw, sh) for s in seg_st], None, (0, 0),
           f'stamp frame lean_step * {THROTTLE_SEGS} + j at at_each[that frame], in the arm frame\'s own cell, for '
           f'every j below round(throttle * {THROTTLE_SEGS}) (j 0 is the lowest segment: 0-4 green, 5-6 amber, 7 red)',
           'throttle 0..1', at_each=at_seg)
    lw = max(s[0].w for s in lamp_st)
    lh = max(s[0].h for s in lamp_st)
    at_lamp = [[sx - crops[i][0], sy - crops[i][1]] for i, (st, sx, sy) in enumerate(lamp_st)]
    p.part('run_lamps', [_pad(s[0], lw, lh) for s in lamp_st], None, (0, 0),
           'stamp frame lean_step at at_each[lean_step], in the arm frame\'s own cell, while the engine runs',
           'engine running (the green run lamp and the teal cooling-water telltale)', at_each=at_lamp)
    stops = []
    bcy, brad = T['button']
    for i, ln in enumerate(TILLER_LEANS):
        a = math.radians(ln)
        X = _TOPX + 0 * math.cos(a) - (bcy - TPY0) * math.sin(a)
        Y = _TOPY + 0 * math.sin(a) + (bcy - TPY0) * math.cos(a)
        stops.append([int(rsnap(X)) - crops[i][0] - 12, int(rsnap(Y)) - crops[i][1] - 12, 24, 24])
    p.hit('stop', *stops[4])
    p.meta['stop_hit_per_lean'] = stops
    p.meta['reads'] = ('the arm leans with the helm; the lit segments in the channel on the grip\'s right shoulder are '
                       'the throttle; the red button with the pale square stops the motor; the gear rocker carries '
                       'chevrons (ahead above, astern below) and the gear piece beside the card lights the gear')
    raster = ('the rotated-raster lean (HelmOverlayHost rotates the card\'s RectTransform, so at k>1 its pixels turn '
              'into rotated squares: mixels). These frames are drawn at each lean instead')
    if kind == 'punt':
        p.meta['replaces'] = 'the dory outboard\'s small tiller on the punt and punt_upgraded (a stand-in); and ' + raster
        p.meta['carried_by'] = 'punt, punt_upgraded (650 and 825 engine power)'
    else:
        p.meta['replaces'] = ('TillerRig (120x244), redrawn with the same parts in the same hand as the band pieces, '
                              'with no keyline and no printed F/R: the gear rocker carries chevrons and the gear piece '
                              'lights the gear; and ' + raster)
        p.meta['carried_by'] = 'dory_outboard'
    p.meta['host_note'] = (f'each frame is cut to the tiller\'s own extent at that lean, in one shared {cw}x{chh} cell; '
                           f'pivot_each gives the clamp pivot inside each frame (TillerRig\'s 60, 214). Place the frame '
                           f'so that point sits where the old card\'s pivot did, then stamp the lit throttle segments '
                           f'and the run lamps at their at_each, measured from the same frame\'s top-left')
    return p


# =============================================================================================
# 14. the redrawn wheel, lever and wind dial (the existing rigs, in the same hand as the band pieces)
# =============================================================================================
_LN = math.hypot(-0.60, -0.72)
_LX, _LY, _LZ = -0.60 / _LN, -0.72 / _LN, 0.62           # wheelRig.js LIGHT and LZ


def _pick(ramp, t):
    t = np.clip(snap_np(t), 0.0, 1.0)
    return np.clip(np.round(snap_np(t * (len(ramp) - 1))), 0, len(ramp) - 1).astype(int)


def _paint(img, mask, ramp, t, lift=0):
    idx = np.minimum(_pick(ramp, t) + lift, len(ramp) - 1)
    pal = np.array(ramp, dtype=np.uint8)
    img[mask, :3] = pal[idx[mask]]
    img[mask, 3] = 255


# The wheel: WheelRig's destroyer wheel (R 92, rim 15, eight spokes, eight turned knobs, hub 24), solved
# per pixel at each angle under the fixed key, as the rig does, but with no keyline on the rim, the knobs
# or the spokes. The band shows its top half with the hub on the bottom edge (HelmBandGeometry.HubX/HubY).
WH_W, WH_HX, WH_HY = 256, 128, 144
WH_R, WH_RI, WH_RO, WH_KNOBL, WH_HUBR = 92, 84, 100, 19, 24
WH_STEP = 1.875                 # degrees between frames: 3 px at the rim
WH_N = 24                       # frames over the 45 degree period of eight spokes
KING_N = 192                    # king-spoke stamps over a full turn
KING_CELL = 32


def _cyl(q, ax, ay):
    px_, py_ = -ay, ax
    nz = np.sqrt(np.clip(1 - q * q, 0, 1))
    d = px_ * q * _LX + py_ * q * _LY + nz * _LZ
    return np.clip(0.16 + 0.84 * np.clip(d, 0, 1), 0, 1)


def _wheel_fields(deg, xs, ys):
    """Per-pixel layers of the wheel at deg, for pixel centres (xs, ys) in band coordinates."""
    dx, dy = xs + 0.5 - WH_HX, ys + 0.5 - WH_HY
    r = np.hypot(dx, dy)
    rr = np.where(r == 0, 1, r)
    face = np.clip(0.5 + 0.5 * (dx / rr * _LX + dy / rr * _LY), 0, 1)
    spokes, knobs = [], []
    for k in range(8):
        a = math.radians(deg + k * 45)
        ax, ay = math.sin(a), -math.cos(a)
        along = dx * ax + dy * ay
        across = dx * (-ay) + dy * ax
        u = np.clip((along - WH_HUBR) / (WH_RI - WH_HUBR), 0, 1)
        hw = 2.9 - 0.7 * u
        m = (along >= WH_HUBR - 2) & (along <= WH_RI + 2) & (np.abs(across) <= hw)
        spokes.append((m, _cyl(np.clip(across / hw, -1, 1), ax, ay)))
        t0, t1 = WH_RO - 4, WH_RO + WH_KNOBL
        u = np.clip((along - t0) / (t1 - t0), 0, 1)
        prof = 0.30 + 0.70 * np.sin(math.pi * np.clip((u + 0.10) / 1.10, 0, 1))
        hw = 1.9 + 3.9 * prof
        m = (along >= t0 - 1) & (along <= t1 + 1) & (np.abs(across) <= hw)
        t = _cyl(np.clip(across / hw, -1, 1), ax, ay)
        t = np.where(u > 0.93, t * 0.55, t)
        knobs.append((m, t, u < 0.16))
    s = (r - WH_RI) / (WH_RO - WH_RI)
    rim = (r >= WH_RI) & (r <= WH_RO)
    sec = 1 - np.abs(s - 0.40) * 1.55
    rim_t = np.clip(0.10 + 0.62 * face + 0.30 * sec, 0, 1)
    hub = r <= WH_HUBR + 2
    hub_t = np.where(r > WH_HUBR - 1, 0.22 + 0.5 * face,
                     np.where(r > WH_HUBR * 0.55, 0.34 + 0.5 * face,
                              np.where(r > WH_HUBR * 0.42, 0.18, 0.40 + 0.45 * face)))
    adeg = snap_np(np.degrees(np.arctan2(dx, -dy)))
    return dict(r=r, spokes=spokes, knobs=knobs, rim=rim, rim_t=rim_t, hub=hub, hub_t=hub_t, adeg=adeg)


def wheel_frame(deg, night):
    c = Canvas(WH_W, H)
    ys, xs = np.mgrid[0:H, 0:WH_W].astype(np.float64)
    f = _wheel_fields(deg, xs, ys)
    dim = 0.62 if night else 1.0
    img = c.a
    # the rim and spokes sit one step lighter than the light alone gives, so the wheel reads first against
    # the panel, day and night
    for m, t in f['spokes']:
        _paint(img, m, STEEL, (0.10 + 0.85 * t) * dim, lift=1)
    _paint(img, f['rim'], RUBBER_W, f['rim_t'] * dim, lift=1)
    for m, t, _ in f['knobs']:
        _paint(img, m, GRAPH, (0.08 + 0.80 * t) * dim)
    _paint(img, f['hub'], GRAPH, f['hub_t'] * dim)
    return c


def king_stamp(j, night):
    """The king spoke's gold (a rim band of +-7.5 degrees and the knob's collar) at angle j * 1.875,
    in a 32 px cell placed at at_each[j]; pixels below the band's edge are left out."""
    deg = j * WH_STEP
    a = math.radians(deg)
    ox = int(rsnap(WH_HX + WH_R * math.sin(a))) - KING_CELL // 2
    oy = int(rsnap(WH_HY - WH_R * math.cos(a))) - KING_CELL // 2
    c = Canvas(KING_CELL, KING_CELL)
    ys, xs = np.mgrid[0:KING_CELL, 0:KING_CELL].astype(np.float64)
    f = _wheel_fields(deg, xs + ox, ys + oy)
    dim = 0.62 if night else 1.0
    inside = (ys + oy < H) & (ys + oy >= 0)
    diff = (f['adeg'] - deg + 180) % 360 - 180
    covered = f['hub'].copy()
    for m, _, _ in f['knobs']:
        covered |= m
    gold_rim = f['rim'] & (np.abs(diff) < 7.5) & ~covered & inside
    _paint(c.a, gold_rim, GOLD, (0.15 + 0.85 * f['rim_t']) * dim)
    km, kt, collar = f['knobs'][0]
    _paint(c.a, km & collar & ~f['hub'] & inside, GOLD, (0.25 + 0.7 * kt) * dim)
    return c, [ox, oy]


def make_wheel():
    p = Piece('wheel', 'Destroyer wheel, redrawn (band piece: the top half, hub on the bottom edge)', WH_W)
    for s in STATES:
        p.body[s] = Canvas(WH_W, H)
    p.part('spokes', [wheel_frame(i * WH_STEP, False) for i in range(WH_N)],
           [wheel_frame(i * WH_STEP, True) for i in range(WH_N)], (0, 0),
           'frame = round(deg / 1.875) % 24: rim, spokes, knobs and hub drawn at each angle (eight spokes repeat every '
           '45 degrees); deg is the wheel angle, WheelRig.step\'s deg', 'the wheel angle (BoatController steer x lock)')
    stamps_d, stamps_n, at = [], [], []
    for j in range(KING_N):
        cd, xy = king_stamp(j, False)
        cn, _ = king_stamp(j, True)
        stamps_d.append(cd)
        stamps_n.append(cn)
        at.append(xy)
    p.part('king', stamps_d, stamps_n, (0, 0),
           'stamp j = round(deg / 1.875) % 192 at at_each[j], over spokes frame j % 24: the gold rim band and knob '
           'collar of the king spoke (dead ahead at deg 0). Its pixels below the band are already left out',
           'the wheel angle', at_each=at)
    p.hit('grab', 0, 16, WH_W, H - 16)
    p.meta['reads'] = 'the wheel turns under the hand; the gold king spoke shows where dead ahead is on the wheel'
    p.meta['replaces'] = ('WheelRig\'s per-repaint draw in the band (its 1 px keylines on rim, knobs and spokes): the '
                          'same geometry and light, pre-drawn at 1.875 degree steps with no keyline')
    p.meta['states_note'] = 'the wheel has no power: off and broken draw the day frames; night draws the night row'
    return p


# The lever: LeverRig's binnacle lever (chrome or graphite arm, a wide rubber palm grip, chrome collar
# and cap), drawn through the drive piece's 96 x 144 window with the rig's own perspective (pitch 17,
# camera 760), at 25 steps of the throw. No keyline: tone only. The throw is re-centred as LeverRig2's
# astern-pose pass asks (neutral lean 18, throw 28.5, so full astern sits 63 degrees off the view axis
# instead of 73 and the grip no longer collapses into a blob), and the pivot sits 4 px lower than the
# rig's window so the cap clears the top edge at full ahead.
LV_W = 96
LV_PX, LV_PY = 48, 186          # LeverRig's pivot (116, 300) less the window's origin (68, 118), plus 4
LV_TH0, LV_THROW, LV_PITCH, LV_CAMD = 18.0, 28.5, 17.0, 760.0
LV_N = 25
LV_NODES = [(0, 15.5, 1.00, 'arm', 0.0), (14, 14.4, 1.00, 'arm', 0.0), (34, 12.6, 1.02, 'arm', 0.0),
            (58, 11.2, 1.05, 'arm', -1.0), (82, 10.2, 1.08, 'arm', -2.6), (100, 9.6, 1.14, 'arm', -3.8),
            (110, 10.0, 1.26, 'collar', -4.4), (117, 11.8, 1.46, 'collar', -4.8), (123, 14.6, 1.62, 'grip', -5.2),
            (133, 16.8, 1.68, 'grip', -5.6), (145, 17.4, 1.68, 'grip', -6.0), (156, 16.6, 1.64, 'grip', -6.2),
            (165, 13.8, 1.52, 'grip', -6.2), (173, 10.0, 1.34, 'cap', -6.2), (178, 6.0, 1.14, 'cap', -6.2)]
# The arm and the grip at two thirds of the rig's thickness (at full size the grip hid what stood beside it). The
# grip's middle stays where it was at every step, so the throw and the hand's place on it are the same.
LV_THICK, LV_NECK, LV_MID = 2 / 3, 100, 145


def _lv_slim(h, r, e, m, b):
    if h <= LV_NECK:
        h = h * (LV_MID - (LV_MID - LV_NECK) * LV_THICK) / LV_NECK
    else:
        h = LV_MID + (h - LV_MID) * LV_THICK
    return h, r * LV_THICK, e, m, b


LV_NODES = [_lv_slim(*n) for n in LV_NODES]
LV_TOP = LV_NODES[-1][0]
_LVL = (lambda v: (v[0] / math.hypot(*v), v[1] / math.hypot(*v), v[2] / math.hypot(*v)))((-0.50, 0.70, 0.51))


def _lv_at(h):
    for (h0, r0, e0, m0, b0), (h1, r1, e1, m1, b1) in zip(LV_NODES, LV_NODES[1:]):
        if h0 <= h <= h1:
            t = (h - h0) / (h1 - h0)
            return r0 + (r1 - r0) * t, e0 + (e1 - e0) * t, (m0 if t < 0.5 else m1), b0 + (b1 - b0) * t
    return LV_NODES[-1][1], LV_NODES[-1][2], LV_NODES[-1][3], LV_NODES[-1][4]


def lever_frame(sig, night, finish='chrome'):
    c = Canvas(LV_W, H)
    th = math.radians(LV_TH0 - sig * LV_THROW)
    ct, st = math.cos(th), math.sin(th)
    cA, sA = math.cos(math.radians(LV_PITCH)), math.sin(math.radians(LV_PITCH))
    dvy, dvz = ct * cA - st * sA, ct * sA + st * cA          # the lever's axis in view
    my, mz = -dvz, dvy                                        # the side of the barrel that faces the camera
    arm = CHR if finish == 'chrome' else GRAPH
    ramps = {'arm': arm, 'collar': CHR, 'cap': CHR, 'grip': RUBBER_W}
    dim = 0.66 if night else 1.0
    ys, xs = np.mgrid[0:H, 0:LV_W].astype(np.float64)
    img = c.a
    h = 0.0
    while h <= LV_TOP:
        r, ell, mat, bend = _lv_at(h)
        y0, z0 = h * ct - bend * st, h * st + bend * ct
        vy, vz = y0 * cA - z0 * sA, y0 * sA + z0 * cA
        k = LV_CAMD / (LV_CAMD - vz)
        sx, sy = LV_PX, LV_PY - vy * k
        rx, ry = r * ell * k, max(0.6, r * k * abs(dvz))
        if sy - ry < H and sy + ry >= 0:
            q = (xs + 0.5 - sx) / rx
            v = (ys + 0.5 - sy) / ry
            m = q * q + v * v <= 1.0
            if m.any():
                nz = np.sqrt(np.clip(1 - q * q, 0, 1))
                d = q * _LVL[0] + nz * (my * _LVL[1] + mz * _LVL[2])
                if mat == 'cap' and h > LV_TOP - 5:
                    d = d * 0.6 + 0.4 * (dvy * _LVL[1] + dvz * _LVL[2])     # the cap's crown faces up
                t = np.clip(0.18 + 0.82 * np.clip(d, 0, 1), 0, 1)
                _paint(img, m, ramps[mat], t * dim)
        h += 0.5
    return c


def lever_grip(sig):
    th = math.radians(LV_TH0 - sig * LV_THROW)
    ct, st = math.cos(th), math.sin(th)
    cA, sA = math.cos(math.radians(LV_PITCH)), math.sin(math.radians(LV_PITCH))
    y0, z0 = LV_MID * ct + 6 * st, LV_MID * st - 6 * ct
    vy, vz = y0 * cA - z0 * sA, y0 * sA + z0 * cA
    k = LV_CAMD / (LV_CAMD - vz)
    return [LV_PX, int(rsnap(LV_PY - vy * k))]


def make_lever():
    p = Piece('lever', 'Binnacle lever, redrawn (the drive piece\'s 96 px window; the gear piece fills its 24 px column)',
              LV_W)
    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        housing(cv, night)
        for y, sym in ((20, 'up'), (128, 'down')):
            icon(cv, sym, LV_PX - 22, y, CHR[3] if not night else AMB[5], centre=True)
    sigs = [-1 + 2 * i / (LV_N - 1) for i in range(LV_N)]
    for fin in ('chrome', 'graphite'):
        p.part(f'lever_{fin}', [lever_frame(sg, False, fin) for sg in sigs], [lever_frame(sg, True, fin) for sg in sigs],
               (0, 0), 'frame = round((drive + 1) / 2 * 24): 0 full astern, 12 neutral, 24 full ahead; drawn at each '
               'step with LeverRig\'s perspective (the grip rides up and away for ahead, down and nearer for astern)',
               'drive -1..+1 (throttle and shift on one lever)', finish=fin,
               carried_by=('sport, Novi and Cape helms' if fin == 'chrome' else 'the console helm'))
    p.meta['grip_at_frame'] = [lever_grip(sg) for sg in sigs]
    p.hit('grip', 0, 0, LV_W, H)
    p.meta['reads'] = 'the grip\'s height and size in the window is the throw; the gear lamps beside it name the gear'
    p.meta['replaces'] = ('LeverRig\'s per-1/48 redraw in the drive window (keylines and a dark outline on the grip): the '
                          'same geometry and light, pre-drawn at 25 steps with no keyline, the throw re-centred as '
                          'LeverRig2 recommends')
    return p


def make_wind():
    """The wind dial's band piece without its drum digits: apparent wind angle only (the speed is the
    wind_speed piece's), red to port and green to starboard, brighter in the close-hauled sectors."""
    g = Gauge(56, 72, 48, -180, 180, majors=12, minors=3, zones=((0.0, 0.5, 'red'), (0.5, 1.0, 'green')), frames=72,
              tail=10)
    p = Piece('wind', 'Wind dial, redrawn without digits (apparent wind angle)', 112)
    for s in STATES:
        night = s == 'night'
        dead = s in ('off', 'broken')
        cv = p.body[s]
        housing(cv, night)
        g.face(cv, night, dead=dead)
        ro = g.face_r - 1
        if not dead:
            for a0, a1, col in ((-50, -25, RED[4] if night else RED[3]), (25, 50, GREEN[3] if night else GREEN[2])):
                cv.annulus_arc(g.cx, g.cy, ro - 2, ro - 4, a0, a1, col)
        # the boat, bow up: a flat hull shape, not an outline
        hull = GRAPH[3] if not night else AMB[3]
        if dead:
            hull = GRAPH[2]
        cx, cy = g.cx, g.cy
        cv.poly([(cx, cy - 16), (cx + 6, cy - 6), (cx + 6, cy + 11), (cx - 6, cy + 11), (cx - 6, cy - 6)], hull)
    g.glint(p.overlay['day'], False)
    g.glint(p.overlay['off'], False)
    crack(p.overlay['broken'], g.cx - g.face_r + 4, g.cy - 8, g.cx + g.face_r - 6, g.cy + g.face_r - 10, seed=4404)
    g.needle(0.62, False, p.overlay['broken'], g.cx, g.cy, bent=38)
    s_, at = g.needle_cell()
    p.part('needle', [g.needle(i / 72.0, False) for i in range(72)], [g.needle(i / 72.0, True) for i in range(72)], at,
           'frame = round((awa + 180) / 5) % 72; awa is the apparent wind angle off the bow, + to starboard. The needle '
           'is drawn at each angle', 'apparent wind angle (HelmWind.TryRead, SailDrive.ResolveWind)',
           pivot=[g.face_r, g.face_r])
    p.meta['reads'] = ('the needle points where the wind comes from, off the bow; red half = wind on the port side, '
                       'green = starboard; the bright sectors are close-hauled (25 to 50 degrees)')
    p.meta['replaces'] = 'the wind dial piece of WindRig (grade 1), whose drum digits break the no-text rule'
    return p


def make_cap():
    """The band's end cap, redrawn with the panel tone for its rim (no near-black keyline)."""
    p = Piece('cap', 'Band end cap', 16)
    for s in STATES:
        night = s == 'night'
        cv = p.body[s]
        cv.rrect(4, 8, 8, H - 16, 3, PLATE['panel_night' if night else 'panel_day'])
        cv.rrect(5, 9, 6, H - 18, 2, PLATE['face_night' if night else 'face_day'])
    p.meta['replaces'] = 'the band\'s end caps (HelmBandPlateRender), whose rim is the near-black plate rim'
    return p


# =============================================================================================
def build():
    makers = [make_tach, make_tach_twin, make_fuel, make_temp_oil, make_speed, make_wind_speed, make_lamps, make_gear,
              make_tanks, make_switches, make_sounder, make_loran, make_plotter, make_paper_chart, make_radar,
              make_compass, lambda: make_compass(True), make_autopilot, make_vhf, lambda: make_hauler(False),
              lambda: make_hauler(True),              make_twin_levers, make_telegraph, make_portable_tank, make_tiller,
              lambda: make_tiller('dory'), make_wheel, make_lever, make_wind,
              make_cap]
    out = []
    for m in makers:
        p = m()
        out.append((p, write_piece(p)))
        print(f'{p.key:15s} {p.w}x{p.h}  parts: ' + ', '.join(f'{x["name"]}[{len(x["day"])}]' for x in p.parts))
    return out


if __name__ == '__main__':
    build()
