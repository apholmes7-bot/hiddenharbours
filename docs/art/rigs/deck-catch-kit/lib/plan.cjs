'use strict';
/* plan.cjs: what the kit bakes, in one list, for bake.cjs, checks/check-kit.cjs and review/contact-sheet.cjs alike.
   load()  runs the kit's drawing scripts (deckCatch.js, deckSolid.js, crate.js, lobsterPot.js, buoyMarks.js) in one vm
           context, nothing else.
   plan(ctx) -> { pictures, pieces }   every picture (folder, name, piece, heading, how to draw it) and every piece it belongs to. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const KIT = path.resolve(__dirname, '..'), ROOT = path.resolve(KIT, '../../../..');
const SCRIPTS = ['deckCatch.js', 'deckSolid.js', 'crate.js', 'lobsterPot.js', 'buoyMarks.js'];
const CATCH_DIR = 'Assets/_Project/Art/Sprites/DeckGear/DeckCatch';
const MARKS_DIR = 'Assets/_Project/Art/Sprites/DeckGear/Buoys/Marks';
const POT_DIR = 'Assets/_Project/Art/Sprites/DeckGear/LobsterPot';
const DIRS = [CATCH_DIR, MARKS_DIR, POT_DIR];   // the kit's own sprite folders (it owns every file in them)
const SETPIECE_DIR = 'Assets/_Project/Data/SetPieces';
const FIXTURE_DIR = 'Assets/Tests/EditMode/Fixtures/DefIdentityAdditions';
const PPM = 32;
const lf = (f) => fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n');

function load() {
  const ctx = {}; vm.createContext(ctx);
  for (const s of SCRIPTS) vm.runInContext(lf(path.join(KIT, s)), ctx, { filename: s });
  return ctx;
}

// the crate's eight set-piece facings: rig dir d shows its show face (the long side) toward FACE[d]
const FACE = ['N', 'NW', 'W', 'SW', 'S', 'SE', 'E', 'NE'];
const CAMERA_SEES = (f) => /^(N|NE|NW)$/.test(f) ? 'its back' : /^(E|W)$/.test(f) ? 'the show face, edge-on or at a diagonal' : 'the show face';
const BEARING = { N: 0, NE: 45, E: 90, SE: 135, S: 180, SW: 225, W: 270, NW: 315 };

function plan(ctx, opts) {
  const DC = ctx.DeckCatch, LC = ctx.LobsterCrate, LP = ctx.LobsterPot, BM = ctx.BuoyMarks, pictures = [], pieces = [];
  const add = (piece, pic) => { pic.piece = piece.key; pictures.push(pic); piece.pictures.push(pic); };

  const catchPieces = [
    ['lobster', 'Lobster', 'Live lobster on the deck'], ['lobster_banded', 'LobsterBanded', 'Banded lobster on the deck'],
    ['lobster_held', 'LobsterHeld', 'Lobster held in the player’s hand'], ['lobster_held_banded', 'LobsterHeldBanded', 'Banded lobster held in the player’s hand'],
    ['lobster_held_bare', 'LobsterHeldBare', 'Held lobster, no hand'], ['lobster_held_bare_banded', 'LobsterHeldBareBanded', 'Banded held lobster, no hand'],
    ['rock_crab', 'RockCrab', 'Rock crab on the deck'], ['green_crab', 'GreenCrab', 'Green crab on the deck'],
  ];
  for (const [key, stem, label] of catchPieces) {
    const P = DC.PIECES[key], held = /held/.test(key);
    const piece = { key, label, what: P.what, kind: held ? 'held' : 'deck', folder: CATCH_DIR, pictures: [],
      anchor: held ? 'the grip: the middle of the hand across the lobster’s back (pins to the character rig’s hand anchor)'
        : 'the middle of the animal’s footprint on the deck', bodyMetres: P.metres };
    pieces.push(piece);
    for (const hd of P.headings) add(piece, { folder: CATCH_DIR, name: stem + '_' + hd, heading: hd, draw: () => DC.render(key, hd) });
  }

  const crateStates = [['empty', 'LobsterCrate_Empty'], ['half', 'LobsterCrate_Half'], ['full', 'LobsterCrate_Full']];
  const crate = { key: 'lobster_crate', label: 'Lobster crate', id: 'prop.lobster_crate', asset: 'SetPiece_lobsterCrate',
    what: 'slatted wooden lobster crate, 0.9 x 0.6 x 0.35 m, lid on: empty, half full and full (lobsters seen through the slats)',
    kind: 'setpiece', folder: CATCH_DIR, pictures: [], states: crateStates.map((s) => s[0]), top: LC.DIMS.height,
    anchor: 'the ground under the middle of the crate', dims: LC.DIMS };
  const stack = { key: 'lobster_crate_stack', label: 'Lobster crates, two high', id: 'prop.lobster_crate_stack', asset: 'SetPiece_lobsterCrateStack',
    what: 'two full lobster crates, the upper on the lower’s lid', kind: 'setpiece', folder: CATCH_DIR, pictures: [], states: ['stack'],
    anchor: 'the ground under the middle of the lower crate', dims: LC.DIMS, top: LC.DIMS.stackHeight };
  const pot = { key: 'lobster_pot', label: 'Lobster pot', id: 'prop.lobster_pot', asset: 'SetPiece_lobsterPot',
    what: 'traditional wooden lath lobster pot, half-round bow-top, 0.9 x 0.55 x 0.40 m: empty, and with two lobsters inside',
    kind: 'setpiece', folder: POT_DIR, pictures: [], states: ['empty', 'catch'], top: LP.DIMS.height,
    anchor: 'the ground under the middle of the pot (PotWorldPos, the deck-loop TrapIso pivot)', dims: LP.DIMS,
    replaces: { sprite: 'Assets/_Project/Art/Fishing/PotWood.png (+ PotWoodWet.png)', rig: 'docs/art/rigs/potRig.js (wood)',
      heldBy: 'Assets/_Project/Data/Traps/LobsterTrap.asset TrapSprite / TrapSpriteWet (TrapDef), drawn by PotDeckWorkController.RefreshPotSprite',
      oldSizePivot: '44 x 36 px cell, single sprite, pivot (22,32) = the front runner\u2019s foot, body 32 px (1.0 m) wide, front-on, 1 px keyline',
      swapIn: 'TrapSprite -> LobsterPot_Empty_S, TrapSpriteWet (the pot while it holds animals) -> LobsterPot_Catch_S; pivot is the ground under the middle, so the art sits about 0.18 m further up the deck than the old front-foot pivot put it' } };
  pieces.push(crate, stack, pot);
  for (const [state, stem] of crateStates) for (let d = 0; d < 8; d++)
    add(crate, { folder: CATCH_DIR, name: stem + '_' + FACE[d], heading: FACE[d], state, dir: d, draw: () => LC.render(state, d) });
  for (let d = 0; d < 8; d++) add(stack, { folder: CATCH_DIR, name: 'LobsterCrateStack_' + FACE[d], heading: FACE[d], state: 'stack', dir: d, draw: () => LC.render('stack', d) });
  for (const [state, stem] of [['empty', 'LobsterPot_Empty'], ['catch', 'LobsterPot_Catch']]) for (let d = 0; d < 8; d++)
    add(pot, { folder: POT_DIR, name: stem + '_' + FACE[d], heading: FACE[d], state, dir: d, draw: () => LP.render(state, d) });

  const marks = { key: 'buoy_marks', label: 'Pot buoy marks', what: 'one pot-buoy paint scheme per fisher, at the deck-loop buoy’s size',
    kind: 'buoy', folder: MARKS_DIR, pictures: [], anchor: 'the ground under the keel toggle (the deck-loop buoy’s own pivot, 5,30)' };
  pieces.push(marks);
  for (const k of Object.keys(BM.SCHEMES)) add(marks, { folder: MARKS_DIR, name: 'BuoyMark_' + k, heading: '-', scheme: k, draw: () => BM.render(k) });

  if (opts && opts.withHeld) return { pictures, pieces, held: [] };
  return { pictures: pictures.filter((p) => !HOLD[p.piece]), pieces: pieces.filter((p) => !HOLD[p.key]), held: pieces.filter((p) => HOLD[p.key]) };
}

/* HOLD: pieces the kit still draws (plan(ctx, { withHeld: true }), the review sheet) but does not write to Assets. Main keeps its
   own lobster crate, Assets/_Project/Art/Fishing/DeckCrate.png (deck-crate-kit/deckCrateRig.js), wired on every pot day. */
