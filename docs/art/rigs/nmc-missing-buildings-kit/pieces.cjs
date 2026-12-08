'use strict';
/* pieces.cjs: what this folder draws, one entry a picture. Each entry names its record row (id, scene, the row's facing), the kind
   and options it renders from, the canvas (a replacement keeps the picture it replaces' size and pivot exactly; a new piece takes its
   ink plus its pivot and a 2 px margin), the look pass's courses for its faces, and whether it gets a SetPieceDef row. */
const L = require('./lib/look.cjs');
const R = L.rowsEvery, Cc = L.colsEvery;
const COURSES = {
  restaurantBar: [{ tag: /^wall\.clap/, q: 'z', sp: R(6), k: 0.9, walls: true }, { tag: /^roof\.(mansard|tower)/, q: 'z', sp: 0.13, k: 0.88, roofs: true }],
  canneryLofts: [{ tag: /^(wall\.brick|pier|loggia\.back|bay\.infill)/, q: 'z', sp: R(4), k: 1.14, walls: true }],
  walkup: [{ tag: /^wall\.buff/, q: 'z', sp: R(4), k: 0.92, walls: true }],
  terrace: [{ tag: /^wall\.cedar/, q: 'e', sp: Cc(5), dir: 'left', k: 0.86, walls: true }, { tag: /^wall\.panel/, q: 'e', sp: 1.4, dir: 'left', k: 0.9, walls: true },
    { tag: /^roof\.seam/, q: 'e', sp: Cc(14), dir: 'left', k: 1.12, roofs: true }],
  comfortStation: [{ tag: /^wall\.board/, q: 'e', sp: Cc(8), dir: 'left', k: 0.84, walls: true }, { tag: /^roof\.seam/, q: 'e', sp: Cc(12), dir: 'left', k: 1.14, roofs: true }],
  tennisCourt: [], camper: [],
};
const SPRITES = 'Assets/_Project/Art/Sprites/NineMileCreek/MissingBuildings';
const P = [
  { key: 'restaurantBar', kind: 'restaurantBar', id: 'structure.nmc_restaurant_bar', name: 'The restaurant and bar', scene: 'keyscene.nmc_main_street', rowDir: 4, dir: 4, opts: {},
    row: { kit: 'ManorIso, its harbourmaster preset', at: [-226, 241.26], z: 6, frontM: 12, footprintM: [13.25, 17.5], defType: 'BuildingDef' }, def: true },
  { key: 'canneryLofts', kind: 'canneryLofts', id: 'structure.nmc_plaza_cannery', name: 'The cannery loft block', scene: 'keyscene.nmc_plaza', rowDir: 4, dir: 4, opts: {},
    row: { kit: 'WalkupIso, its cannery8Loft preset', at: [-271.45, 25.25], footprintM: [30.3, 20.9], defType: 'BuildingDef' }, def: true },
  { key: 'walkup', kind: 'walkup', id: 'structure.nmc_plaza_walkup', name: 'The walk-up', scene: 'keyscene.nmc_plaza', rowDir: 4, dir: 4, opts: {},
    row: { kit: 'WalkupIso, its walkup8 preset', at: [-240.9, 27.56], footprintM: [22.6, 18.9], defType: 'BuildingDef' }, def: true },
  { key: 'terrace', kind: 'terrace', id: 'structure.nmc_plaza_terrace', name: 'The coastal terrace', scene: 'keyscene.nmc_plaza', rowDir: 4, dir: 4, opts: {},
    row: { kit: 'RowhouseIso, its coastalRow4 preset', at: [-201.6, 32.86], footprintM: [28, 11.6], defType: 'BuildingDef' }, def: true },
  { key: 'comfortStation', kind: 'comfortStation', id: 'structure.nmc_camp_comfort_a', name: 'The loop A comfort station', scene: 'keyscene.nmc_campground', rowDir: 4, dir: 4, opts: {},
    row: { kit: 'NmcSetPieces comfortStation', at: [-6, -66], footprintM: [8, 6], defType: 'SetPieceDef' }, def: true,
    replaces: { pr: 1673, file: 'NmcCamp_comfortStation_d4_4f53cda1.png', why: 'its roof read as brick and its porch hid the door words and lamps' }, target: { w: 274, h: 224, px: 137, py: 135 } },
  { key: 'tennisCourt', kind: 'tennisCourt', id: 'structure.nmc_camp_tennis', name: 'The tennis court', scene: 'keyscene.nmc_campground', rowDir: 4, dir: 4, opts: {}, mesh: true,
    row: { kit: 'NmcCampKit tennisCourt', at: [-38, -45], footprintM: [16.5, 32], defType: 'SetPieceDef' }, def: true,
    replaces: { pr: 1673, file: 'NmcCamp_tennisCourt_d4_4f53cda1.png', why: 'its fence was drawn as dark rails and a dithered mesh' }, target: { w: 567, h: 737, px: 265, py: 405 } },
  { key: 'camperA6', kind: 'camper', id: 'camper.nmc_camp_a6', name: 'A teal bantam trailer', scene: 'keyscene.nmc_campground', rowDir: 6, dir: 4, opts: { variant: 'bantam', paint: 'teal', awning: true, winAwn: true },
    row: { kit: 'CamperIso', defType: 'VehicleDef' }, def: false, replaces: { pr: 1673, file: 'NmcCamp_CamperIso_d6_6bc915c2.png', why: 'CamperIso shades with an ordered dither' }, target: { w: 185, h: 122, px: 75, py: 75 } },
  { key: 'camperA10', kind: 'camper', id: 'camper.nmc_camp_a10', name: 'A bare aluminium clipper trailer', scene: 'keyscene.nmc_campground', rowDir: 6, dir: 4, opts: { variant: 'clipper', paint: null, awning: true, winAwn: true },
    row: { kit: 'CamperIso', defType: 'VehicleDef' }, def: false, replaces: { pr: 1673, file: 'NmcCamp_CamperIso_d6_2843d0ac.png', why: 'CamperIso shades with an ordered dither' }, target: { w: 281, h: 139, px: 120, py: 81 } },
  { key: 'camperA24', kind: 'camper', id: 'camper.nmc_camp_a24', name: 'A cream clipper trailer', scene: 'keyscene.nmc_campground', rowDir: 2, dir: 0, opts: { variant: 'clipper', paint: 'cream', awning: true, winAwn: false },
    row: { kit: 'CamperIso', defType: 'VehicleDef' }, def: false, replaces: { pr: 1673, file: 'NmcCamp_CamperIso_d2_0d892f39.png', why: 'CamperIso shades with an ordered dither' }, target: { w: 281, h: 127, px: 161, py: 105 } },
];
/* each building's era (round 7 of 12-05), judged from its own age and look: rustic | mid | contemporary. Its signs and lamps follow it
   (check-kit.cjs: no lit sign, LED or metal halide on a rustic building; no LED or metal halide on a mid one) */
