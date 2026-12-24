"""Repaint a region's visual layer from the shipped maps and layout, without saving a scene.
Run from repo root with Python 3, Pillow and NumPy. The PNGs are read-only data grids.
"""
import argparse
import base64
import gzip
import json
import re
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path("Assets/_Project")
DATA = ROOT / "Data/Terrain"
OUTPUT = ROOT / "Art/Resources/GroundPaint"
MATERIALS = ("Grass Marram Sand Shingle Ripple Shelf Silt Dirt Marsh Sedge Foreshore Talus "
             "Ledge Rockweed Musselbed Oysterreef Eelgrass Irishmoss Lawn Mud Path Woodsfloor Heath Tilled").split()
KINDS = [0, 18, 21, 22, 23]
STEPS = [48, 128, 255]


def distance(mask):
    """Two sweeps of the half-metre grid. Diagonal cost sqrt(2)."""
    d = np.where(mask, 0, 10000).astype(np.float32)
    for rows in (d, d[::-1]):
        for prev, row in zip(rows, rows[1:]):
            np.minimum(row, prev + .5, out=row)
            np.minimum(row[:-1], prev[1:] + .707107, out=row[:-1])
            np.minimum(row[1:], prev[:-1] + .707107, out=row[1:])
            dx = np.arange(len(row)) * .5
            for r in (row, row[::-1]):
                r[:] = np.minimum.accumulate(r - dx) + dx
    return d


def scene_points(region):
    scene = (ROOT / "Scenes" / (region + ".unity")).read_text(encoding="utf8")
    # The planting and village roots are at the origin. Read stand points, not renderer bounds.
    for name, x, y in re.findall(r"  m_Name: (.*)\n[\s\S]{1,580}?m_LocalPosition: \{x: (.*?), y: (.*?),", scene):
        yield name, float(x), float(y)


def path_cells(out, routes):
    h, w = out.shape
    for route in routes:
        points = route["pts"]
        for (x, y, *_), (u, v, *_) in zip(points, points[1:]):
            count = int(np.hypot(u-x, v-y) * 4) + 2
            cols = np.floor(w/2 + np.linspace(x, u, count)*2).astype(int)
            rows = np.floor(h/2 - np.linspace(y, v, count)*2).astype(int)
            ok = (rows >= 0) & (rows < h) & (cols >= 0) & (cols < w)
            out[rows[ok], cols[ok]] = True


def report(region, label, land, kinds):
    counts = np.bincount(kinds[land], minlength=25)
    print(region, label, int(land.sum()), "cells above mean sea level")
    print(" ".join(f"{name}={100*count/land.sum():.2f}%" for name, count in zip(MATERIALS+["height"], counts)))


