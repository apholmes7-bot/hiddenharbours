'use strict';
/* bake.cjs: the north creek's sprites (keyscene.nmc_north_creek): its seven houses and the garage, the yard props, the docks,
   their stairs and gangways.   node docs/art/rigs/north-creek-bake/bake.cjs [outDir]
   A scratch outDir gets pictures and a manifest only (no .meta, no sidecars). See sceneBake.cjs for what is written. */
const path = require('path'), L = require('./bakeLib.cjs'), SB = require('./sceneBake.cjs');
const r3 = (v) => +(+v).toFixed(3);
/* a house's gameplay, from the same options its picture is drawn from: one box a part, the door on its lane side */
function houseGameplay(ctx, p, o) { const parts = typeof o.parts === 'string' ? JSON.parse(o.parts) : (o.parts || []), entry = typeof o.entry === 'string' ? JSON.parse(o.entry) : o.entry;
  const boxes = parts.map(q => [q.e0, q.e1, q.n0, q.n1]), foot = [Math.min(...boxes.map(b => b[0])), Math.max(...boxes.map(b => b[1])), Math.min(...boxes.map(b => b[2])), Math.max(...boxes.map(b => b[3]))];
  return { foot: foot.map(r3), walk: 'solid', collider: { shape: 'boxes', boxes: boxes.map(b => b.map(r3)) }, sortN: r3(foot[2]), lights: [],      // the placed scene hangs no light on a house yet; its lanterns wait in `lanterns` for the next placement run
    lanterns: (ctx.NmcStores.frame(p.piece, p.dir, o).mdl.lamps || []).map(l => ({ at: l.p.map(r3), kind: 'incandescent', colour: l.c, reachM: l.r, intensity: l.I, when: 'dusk', castsShadows: true })), anchors: entry ? { door: [entry.e, entry.n, 0], doorFaces: entry.facing } : {},
    residence: { door: !!entry, windows: 'every sash and pane is glass that lights warm after dark (the _glow sprite)', interior: 'none for now' } }; }
const CFG = {
  scene: 'keyscene.nmc_north_creek', prefix: 'NmcCreek', manifest: 'NmcNorthCreek.sprites.json', generatedBy: 'north-creek-bake/bake.cjs',
  record: path.join(L.ROOT, 'Assets/_Project/Data/KeyScenes/KeyScene_nmc_north_creek.asset'),
  out: path.join(L.ROOT, 'Assets/_Project/Art/Sprites/NineMileCreek/NorthCreek'), gameplay: path.join(__dirname, 'gameplay'),
  files: ['north-creek-bake/shoreLaneLib.js', 'north-creek/nmcCreekHouses.js', 'north-creek-bake/nmcCreekProps.js'],
  storesFamilies: ['NmcCreekHouses', 'NmcShoreLane'],
  notBakedHere: { DoryIso: 'the dory is the fleet’s mesh hull (Data/Boats/HullMeshes/DoryIsoHullMesh.asset), moored by the fleet step, not a sprite',
    VehicleIso: 'the two trucks are the road fleet’s existing truck prefabs, stood by the placement step, not sprites from this bake' },
  note: 'The north creek’s pieces as sprites, baked by node from the rig sources. Flat tones, no outline; a glow sprite is lit window glass only and every lamp is a recorded position.',
  /* a house the record marks modern is contemporary; the shingled and clapboard houses and the carriage garage are older */
  eraOf: (p, o) => p.piece !== 'creekHouse' ? null : (o.modern === true || o.modern === 'true') ? 'contemporary' : 'rustic',
  gameplayOf: (ctx, p, o) => p.piece === 'creekHouse' ? houseGameplay(ctx, p, o) : ctx.NmcCreekProps.gameplay(p.piece, o),
};
if (require.main === module) { const out = process.argv[2]; SB.bake(out ? Object.assign({}, CFG, { out: path.resolve(out) }) : CFG, { noMetas: !!out }); }
module.exports = { CFG, houseGameplay };