const ERA = {
  restaurantBar: ['rustic', 'a converted Second Empire manor: painted clapboard, a slate mansard with dormers, shutters, six-over-six windows'],
  canneryLofts: ['rustic', 'the old cannery works in reclaimed brick, its name painted on the parapet; the lofts keep the old shell'],
  walkup: ['mid', 'a 1960s to 1970s walk-up: concrete-banded buff brick, aluminium sliders, a galvanised stair tower, window air conditioners'],
  terrace: ['contemporary', 'a new coastal block in standing seam, cedar and glass'],
  comfortStation: ['mid', 'a mid-century park washroom: board and batten under a standing-seam roof'],
  tennisCourt: ['contemporary', 'a modern acrylic court with galvanised fencing and sports floodlights'],
  camperA6: ['mid', 'a vintage aluminium bantam trailer of the 1950s and 1960s'],
  camperA10: ['mid', 'a vintage aluminium clipper trailer of the 1950s and 1960s'],
  camperA24: ['mid', 'a vintage aluminium clipper trailer of the 1950s and 1960s'],
};
/* the trailers as towable data (round 8 of 12-05: small trailers may become towable later, Ginny's camper is a home and never moves).
   Where each stands is its row in Assets/_Project/Data/KeyScenes/KeyScene_nmc_campground.asset
   (region metres: x east, y north; z above mean sea level; dir as the row has it). None of the three is Ginny's: hers stands on her
   back lot in St Peters (docs/design/st-peters-village-plan.md), so each is towable_later. */
const TRAILER = {
  camperA6: { pitch: 'pitch.nmc_camp_a6', at: [-1.38, -36], z: 6, dir: 6, facing: 'its hitch east, its door and awning south (to the camera)', recordName: 'a 16 ft bantam (teal paint)', household: 'two sisters and their kids; the kids sleep in the tent', bodyStyle: 'a riveted aluminium travel trailer with rounded nose and tail: a bantam, the short model', modelEra: '1950s to 1960s' },
  camperA10: { pitch: 'pitch.nmc_camp_a10', at: [8.25, -80.98], z: 6, dir: 6, facing: 'its hitch east, its door and awning south (to the camera)', recordName: 'a 26 ft clipper (bare polished aluminium)', household: 'a retired fisherman from St Peters in his polished clipper', bodyStyle: 'a riveted aluminium travel trailer with rounded nose and tail: a clipper, the long model', modelEra: '1950s to 1960s' },
  camperA24: { pitch: 'pitch.nmc_camp_a24', at: [-19.02, -36.38], z: 6, dir: 2, facing: 'its hitch west, its door and awning north (its road side to the camera)', recordName: 'a 26 ft clipper (cream paint)', household: 'a painter from Baddeck in a cream clipper', bodyStyle: 'a riveted aluminium travel trailer with rounded nose and tail: a clipper, the long model', modelEra: '1950s to 1960s' },
};
for (const p of P) { if (p.kind === 'camper') { if (!TRAILER[p.key]) throw new Error('pieces.cjs: no trailer data for ' + p.key); p.trailer = Object.assign({ source: 'Assets/_Project/Data/KeyScenes/KeyScene_nmc_campground.asset', moves: 'towable_later' }, TRAILER[p.key]); } }
/* a replacement takes the place of the campground picture it replaces: the same folder, file name, .meta, GUID and sprite ids, so
   the campground's scene keeps its references. The campground bake (campground/bake.cjs) reads these pictures instead of drawing
   its own for those sprites (its drawnElsewhere list); every other piece lands in this kit's own folder. */
const CAMPGROUND = 'Assets/_Project/Art/Sprites/NineMileCreek/Campground';
for (const p of P) {
  if (p.replaces) { p.folder = CAMPGROUND; p.file = p.replaces.file.replace(/\.png$/, ''); } else { p.folder = SPRITES; p.file = 'NmcMissing_' + p.key; }
  if (!ERA[p.key]) throw new Error('pieces.cjs: no era for ' + p.key); [p.era, p.eraWhy] = ERA[p.key]; }
module.exports = { P, COURSES, SPRITES, CAMPGROUND };
