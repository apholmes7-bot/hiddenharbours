#!/usr/bin/env python3
"""cmb_key_scenes.py: Cumberland's key-scene records, written from the ground plan, every row unplaced.

    python3 docs/design/cmb-key-scenes/tools/cmb_key_scenes.py           # records, identity additions, map sketch, rows table
    python3 docs/design/cmb-key-scenes/tools/cmb_key_scenes.py --check   # writes nothing; fails if a written file would change

Reads only Assets/_Project/Data/Terrain/CumberlandGround/plan.json and its 16-bit height texture (Python 3.9+, Pillow and
numpy for the texture and the sketch). Writes:

  Assets/_Project/Data/KeyScenes/KeyScene_cmb_<name>.asset (+ .meta, a GUID kept once written)
  Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json (+ .meta): each record's identity, appended
  docs/design/cmb-key-scenes/map-sketch.png: the ground with every scene's box and every row's place
  docs/design/cmb-key-scenes/rows.tsv: every row as one line (id, scene, art group, status, kit, at, z, size)

Every place is the plan's own number in Cumberland's ground metres (x east, y north, centre (0, 0)); a row's z is read off
the height texture at its place unless it stands on the apron (+3.4), a lot's pad, a deck or the water. A row's Dir is
the side its front faces (0 N, counterclockwise: 2 W, 4 S, 6 E), as the Nine Mile Creek records carry it. Every record is
Placed: 0 with no PlacementIds: placement is a later, named step. No name is invented: a sign is a board with its lamps,
its lettering a separate layer, and a board that waits for an owner's name says so in cmb.signWaiting.
"""
import hashlib, json, math, os, re, secrets, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..', '..'))
PLAN = 'Assets/_Project/Data/Terrain/CumberlandGround/plan.json'
HEIGHT = 'Assets/_Project/Data/Terrain/CumberlandGround/CumberlandSeabed_HeightTex_plan.png'
DATA = 'Assets/_Project/Data/KeyScenes'
ADDITIONS = 'Assets/Tests/EditMode/Fixtures/DefIdentityAdditions'
DOC = 'docs/design/cmb-key-scenes'
SCRIPT_GUID = '4c5d4ebc05de4cf6957872faaf3cb719'      # HiddenHarbours.World.KeySceneDef
KEYSCENE_TYPE = 'HiddenHarbours.World.KeySceneDef'
APRON_Z = 3.4

# ---- the plan and its ground ---------------------------------------------------------------------------------------------
def rel(p): return os.path.join(ROOT, p)
def sha_file(p):
    with open(rel(p), 'rb') as f: return hashlib.sha256(f.read()).hexdigest()

PLAN_JSON = json.load(open(rel(PLAN), encoding='utf-8'))
_H = None
def ground(x, y):
    """the height texture's metres at (x, y), bilinear over its texel centres"""
    global _H
    if _H is None:
        import numpy as np
        from PIL import Image
        _H = np.array(Image.open(rel(HEIGHT)), dtype=np.float64) * 12.0 / 65535.0 - 6.0
    c = (x + 380.0) * 2.0 - 0.5; r = (280.0 - y) * 2.0 - 0.5
    c0 = max(0, min(1518, int(math.floor(c)))); r0 = max(0, min(1118, int(math.floor(r))))
    tc = min(1.0, max(0.0, c - c0)); tr = min(1.0, max(0.0, r - r0))
    h = (_H[r0, c0] * (1 - tc) * (1 - tr) + _H[r0, c0 + 1] * tc * (1 - tr) + _H[r0 + 1, c0] * (1 - tc) * tr + _H[r0 + 1, c0 + 1] * tc * tr)
    return round(float(h), 2)

def by_id(items, i): return next(x for x in items if x.get('id') == i)
LOTS = {l['id']: l for g in PLAN_JSON['lots'].values() if isinstance(g, list) for l in g}
DOCKS = {x['id']: x for x in PLAN_JSON['marina']['docks']}
DRIVES = {x['id']: x for x in PLAN_JSON['drives']}
PATHS = {x['id']: x for x in PLAN_JSON['paths']}
ROADS = {x['id']: x for x in PLAN_JSON['roads']}
HOLES = {h['n']: h for h in PLAN_JSON['course']['holes']}
BUNKERS = PLAN_JSON['course']['bunkers']
SHAPES = {x['id']: x for x in PLAN_JSON['water']['shapes']}
BROOK = PLAN_JSON['water']['streams'][0]['pts']

def along(pts, step, start=None):
    """points every `step` metres along a polyline, at the middle of each step: [(x, y, ux, uy)]"""
    segs, total = [], 0.0
    for a, b in zip(pts, pts[1:]):
        L = math.hypot(b[0] - a[0], b[1] - a[1]); segs.append((a, b, L, total)); total += L
    n = max(1, int(round(total / step))); s = total / n; out = []
    for k in range(n):
        t = (k + 0.5) * s
        for a, b, L, t0 in segs:
            if t <= t0 + L + 1e-9:
                u = (t - t0) / L if L else 0.0
                out.append((a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u, (b[0] - a[0]) / L, (b[1] - a[1]) / L)); break
    return out, s

def cross(p, q):
    """the first crossing of two polylines"""
    for a, b in zip(p, p[1:]):
        for c, d in zip(q, q[1:]):
            den = (b[0] - a[0]) * (d[1] - c[1]) - (b[1] - a[1]) * (d[0] - c[0])
            if abs(den) < 1e-12: continue
            t = ((c[0] - a[0]) * (d[1] - c[1]) - (c[1] - a[1]) * (d[0] - c[0])) / den
            u = ((c[0] - a[0]) * (b[1] - a[1]) - (c[1] - a[1]) * (b[0] - a[0])) / den
            if 0 <= t <= 1 and 0 <= u <= 1: return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, b[0] - a[0], b[1] - a[1])
    return None

def dir8(ux, uy):
    """the record's facing for a direction in plan metres: 0 N, 2 W, 4 S, 6 E (counterclockwise)"""
    a = math.degrees(math.atan2(-ux, uy)) % 360.0                     # 0 north, counterclockwise positive toward west
    return int(round(a / 45.0)) % 8

FACES = {'N': 0, 'NW': 1, 'W': 2, 'SW': 3, 'S': 4, 'SE': 5, 'E': 6, 'NE': 7}

# ---- one row ---------------------------------------------------------------------------------------------------------------
GROUPS = {'A': 'Group A, the marina', 'B': 'Group B, the resort', 'C': 'Group C, the course', 'D': 'Group D, the beach and shore',
          'E': 'Group E, houses and lanes', 'none': 'in no group of this handoff (owner question)', 'other': 'another lane draws it'}

class Scene:
    def __init__(self, key, name, box, why, waves):
        self.key, self.id, self.name, self.box, self.why, self.waves = key, 'keyscene.cmb_' + key, name, box, why, waves
        self.rows, self.lights = [], []
    def row(self, id_, kind, piece, kit, at, group, status, *, z=None, on='ground', dir_=4, sort_y=None, layer='raised',
            walk='solid', collider='', variants=('today',), tide='', owner='CMB3', host='', anchor='', name='', size=None,
            source='', reuse='', question='', lettering='', waiting='', extra=None):
        if z is None:
            z = APRON_Z if on == 'apron' else ground(at[0], at[1])
        opts = [('cmb.name', name or piece), ('cmb.artGroup', group), ('cmb.status', status)]
        if size: opts.append(('cmb.size', [round(v, 2) for v in size]))
        if source: opts.append(('cmb.source', source))
        if reuse: opts.append(('cmb.reuse', reuse))
        if lettering: opts.append(('cmb.lettering', lettering))
        if waiting: opts.append(('cmb.signWaiting', waiting))
        if question: opts.append(('cmb.question', question))
        for k, v in (extra or {}).items(): opts.append(('cmb.' + k, v))
        opts.append(('cmb.ownerScene', self.id))
        self.rows.append(dict(Id=id_, Kind=kind, Owner=owner, Kit=kit, Piece=piece, At=(round(at[0], 2), round(at[1], 2)),
                              Z=round(z, 2), StandsOn='ground' if on == 'apron' else on, MountHost=host, MountAnchor=anchor,
                              Dir=dir_, SortY=sort_y, Layer=layer, Walk=walk, Collider=collider, Variants=list(variants),
                              WhenTide=tide, Options=opts))
        return self.rows[-1]
    def light(self, piece_id, at, reach, colour='#ffcf86', intensity=0.8, pool=1, preset='', note=''):
        self.lights.append(dict(PieceId=piece_id, Preset=preset, Pool=pool, ReachMetres=reach, At=at, Colour=colour,
                                Intensity=intensity, When='dusk', WhoLights='', Budget=1, Note=note))

# kits: the kit that draws each piece. A planned kit is named by the folder its group's change will add.
KIT = {
    'A': 'CmbMarina (docs/art/rigs/cmb-marina-kit, Group A)', 'B': 'CmbResort (docs/art/rigs/cmb-resort-kit, Group B)',
    'C': 'CmbCourse (docs/art/rigs/cmb-course-kit, Group C)', 'D': 'CmbShore (docs/art/rigs/cmb-shore-kit, Group D)',
    'E': 'CmbHouses (docs/art/rigs/cmb-houses-kit, Group E)',
    'marinaRig': 'MarinaGeo (docs/art/rigs/nmc-marina-kit/marinaRig.js on wharf rig pass 2)',
    'roads': 'road path kit v4 (docs/art/rigs/road-path-kit-v4), ground paint',
}

def r2(v):
    return round(v + 0.0, 2) + 0.0