def paint(region, verify):
    cfg = json.loads((Path(__file__).parent / (region + ".json")).read_text())
    base = next(DATA.rglob(region + "SplatA.png"))
    maps = [np.asarray(Image.open(base.with_name(region + "Splat" + letter + ".png"))) for letter in "ABCDEF"]
    data = np.concatenate(maps, axis=2)
    kind = data.argmax(axis=2)
    empty = ~data.any(axis=2)
    kind[empty] = 24
    raw = np.asarray(Image.open(DATA / cfg["height"]))
    assert raw.shape == kind.shape and raw.max() > 255
    low, high = cfg["range"]
    z = low + raw.astype(np.float32) * ((high-low) / 65535)
    land = z > 0
    report(region, "before", land, kind)
    h, w = kind.shape
    x, y = np.meshgrid((np.arange(w, dtype=np.float32)+.5-w/2)/2, (h/2-np.arange(h, dtype=np.float32)-.5)/2)
    def spot(u, v):
        return (int(h/2 - 2*v), int(w/2 + 2*u))
    def rect(u, v, width, depth):
        return (abs(x-u) < width/2) & (abs(y-v) < depth/2)

    roads = (data[:,:,20] > 0) | (data[:,:,7] > 0)
    doors = np.zeros_like(roads)
    woods = np.zeros_like(roads)
    trees = np.zeros_like(roads)
    beds = np.zeros_like(roads)
    for name, u, v in scene_points(region):
        if re.match(r"(RedMaple|RedOak|WhiteBirch|WhitePine|BlackSpruce|RedSpruce|WhiteCedar|BalsamFir|Tamarack)_", name):
            row, col = spot(u, v)
            if 0 <= row < h and 0 <= col < w:
                trees[row, col] = True
        if "common_garden_beds_" in name:
            beds |= rect(u, v, 4.5, 3)
    for u, v in cfg["doors"]:
        doors[spot(u, v)] = True
    if "network" in cfg:
        path_cells(roads, json.loads((DATA / cfg["network"]).read_text())["routes"])
    if "plan" in cfg:
        plan = json.loads((DATA / cfg["plan"]).read_text())
        for routes in ("roads", "lanes", "drives", "paths"):
            path_cells(roads, plan[routes])
        for lots in plan["lots"].values():
            if not isinstance(lots, list):
                continue
            for lot in lots:
                if "at" not in lot or lot.get("stage", 1) > 1:
                    continue
                u, v = lot["at"]
                width, depth = lot.get("size", [0, 0])
                du, dv = {"W":(-1, 0), "E":(1, 0), "S":(0,-1), "N":(0,1)}.get(lot.get("faces"), (0, 0))
                row, col = spot(u + du*depth/2, v + dv*depth/2)
                if 0 <= row < h and 0 <= col < w:
                    doors[row, col] = True
                if "farmhouse" in lot["id"] or "clubhouse" in lot["id"]:
                    cfg["lawns"].append([u, v, width+8, depth+8, 128])
        for stand in plan["woods"]:
            if "poly" in stand:
                poly = stand["poly"]
                inside = np.zeros_like(woods)
                for (u,v), (r,s) in zip(poly, poly[1:]+poly[:1]):
                    if v != s:
                        inside ^= ((y > v) != (y > s)) & (x < (r-u)*(y-v)/(s-v)+u)
                woods |= inside
            elif "at" in stand and "r" in stand:
                u, v = stand["at"]
                woods |= (x-u)**2 + (y-v)**2 < stand["r"]**2
    for mask, key in [(roads, "road"), (doors, "door")]:
        if not mask.any():
            raise ValueError(region + ": no " + key + " positions")
    tree_distance = distance(trees)
    print("tree stands", int(trees.sum()), "garden cells", int(beds.sum()))
    shore = distance(z < cfg["shore"])
    near = np.minimum(distance(roads)-cfg["verge"], distance(doors)-2.5)
    # Broad drifts broken at two shorter scales. All coordinates are world metres.
    drift = (np.sin(.19*x+.13*y) + np.sin(.37*y-.08*x) + .42*np.cos(.91*x+.53*y)
             + .23*np.sin(1.7*y-1.17*x))
    edge = near + drift*.55
    eligible = ((kind == 0) | (empty & (z >= cfg["cap"]))) & (z >= cfg["shore"])
    # Keep existing dirt, paths and course masks. Planned centrelines with no road
    # pixels still need short turf, or they leave a stripe of tall grass in the verge.
    eligible &= (data[:,:,18] == 0) & (data[:,:,20] == 0) & (data[:,:,7] == 0)
    cover = np.zeros_like(kind)
    cover[eligible] = 128
    cover[eligible & (edge > cfg["rank"]) & (drift > cfg["drift"])] = 255
    cover[eligible & ((edge < 2) | (shore < 1.5) | (drift < cfg["short"]))] = 48
    kind[eligible] = 0
    heath = eligible & (shore < cfg["barren"] + drift*2) & (edge > 4) & (shore > 1)
    kind[heath] = 22
    wood = eligible & (woods | (tree_distance < 3.8 + drift*.55)) & (near > .25)
    kind[wood] = 21
    cover[wood] = np.where(tree_distance[wood] < 1.8, 255, np.where(drift[wood] < -.9, 48, 128))
    for lot in cfg.get("yards", []):
        path = ROOT / "Data/Regions/StPetersVillage" / ("yard.st_peters." + lot + ".asset")
        outline = path.read_text().split("Outline:")[1]
        points = re.findall(r"- \{x: ([-.\d]+), y: ([-.\d]+)\}", outline)[:4]
        left, bottom = map(float, points[0])
        right, top = map(float, points[2])
        cfg["lawns"].append([(left+right)/2, (bottom+top)/2, right-left, top-bottom, 128])
    for u, v, width, depth, value in cfg["lawns"]:
        yard = rect(u, v, width, depth)
        if region == "StPeters" and u == 21:
            # The farmhouse pickets form a rectangle in ground space, pitched forty degrees.
            north = (y-v)/np.sin(np.deg2rad(40))
            along, across = (x-u+north)/np.sqrt(2), (u-x+north)/np.sqrt(2)
            yard = (along >= -8.9) & (along <= 8.4) & (across >= -8.4) & (across <= 8.9)
        m = eligible & yard
        kind[m], cover[m] = 18, value
    for u, v, width, depth in cfg["rough"]:
        # The dry area is a patch within the yard. Let its edges follow the
        # same drift as the meadow, without tracing the lot corners.
        radius = ((x-u)*2/width)**2 + ((y-v)*2/depth)**2
        m = eligible & (radius < 1 + .17*drift)
        kind[m], cover[m] = 0, 48
    m = beds & land & ((kind == 7) | eligible)
    kind[m], cover[m] = 23, 128
    report(region, "after", land, kind)
    # The low two bits are the ladder (0 means untouched), upper bits are the canonical slot.
    encoded = np.zeros_like(cover, dtype=np.uint8)
    for step, value in enumerate(STEPS, 1):
        use = cover == value
        encoded[use] = kind[use]*4 + step
        print(value, int(use.sum()))
    assert np.all(np.isin(kind[encoded != 0], KINDS))
    assert not encoded[~land].any() and not encoded[data[:,:,20] != 0].any()
    assert not encoded[data[:,:,18] != 0].any()
    target = OUTPUT / (region + "SplatA.bytes")
    payload = encoded[::-1].tobytes()
    assert len(payload) == h * w
    if verify:
        assert gzip.decompress(base64.b64decode(target.read_bytes(), validate=True)) == payload
    else:
        OUTPUT.mkdir(exist_ok=True)
        target.write_bytes(base64.b64encode(gzip.compress(payload, mtime=0)))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("region", choices=[p.stem for p in Path(__file__).parent.glob("*.json")])
    parser.add_argument("--verify", action="store_true")
    args = parser.parse_args()
    paint(args.region, args.verify)
