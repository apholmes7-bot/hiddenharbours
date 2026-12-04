"""The tavern's round-5 room pieces and its delivery door, drawn in flat tones from the room kit's own colours.

    python make_tavern_rooms.py

Owner 2026-12-03: "the tavern should be larger with a backroom for stores/kegs/maintenance" and "create an apartment
above it". The room kit bakes each storey as one open room (Interior_stPetersTavern / _stPetersTavernUpper); the
walls and the stair that divide them are drawn here, in the room kit's cutaway convention, read off its own pictures:

* a wall running north-south (seen edge on) is drawn as its CAP at the wall's top, the room's cream (220, 210, 188)
  five texels wide, as the room draws its east and west walls;
* a wall running east-west (facing the camera) is cut to its foot, as the room cuts its front wall: a cream strip on
  the floor;
* no outline on anything (owner: no keylines on new art). The room's own caps carry a dark edge; these do not.

Every piece is drawn in WORLD metres from its storey's ground centre (x east, y north, z up) and projected as the
village is: a texel row is y + z * cos(elevation), 32 texels a metre (SpriteLightMath: the ground squash 0.64, the
height 0.768). Each is cropped to what it draws and its pivot is the world point named as its ANCHOR, written to
TavernRoomPieces.json beside the pictures; StPetersTavern stands each piece at its anchor and reads the pivots from
that file, and its test holds the geometry below to the C# plan (StPetersTavern.Rooms).

Writes into Assets/_Project/Art/Sprites/Buildings/Tavern/Interior/:
  TavernRoom_Partition   the ground floor's wall between the public room and the backroom, its doorway behind the bar
  TavernRoom_Stair       the backroom's stair flight, up along the east wall to the flat
  TavernRoom_Stairwell   the flat's stairwell: the hole the flight comes up through, railed on its open sides
  TavernRoom_Closet      the flat's bathroom closet walls in the north-west corner, its door in the east wall
and into Assets/_Project/Art/Sprites/Buildings/Tavern/:
  TavernFront_DeliveryDoor  the backroom's street door, over the facade's east window: the shell's own front door,
                            copied texel for texel from cell 2, with a stone step under it
"""
import json, math, os
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "../../.."))
TAVERN = os.path.join(REPO, "Assets/_Project/Art/Sprites/Buildings/Tavern")
INTERIOR = os.path.join(TAVERN, "Interior")

PPM = 32
ELEV = math.asin(0.64)        # SpriteLightMath.CameraElevationDeg: the ground squash is its sine
HEIGHT = math.cos(ELEV)       # 0.768

# ---- the room kit's colours (sampled off Interior_stPetersTavern cell 2 and _stPetersTavernUpper cell 2) ----------
CAP = (220, 210, 188, 255)          # the wall caps
CAP_SHADE = (196, 186, 164, 255)    # the cap's shaded side (one texel), the same cream a step down
TREAD = (152, 113, 74, 255)         # the flat's light plank, for the stair's treads
RISER = (105, 72, 45, 255)          # the flat's dark plank, for the risers
STRINGER = (82, 57, 37, 255)        # the barroom's darkest board, for the stair's side and the rail
WELL = (46, 33, 22, 255)            # the stairwell's depth: the barroom's dark board, in shadow
WELL_EDGE = (82, 57, 37, 255)
RAIL = (116, 89, 60, 255)           # the flat's wainscot brown
RAIL_LIGHT = (152, 113, 74, 255)

# ---- the geometry (world metres from the storey's ground centre). StPetersTavern.Rooms holds the same numbers. ----
OUTER_HALF_W, OUTER_HALF_D = 6.02, 2.8416      # 12.04 m across; 8.88 m deep at the 0.64 squash
INNER_BACK_Y = 2.65                            # the back wall's inner face
GROUND_WALL_Z = 3.5                            # the barroom's wall top (its caps' row, measured)
UPPER_WALL_Z = 1.55                            # the flat's knee wall top (its back wall's row, measured)

PARTITION_X0, PARTITION_X1 = 2.87, 3.17        # the ground floor's dividing wall
PARTITION_DOOR_Y0 = 1.73                       # its doorway runs from here to the back wall, behind the bar

STAIR_X0, STAIR_X1 = 4.97, 5.72                # the flight, along the east wall
STAIR_Y0, STAIR_Y1 = -0.58, 1.92               # its foot (south) and its head (north)
STAIR_RISE = 3.22                              # the barroom's storey (Interiors.json storeyHeightMetres)
STAIR_STEPS = 15

CLOSET_X0, CLOSET_X1 = -4.27, -3.97            # the closet's east wall (north-south)
CLOSET_FRONT_Y0, CLOSET_FRONT_Y1 = 0.92, 1.11  # its front wall (east-west), cut to its foot
CLOSET_DOOR_Y0, CLOSET_DOOR_Y1 = 1.56, 2.07    # the door in its east wall
RAIL_Z = 0.9

CAP_TEXELS = 5