def drive_in(d0, d1):
    """the unit vector along a drive from the road toward its house"""
    L = math.hypot(d1[0] - d0[0], d1[1] - d0[1]); return ((d1[0] - d0[0]) / L, (d1[1] - d0[1]) / L)

def lot_row(sc, lot_id, kind, piece, group, status, **kw):
    lot = LOTS[lot_id]; b = lot['building']; w, dpt = lot['size']; f = lot['faces']
    fp = lot['footprint']; south = min(p[1] for p in fp)
    return sc.row(b['id'], kind, piece, KIT[group] if group in KIT else group, lot['at'], group, status, z=lot['z'],
                  dir_=FACES[f], sort_y=south, name=lot['name'] + ': ' + b['kind'], size=[w, dpt],
                  source=lot_id + ' (plan.json lots)', collider='the footprint ' + json.dumps(fp), **kw)

def sign_row(sc, id_, host, anchor, at, z, lettering='', waiting='', dir_=4, group='A', name='a sign board'):
    sc.row(id_, 'setPiece', 'signBoard', KIT[group], at, group, 'missing', z=z, on='mount', host=host, anchor=anchor, dir_=dir_,
           layer='raised', walk='none: on the wall', name=name + ' with two gooseneck lamps', lettering=lettering, waiting=waiting,
           extra={'lamps': 'two goosenecks over the board, lit dusk to dawn'})
    sc.light(id_, (0.0, -0.3, 0.4), 3.0, intensity=0.6, preset='gooseneck')

# ==== the scenes ============================================================================================================
SCENES = []
def scene(*a):
    s = Scene(*a); SCENES.append(s); return s

# ---- 1. the marina: the water side --------------------------------------------------------------------------------------------
m = scene('marina', 'The marina: its basin, floats and slips, the bulkhead, the jetty, the breakwater and the ramp',
          [160, 300, -192, -104],
          'The basin the ground dredged to -6 in the point’s lee: the plan’s own first key scene, its docks and berths placed by pass B.',
          'CMB1 (the bulkhead face), CMB4 (floats, berths, fuel), CMB3 (what stands on them)')
for k, (x, y, ux, uy) in enumerate(along([[182, -126], [286, -126]], 8)[0]):
    m.row('structure.cmb_bulkhead_%02d' % k, 'setPiece', 'bulkheadFace', KIT['A'], (x, y), 'A', 'missing', z=APRON_Z, dir_=4,
          sort_y=-126, owner='CMB1', walk='a wall: the apron’s edge, its cap walked over', name='the bulkhead face, an 8 m run',
          size=[8, 0.6, 9.4], source='apron.cmb_marina (plan.json grading)', collider='the face, a line along the run',
          extra={'faceFrom': APRON_Z, 'faceTo': -6, 'note': 'vertical, timber-capped steel sheet piling; rough at its foot'})
for side, x in (('w', 182), ('e', 286)):
    m.row('structure.cmb_bulkhead_return_' + side, 'setPiece', 'bulkheadReturn', KIT['A'], (x, -124), 'A', 'missing', z=APRON_Z,
          dir_=2 if side == 'w' else 6, owner='CMB1', name='the bulkhead’s %s return' % ('west' if side == 'w' else 'east'),
          size=[0.6, 4, 9.4], source='apron.cmb_marina (plan.json grading)', question='Q6')
pier = DOCKS['dock.cmb_main_pier']
m.row('dock.cmb_main_pier', 'setPiece', 'fixedPier', KIT['A'], (225, -133.75), 'A', 'missing', z=APRON_Z, dir_=4, owner='CMB4',
      walk='on: its deck at the apron’s height', layer='raised', name='the main pier, fixed on piles', size=[3, 15.5],
      source='dock.cmb_main_pier (plan.json marina.docks)', question='Q3',
      extra={'planLength': 32, 'piles': 'timber piles every 3 m, cross-braced', 'deck': 'timber, 3 m wide, curbs and cleats'})
m.row('structure.cmb_main_gangway', 'setPiece', 'gangway', KIT['marinaRig'], (225, -149.5), 'A', 'reuse', on='water', z=0.5,
      dir_=4, owner='CMB4', walk='stairs: its treads, between its rails', name='the gangway from the pier head down to the T-head',
      size=[1.2, 16], reuse='MarinaGeo gangway (nmc-marina-kit/marinaRig.js, marinaGangway.js), baked in tide steps as NineMileCreek/WaterSide *_gangway_s0..s8',
      question='Q3', extra={'top': APRON_Z, 'bottomRidesTide': 0.5, 'tideSteps': 9})
m.row('dock.cmb_t_head', 'setPiece', 'walkwayFloat', KIT['marinaRig'], (227, -158), 'A', 'reuse', on='water', z=0.5, dir_=4,
      owner='CMB4', walk='on', name='the T-head float, its outer face the visitors’ berth', size=[50, 3],
      reuse='MarinaGeo float (composite hull) in 10 m modules', source='dock.cmb_t_head (plan.json marina.docks)',
      extra={'freeboard': 0.5, 'riding': 'the tide, 0.5 m over it'})
m.row('dock.cmb_east_pier', 'setPiece', 'walkwayFloat', KIT['marinaRig'], (252, -137), 'A', 'reuse', on='water', z=0.5, dir_=4,
      owner='CMB4', walk='on', name='the east pier float', size=[2.4, 22], reuse='MarinaGeo float (composite hull)',
      source='dock.cmb_east_pier (plan.json marina.docks)', question='Q3')
m.row('structure.cmb_east_gangway', 'setPiece', 'gangway', KIT['marinaRig'], (252, -134), 'A', 'reuse', on='water', z=0.5, dir_=4,
      owner='CMB4', walk='stairs', name='the gangway from the bulkhead down to the east pier', size=[1.2, 16],
      reuse='MarinaGeo gangway, tide steps', question='Q3', extra={'top': APRON_Z, 'bottomRidesTide': 0.5, 'tideSteps': 9})
for side, did, x in (('main', 'dock.cmb_main_pier_fingers', 217.5), ('east', 'dock.cmb_east_pier_fingers', 246.8)):
    for k, line in enumerate(DOCKS[did]['lines']):
        y = line[0][1]; L = abs(line[0][0] - line[1][0])
        m.row('dock.cmb_%s_finger_%d' % (side, k + 1), 'setPiece', 'fingerFloat', KIT['marinaRig'], (x, y), 'A', 'reuse', on='water',
              z=0.5, dir_=2, owner='CMB4', walk='on', name='a finger float, %g m' % L, size=[L, 1], reuse='MarinaGeo finger',
              source=did + ' (plan.json marina.docks)', question='Q3' if side == 'main' else '')
bar = DOCKS['dock.cmb_bar_float']
m.row('dock.cmb_bar_float', 'setPiece', 'barFloat', KIT['marinaRig'], (258.4, -137), 'A', 'reuse', on='water', z=0.6, dir_=4,
      owner='CMB4', walk='on', name='the bar float, the owner’s floating performance area', size=[10, 18],
      reuse='MarinaGeo venue family (marinaRig.js): bar, stage, festoons', source='dock.cmb_bar_float (plan.json marina.docks)', question='Q9')
for part in bar['parts']:
    fp = part['footprint']; cx = sum(p[0] for p in fp) / 4; cy = sum(p[1] for p in fp) / 4
    w = max(p[0] for p in fp) - min(p[0] for p in fp); dd = max(p[1] for p in fp) - min(p[1] for p in fp)
    m.row(part['id'], 'building' if 'bar' in part['id'] else 'setPiece', 'venueBar' if 'bar' in part['id'] else 'venueStage',
          KIT['marinaRig'], (cx, cy), 'A', 'reuse', on='water', z=0.6, dir_=FACES[part['faces']], sort_y=min(p[1] for p in fp),
          owner='CMB4', name=part['name'] + ': ' + part['what'], size=[w, dd], reuse='MarinaGeo venue family', question='Q9')
# the fuel berth's section of the T-head (plan: the pump and the pump-out on its north face)
for pid, piece, x, nm in (('prop.cmb_fuel_pump_gas', 'fuelPump', 238, 'the gasoline pump'), ('prop.cmb_fuel_pump_diesel', 'fuelPump', 242, 'the diesel pump'),
                          ('prop.cmb_pump_out', 'pumpOut', 246.5, 'the sewage pump-out')):
    m.row(pid, 'setPiece', piece, KIT['A'], (x, -156.9), 'A', 'missing', on='water', z=0.5, dir_=0, owner='CMB4', name=nm,
          size=[0.7, 0.5, 1.6], source='dock.cmb_t_head: the fuel pump and the pump-out on its north face', question='Q4',
          reuse='candidates: GasStation dispenser_sDock, Utility fuelPump (look-rule check owed)' if piece == 'fuelPump' else 'MarinaGeo pump-out (marinaRig.js)')
m.row('structure.cmb_fuel_locker', 'setPiece', 'fuelLocker', KIT['A'], (241, -157.9), 'A', 'missing', on='water', z=0.5, dir_=4,
      owner='CMB4', name='the fuel attendant’s locker: hose reels, spill kit, the FUEL board', size=[2.2, 1.2, 2.1], question='Q4')
# the locker faces south, across the T-head's walk, so its board reads from the camera (a north face is never seen)
sign_row(m, 'prop.cmb_fuel_sign', 'structure.cmb_fuel_locker', 'its south face', (241, -158.55), 2.4, lettering='FUEL', dir_=4)
peds = [(223.9, l[0][1]) for l in DOCKS['dock.cmb_main_pier_fingers']['lines']] + \
       [(251.1, l[0][1]) for l in DOCKS['dock.cmb_east_pier_fingers']['lines']] + \
       [(x, -159.2) for x in (210, 220, 230, 240)] + [(226.2, -132), (226.2, -140), (263, -137)]
