'use strict';
/* bake.cjs: the campground's sprites (keyscene.nmc_campground): the campers, tents, tarps and pads, the camp chairs and coolers,
   the pool and the court (nmcCampKit.js here), the three aluminium trailers (camper-iso-kit) and the set pieces kit's comfort
   station, fire rings, picnic tables, site posts, site lights and benches.   node docs/art/rigs/campground/bake.cjs [outDir]
   A scratch outDir gets pictures and a manifest only (no .meta, no sidecars). The engine is north-creek-bake/sceneBake.cjs. */
const path = require('path'), L = require('../north-creek-bake/bakeLib.cjs'), SB = require('../north-creek-bake/sceneBake.cjs');
const CFG = {
  scene: 'keyscene.nmc_campground', prefix: 'NmcCamp', manifest: 'NmcCampground.sprites.json', generatedBy: 'campground/bake.cjs',
  record: path.join(L.ROOT, 'Assets/_Project/Data/KeyScenes/KeyScene_nmc_campground.asset'),
  out: path.join(L.ROOT, 'Assets/_Project/Art/Sprites/NineMileCreek/Campground'), gameplay: path.join(__dirname, 'gameplay'),
  files: ['north-creek-bake/shoreLaneLib.js', 'campground/nmcCampKit.js', 'camper-iso-kit/camperIsoRig.js'],
  storesFamilies: ['NmcCampKit'], notBakedHere: {},
  note: 'The campground’s pieces as sprites, baked by node from the rig sources. Flat tones, no outline; a glow sprite is lit window glass only and every lamp is a recorded position.',
  gameplayOf: (ctx, p, o) => ctx.NmcCampKit.gameplay(p.piece, o),
  /* the shared kit's lit pieces: what kind of lamp each is, and the site lights as a string the game draws */
  /* a mid-century family campground: its buildings and trailers take sodium, fluorescent and incandescent light, nothing newer */
  eraOf: (p) => ({ boxCamper: 'mid', fifthWheel: 'mid', popup: 'mid', CamperIso: 'mid', comfortStation: 'mid', poolArea: 'mid', tennisCourt: 'mid' })[p.piece] || null,
  lampKinds: { comfortStation: { kind: 'fluorescent', colour: '#e6f6dc', reach: 4 }, fireRing: { kind: 'fire', colour: '#ff9a4a', reach: 3.5 } },
  stringKinds: { siteLights: { bulbs: 12, colours: ['#ff5a4d', '#ffd24a', '#59c96b', '#4d9bff'], kind: 'incandescent' } },      // 12: the kit's own bulb count
};
if (require.main === module) { const out = process.argv[2]; SB.bake(out ? Object.assign({}, CFG, { out: path.resolve(out) }) : CFG, { noMetas: !!out }); }
module.exports = { CFG };