class Canvas:
    """A transparent canvas in world metres: texel (u, v) of world point (x, y, z)."""

    def __init__(self):
        self.ox, self.oy = 7.0, 7.5          # the world point at texel (0, 0) is (-ox, +oy)
        self.im = Image.new("RGBA", (int(14 * PPM), int(14 * PPM)), (0, 0, 0, 0))

    def uv(self, x, y, z=0.0):
        return (x + self.ox) * PPM, (self.oy - (y + z * HEIGHT)) * PPM

    def rect(self, u0, v0, u1, v1, col):
        for v in range(int(round(min(v0, v1))), int(round(max(v0, v1)))):
            for u in range(int(round(min(u0, u1))), int(round(max(u0, u1)))):
                if 0 <= u < self.im.width and 0 <= v < self.im.height:
                    self.im.putpixel((u, v), col)

    def save(self, path, anchor):
        bbox = self.im.getbbox()
        if bbox is None:
            raise SystemExit(f"{path}: nothing drawn")
        crop = self.im.crop(bbox)
        au, av = self.uv(*anchor)
        # Unity's pivot is from the bottom-left, normalised.
        px = (au - bbox[0]) / crop.width
        py = (bbox[3] - av) / crop.height
        crop.save(path)
        return {"w": crop.width, "h": crop.height, "pivotX": round(px, 6), "pivotY": round(py, 6)}


def cap_ns(c, xc, y0, y1, z):
    """A north-south wall's cap at height z, centred on xc: the room's five-texel cream strip, its east texel shaded."""
    u = c.uv(xc, 0)[0] - CAP_TEXELS / 2
    _, v0 = c.uv(0, y1, z)
    _, v1 = c.uv(0, y0, z)
    c.rect(u, v0, u + CAP_TEXELS, v1, CAP)
    c.rect(u + CAP_TEXELS - 1, v0, u + CAP_TEXELS, v1, CAP_SHADE)


def partition():
    c = Canvas()
    cap_ns(c, (PARTITION_X0 + PARTITION_X1) / 2, -OUTER_HALF_D, PARTITION_DOOR_Y0, GROUND_WALL_Z)
    return c, ((PARTITION_X0 + PARTITION_X1) / 2, PARTITION_DOOR_Y0, 0.0)


def stair():
    c = Canvas()
    run = (STAIR_Y1 - STAIR_Y0) / STAIR_STEPS
    rise = STAIR_RISE / STAIR_STEPS
    u0, _ = c.uv(STAIR_X0, 0)
    u1, _ = c.uv(STAIR_X1, 0)
    for i in range(STAIR_STEPS):
        y, z = STAIR_Y0 + i * run, i * rise
        # the riser, facing the camera, then the tread on top of it
        _, va = c.uv(0, y, z + rise)
        _, vb = c.uv(0, y, z)
        c.rect(u0, va, u1, vb, RISER)
        _, vc = c.uv(0, y + run, z + rise)
        c.rect(u0, vc, u1, va, TREAD)
    # the open west side's stringer: a two-texel board along the flight's edge, from the floor to the head
    _, vt = c.uv(0, STAIR_Y1, STAIR_RISE)
    _, vf = c.uv(0, STAIR_Y0, 0)
    c.rect(u0, vt, u0 + 2, vf, STRINGER)
    return c, ((STAIR_X0 + STAIR_X1) / 2, STAIR_Y1, 0.0)


def stairwell():
    c = Canvas()
    u0, _ = c.uv(STAIR_X0, 0)
    u1, _ = c.uv(STAIR_X1, 0)
    _, vn = c.uv(0, STAIR_Y1)
    _, vs = c.uv(0, STAIR_Y0)
    c.rect(u0, vn, u1, vs, WELL)
    c.rect(u0, vn, u1, vn + 2, WELL_EDGE)             # the far edge of the floor, cut
    # the rail on the open west side: a top rail at RAIL_Z along the hole, posts at both ends
    _, vrn = c.uv(0, STAIR_Y1, RAIL_Z)
    _, vrs = c.uv(0, STAIR_Y0, RAIL_Z)
    c.rect(u0, vrn, u0 + 2, vrs + 2, RAIL)
    for y in (STAIR_Y0, STAIR_Y1):
        _, vt = c.uv(0, y, RAIL_Z)
        _, vb = c.uv(0, y)
        c.rect(u0, vt, u0 + 2, vb, RAIL)
    # the rail across the south end (facing the camera): a top rail and balusters every 0.15 m
    c.rect(u0, vrs, u1, vrs + 2, RAIL_LIGHT)
    x = STAIR_X0
    while x <= STAIR_X1 + 1e-6:
        ub, _ = c.uv(x, 0)
        c.rect(ub, vrs + 2, ub + 1, vs, RAIL)
        x += 0.15
    return c, ((STAIR_X0 + STAIR_X1) / 2, STAIR_Y0, 0.0)