for k, (x, y) in enumerate(peds):
    floating = y < -141 or x > 250 or y == -159.2
    m.row('prop.cmb_pedestal_%02d' % (k + 1), 'setPiece', 'utilityPedestal', KIT['marinaRig'], (x, y), 'A', 'reuse',
          on='water' if floating else 'ground', z=0.5 if floating else APRON_Z, dir_=4, owner='CMB4',
          name='a power and water pedestal: two outlets, two taps, a light dome', size=[0.35, 0.35, 1.1],
          reuse='MarinaGeo utility pedestal (marinaRig.js)')
    m.light('prop.cmb_pedestal_%02d' % (k + 1), (0, 0, 1.1), 1.6, intensity=0.35, preset='pedestalDome')
for k, (x, y) in enumerate([(224, -131.75), (224, -138.25), (251.2, -130.75), (251.2, -139.75), (215, -157.5), (232, -157.5)]):
    m.row('prop.cmb_dock_box_%d' % (k + 1), 'setPiece', 'dockBox', KIT['A'], (x, y), 'A', 'missing',
          on='ground' if (x == 224) else 'water', z=APRON_Z if x == 224 else 0.5, dir_=6 if x < 250 else 2, owner='CMB3',
          name='a dock box: a white fibreglass locker with a lid', size=[1.5, 0.7, 0.8])
for k, x in enumerate((221, 230, 248)):
    m.row('prop.cmb_dock_cart_%d' % (k + 1), 'setPiece', 'dockCart', KIT['A'], (x, -124.4), 'A', 'missing', on='apron', dir_=4,
          name='a dock cart: a deep tub on two wheels', size=[0.8, 1.4, 0.9], reuse='candidate: Wharf/Decor dockCart (look-rule check owed)')
for k, (x, y, on) in enumerate([(203, -159.2, 'water'), (251, -159.2, 'water'), (253.4, -147.6, 'water'), (205, -125, 'apron'), (270, -125, 'apron')]):
    m.row('prop.cmb_life_ring_%d' % (k + 1), 'setPiece', 'lifeRingPost', 'NmcSetPieces 1.4.0 (docs/art/rigs/nmc-set-pieces-kit/nmcSetPieces.js), lifeRingPost',
          (x, y), 'A', 'reuse', on=on, z=0.5 if on == 'water' else None, dir_=4, name='a life ring on its post',
          reuse='Assets/_Project/Art/Sprites/NineMileCreek/Landing/SetPiece_nmc_lifeRingPost.png')
lamps = [(226.4, -134, 'ground'), (206, -156.9, 'water'), (218, -156.9, 'water'), (232, -156.9, 'water'), (251.5, -156.9, 'water'),
         (253.4, -131, 'water'), (253.4, -144, 'water'), (190, -125, 'apron'), (213, -125, 'apron'), (238, -125, 'apron'),
         (262, -125, 'apron'), (282, -125, 'apron')]
for k, (x, y, on) in enumerate(lamps):
    rid = 'prop.cmb_dock_lamp_%02d' % (k + 1)
    m.row(rid, 'setPiece', 'marinaLamp', KIT['A'], (x, y), 'A', 'missing', on=on, z=0.5 if on == 'water' else APRON_Z, dir_=4,
          name='a marina lamp: a 3.5 m post, a hooded lantern', size=[0.3, 0.3, 3.5])
    m.light(rid, (0, 0, 3.3), 7.0, intensity=0.85)
for gid, x, y in (('prop.cmb_gate_main', 225, -141.2), ('prop.cmb_gate_east', 252, -126.4)):
    m.row(gid, 'setPiece', 'gangwayGate', KIT['marinaRig'], (x, y), 'A', 'reuse', z=APRON_Z, dir_=4, owner='CMB4',
          name='the gate at a gangway’s head', size=[1.4, 0.2, 2.1], reuse='MarinaGeo security gate (marinaRig.js)', question='Q3')
bw = SHAPES['ridge.cmb_breakwater']
pts, step = along(bw['pts'], 8)
for k, (x, y, ux, uy) in enumerate(pts):
    m.row('structure.cmb_breakwater_%02d' % k, 'setPiece', 'rubbleMound', KIT['A'], (x, y), 'A', 'missing', z=3.6, dir_=dir8(-uy, ux),
          owner='CMB1', walk='rough: walkable on its crest, blocked on its sides', name='the breakwater, a %.1f m run of armour stone' % step,
          size=[round(step, 2), 6 + 2 * 1.5 * 9.6], source='ridge.cmb_breakwater (plan.json water.shapes)',
          extra={'crest': 3.6, 'run': [round(ux, 3), round(uy, 3)], 'stone': 'rough grey granite armour, 1 to 2 m blocks'})
m.row('structure.cmb_breakwater_head', 'setPiece', 'rubbleHead', KIT['A'], (214, -186), 'A', 'missing', z=3.6, dir_=2, owner='CMB1',
      name='the breakwater’s rounded head', size=[8, 8], source='ridge.cmb_breakwater')
m.row('navmark.cmb_breakwater_light', 'navMark', 'beacon', 'nav marks (Art/Sprites/Utility/beacon.png)', (215, -186), 'other', 'reuse',
      z=3.6, dir_=4, owner='nav marks', name='the breakwater head’s light', reuse='Art/Sprites/Utility/beacon.png (look-rule check owed)',
      question='Q10')
jt = SHAPES['ridge.cmb_jetty']
pts, step = along(jt['pts'], 8)
for k, (x, y, ux, uy) in enumerate(pts):
    zc = 3.4 - 0.4 * (k + 0.5) / len(pts)
    m.row('structure.cmb_jetty_rubble_%d' % k, 'setPiece', 'rubbleMound', KIT['A'], (x, y), 'A', 'missing', z=zc, dir_=6, owner='CMB1',
          name='the jetty’s rubble flanks, a %.1f m run' % step, size=[round(step, 2), 3 + 2 * 1.25 * 9], source='ridge.cmb_jetty')
    m.row('structure.cmb_jetty_deck_%d' % k, 'setPiece', 'jettyDeck', KIT['A'], (x, y), 'A', 'missing', z=zc, dir_=4, owner='CMB3',
          walk='on', layer='floor', name='the jetty’s deck: timber on its crest, a rail on the basin side', size=[2.4, round(step, 2)],
          source='ridge.cmb_jetty', extra={'run': [round(ux, 3), round(uy, 3)]})
# faces south, not south-west: at a diagonal facing its 5 x 7 letters squeeze until N reads as H
m.row('prop.cmb_no_wake_sign', 'setPiece', 'postSign', KIT['A'], (182.4, -145), 'A', 'missing', z=3.0, dir_=4,
      name='a sign on two posts at the jetty’s head, facing south over the mouth', lettering='NO WAKE', size=[1.4, 0.2, 2.2])
m.row('structure.cmb_launch_ramp', 'setPiece', 'launchRamp', KIT['A'], (166, -136), 'A', 'missing', z=ground(166, -136), dir_=4,
      owner='CMB2', walk='on', layer='floor', name='the launch ramp: grooved concrete, 5 m wide, 1 in 7.9', size=[5, 44],
      source='slip.cmb_launch_ramp (plan.json grading)', extra={'from': [166, -114, 3.2], 'to': [166, -158, -2.4], 'pieces': 'head, run (tiles north to south), toe'})
for k, (x, y, ux, uy) in enumerate(along([[288, -131], [300, -137], [318, -141], [336, -141], [350, -138]], 13)[0]):
    m.row('rock.cmb_point_ledge_%d' % (k + 1), 'rock', 'ledge', KIT['D'], (x, y), 'D', 'missing', dir_=4,
          name='a sandstone ledge at the marina point’s foot',
          source='coast.cmb_marina_point (plan.json coast.sections)')
for k, (x, y) in enumerate([(300, -131), (322, -134), (344, -131)]):
    m.row('structure.cmb_point_bank_%d' % (k + 1), 'setPiece', 'bankFace', KIT['D'], (x, y), 'D', 'missing', dir_=4, owner='CMB1',
          name='the point’s red bank, 3 m tall', size=[20, 1, 3], source='coast.cmb_marina_point', question='Q6')

# ---- 2. the marina ashore -----------------------------------------------------------------------------------------------------
a = scene('marina_ashore', 'The marina ashore: the office and chandlery, the washrooms, the boat shed and the hard',
          [180, 290, -126, -100],
          'The apron behind the bulkhead at +3.4: the plan’s office and shed lots, its car park and hard standing.',
          'CMB3 (the standing marina)')
lot_row(a, 'lot.cmb_marina_office', 'building', 'marinaOffice', 'A', 'missing',
        extra={'holds': 'the office, a chandlery counter, washrooms and showers (the plan)', 'kitchen': 'staff microwave counter',
               'bathroom': 'toilets and showers', 'windows': 'marine: no cross frames'})
sign_row(a, 'prop.cmb_marina_name_board', 'structure.cmb_marina_office', 'the front fascia, over the door', (196, -116.7), 3.4 + 3.2,
         waiting='the marina’s name (none given)', name='the marina’s name board')
