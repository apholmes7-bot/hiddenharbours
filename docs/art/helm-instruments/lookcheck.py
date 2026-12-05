"""Look check for the helm sheets: finds dark outlines and single-pixel dots.

    python -I docs/art/helm-instruments/lookcheck.py [--list] [sheet-name-substring]

* **Dark outline:** a near-black run one or two pixels wide that has a lighter tone on both sides
  (or a lighter tone on one side and transparency on the other), across or down. That is a keyline
  drawn around a shape, which the look rules forbid: shapes are separated by tone.
* **Dot:** an opaque pixel none of whose eight neighbours shares its colour. Texture is carried by
  flat shapes two pixels or larger, never by single pixels.

Some hits are meant: a needle tip, the end pixel of a tick, a pictogram's stroke. The script prints
counts per sheet so a change that adds outlines or dots shows up; `--list` prints coordinates.
"""
import os
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SHEETS = os.path.join(HERE, 'sheets')

DARK = 40        # luminance at or under which a pixel counts as near-black
STEP = 18        # how much lighter the sides must be


def lum(a):
    return 0.299 * a[..., 0] + 0.587 * a[..., 1] + 0.114 * a[..., 2]


def outlines(a):
    """Boolean mask of outline pixels."""
    op = a[..., 3] > 0
    Y = np.where(op, lum(a.astype(np.float32)), 999.0)   # transparent counts as 'lighter'
    dark = op & (Y <= DARK)
    rgb = a[..., :3].astype(np.int64)
    key = np.where(op, (rgb[..., 0] << 16) | (rgb[..., 1] << 8) | rgb[..., 2], -1)
    hits = np.zeros(op.shape, bool)
    H, W = op.shape
    for axis in (0, 1):
        for width in (1, 2):
            # P..P+width-1 dark; sides at -1 and +width lighter by STEP (or transparent)
            Yp = np.pad(Y, ((2, 3), (2, 3)), constant_values=999.0)
            dp = np.pad(dark, ((2, 3), (2, 3)), constant_values=False)
            opp = np.pad(op, ((2, 3), (2, 3)), constant_values=False)

            def sh(m, k):
                return np.roll(m, -k, axis=axis)
            run = dp.copy()
            for k in range(1, width):
                run &= sh(dp, k)
            ymax = Yp.copy()
            for k in range(1, width):
                ymax = np.maximum(ymax, sh(Yp, k))
            before, after = sh(Yp, -1), sh(Yp, width)
            ob, oa = sh(opp, -1), sh(opp, width)
            kp = np.pad(key, ((2, 3), (2, 3)), constant_values=-1)
            differ = sh(kp, -1) != sh(kp, width)     # the two sides are different tones: a contour,
            #                                          not the face showing between two marks
            lighter_b = before >= ymax + STEP
            lighter_a = after >= ymax + STEP
            # at least one side must be an opaque lighter tone (a line between two empties is a stroke)
            m = run & lighter_b & lighter_a & (ob | oa) & differ
            # a run wider than `width` is not this width's outline
            m = m[2:2 + H, 2:2 + W]
            for k in range(width):
                hits |= np.roll(m, k, axis=axis) if k else m
    return hits


def dots(a):
    op = a[..., 3] > 0
    rgb = a[..., :3].astype(np.int32)
    key = (rgb[..., 0] << 16) | (rgb[..., 1] << 8) | rgb[..., 2]
    key = np.where(op, key, -1)
    k = np.pad(key, 1, constant_values=-2)
    H, W = key.shape
    same = np.zeros((H, W), bool)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            if dx == 0 and dy == 0:
                continue
            same |= k[1 + dy:1 + dy + H, 1 + dx:1 + dx + W] == key
    return op & ~same


def main(argv):
    show = '--list' in argv
    pat = [x for x in argv if not x.startswith('--')]
    tot_o = tot_d = 0
    for f in sorted(os.listdir(SHEETS)):
        if not f.endswith('.png') or (pat and not any(p in f for p in pat)):
            continue
        a = np.array(Image.open(os.path.join(SHEETS, f)).convert('RGBA'))
        o, d = outlines(a), dots(a)
        no, nd = int(o.sum()), int(d.sum())
        tot_o += no
        tot_d += nd
        if no or nd:
            print(f'{f:42s} outline {no:6d}   dots {nd:6d}')
            if show:
                for name, m in (('outline', o), ('dot', d)):
                    ys, xs = np.nonzero(m)
                    print('   ', name, list(zip(xs.tolist(), ys.tolist()))[:60])
    print(f'total outline {tot_o}  dots {tot_d}')


if __name__ == '__main__':
    main(sys.argv[1:])
