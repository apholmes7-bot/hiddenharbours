'use strict';
/* plan.cjs: what the kit bakes, in one list, for bake.cjs, checks/check-kit.cjs and review/contact-sheet.cjs alike.
   load()  runs the kit's drawing scripts (solid.js, pallets.js) in one vm context, nothing else.
   plan(ctx) -> { pictures, pieces }   every picture (folder, name, piece, state, facing, how to draw it) and every piece it
                                       belongs to.
   FORKS  the numbers of main's only pallet forks (implement.tractor_forks and carrier.tractor_forks), for the liftability
          facts the sidecars record; check-kit.cjs reads the two assets and fails if they move. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const KIT = path.resolve(__dirname, '..'), ROOT = path.resolve(KIT, '../../../..');
const KIT_REL = 'docs/art/rigs/pallet-loads-kit';
const SCRIPTS = ['solid.js', 'pallets.js'];
const SPRITE_DIR = 'Assets/_Project/Art/Sprites/Wharf/Pallets';
const DIRS = [SPRITE_DIR];   // the kit's own sprite folder (it owns every file in it)
const SETPIECE_DIR = 'Assets/_Project/Data/SetPieces';
const FIXTURE_DIR = 'Assets/Tests/EditMode/Fixtures/DefIdentityAdditions';
const PPM = 32;
const lf = (f) => fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n');

function load() {
  const ctx = {}; vm.createContext(ctx);
  for (const s of SCRIPTS) vm.runInContext(lf(path.join(KIT, s)), ctx, { filename: s });
  return ctx;
}

// rig dir d heads the pallet (its +y, along the stringers) toward FACE[d]; the camera looks north
const FACE = ['N', 'NW', 'W', 'SW', 'S', 'SE', 'E', 'NE'];
const BEARING = { N: 0, NE: 45, E: 90, SE: 135, S: 180, SW: 225, W: 270, NW: 315 };
const CAMERA_SEES = (dir) => (dir === 0 || dir === 4 ? 'an end and its two fork pockets'
  : dir === 2 || dir === 6 ? 'a long side, the solid side stringer (the ends are edge-on)' : 'an end (its two fork pockets) and a long side');
// which end's pockets face the camera at a rig dir: the front end (+y) at 3, 4, 5; the back end (-y) at 7, 0, 1; none at 2, 6
const ENDS_SEEN = (dir) => (dir >= 3 && dir <= 5 ? ['front'] : dir === 7 || dir <= 1 ? ['back'] : []);
const cap = (s) => s[0].toUpperCase() + s.slice(1);

const FORKS = { implement: 'implement.tractor_forks', carrier: 'carrier.tractor_forks', ratedKg: 600, ratedLoadCentre: 0.5, ratedFractionAtMaxLift: 0.8,
  minLift: 0.06, maxLift: 2.2, forkLength: 1.07, forkThickness: 0.04, travelHeight: 0.3 };

const PIECES = [
  { part: 'bare', key: 'palletGmaBare', id: 'prop.pallet_gma_bare', asset: 'SetPiece_palletGmaBare', stem: 'PalletGmaBare', label: 'Pallet',
    what: 'the bare 48 x 40 inch GMA wooden stringer pallet (pallet.gma), 1.219 x 1.016 x 0.14 m, 20 kg' },
  { part: 'groceries', key: 'palletGmaGroceries', id: 'prop.pallet_gma_groceries', asset: 'SetPiece_palletGmaGroceries', stem: 'PalletGmaGroceries', label: 'Pallet of groceries',
    what: 'a pallet.gma of grocery cartons under stretch film: full 36 cartons (four layers), half 18 (two layers)' },
  { part: 'propane', key: 'palletGmaPropane', id: 'prop.pallet_gma_propane', asset: 'SetPiece_palletGmaPropane', stem: 'PalletGmaPropane', label: 'Pallet of propane',
    what: 'a pallet.gma with a steel cage of 20 lb propane cylinders: full 20 cylinders (two tiers), half 10 (one tier)' },
  { part: 'fishTotes', key: 'palletGmaFishTotes', id: 'prop.pallet_gma_fish_totes', asset: 'SetPiece_palletGmaFishTotes', stem: 'PalletGmaFishTotes', label: 'Pallet of fish totes',
    what: 'a pallet.gma of fish totes full of herring on ice (bait), stacked two to a layer: full 12 totes (six high), half 6 (three high)' },
];

function plan(ctx) {
  const PL = ctx.PalletLoads, pictures = [], pieces = [];
  for (const c of PIECES) {
    const R = PL.PIECES[c.part];
    const piece = Object.assign({}, c, { folder: SPRITE_DIR, pictures: [], states: R.STATES, load: R.LOAD,
      anchor: 'the ground under the middle of the pallet (on forks: the same point, raised by the lift)' });
    pieces.push(piece);
    for (const state of R.STATES) for (let d = 0; d < 8; d++) {
      const name = c.part === 'bare' ? c.stem + '_' + FACE[d] : c.stem + '_' + cap(state) + '_' + FACE[d];
      const pic = { folder: SPRITE_DIR, name, piece: c.key, heading: FACE[d], state, dir: d, draw: () => R.render(state, d) };
      pictures.push(pic); piece.pictures.push(pic);
    }
  }
  return { pictures, pieces };
}
module.exports = { KIT, KIT_REL, ROOT, SCRIPTS, SPRITE_DIR, DIRS, SETPIECE_DIR, FIXTURE_DIR, PPM, FACE, BEARING, CAMERA_SEES, ENDS_SEEN, FORKS, lf, load, plan };