sign_row(a, 'prop.cmb_office_sign', 'structure.cmb_marina_office', 'beside the door', (192, -116.7), 3.4 + 2.3, lettering='OFFICE')
sign_row(a, 'prop.cmb_chandlery_sign', 'structure.cmb_marina_office', 'over the shop window', (200.5, -116.7), 3.4 + 2.3, lettering='CHANDLERY')
a.row('structure.cmb_marina_washrooms', 'building', 'washroomBlock', KIT['A'], (185.8, -120.5), 'A', 'missing', z=APRON_Z, dir_=4,
      sort_y=-123, name='the washrooms and showers: a small block of its own by the jetty’s root', size=[6, 5],
      collider='the footprint [[182.8, -123], [188.8, -123], [188.8, -118], [182.8, -118]]', question='Q5',
      extra={'bathroom': 'men’s and women’s washrooms with showers', 'windows': 'high frosted lights, no cross frames'})
sign_row(a, 'prop.cmb_washrooms_sign', 'structure.cmb_marina_washrooms', 'its south face', (185.8, -123.1), 3.4 + 2.2,
         lettering='WASHROOMS  SHOWERS')
lot_row(a, 'lot.cmb_marina_shed', 'building', 'boatShed', 'A', 'missing',
        extra={'holds': 'a boat shed and workshop, its big doors to the apron', 'windows': 'a clerestory of marine lights, no cross frames'})
sign_row(a, 'prop.cmb_shed_sign', 'structure.cmb_marina_shed', 'over the big doors', (248, -119.1), 3.4 + 6.2, lettering='BOAT SHED')
for k, x in enumerate((266, 272, 278)):
    a.row('prop.cmb_boat_cradle_%d' % (k + 1), 'setPiece', 'boatCradle', KIT['A'], (x, -114), 'A', 'missing', z=APRON_Z, dir_=4,
          name='a steel boat cradle for a hull of 8 to 11 m', size=[2.6, 7, 1.6], reuse='candidates: Shipyard/Iso cradle, NineMileCreek/Shore boatCradle (look-rule check owed)',
          source='yard.cmb_marina_hard (plan.json marina.ashore)')
for k, y in enumerate((-109, -118)):
    a.row('prop.cmb_jack_stands_%d' % (k + 1), 'setPiece', 'jackStands', KIT['A'], (282.5, y), 'A', 'missing', z=APRON_Z, dir_=4,
          name='a set of four jack stands and keel blocks', size=[2.2, 5, 1.2])
a.row('prop.cmb_travel_lift', 'setPiece', 'travelLift', KIT['A'], (273, -121), 'A',
      'missing', z=APRON_Z, dir_=4, variants=('travel_lift',), name='a travel lift over a lift well cut in the bulkhead',
      size=[7, 9, 9], question='Q7')   # drawn new (the owner, 2026-12-05): the yard's old picture was speckled
for k in range(3):
    a.row('boat.cmb_hauled_%d' % (k + 1), 'boat', 'hullOnStands', 'NineMileCreek Yard hulls on the hard (Art/Sprites/NineMileCreek/Yard hardA/B/C)',
          (266 + 6 * k, -114), 'other', 'reuse', z=APRON_Z + 1.6, dir_=4, owner='boats lane', name='a hull hauled out on its cradle',
          reuse='Art/Sprites/NineMileCreek/Yard hardA, hardB, hardC', question='Q7')
for k, x in enumerate((206.5, 232.5)):
    rid = 'prop.cmb_car_park_lamp_%d' % (k + 1)
    a.row(rid, 'setPiece', 'marinaLamp', KIT['A'], (x, -114), 'A', 'missing', z=APRON_Z, dir_=4, name='a car park lamp, the marina’s post',
          size=[0.3, 0.3, 4.5])
    a.light(rid, (0, 0, 4.3), 9.0, intensity=0.9)
for k, (x, y, dr) in enumerate([(210, -110, 0), (216, -110, 0), (222, -118, 4), (228, -118, 4)]):
    a.row('vehicle.cmb_marina_car_%d' % (k + 1), 'vehicle', 'parkedCar', KIT['E'], (x, y), 'E', 'missing', z=APRON_Z, dir_=dr,
          name='a parked car, late 1980s', question='Q12')
for k, x in enumerate((240, 256)):
    a.row('prop.cmb_picnic_table_%d' % (k + 1), 'setPiece', 'picnicTable', KIT['A'], (x, -123), 'A', 'reuse', z=APRON_Z, dir_=4,
          name='a picnic table on the promenade', reuse='Art/Sprites/NineMileCreek/FuelStop/SetPiece_picnic.png or Wharf/Decor picnicTable')
for k, x in enumerate((195, 213)):
    a.row('prop.cmb_bench_%d' % (k + 1), 'setPiece', 'bench', KIT['A'], (x, -124.2), 'A', 'reuse', z=APRON_Z, dir_=4,
          name='a bench facing the basin', reuse='Art/Sprites/NineMileCreek/Landing/SetPiece_nmc_bench.png')
a.row('prop.cmb_flagpole', 'setPiece', 'flagpole', KIT['A'], (204, -118), 'A', 'missing', z=APRON_Z, dir_=4,
      name='a flagpole by the office')   # drawn new (the owner, 2026-12-05): the wharf's old picture was speckled
a.row('prop.cmb_bin_screen', 'setPiece', 'binScreen', KIT['marinaRig'], (204.5, -106), 'A', 'reuse', z=APRON_Z, dir_=4,
      name='the bin screen: general, recycling, a bottle bank', reuse='MarinaGeo waste station (marinaRig.js)')
a.row('prop.cmb_waste_oil_tank', 'setPiece', 'oilTank', KIT['marinaRig'], (285, -107.5), 'A', 'reuse', z=APRON_Z, dir_=4,
      name='the bunded waste-oil tank on the hard', reuse='MarinaGeo waste station (marinaRig.js)')

# ---- 3. the resort -----------------------------------------------------------------------------------------------------------
r = scene('resort', 'The resort: the lodge, its cottages, the lawns, the terrace and the walk to the beach',
          [124, 345, -126, -10],
          'The plan’s resort grounds between the road and the shore, less the marina; its lodge and four cottage lots.',
          'CMB3 (the resort’s buildings and grounds)')
lot_row(r, 'lot.cmb_resort_lodge', 'building', 'resortLodge', 'B', 'missing',
        extra={'storeys': 3, 'verandah': 'the whole south front, to the bay', 'kitchen': 'commercial kitchen', 'bathroom': 'guest washrooms; a bath in every room'})
r.row('structure.cmb_resort_dining_front', 'setPiece', 'diningFront', KIT['B'], (201, -69.3), 'B', 'missing', z=6, on='mount',
      host='structure.cmb_resort_lodge', anchor='the west wing, ground floor', dir_=4, name='the dining room and the bar’s front onto the terrace',
      size=[16, 0.6, 4], question='Q8')
sign_row(r, 'prop.cmb_lodge_name_board', 'structure.cmb_resort_lodge', 'over the verandah steps', (225, -69.4), 6 + 4.2,
         waiting='the resort’s name (none given)', group='B', name='the lodge’s name board')
sign_row(r, 'prop.cmb_dining_sign', 'structure.cmb_resort_lodge', 'over the dining room’s doors', (201, -69.6), 6 + 3.0,
         lettering='DINING ROOM', group='B')
designs = ['a', 'b', 'c', 'a']
for k in range(4):
    lot_row(r, 'lot.cmb_resort_cottage_%d' % (k + 1), 'building', 'guestCottage', 'B', 'missing', question='Q8',
            extra={'design': designs[k], 'kitchen': 'a kitchenette', 'bathroom': 'a bathroom with a shower'})
for k, x in enumerate((200, 210, 220, 230, 240, 250)):
    r.row('prop.cmb_terrace_table_%d' % (k + 1), 'setPiece', 'terraceTable', KIT['B'], (x, -76), 'B', 'missing', z=6, dir_=4,
          name='a round terrace table and four chairs', size=[2.2, 2.2, 0.8])
    r.row('prop.cmb_terrace_umbrella_%d' % (k + 1), 'setPiece', 'umbrella', KIT['B'], (x, -76), 'B', 'missing', z=6, dir_=4,
          name='a market umbrella over the table', size=[2.6, 2.6, 2.5], extra={'states': 'open by day, closed at dusk'})
for k, x in enumerate((204, 214, 236, 246)):
    r.row('prop.cmb_lounger_%d' % (k + 1), 'setPiece', 'lounger', KIT['B'], (x, -80.5), 'B', 'missing', z=6, dir_=4,
          name='a wooden lounger on the lawn’s brow', size=[0.7, 1.9, 0.5])
for k, x in enumerate((196, 210, 240, 254)):
    r.row('prop.cmb_planter_%d' % (k + 1), 'setPiece', 'planter', KIT['B'], (x, -70.6), 'B', 'missing', z=6, dir_=4,
          name='a painted timber planter at the verandah’s foot', size=[1.2, 0.6, 0.6])
for k, x in enumerate((206, 225, 244)):
    r.row('prop.cmb_lawn_bench_%d' % (k + 1), 'setPiece', 'bench', KIT['B'], (x, -81.6), 'B', 'reuse', z=6, dir_=4,
          name='a bench on the brow over the marina', reuse='Art/Sprites/NineMileCreek/Landing/SetPiece_nmc_bench.png')
r.row('prop.cmb_croquet_set', 'setPiece', 'croquetSet', KIT['B'], (160, -55), 'B', 'missing', dir_=4,
      name='croquet hoops and a stake on the west lawn', size=[14, 8, 0.4], source='lawn.cmb_resort_west_lawn (plan.json resort.grounds)')