const HOLD = {
  lobster_crate: 'main keeps Fishing/DeckCrate.png; this crate would first need resizing to it (0.72 x 0.56 x 0.40 m, lid on)',
  lobster_crate_stack: 'the two-high stack of the held crate',
};

/* REPLACE: main's pictures this kit's art replaces, at main's own paths. Only the pixels are written: each sheet keeps its
   size, and its .meta (GUID, sprite ids, rects, pivots) is never touched, so every reference to it stays. A cell is filled
   with one kit picture placed so its pivot lands on the cell's pivot (top-left pixel edges), or with anchor 'foot' so its
   bottom edge sits on the pivot line, centred on the pivot column (the old pot's pivot is its front foot). The pot on deck is the
   south-west view: from the long side (S) the half-round top reads as a flat-topped box, much like a crate. */
const row = (n, w, h, px, py, names, anchor) => names.slice(0, n).map((pic, i) => ({ x: i * w, y: 0, w, h, px, py, pic, anchor }));
const HELD_BY_FACING = ['R', 'R', 'R', 'R', 'L', 'L', 'L', 'L'];   // facing index clockwise from north: east half head right, south and west half head left
const REPLACE = [
  { path: 'Assets/_Project/Art/Fishing/LobsterDeck.png', w: 384, h: 48, use: 'PotDeckWork.asset lobster rules: crawl frames 0-5, rear 6, defend 7',
    cells: row(8, 48, 48, 24, 24, ['Lobster_W', 'Lobster_W', 'Lobster_W', 'Lobster_W', 'Lobster_W', 'Lobster_W', 'Lobster_S', 'Lobster_S']) },
  { path: 'Assets/_Project/Art/Fishing/RockCrabDeck.png', w: 384, h: 48, use: 'PotDeckWork.asset rock crab rules: crawl 0-5, rear 6, defend 7',
    cells: row(8, 48, 48, 24, 24, Array(8).fill('RockCrab_S')) },
  { path: 'Assets/_Project/Art/Fishing/GreenCrabDeck.png', w: 384, h: 48, use: 'PotDeckWork.asset green crab rules: crawl 0-5, rear 6, defend 7',
    cells: row(8, 48, 48, 24, 24, Array(8).fill('GreenCrab_S')) },
  { path: 'Assets/_Project/Art/Fishing/Storage/CatchItem2_lobster.png', w: 256, h: 64, use: 'CatchItemLibrary laid lobster, four lay variants',
    cells: row(4, 64, 64, 32, 40, ['Lobster_W', 'Lobster_SW', 'Lobster_E', 'Lobster_NW']) },
  { path: 'Assets/_Project/Art/Fishing/Storage/CatchItem2_crab.png', w: 256, h: 64, use: 'CatchItemLibrary laid crab, four lay variants',
    cells: row(4, 64, 64, 32, 40, ['RockCrab_N', 'RockCrab_E', 'RockCrab_S', 'RockCrab_W']) },
  { path: 'Assets/_Project/Art/Fishing/Storage/Crust2Held_lobster.png', w: 128, h: 512, use: 'CatchItemLibrary held lobster: eight facing rows x two frames, the carrier’s own hand',
    cells: [0, 1, 2, 3, 4, 5, 6, 7].flatMap((d) => [0, 1].map((f) => ({ x: f * 64, y: d * 64, w: 64, h: 64, px: 32, py: 16, pic: 'LobsterHeldBare_' + HELD_BY_FACING[d] }))) },
  { path: 'Assets/_Project/Art/Fishing/PotWood.png', w: 44, h: 36, use: 'LobsterTrap.asset TrapSprite (the pot on deck, dry)',
    cells: [{ x: 0, y: 0, w: 44, h: 36, px: 22, py: 32, pic: 'LobsterPot_Empty_SW', anchor: 'foot' }] },
  { path: 'Assets/_Project/Art/Fishing/PotWoodWet.png', w: 44, h: 36, use: 'LobsterTrap.asset TrapSpriteWet (the pot while it holds animals)',
    cells: [{ x: 0, y: 0, w: 44, h: 36, px: 22, py: 32, pic: 'LobsterPot_Catch_SW', anchor: 'foot' }] },
];
module.exports = { KIT, ROOT, SCRIPTS, CATCH_DIR, MARKS_DIR, POT_DIR, DIRS, SETPIECE_DIR, FIXTURE_DIR, PPM, FACE, CAMERA_SEES, BEARING, HOLD, REPLACE, lf, load, plan };
