'use strict';
/* plan.cjs: what the kit bakes, in one list, for bake.cjs, checks/check-kit.cjs and review/contact-sheet.cjs alike.
   load()  runs the kit's three drawing scripts (deckCatch.js, crate.js, buoyMarks.js) in one vm context, nothing else.
   plan(ctx) -> { pictures, pieces }   every picture (folder, name, piece, heading, how to draw it) and every piece it belongs to. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const KIT = path.resolve(__dirname, '..'), ROOT = path.resolve(KIT, '../../../..');
const SCRIPTS = ['deckCatch.js', 'crate.js', 'buoyMarks.js'];
const CATCH_DIR = 'Assets/_Project/Art/Sprites/DeckGear/DeckCatch';
const MARKS_DIR = 'Assets/_Project/Art/Sprites/DeckGear/Buoys/Marks';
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

function plan(ctx) {
  const DC = ctx.DeckCatch, LC = ctx.LobsterCrate, BM = ctx.BuoyMarks, pictures = [], pieces = [];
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
    kind: 'setpiece', folder: CATCH_DIR, pictures: [], states: crateStates.map((s) => s[0]),
    anchor: 'the ground under the middle of the crate', dims: LC.DIMS };
  const stack = { key: 'lobster_crate_stack', label: 'Lobster crates, two high', id: 'prop.lobster_crate_stack', asset: 'SetPiece_lobsterCrateStack',
    what: 'two full lobster crates, the upper on the lower’s lid', kind: 'setpiece', folder: CATCH_DIR, pictures: [], states: ['stack'],
    anchor: 'the ground under the middle of the lower crate', dims: LC.DIMS };
  pieces.push(crate, stack);
  for (const [state, stem] of crateStates) for (let d = 0; d < 8; d++)
    add(crate, { folder: CATCH_DIR, name: stem + '_' + FACE[d], heading: FACE[d], state, dir: d, draw: () => LC.render(state, d) });
  for (let d = 0; d < 8; d++) add(stack, { folder: CATCH_DIR, name: 'LobsterCrateStack_' + FACE[d], heading: FACE[d], state: 'stack', dir: d, draw: () => LC.render('stack', d) });

  const marks = { key: 'buoy_marks', label: 'Pot buoy marks', what: 'one pot-buoy paint scheme per fisher, at the deck-loop buoy’s size',
    kind: 'buoy', folder: MARKS_DIR, pictures: [], anchor: 'the ground under the keel toggle (the deck-loop buoy’s own pivot, 5,30)' };
  pieces.push(marks);
  for (const k of Object.keys(BM.SCHEMES)) add(marks, { folder: MARKS_DIR, name: 'BuoyMark_' + k, heading: '-', scheme: k, draw: () => BM.render(k) });

  return { pictures, pieces };
}
module.exports = { KIT, ROOT, SCRIPTS, CATCH_DIR, MARKS_DIR, SETPIECE_DIR, FIXTURE_DIR, PPM, FACE, CAMERA_SEES, BEARING, lf, load, plan };