pts, step = along(PATHS['path.cmb_beach_walk']['pts'], 8)
for k, (x, y, ux, uy) in enumerate(pts):
    zz = ground(x, y)
    r.row('structure.cmb_boardwalk_%02d' % k, 'setPiece', 'boardwalk', KIT['B'], (x, y), 'B', 'missing', z=zz, dir_=dir8(ux, uy),
          walk='on', layer='floor', name='the boardwalk to the beach, a %.1f m piece' % step, size=[1.8, round(step, 2)],
          source='path.cmb_beach_walk (plan.json paths)', extra={'run': [round(ux, 3), round(uy, 3)], 'pieces': 'straight, bend, steps, end: they tile both ways'})
r.row('structure.cmb_marina_steps', 'setPiece', 'bankSteps', KIT['B'], (223, -93), 'B', 'missing', z=ground(223, -93), dir_=4,
      walk='stairs', name='the steps down the bank from the lodge to the apron', size=[1.8, 24],
      source='path.cmb_marina_steps (plan.json paths)', extra={'from': [225, -69, 6], 'to': [222, -104, APRON_Z], 'landings': 2})
lampath = along(PATHS['path.cmb_beach_walk']['pts'], 20)[0] + along(PATHS['path.cmb_cottage_walk']['pts'], 20)[0]
for k, (x, y, ux, uy) in enumerate(lampath):
    rid = 'prop.cmb_resort_path_lamp_%02d' % (k + 1)
    r.row(rid, 'setPiece', 'pathLamp', KIT['B'], (x - uy * 1.6, y + ux * 1.6), 'B', 'missing', dir_=4,
          name='a resort path lamp: a low post with a lantern', size=[0.25, 0.25, 1.4])
    r.light(rid, (0, 0, 1.3), 4.0, intensity=0.55)
r.row('prop.cmb_resort_gate_sign', 'setPiece', 'gateSign', KIT['B'], (238.5, 1.5), 'B', 'missing', dir_=0,
      name='the resort’s sign at its gate on the road, on two posts with two lamps', size=[2.4, 0.4, 2.4],
      waiting='the resort’s name (none given)', question='Q1')
r.light('prop.cmb_resort_gate_sign', (0, 0.3, 2.4), 3.0, intensity=0.6, preset='gooseneck')
r.row('prop.cmb_resort_flagpole', 'setPiece', 'flagpole', KIT['A'], (190, -74), 'B', 'missing', z=6, dir_=4,
      name='a flagpole on the front lawn')   # the marina's flagpole picture (cmb-marina-kit), drawn new at the owner's word of 2026-12-05

# ---- 4. the clubhouse ---------------------------------------------------------------------------------------------------------
c = scene('clubhouse', 'The clubhouse, the 18th green and the 1st tee',
          [190, 306, 0, 143],
          'The plan’s keyscene.cmb_clubhouse: the club’s building, the green below it and the tee beside it, the cart path’s start.',
          'CMB3 (the club)')
lot_row(c, 'lot.cmb_clubhouse', 'building', 'clubhouse', 'C', 'missing',
        extra={'deck': 'east, over the 18th green', 'holds': 'the club room, the pro shop, the locker rooms', 'kitchen': 'a grill kitchen',
               'bathroom': 'locker rooms with toilets and showers'})
sign_row(c, 'prop.cmb_club_name_board', 'structure.cmb_clubhouse', 'over the front door', (240, 52.8), 6 + 3.4,
         waiting='the club’s name (none given)', group='C', name='the club’s name board')
sign_row(c, 'prop.cmb_pro_shop_sign', 'structure.cmb_clubhouse', 'over the pro shop’s door', (230, 52.8), 6 + 2.4,
         lettering='PRO SHOP', group='C')
c.row('prop.cmb_club_gate_sign', 'setPiece', 'gateSign', KIT['C'], (226, 16), 'C', 'missing', dir_=4,
      name='the club’s sign at its drive, on two posts with two lamps', size=[2.4, 0.4, 2.4], waiting='the club’s name (none given)', question='Q1')
c.light('prop.cmb_club_gate_sign', (0, -0.3, 2.4), 3.0, intensity=0.6, preset='gooseneck')
c.row('structure.cmb_cart_shed', 'building', 'cartShed', KIT['C'], (203, 60), 'C', 'missing', dir_=6, sort_y=57,
      name='the cart shed: an open-fronted shed for eight carts, its doors to the cart path', size=[12, 6],
      collider='the footprint [[197, 57], [209, 57], [209, 63], [197, 63]]', question='Q11')
for k, (y, dr) in enumerate([(55.5, 6), (58.5, 6), (61.5, 2), (64.5, 4)]):
    c.row('vehicle.cmb_golf_cart_%d' % (k + 1), 'vehicle', 'golfCart', KIT['C'], (211.5, y), 'C', 'missing', dir_=dr,
          name='a parked golf cart (drawn at four facings)', size=[1.2, 2.4, 1.8])
for k, (x, y, dr) in enumerate([(236, 49, 4), (244, 49, 4)]):
    c.row('vehicle.cmb_golf_cart_%d' % (k + 5), 'vehicle', 'golfCart', KIT['C'], (x, y), 'C', 'missing', dir_=dr,
          name='a golf cart at the clubhouse door', size=[1.2, 2.4, 1.8])
c.row('prop.cmb_bag_rack', 'setPiece', 'bagRack', KIT['C'], (250, 50.5), 'C', 'missing', dir_=4, name='a bag rack by the door', size=[2.4, 0.6, 1.0])

def hole_kit(sc, n, tee=True, green=True):
    h = HOLES[n]
    if tee and h.get('tee'):
        tx, ty = h['tee']; nxt = h['line'][1] if len(h.get('line', [])) > 1 else (tx - 10, ty)
        ux, uy = nxt[0] - tx, nxt[1] - ty; L = math.hypot(ux, uy) or 1; ux, uy = ux / L, uy / L
        sc.row('prop.cmb_tee_markers_%d' % n, 'setPiece', 'teeMarkers', KIT['C'], (tx, ty), 'C', 'missing', dir_=dir8(ux, uy), walk='none: on the turf',
               layer='floor', name='hole %d’s tee markers, a pair' % n, size=[3, 0.3, 0.3], source=h['id'] + ' (plan.json course.holes)')
        sx, sy = tx - uy * 5.5, ty + ux * 5.5
        sc.row('prop.cmb_ball_washer_%d' % n, 'setPiece', 'ballWasher', KIT['C'], (sx, sy), 'C', 'missing', dir_=dir8(ux, uy),
               name='a ball washer on its post, a towel and a bin', size=[0.6, 0.4, 1.1])
        sc.row('prop.cmb_tee_bench_%d' % n, 'setPiece', 'bench', KIT['C'], (sx - ux * 2.5, sy - uy * 2.5), 'C', 'missing', dir_=dir8(ux, uy),
               name='a slatted bench at the tee', size=[1.6, 0.6, 0.8])
        sc.row('prop.cmb_hole_sign_%d' % n, 'setPiece', 'holeSign', KIT['C'], (tx + uy * 5.5, ty - ux * 5.5), 'C', 'missing', dir_=dir8(ux, uy),
               name='the hole’s board: its number, par and a plan of the hole', size=[0.8, 0.2, 1.2],
               lettering='HOLE %d  PAR %d' % (n, h['par']))
    if green and h.get('green'):
        gx, gy = h['green']
        sc.row('prop.cmb_green_flag_%d' % n, 'setPiece', 'greenFlag', KIT['C'], (gx, gy), 'C', 'missing', dir_=4, walk='none',
               name='hole %d’s flag in its cup' % n, size=[0.6, 0.1, 2.3], source=h['id'] + ' (plan.json course.holes)',
               extra={'cloth': 'a plain flag, numbered %d' % n})
hole_kit(c, 1, green=False); hole_kit(c, 18)
def bunker_row(sc, k):
    x, y, rr = BUNKERS[k - 1]
    sc.row('prop.cmb_bunker_edge_%d' % k, 'setPiece', 'bunkerEdge', KIT['C'], (x, y), 'C', 'missing', dir_=4, walk='on', layer='floor',
           name='bunker %d’s lip: a turf edge over the sand, in pieces round a %g m bowl' % (k, rr), size=[2 * rr, 2 * rr],
           source='plan.json course.bunkers[%d]' % (k - 1), question='Q11')
for k in (8, 9): bunker_row(c, k)
for k, (x, y) in enumerate([(236, 30), (236, 44)]):
    rid = 'prop.cmb_club_drive_lamp_%d' % (k + 1)
    c.row(rid, 'setPiece', 'pathLamp', KIT['C'], (x, y), 'C', 'missing', dir_=4, name='a lamp on the club’s drive', size=[0.25, 0.25, 3.2])
    c.light(rid, (0, 0, 3.0), 6.0, intensity=0.7)

# ---- 5. the course --------------------------------------------------------------------------------------------------------------
g = scene('course', 'The course: holes 1 to 4 and the 5th tee, the brook and its bridges, the two ponds',
          [-150, 380, 34, 280],
          'The mown ground north of the road: the furniture of the four holes in the frame, and the two crossings of the brook.',
          'CMB3 (the course furniture), CMB2 (the cart path)')
for n in (2, 3, 4, 5): hole_kit(g, n)
for n in (1,):
    gx, gy = HOLES[1]['green']
    g.row('prop.cmb_green_flag_1', 'setPiece', 'greenFlag', KIT['C'], (gx, gy), 'C', 'missing', dir_=4, walk='none',
          name='hole 1’s flag in its cup', size=[0.6, 0.1, 2.3], source='hole.cmb_1 (plan.json course.holes)', extra={'cloth': 'a plain flag, numbered 1'})
