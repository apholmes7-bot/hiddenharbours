'use strict';
/* The one load order.  Everything older is loaded and never edited:
     B        the pot boat, as the fleet has her (fleet-finish-1)
     C        character rig 13 with every add-on of its own, and this folder's deck work clips put in before the poses, where the rig wants them
     dress    dress(person, set) from the people table
     A        this folder's drawings: S (pen and painter), ST (stations), DC (lobsters and crabs), POT (deck-crate-kit's wooden pot), CRATE (the open crate)
   load() may be called as often as one likes. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ART = path.join(KIT, 'Art');
const run = (f) => vm.runInThisContext(fs.readFileSync(f, 'utf8'), { filename: f });
const read = (f) => JSON.parse(fs.readFileSync(f, 'utf8'));
let G = null;
function load() {
  if (G) return G;
  /* rig 13's loader runs its files one after the other; ours goes in straight after its last file of work clips */
  const real = vm.runInThisContext, mine = path.join(ART, 'characterIsoRig13.deckWork.js');
  vm.runInThisContext = (src, o) => { const r = real(src, o); if (/characterIsoRig13\.work\.js$/.test((o && o.filename) || '') && fs.existsSync(mine)) real(fs.readFileSync(mine, 'utf8'), { filename: mine }); return r; };
  let L; try { L = require(path.join(RIGS, 'character/rig13/tools/load.cjs')); } finally { vm.runInThisContext = real; }
  run(path.join(RIGS, 'deck-loop-kit/Art/isoSolid.js')); run(path.join(RIGS, 'deck-crate-kit/deckPotRig.js')); run(path.join(RIGS, 'fleet-finish-1/src/lobsterBoatVariantsIsoRig.js'));
  const sea = require(path.join(RIGS, 'sea-life-2/lib/load.cjs')).load();
  vm.runInContext(fs.readFileSync(path.join(ART, 'deckCatch.js'), 'utf8'), sea, { filename: 'deckCatch.js' }); globalThis.DeckCatch = sea.DeckCatch;
  for (const f of ['stationSolid.js', 'crateOpen.js', 'deckStations.js']) { const p = path.join(ART, f); if (fs.existsSync(p)) run(p); }
  const boat = 'lobster_inshore_hardtop_northumberland', B = globalThis.LobsterBoatVariantsIso.byId(boat), pl = path.join(KIT, 'data', 'boats', boat + '.json');
  return (G = { B, boat, C: L.C, L, D: require(path.join(RIGS, 'character/rig13/tools/draw.cjs')), dress: L.dress, S: globalThis.StationSolid, ST: globalThis.DeckStations, DC: globalThis.DeckCatch, POT: globalThis.DeckPot, sea, KIT, RIGS, read, plan: fs.existsSync(pl) ? read(pl) : null });
}
const HEADINGS = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
/* the boats turn counter-clockwise by dir; everything else here turns clockwise by yaw, in degrees */
const yawOf = (dir) => ((360 - 45 * dir) % 360 + 360) % 360, dirOf = (heading) => (8 - HEADINGS.indexOf(heading)) % 8;
module.exports = { load, KIT, RIGS, ART, HEADINGS, yawOf, dirOf };