def closet():
    c = Canvas()
    xc = (CLOSET_X0 + CLOSET_X1) / 2
    # the east wall's cap, cut through for the door, and its south end standing edge on from the floor to the cap
    cap_ns(c, xc, CLOSET_FRONT_Y0, CLOSET_DOOR_Y0, UPPER_WALL_Z)
    u = c.uv(xc, 0)[0] - CAP_TEXELS / 2
    _, vt = c.uv(0, CLOSET_FRONT_Y0, UPPER_WALL_Z)
    _, vb = c.uv(0, CLOSET_FRONT_Y0)
    c.rect(u, vt, u + CAP_TEXELS, vb, CAP_SHADE)
    cap_ns(c, xc, CLOSET_DOOR_Y1, INNER_BACK_Y, UPPER_WALL_Z)
    # the front wall, cut to its foot: a cream strip on the floor from the west wall to the east wall
    ua, _ = c.uv(-OUTER_HALF_W + 0.3, 0)
    ub, _ = c.uv(CLOSET_X1, 0)
    _, va = c.uv(0, CLOSET_FRONT_Y1)
    _, vb = c.uv(0, CLOSET_FRONT_Y0)
    c.rect(ua, va, ub, vb, CAP)
    c.rect(ua, vb - 1, ub, vb, CAP_SHADE)
    return c, (xc, CLOSET_FRONT_Y0, 0.0)


# ---- the delivery door ------------------------------------------------------------------------------------------
FACING_CELL = 2
DOOR_SRC = (234, 428, 270, 476)      # the front door and its frame in cell 2 (left, top, right, bottom), measured
DELIVERY_CENTRE_U = 404              # over the facade's east window (its glass runs 399..425), clear of the rain barrel
WINDOW_PATCH = (393, 412, 429, 456)  # the east window and its frame, papered over with the wall beside the front door
WALL_SRC_U = 287                     # the clean shingle run between the front door's hood and the next window
STEP_ROWS = (476, 487)               # a stone step from the sill to the foundation's foot
STEP = (120, 118, 112, 255)
STEP_TOP = (150, 147, 138, 255)


def delivery_door():
    side = json.load(open(os.path.join(TAVERN, "Village_stPetersTavern.json")))
    cw, ch, cols = side["cellW"], side["cellH"], side["cols"]
    ox, oy = (FACING_CELL % cols) * cw, (FACING_CELL // cols) * ch
    shell = Image.open(os.path.join(TAVERN, "Village_stPetersTavern.png")).convert("RGBA").crop((ox, oy, ox + cw, oy + ch))
    out = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    l, t, r, b = WINDOW_PATCH
    out.alpha_composite(shell.crop((WALL_SRC_U, t, WALL_SRC_U + (r - l), b)), (l, t))
    door = shell.crop(DOOR_SRC)
    left = DELIVERY_CENTRE_U - door.width // 2
    out.alpha_composite(door, (left, DOOR_SRC[1]))
    for v in range(STEP_ROWS[0], STEP_ROWS[1] + 1):
        for u in range(left - 1, left + door.width + 1):
            out.putpixel((u, v), STEP_TOP if v == STEP_ROWS[0] else STEP)
    # at the shell cell's own size and pivot, like the lit windows
    return out, out.getbbox()


def main():
    os.makedirs(INTERIOR, exist_ok=True)
    pieces = {}
    for stem, fn, storey in (("TavernRoom_Partition", partition, 0), ("TavernRoom_Stair", stair, 0),
                             ("TavernRoom_Stairwell", stairwell, 1), ("TavernRoom_Closet", closet, 1)):
        c, anchor = fn()
        meta = c.save(os.path.join(INTERIOR, stem + ".png"), anchor)
        meta.update({"stem": stem, "storey": storey, "anchorX": anchor[0], "anchorY": anchor[1]})
        pieces[stem] = meta
    door, box = delivery_door()
    door.save(os.path.join(TAVERN, "TavernFront_DeliveryDoor.png"))
    record = {
        "note": "Written by docs/art/st-peters-tavern/make_tavern_rooms.py. Pivots are Unity's (bottom-left, normalised); "
                "each anchor is the world point (metres from its storey's ground centre) the pivot stands on.",
        "ppm": PPM,
        "pieces": list(pieces.values()),
        "deliveryDoorBox": list(box),
        "geometry": {
            "partitionX0": PARTITION_X0, "partitionX1": PARTITION_X1, "partitionDoorY0": PARTITION_DOOR_Y0,
            "stairX0": STAIR_X0, "stairX1": STAIR_X1, "stairY0": STAIR_Y0, "stairY1": STAIR_Y1,
            "closetX0": CLOSET_X0, "closetX1": CLOSET_X1, "closetFrontY0": CLOSET_FRONT_Y0,
            "closetFrontY1": CLOSET_FRONT_Y1, "closetDoorY0": CLOSET_DOOR_Y0, "closetDoorY1": CLOSET_DOOR_Y1,
        },
    }
    with open(os.path.join(INTERIOR, "TavernRoomPieces.json"), "w", newline="\n") as f:
        json.dump(record, f, indent=2)
        f.write("\n")
    for p in pieces.values():
        print(p)
    print("delivery door box", box)


if __name__ == "__main__":
    main()