for k in range(1, 8): bunker_row(g, k)
cp = cross(PATHS['path.cmb_cart_path']['pts'], BROOK); hl = cross(HOLES[1]['line'], BROOK)
for rid, X, nm, w in (('structure.cmb_cart_bridge', cp, 'the cart path’s bridge over the brook', 2.6),
                      ('structure.cmb_fairway_footbridge', hl, 'a footbridge over the brook on hole 1’s line', 1.6)):
    x, y, ux, uy = X; L = math.hypot(ux, uy); ux, uy = ux / L, uy / L
    g.row(rid, 'setPiece', 'footbridge', KIT['C'], (x, y), 'C', 'missing', dir_=dir8(ux, uy), walk='on: its deck, between its rails',
          layer='raised', name=nm + ': timber, square to the way it carries', size=[w, 7],
          source='the crossing of %s with stream.cmb_brook (plan.json)' % ('path.cmb_cart_path' if 'cart' in rid else 'hole.cmb_1'),
          extra={'run': [round(ux, 3), round(uy, 3)], 'square': 'the deck runs along the way, its ends square to it'})
for k, (x, y) in enumerate([(-96, 228), (340, 158)]):
    g.row('prop.cmb_pond_bench_%d' % (k + 1), 'setPiece', 'bench', KIT['C'], (x, y), 'C', 'missing', dir_=0 if k == 0 else 2,
          name='a bench by the %s pond' % ('west' if k == 0 else 'east'), size=[1.6, 0.6, 0.8])

# ---- 6. the north beach --------------------------------------------------------------------------------------------------------
b = scene('north_beach', 'The north beach: the bank top, the stairs, the sand and the swimming line',
          [20, 110, -280, -180],
          'The plan’s north beach on Cumberland’s side of the seam: the shore wood’s path ends on the bank top at (40, -246).',
          'CMB3 (the beach), CMB1 (the bank)')
b.row('structure.cmb_beach_canteen', 'building', 'canteen', KIT['D'], (31, -240), 'D', 'missing', z=6, dir_=6, sort_y=-243,
      name='the beach canteen: a hatch, a counter, shutters', size=[6, 4],
      collider='the footprint [[28, -242], [34, -242], [34, -238], [28, -238]]', extra={'kitchen': 'a fryer and a grill behind the hatch', 'bathroom': 'none: the change huts’ toilet'})
sign_row(b, 'prop.cmb_canteen_sign', 'structure.cmb_beach_canteen', 'over the hatch', (34.1, -240), 6 + 2.4, lettering='CANTEEN', dir_=6, group='D')
for k, y in enumerate((-251, -256)):
    b.row('structure.cmb_change_hut_%d' % (k + 1), 'building', 'changeHut', KIT['D'], (32, y), 'D', 'missing', z=6, dir_=6, sort_y=y - 1.5,
          name='a change hut: two cubicles, %s' % ('and a toilet' if k == 0 else 'and a cold shower outside'), size=[4, 3])
b.row('structure.cmb_beach_stairs', 'setPiece', 'beachStairs', KIT['D'], (45.5, -246), 'D', 'missing', z=ground(45.5, -246), dir_=6,
      walk='stairs', name='the stairs down the bank from the path’s end to the sand', size=[1.4, 9],
      extra={'from': [41, -246, ground(41, -246)], 'to': [50, -246, ground(50, -246)]})
b.row('prop.cmb_lifeguard_chair', 'setPiece', 'lifeguardChair', KIT['D'], (51, -238), 'D', 'missing', dir_=6,
      name='the lifeguard chair: a tall white frame, a seat, a ladder', size=[1.4, 1.4, 2.8], extra={'states': 'manned in summer by day'})
for k, (x, y) in enumerate([(51.5, -252), (52, -258), (51, -262), (51.5, -231)]):
    b.row('prop.cmb_beach_umbrella_%d' % (k + 1), 'setPiece', 'beachUmbrella', KIT['D'], (x, y), 'D', 'missing', dir_=4,
          variants=('today', 'summer_day'), name='a beach umbrella, open', size=[2, 2, 2])
    b.row('prop.cmb_beach_towel_%d' % (k + 1), 'setPiece', 'beachTowel', KIT['D'], (x + 0.6, y - 1.4), 'D', 'missing', dir_=4,
          variants=('today', 'summer_day'), walk='on', layer='floor', name='a towel on the sand', size=[0.8, 1.8])
for k, (x, y, ux, uy) in enumerate(along([[44, -270], [42, -258], [41.5, -250]], 6)[0] + along([[42, -242], [45, -226], [50, -206]], 6)[0]):
    b.row('prop.cmb_dune_fence_%d' % (k + 1), 'setPiece', 'duneFence', KIT['D'], (x, y), 'D', 'missing', dir_=dir8(-uy, ux),
          name='a run of snow fence on the bank’s crest, slats and wire', size=[6, 0.1, 1.2])
for k, y in enumerate((-266, -258, -250, -242, -234, -226)):
    b.row('prop.cmb_swim_buoy_%d' % (k + 1), 'setPiece', 'swimBuoy', KIT['D'], (72, y), 'D', 'missing', on='water', z=0, dir_=4,
          walk='none: in the water', name='a float of the swimming line, roped to the next', size=[0.5, 0.5, 0.4],
          extra={'riding': 'the tide; on the flat at a spring low'})

# ---- 7. the village -------------------------------------------------------------------------------------------------------------
v = scene('village', 'The village: five houses along the road to Rocky Point, the hall and the church',
          [-196, 36, -128, 2],
          'The plan’s village between the fork and the brook wood: five house lots, the hall and the church, each with its drive.',
          'CMB3 (the houses), CMB2 (the road and drives)')
for k in range(1, 6):
    lot = LOTS['lot.cmb_house_%d' % k]
    lot_row(v, 'lot.cmb_house_%d' % k, 'building', 'house', 'E', 'missing', question='Q2',
            extra={'kitchen': 'a full kitchen', 'bathroom': 'a bathroom with a tub', 'interior': 'closed for now: exteriors only',
                   'forSale': 'home.cumberland_two_storey' if k == 4 else ''})
    x, y = lot['at']; dr = FACES[lot['faces']]
    v.row('structure.cmb_garage_%d' % k, 'building', 'garage', KIT['E'], (x + 9.5, y), 'E', 'missing', z=6, dir_=dr, sort_y=y - 3.5,
          name='house %d’s garage, one bay' % k, size=[5, 7], question='Q2')
    d0, d1 = DRIVES['drive.cmb_house_%d_drive' % k]['pts'][:2]; du = drive_in(d0, d1)
    # the mailbox beside its drive just off the road (the drive starts on the road's centre line; 4.5 m in clears the 3.5 m of asphalt and
    # shoulder), its door to the road
    v.row('prop.cmb_mailbox_%d' % k, 'setPiece', 'mailbox', KIT['E'], (r2(d0[0] + du[0] * 4.5 + 2.2), r2(d0[1] + du[1] * 4.5)), 'E', 'reuse', dir_=4 if d0[1] < y else 0,
          name='house %d’s mailbox on its post' % k, reuse='NineMileCreek/Shore mailbox (NmcShorePieces mailbox), drawn through cmb-houses-kit')
    side = 1 if lot['faces'] == 'N' else -1
    v.row('prop.cmb_front_fence_%d' % k, 'setPiece', 'picketFence' if k % 2 else 'stoneWall', KIT['E'], (x - 4, y + side * 6.5), 'E', 'missing',
          dir_=dr, name='house %d’s front %s, a 6 m run' % (k, 'picket fence' if k % 2 else 'low stone wall'), size=[6, 0.3, 1.0])
    v.row('vehicle.cmb_house_car_%d' % k, 'vehicle', 'parkedCar', KIT['E'], (x, y + side * 9), 'E', 'missing', dir_=dr,
          name='house %d’s car in the drive' % k, question='Q12')
lot_row(v, 'lot.cmb_hall', 'building', 'communityHall', 'none', 'missing', question='Q13', extra={'kitchen': 'a hall kitchen', 'bathroom': 'two washrooms'})
lot_row(v, 'lot.cmb_church', 'building', 'church', 'none', 'missing', question='Q13', extra={'bathroom': 'one washroom'})
for k, (x, y, ux, uy) in enumerate(along([[-190, -100], [-176, -88], [-160, -76], [-140, -64], [-115, -54], [-85, -46], [-55, -40], [-25, -36], [5, -33], [35, -31]], 45)[0]):
    rid = 'prop.cmb_street_lamp_%02d' % (k + 1)
    v.row(rid, 'setPiece', 'streetLamp', KIT['E'], (x - uy * 5.5, y + ux * 5.5), 'E', 'missing', dir_=4,
          name='a street lamp on a wooden pole, a cobra head')
    v.light(rid, (0, -1.2, 7.5), 12.0, intensity=0.9)
v.row('road.cmb_rocky_point_road', 'setPiece', 'road', KIT['roads'], (-80, -46), 'E', 'missing', z=6, dir_=6, owner='CMB2', walk='on',
      layer='floor', name='the road to Rocky Point: asphalt, 5.8 m, in tiling pieces', size=[5.8, 600],
      source='road.cmb.rocky_point_road (plan.json roads)', extra={'pieces': 'straight, bend, T, end, the Y at the fork: they tile both ways'})

# ---- 8. the fork --------------------------------------------------------------------------------------------------------------
f = scene('fork', 'The fork and the store', [-236, -156, -155, -85],
          'The plan’s keyscene.cmb_fork: the Y where the road to Rocky Point leaves Route 91, the store in its south angle.',
          'CMB2 (the roads), CMB3 (the store)')
f.row('road.cmb_fork_y', 'setPiece', 'roadY', KIT['roads'], (-200.3, -110), 'E', 'missing', z=6, dir_=0, owner='CMB2', walk='on', layer='floor',
      name='the Y: the road to Rocky Point bearing off north-east from Route 91', size=[24, 24], source='junction.cmb_fork (plan.json junctions)')
