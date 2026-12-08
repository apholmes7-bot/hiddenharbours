'use strict';
/* bake.cjs: the campground's sprites (keyscene.nmc_campground): the campers, tents, tarps and pads, the camp chairs and coolers,
   the pool and the court (nmcCampKit.js here), the three aluminium trailers (camper-iso-kit) and the set pieces kit's comfort
   station, fire rings, picnic tables, site posts, site lights and benches.   node docs/art/rigs/campground/bake.cjs [outDir]
   A scratch outDir gets pictures and a manifest only (no .meta, no sidecars). The engine is north-creek-bake/sceneBake.cjs.
   Five pictures are drawn by nmc-missing-buildings-kit instead (the comfort station, the tennis court and the trailers at a6, a10
   and a24): that kit writes them here under these sprites' own names and keeps their .metas; this bake reads them (drawnElsewhere)
   and writes neither picture nor .meta for them. Run that kit's bake first. */
const fs = require('fs'), path = require('path'), L = require('../north-creek-bake/bakeLib.cjs'), SB = require('../north-creek-bake/sceneBake.cjs');
const MB = 'docs/art/rigs/nmc-missing-buildings-kit', MB_MANIFEST = path.join(L.ROOT, 'Assets/_Project/Art/Sprites/NineMileCreek/MissingBuildings/NmcMissingBuildings.sprites.json');
const WARM = require('../nmc-missing-buildings-kit/lib/look.cjs').WARM;
/* the replacements, by the campground sprite each one stands for */
function drawnElsewhere() { const out = {};
  for (const s of JSON.parse(fs.readFileSync(MB_MANIFEST, 'utf8')).sprites) { if (!s.replaces) continue; const dir = path.join(L.ROOT, s.folder);
    out[s.file.replace(/\.png$/, '')] = { by: MB + ' (pieces.cjs: ' + s.key + ')', key: s.key, day: path.join(dir, s.file), glow: s.glow ? path.join(dir, s.glow) : null, pivotPx: s.pivotPx, glowTones: Object.values(WARM) }; }
  return out; }
/* the court's floodlights stand where that kit draws their heads: its sidecar's lamps, in the frame the row shows (dir 4), which is the
   frame the key scene step reads a sidecar light in (it turns a light by the row's dir less 4). The colour stays the court floodlight's own in the
   region's fittings (KeySceneFittings.asset keys each light's look by its colour); the game's lamp palette tints it by kind.
   Reach: a court flood throws its light across the court to the nearest pole opposite (the sidecar's 9 m stopped short of the court's middle,
   which every pole stands about 10 m from, so the corners were lit and the middle dark). With the flood's near-linear fall-off the four pools
   then overlap over the whole playing surface. Strength: the same lamp spread over the wider pool, so the sidecar's strength scales by the
   ratio of the two pools' areas (its reach over the new reach, squared); four overlapping pools at the sidecar's full strength blew the
   middle of the court to white. */
const COURT_FLOOD_COLOUR = '#f6f0dc';
function courtFloodReach(l, all) { return Math.min(...all.filter(o => o !== l).map(o => Math.hypot(o.at[0] - l.at[0], o.at[1] - l.at[1]))); }
function courtLights() { const side = JSON.parse(fs.readFileSync(path.join(L.ROOT, MB, 'gameplay/tennisCourt.gameplay.json'), 'utf8'));
  return side.lights.map(l => { const reach = courtFloodReach(l, side.lights);
    return { at: [l.at[0], l.at[1], l.heightM], kind: l.kind, colour: COURT_FLOOD_COLOUR, reachM: +reach.toFixed(2),
      intensity: +(l.light.intensity * (l.light.radiusM / reach) ** 2).toFixed(3), when: 'dusk', castsShadows: true }; }); }
const CFG = {
  scene: 'keyscene.nmc_campground', prefix: 'NmcCamp', manifest: 'NmcCampground.sprites.json', generatedBy: 'campground/bake.cjs',
  record: path.join(L.ROOT, 'Assets/_Project/Data/KeyScenes/KeyScene_nmc_campground.asset'),
  out: path.join(L.ROOT, 'Assets/_Project/Art/Sprites/NineMileCreek/Campground'), gameplay: path.join(__dirname, 'gameplay'),
  files: ['north-creek-bake/shoreLaneLib.js', 'campground/nmcCampKit.js', 'camper-iso-kit/camperIsoRig.js'],
  storesFamilies: ['NmcCampKit'], notBakedHere: {},
  note: 'The campground’s pieces as sprites, baked by node from the rig sources. Flat tones, no outline; a glow sprite is lit window glass only and every lamp is a recorded position. A sprite with drawnBy is drawn by that kit and read here.',
  gameplayOf: (ctx, p, o) => { const g = ctx.NmcCampKit.gameplay(p.piece, o); return p.piece === 'tennisCourt' ? Object.assign({}, g, { lights: courtLights() }) : g; },
  drawnElsewhere: drawnElsewhere(),
  /* the shared kit's lit pieces: what kind of lamp each is, and the site lights as a string the game draws */
  /* a mid-century family campground: its buildings and trailers take sodium, fluorescent and incandescent light; the tennis court is
     the one new thing (an acrylic court under metal halide floods, as nmc-missing-buildings-kit judges it; the game's lamp palette also counts it new) */
  eraOf: (p) => ({ boxCamper: 'mid', fifthWheel: 'mid', popup: 'mid', CamperIso: 'mid', comfortStation: 'mid', poolArea: 'mid', tennisCourt: 'contemporary' })[p.piece] || null,
  lampKinds: { comfortStation: { kind: 'fluorescent', colour: '#e6f6dc', reach: 4 }, fireRing: { kind: 'fire', colour: '#ff9a4a', reach: 3.5 } },
  stringKinds: { siteLights: { bulbs: 12, colours: ['#ff5a4d', '#ffd24a', '#59c96b', '#4d9bff'], kind: 'incandescent' } },      // 12: the kit's own bulb count
};
if (require.main === module) { const out = process.argv[2]; SB.bake(out ? Object.assign({}, CFG, { out: path.resolve(out) }) : CFG, { noMetas: !!out }); }
module.exports = { CFG };
