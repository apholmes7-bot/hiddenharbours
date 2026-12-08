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
WAINSCOT = (116, 89, 60, 255)       # a cut wall's inside face: the flat's wainscot brown
WAINSCOT_SHADE = (96, 72, 48, 255)  # its east texel, a step down
WAINSCOT_SKIRT = (82, 57, 37, 255)  # the skirting board at its foot: the barroom's darkest board
SILL = (152, 113, 74, 255)          # the doorway's sill board: the flat's light plank
SILL_EDGE = (105, 72, 45, 255)      # its camera-facing edge: the dark plank

# ---- the geometry (world metres from the storey's ground centre). StPetersTavern.Rooms holds the same numbers. ----
OUTER_HALF_W, OUTER_HALF_D = 6.02, 2.8416      # 12.04 m across; 8.88 m deep at the 0.64 squash
INNER_BACK_Y = 2.65                            # the back wall's inner face
GROUND_WALL_Z = 3.5                            # the barroom's wall top (its caps' row, measured)
UPPER_WALL_Z = 1.55                            # the flat's knee wall top (its back wall's row, measured)

PARTITION_X0, PARTITION_X1 = 2.87, 3.17        # the ground floor's dividing wall
PARTITION_DOOR_Y0 = 1.73                       # its doorway runs from here to the back wall, behind the bar
STUB_Z = 0.45                                  # the cut wall's height: a wall base, half the houses' 0.9 m cutH, so
                                               # the doorway behind it still shows from the camera's elevation
JAMB_Z = 0.45                                  # the doorway's far jamb, against the back wall: the wall's height
JAMB_D = 0.12                                  # each jamb's depth along the wall
FRONT_WALL_T = 0.19                            # the front wall's thickness: the partition stops at its inner face
SILL_OVERHANG = 0.03                           # the sill board's lip past the wall's faces
SKIRT_TEXELS = 2
PARTITION_POST_YS = (-1.0, 0.0)                # the posts the partition's two lamps hang on (StPetersTavern.Furniture);
                                               # both south of 0.25, so neither post hides the doorway behind the bar
POST_Z = 2.2                                   # a post's top: over the wall lamp's drawing (53 px, ~2.16 m true)
POST_D = 0.3                                   # a post's depth along the wall (square: the wall's thickness)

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


def stub_face(c, x0, x1, y, z0, z1):
    """A camera-facing end of a cut wall at y, from z0 to z1: the room's wainscot, a lighter board at its foot."""
    u0, _ = c.uv(x0, 0)
    u1, _ = c.uv(x1, 0)
    _, vt = c.uv(0, y, z1)
    _, vb = c.uv(0, y, z0)
    c.rect(u0, vt, u1, vb, WAINSCOT)
    c.rect(u0, vb - SKIRT_TEXELS, u1, vb, WAINSCOT_SKIRT)
    c.rect(u1 - 1, vt, u1, vb, WAINSCOT_SHADE)


def stub_top(c, x0, x1, y0, y1, z):
    """A cut wall's top at height z, its full thickness: the pale cap on the cut, its east texel shaded."""
    u0, _ = c.uv(x0, 0)
    u1, _ = c.uv(x1, 0)
    _, vn = c.uv(0, y1, z)
    _, vs = c.uv(0, y0, z)
    c.rect(u0, vn, u1, vs, CAP)
    c.rect(u1 - 1, vn, u1, vs, CAP_SHADE)


def partition():
    """Round 6: the dividing wall as the village cuts its walls (interiorIsoRig's cutaway 'section'): a stub to
    STUB_Z, its whole thickness, the pale cap on the cut, its camera-facing end in the room's wainscot, then the
    doorway behind the bar: the wall stops, a sill board crosses the floor and a jamb stub stands against the back wall.
    Two posts rise out of it to carry the lamps that hang on it. Round 5 drew only the 3.5 m wall's cap, which floated a
    storey above its own foot and read as a rail."""
    c = Canvas()
    x0, x1 = PARTITION_X0, PARTITION_X1
    front = -OUTER_HALF_D + FRONT_WALL_T
    # the sill board across the doorway, on the floor (drawn first: the jamb and the wall stand in front of it)
    u0, _ = c.uv(x0 - SILL_OVERHANG, 0)
    u1, _ = c.uv(x1 + SILL_OVERHANG, 0)
    _, vn = c.uv(0, INNER_BACK_Y)
    _, vs = c.uv(0, PARTITION_DOOR_Y0)
    c.rect(u0, vn, u1, vs, SILL)
    c.rect(u0, vs - 1, u1, vs, SILL_EDGE)
    # the jamb against the back wall
    stub_face(c, x0, x1, INNER_BACK_Y - JAMB_D, 0.0, JAMB_Z)
    stub_top(c, x0, x1, INNER_BACK_Y - JAMB_D, INNER_BACK_Y, JAMB_Z)
    # then the wall's run from the doorway to the front wall, back to front (the painter's order), broken by the
    # posts its two lamps hang on: the barroom's door-end lamp on its west face, the backroom's on its east face
    north = PARTITION_DOOR_Y0
    for yc in sorted(PARTITION_POST_YS, reverse=True):
        ps, pn = yc - POST_D / 2, yc + POST_D / 2
        stub_top(c, x0, x1, pn, north, STUB_Z)
        stub_face(c, x0, x1, ps, 0.0, POST_Z)
        stub_top(c, x0, x1, ps, pn, POST_Z)
        north = ps
    stub_top(c, x0, x1, front, north, STUB_Z)
    stub_face(c, x0, x1, front, 0.0, STUB_Z)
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
            "partitionStubZ": STUB_Z, "partitionJambZ": JAMB_Z, "partitionPostZ": POST_Z,
            "partitionPostYs": list(PARTITION_POST_YS),"partitionFrontY": round(-OUTER_HALF_D + FRONT_WALL_T, 4),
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