lot_row(f, 'lot.cmb_store', 'building', 'generalStore', 'none', 'missing', question='Q13',
        extra={'holds': 'a general store and gas bar, its porch to Route 91', 'kitchen': 'a deli counter', 'bathroom': 'a customer washroom'})
for k, y in enumerate((-119, -125)):
    f.row('prop.cmb_store_pump_%d' % (k + 1), 'setPiece', 'gasPump', 'GasStation iso (docs/art/rigs/gas-station-rig)', (-193, y), 'other', 'reuse',
          z=6, dir_=2, name='a gas pump on the forecourt island', reuse='Art/Sprites/GasStation/Iso or NineMileCreek/FuelStop pumps (look-rule check owed)')
f.row('prop.cmb_fork_sign', 'setPiece', 'roadSign', KIT['E'], (-195, -101), 'E', 'missing', z=6, dir_=4,
      name='the direction board at the fork, on two posts', size=[1.8, 0.2, 2.2], waiting='the place names on it (owner to confirm)', question='Q1')
f.row('prop.cmb_fork_stop_sign', 'setPiece', 'stopSign', 'NineMileCreek FuelStop stopSign', (-196, -104), 'other', 'reuse', z=6, dir_=3,
      name='a stop sign where the road to Rocky Point meets Route 91', lettering='STOP', reuse='Art/Sprites/NineMileCreek/FuelStop/SetPiece_stopSign.png')
for k, (x, y, dr) in enumerate([(-205.5, -112, 6), (-193, -129, 2)]):   # each lamp's arm reaches over Route 91: east from the west side, west from the east
    rid = 'prop.cmb_fork_lamp_%d' % (k + 1)
    f.row(rid, 'setPiece', 'streetLamp', KIT['E'], (x, y), 'E', 'missing', z=6, dir_=dr, name='a street lamp at the fork')
    f.light(rid, (0, -1.2, 7.5), 12.0, intensity=0.9)
f.row('prop.cmb_south_farm_mailbox', 'setPiece', 'mailbox', KIT['E'], (-204, -147.5), 'E', 'reuse', z=6, dir_=6,
      name='the south farm’s mailbox at its lane', reuse='NineMileCreek/Shore mailbox (NmcShorePieces mailbox), drawn through cmb-houses-kit')
f.row('prop.cmb_south_farm_gate', 'setPiece', 'farmGate', KIT['E'], (-212, -150), 'E', 'missing', z=6, dir_=6,
      name='a five-bar farm gate across the lane, open', size=[3.5, 0.2, 1.3], extra={'states': 'open, shut'})
f.row('road.cmb_south_farm_lane', 'setPiece', 'lane', KIT['roads'], (-228, -150), 'E', 'missing', z=6, dir_=2, owner='CMB2', walk='on', layer='floor',
      name='the south farm lane: gravel, 3.5 m', size=[3.5, 58], source='lane.cmb_south_farm_lane (plan.json lanes)')

# ---- 9. Route 91 ---------------------------------------------------------------------------------------------------------------
q = scene('route_91', 'Route 91 between the seam and the fork: its two houses and its hedges', [-236, -150, -280, -155],
          'Cumberland’s side of Route 91 north of Nine Mile Creek’s street end: two house lots, one of them a home for sale.',
          'CMB2 (the road), CMB3 (the houses)')
for k in (1, 2):
    lot = LOTS['lot.cmb_route_house_%d' % k]; x, y = lot['at']; dr = FACES[lot['faces']]
    lot_row(q, 'lot.cmb_route_house_%d' % k, 'building', 'house', 'E', 'missing', question='Q2',
            extra={'kitchen': 'a full kitchen', 'bathroom': 'a bathroom with a tub', 'interior': 'closed for now: exteriors only',
                   'forSale': 'home.cumberland_route_bungalow' if k == 1 else ''})
    ox = 9.5 if dr in (2, 6) else 0
    q.row('structure.cmb_route_garage_%d' % k, 'building', 'garage', KIT['E'], (x, y - 9.5), 'E', 'missing', z=6, dir_=dr, sort_y=y - 13,
          name='route house %d’s garage' % k, size=[7, 5], question='Q2')
    d0, d1 = DRIVES['drive.cmb_route_house_%d_drive' % k]['pts'][:2]; du = drive_in(d0, d1)
    q.row('prop.cmb_route_mailbox_%d' % k, 'setPiece', 'mailbox', KIT['E'], (r2(d0[0] + du[0] * 4.5), r2(d0[1] + du[1] * 4.5 + 2)), 'E', 'reuse', dir_=dr,
          name='route house %d’s mailbox at the road' % k, reuse='NineMileCreek/Shore mailbox (NmcShorePieces mailbox), drawn through cmb-houses-kit')
