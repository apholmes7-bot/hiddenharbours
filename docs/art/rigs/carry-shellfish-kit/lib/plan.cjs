'use strict';
/* plan.cjs: what the kit bakes, in one list, for bake.cjs, checks/check-kit.cjs and review/contact-sheet.cjs alike.
   load()  runs the kit's drawing scripts (solid.js, containers.js, shellfishBeds.js) in one vm context, nothing else.
   plan(ctx) -> { pictures, pieces }   every picture (folder, name, piece, state, facing or variant, how to draw it) and every
                                       piece it belongs to. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const KIT = path.resolve(__dirname, '..'), ROOT = path.resolve(KIT, '../../../..');
const KIT_REL = 'docs/art/rigs/carry-shellfish-kit';
const SCRIPTS = ['solid.js', 'containers.js', 'shellfishBeds.js'];
const CARRY_DIR = 'Assets/_Project/Art/Sprites/DeckGear/Carry';
const BED_DIR = 'Assets/_Project/Art/Sprites/Shore/ShellfishBeds';
const DIRS = [CARRY_DIR, BED_DIR];   // the kit's own sprite folders (it owns every file in them)
const SETPIECE_DIR = 'Assets/_Project/Data/SetPieces';
const FIXTURE_DIR = 'Assets/Tests/EditMode/Fixtures/DefIdentityAdditions';
const PPM = 32;
const lf = (f) => fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n');

function load() {
  const ctx = {}; vm.createContext(ctx);
  for (const s of SCRIPTS) vm.runInContext(lf(path.join(KIT, s)), ctx, { filename: s });
  return ctx;
}

// a container's eight set-piece facings: rig dir d shows its show face (the long side) toward FACE[d]
const FACE = ['N', 'NW', 'W', 'SW', 'S', 'SE', 'E', 'NE'];
const CAMERA_SEES = (f) => /^(N|NE|NW)$/.test(f) ? 'its back' : /^(E|W)$/.test(f) ? 'the show face, edge-on or at a diagonal' : 'the show face';
const BEARING = { N: 0, NE: 45, E: 90, SE: 135, S: 180, SW: 225, W: 270, NW: 315 };
const cap = (s) => s[0].toUpperCase() + s.slice(1);

const CONTAINERS = [
  { part: 'fishTray', key: 'carryFishTray', id: 'prop.carry_fish_tray', asset: 'SetPiece_carryFishTray', stem: 'CarryFishTray', label: 'Fish tray',
    what: 'moulded plastic stacking fish box, 0.80 x 0.50 x 0.20 m, faded blue, a hand hole in each end: empty, part full and full of whole groundfish (cod and haddock) on ice' },
  { part: 'clamTote', key: 'carryClamTote', id: 'prop.carry_clam_tote', asset: 'SetPiece_carryClamTote', stem: 'CarryClamTote', label: 'Clam tote',
    what: 'vented plastic harvest tote, 0.56 x 0.38 x 0.28 m (a heaped bushel inside, about 44 litres), green, a hand hole in each end: empty, part full and full of soft-shell clams' },
  { part: 'lobsterCrate', key: 'carryLobsterCrate', id: 'prop.carry_lobster_crate', asset: 'SetPiece_carryLobsterCrate', stem: 'CarryLobsterCrate', label: 'Lobster crate',
    what: 'slatted wooden lobster crate, 0.90 x 0.60 x 0.35 m, rope handles on the end boards, open at the top: empty, part full and full of live lobster (a dark red mass with a few bold shapes, seen from above over the rim); the size and wood of the deck catch kit’s crate (#1686), redrawn here' },
];
const BEDS = [
  { shell: 'mussel', key: 'stpMusselBed', id: 'prop.stp_mussel_bed', asset: 'SetPiece_stpMusselBed', stem: 'MusselBed', label: 'Mussel bed',
    what: 'blue mussels on bare ledge rock at low water, 2.00 x 1.94 m of ground: full, part picked and bare (a few scuffed patches and broken shell clumps), ragged patches that stand alone, three variants each' },
  { shell: 'oyster', key: 'stpOysterBed', id: 'prop.stp_oyster_bed', asset: 'SetPiece_stpOysterBed', stem: 'OysterBed', label: 'Oyster bed',
    what: 'American oysters on bare ledge rock at low water, 2.00 x 1.94 m of ground: full, part picked and bare (a few scuffed patches and broken dead shell), ragged patches that stand alone, three variants each' },
];

function plan(ctx) {
  const C = ctx.CarryContainers, B = ctx.ShellfishBeds, pictures = [], pieces = [];
  const add = (piece, pic) => { pic.piece = piece.key; pictures.push(pic); piece.pictures.push(pic); };
  for (const c of CONTAINERS) {
    const R = C.PIECES[c.part];
    const piece = Object.assign({}, c, { kind: 'carry', folder: CARRY_DIR, pictures: [], states: C.STATES, dims: R.DIMS, top: R.DIMS.height,
      grips: R.GRIPS, weight: R.WEIGHT, anchor: 'the ground under the middle of the container (on a deck: the deck point under it)' });
    pieces.push(piece);
    for (const state of C.STATES) for (let d = 0; d < 8; d++)
      add(piece, { folder: CARRY_DIR, name: c.stem + '_' + cap(state) + '_' + FACE[d], heading: FACE[d], state, dir: d, draw: () => R.render(state, d) });
  }
  for (const b of BEDS) {
    const piece = Object.assign({}, b, { kind: 'bed', folder: BED_DIR, pictures: [], states: B.STATES, variants: B.VARIANTS,
      groundMetres: B.groundMetres, anchor: 'the middle of the piece’s near (south) edge, on the ground' });
    pieces.push(piece);
    for (const state of B.STATES) for (const v of B.VARIANTS)
      add(piece, { folder: BED_DIR, name: b.stem + '_' + cap(state) + '_' + v.toUpperCase(), state, variant: v, dir: 0, draw: () => B.render(b.shell, state, v) });
  }
  return { pictures, pieces };
}
module.exports = { KIT, KIT_REL, ROOT, SCRIPTS, CARRY_DIR, BED_DIR, DIRS, SETPIECE_DIR, FIXTURE_DIR, PPM, FACE, CAMERA_SEES, BEARING, lf, load, plan };