for hid in ('hedge.cmb_route_west_1', 'hedge.cmb_route_west_2'):
    h = by_id(PLAN_JSON['hedges']['lines'], hid); mid = h['pts'][len(h['pts']) // 2]
    q.row('plant.cmb_' + hid.split('.cmb_')[1], 'plant', 'hedgeRun', KIT['E'], mid, 'E', 'missing', dir_=6,
          name='a hawthorn and wild rose hedge on its low bank, along Route 91', size=[2, h.get('length_m') or 30],
          source=hid + ' (plan.json hedges)', extra={'pts': h['pts']})
q.row('road.cmb_route_91', 'setPiece', 'road', KIT['roads'], (-193, -220), 'E', 'missing', z=6, dir_=0, owner='CMB2', walk='on', layer='floor',
      name='Route 91: asphalt, 5.8 m, in tiling pieces', size=[5.8, 170], source='road.cmb.route_91 (plan.json roads)')

# ==== writing =============================================================================================================
def yq(s):
    """a YAML scalar as Unity's Force Text writes it: plain when it can be, else single-quoted"""
    s = str(s)
    if s == '': return ''
    if re.search(r"[:#'\"{}\[\],&*!|>%@`]|^[-?\s]|\s$", s) or s in ('true', 'false', 'null', '~') or re.match(r'^-?\d', s):
        return "'" + s.replace("'", "''") + "'"
    return s
def num(v):
    v = round(float(v), 4)
    return str(int(v)) if v == int(v) else repr(v)

def record_text(sc):
    src = '%s, sha256 %s; %s, sha256 %s; written by %s/tools/cmb_key_scenes.py' % (PLAN, sha_file(PLAN), HEIGHT, sha_file(HEIGHT), DOC)
    L = ['%YAML 1.1', '%TAG !u! tag:unity3d.com,2011:', '--- !u!114 &11400000', 'MonoBehaviour:', '  m_ObjectHideFlags: 0',
         '  m_CorrespondingSourceObject: {fileID: 0}', '  m_PrefabInstance: {fileID: 0}', '  m_PrefabAsset: {fileID: 0}', '  m_GameObject: {fileID: 0}',
         '  m_Enabled: 1', '  m_EditorHideFlags: 0', '  m_Script: {fileID: 11500000, guid: %s, type: 3}' % SCRIPT_GUID,
         '  m_Name: KeyScene_cmb_' + sc.key, '  m_EditorClassIdentifier: HiddenHarbours.World::HiddenHarbours.World.KeySceneDef',
         '  Id: ' + sc.id, '  DisplayName: ' + yq(sc.name), '  RegionId: region.cumberland', '  Source: ' + yq(src), '  Placed: 0', '  Pieces:']
    for rw in sc.rows:
        L += ['  - Id: ' + rw['Id'], '    Kind: ' + rw['Kind'], '    Owner: ' + yq(rw['Owner']), '    Kit: ' + yq(rw['Kit']), '    Piece: ' + rw['Piece'],
              '    State: ', '    At: {x: %s, y: %s}' % (num(rw['At'][0]), num(rw['At'][1])), '    Z: ' + num(rw['Z']), '    StandsOn: ' + rw['StandsOn'],
              '    MountHost: ' + yq(rw['MountHost']), '    MountAnchor: ' + yq(rw['MountAnchor']), '    HasFoot: 0', '    Foot: {x: 0, y: 0}',
              '    Dir: %d' % rw['Dir'], '    HasSortY: %d' % (1 if rw['SortY'] is not None else 0), '    SortY: ' + num(rw['SortY'] or 0),
              '    Layer: ' + yq(rw['Layer']), '    Walk: ' + yq(rw['Walk']), '    Collider: ' + yq(rw['Collider']), '    Variants:']
        L += ['    - ' + yq(vv) for vv in rw['Variants']]
        L += ['    WhenTide: ' + yq(rw['WhenTide']), '    Words: []', '    Options:']
        for k, val in rw['Options']:
            L += ['    - Key: ' + yq(k), '      Value: ' + yq(json.dumps(val, ensure_ascii=False))]
    if sc.lights:
        L.append('  Lights:')
        for lt in sc.lights:
            L += ['  - PieceId: ' + lt['PieceId'], '    Preset: ' + yq(lt['Preset']), '    Pool: %d' % lt['Pool'], '    ReachMetres: ' + num(lt['ReachMetres']),
                  '    At: {x: %s, y: %s, z: %s}' % tuple(num(c) for c in lt['At']), "    Colour: '%s'" % lt['Colour'], '    Intensity: ' + num(lt['Intensity']),
                  '    When: ' + lt['When'], '    WhoLights: ', '    Budget: %d' % lt['Budget'], '    Note: ' + yq(lt['Note'])]
    else:
        L.append('  Lights: []')
    L += ['  RetiredIds: []', '  PlacementIds: []', '']
    return '\n'.join(L)

def asset_meta(guid): return 'fileFormatVersion: 2\nguid: %s\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' % guid
def text_meta(guid): return 'fileFormatVersion: 2\nguid: %s\nTextScriptImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n' % guid
def old_guid(meta):
    p = rel(meta)
    if not os.path.exists(p): return None
    mm = re.search(r'^guid: ([0-9a-f]{32})', open(p, encoding='utf-8').read(), re.M); return mm.group(1) if mm else None

def tree_guids():
    out = set()
    for base in ('Assets', 'Packages', 'ProjectSettings'):
        for dp, dn, fn in os.walk(rel(base)):
            for n in fn:
                if n.endswith('.meta'):
                    mm = re.search(r'^guid: ([0-9a-f]{32})', open(os.path.join(dp, n), encoding='utf-8', errors='replace').read(), re.M)
                    if mm: out.add(mm.group(1))
    return out

def fresh(taken):
    while True:
        g_ = secrets.token_hex(16)
        if g_ not in taken: taken.add(g_); return g_

def plan_files():
    """every file this script owns, as {path: text or bytes}"""
    taken = None; files = {}
    for sc in SCENES:
        ap = '%s/KeyScene_cmb_%s.asset' % (DATA, sc.key)
        guid = old_guid(ap + '.meta')
        if guid is None:
            taken = taken or tree_guids(); guid = fresh(taken)
        files[ap] = record_text(sc); files[ap + '.meta'] = asset_meta(guid)
        add = '%s/%s.json' % (ADDITIONS, guid)
        files[add] = '{\n  "Type": "%s",\n  "Guid": "%s",\n  "Id": "%s"\n}\n' % (KEYSCENE_TYPE, guid, sc.id)
        mg = old_guid(add + '.meta')
        if mg is None:
            taken = taken or tree_guids(); mg = fresh(taken)
        files[add + '.meta'] = text_meta(mg)
    lines = ['id\tscene\tkind\tartGroup\tstatus\tkit\tx\ty\tz\tstandsOn\tdir\tsize\treuse\tquestion']
    for sc in SCENES:
        for rw in sc.rows:
            o = dict(rw['Options'])
            lines.append('\t'.join(str(v) for v in [rw['Id'], sc.id, rw['Kind'], o['cmb.artGroup'], o['cmb.status'], rw['Kit'], rw['At'][0], rw['At'][1],
                                                    rw['Z'], rw['StandsOn'], rw['Dir'], json.dumps(o.get('cmb.size', '')), o.get('cmb.reuse', ''), o.get('cmb.question', '')]))
    files[DOC + '/rows.tsv'] = '\n'.join(lines) + '\n'
    return files

def check_ids():
    seen = {}
    for sc in SCENES:
        for rw in sc.rows:
            assert re.match(r'^[a-z][a-z0-9_]*\.[a-z][a-z0-9_]*$', rw['Id']), rw['Id']
            assert rw['Id'] not in seen, 'repeated id ' + rw['Id'] + ' in ' + sc.id + ' and ' + seen[rw['Id']]
            seen[rw['Id']] = sc.id
        for lt in sc.lights: assert any(rw['Id'] == lt['PieceId'] for rw in sc.rows), lt['PieceId']
    return seen

# ---- the map sketch ------------------------------------------------------------------------------------------------------------
SCENE_COLOURS = ['#e8c547', '#f08a4b', '#d65db1', '#9b6bd6', '#5b8def', '#36b3a8', '#f2f2f2', '#ff6161', '#a0d468']
def sketch(path):
    import numpy as np
    from PIL import Image, ImageDraw, ImageFont
    ground(0, 0); Hh = _H; S = 2                                              # 2 px a metre: the texture's own grid
    rgb = np.zeros(Hh.shape + (3,), dtype=np.uint8)
    steps = [(-99, (31, 58, 82)), (-4, (40, 74, 102)), (-2.2, (64, 105, 128)), (0, (150, 140, 112)), (2.2, (196, 182, 140)),
             (3.6, (120, 150, 92)), (5.0, (96, 132, 76)), (99, (84, 118, 66))]
    for (lo, _), (hi, col) in zip(steps, steps[1:]): rgb[(Hh >= lo) & (Hh < hi)] = col
    from PIL import Image as _I
    still = np.array(_I.open(rel('Assets/_Project/Data/Terrain/CumberlandGround/CumberlandSeabed_StillTex_plan.png')))
    rgb[still > 0] = (88, 150, 186)
    im = Image.fromarray(rgb, 'RGB').convert('RGBA'); dr = ImageDraw.Draw(im, 'RGBA')
    P = lambda x, y: ((x + 380) * S, (280 - y) * S)
    font = ImageFont.load_default()
    for h in PLAN_JSON['course']['holes']:
        if h.get('line'): dr.line([P(*p) for p in h['line']], fill=(210, 236, 170, 150), width=int(h['width'] * S * 0.5))
    for rd in PLAN_JSON['roads']: dr.line([P(*p) for p in rd['pts']], fill=(70, 70, 74, 255), width=int(5.8 * S))
    for ln in PLAN_JSON['lanes'] + PLAN_JSON['drives']: dr.line([P(*p) for p in ln['pts']], fill=(150, 138, 118, 255), width=max(2, int((ln.get('width') or 3) * S)))
    for pth in PLAN_JSON['paths']: dr.line([P(*p) for p in pth['pts']], fill=(232, 220, 190, 255), width=2)
    for sh in PLAN_JSON['water']['shapes']:
        if sh.get('pts'): dr.line([P(*p) for p in sh['pts']], fill=(150, 150, 150, 255), width=int(sh['hw'][0] * 2 * S))
    for l in LOTS.values(): dr.polygon([P(*p) for p in l['footprint']], fill=(40, 34, 30, 255))
    for dk in PLAN_JSON['marina']['docks']:
        if dk.get('outline'): dr.polygon([P(*p) for p in dk['outline']], fill=(220, 210, 190, 255))
        for line in dk.get('lines', [dk.get('pts')] if dk.get('pts') else []):
            dr.line([P(*p) for p in line], fill=(220, 210, 190, 255), width=max(2, int(dk['width'] * S)))
    for k, sc in enumerate(SCENES):
        col = SCENE_COLOURS[k % len(SCENE_COLOURS)]; c3 = tuple(int(col[i:i + 2], 16) for i in (1, 3, 5))
        x0, x1, y0, y1 = sc.box
        dr.rectangle([P(x0, y1), P(x1, y0)], outline=c3 + (255,), width=3)
        for rw in sc.rows:
            px, py = P(*rw['At']); dr.rectangle([px - 2, py - 2, px + 2, py + 2], fill=c3 + (255,))
        tx, ty = P(x0, y1); label = '%d %s (%d)' % (k + 1, sc.key, len(sc.rows))
        tw = dr.textlength(label, font=font); dr.rectangle([tx + 3, ty + 3, tx + 7 + tw, ty + 16], fill=(0, 0, 0, 200)); dr.text((tx + 5, ty + 4), label, fill=c3 + (255,), font=font)
    for x in range(-380, 381, 100): dr.line([P(x, 280), P(x, 272)], fill=(255, 255, 255, 255), width=1); dr.text((P(x, 272)[0] + 2, 2), str(x), fill=(255, 255, 255, 255), font=font)
    for y in range(-200, 281, 100): dr.line([P(-380, y), P(-372, y)], fill=(255, 255, 255, 255), width=1); dr.text((2, P(-380, y)[1] + 2), str(y), fill=(255, 255, 255, 255), font=font)
    key = ['Cumberland, 760 x 560 m, 2 px a metre, north up. Scene boxes and every row (a dot), numbered as the README.',
           'Water below -2.2 blue, between the tides tan, land green; still water light blue; roads grey, drives brown, paths cream;',
           'buildings dark, docks and floats pale, the breakwater and jetty grey; the course’s holes pale green. Seam with Nine Mile Creek at the bottom edge.']
    W_, H_ = im.size; out = Image.new('RGBA', (W_, H_ + 46), (20, 20, 22, 255)); out.paste(im, (0, 0)); d2 = ImageDraw.Draw(out)
    for i, t in enumerate(key): d2.text((6, H_ + 4 + 13 * i), t, fill=(230, 230, 230, 255), font=font)
    out.convert('RGB').save(path, optimize=True)

def main():
    seen = check_ids(); files = plan_files(); check = '--check' in sys.argv; moved = []
    for p, txt in files.items():
        full = rel(p); cur = open(full, encoding='utf-8').read() if os.path.exists(full) else None
        if cur != txt:
            moved.append(p)
            if not check:
                os.makedirs(os.path.dirname(full), exist_ok=True)
                with open(full, 'w', encoding='utf-8', newline='\n') as fh: fh.write(txt)
    if not check: sketch(rel(DOC + '/map-sketch.png'))
    n = sum(len(sc.rows) for sc in SCENES)
    print('%d scenes, %d rows, %d lights; %s' % (len(SCENES), n, sum(len(sc.lights) for sc in SCENES),
          ('unchanged' if not moved else ('WOULD CHANGE: ' if check else 'wrote: ') + ', '.join(moved))))
    for sc in SCENES:
        grp = {}
        for rw in sc.rows: o = dict(rw['Options']); grp[o['cmb.artGroup']] = grp.get(o['cmb.artGroup'], 0) + 1
        print('  %-26s %3d rows  %s' % (sc.id, len(sc.rows), ' '.join('%s:%d' % kv for kv in sorted(grp.items()))))
    if check and moved: sys.exit(1)

if __name__ == '__main__':
    main()
