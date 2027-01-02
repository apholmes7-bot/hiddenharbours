/* ST PETERS: everything the shore tools know about this one region. First where its files are and how big it is, then the hand-made part: what stands where.
   Metres, y up the screen. region11.js reads this file; places11.js, game11.js and the checks ask for it there.

     edges    BANKS, the stretches that get pieces; NORTH, the edges that face away; RISES, the steps up through them
     walls    WALLS, walls the region does not have yet; STANDS, join pieces on walls
     ground   REPAINT, the ground that follows; the fresh water; what has to move out of the way; the views of the pictures
     checks   what checks11.js knows of single places
     game     what game11.js does to single places: its own bends, slumps, runs, loose stones and corners */
'use strict';
const fs = require('fs'), path = require('path'), RD = Math.round;

module.exports = {
  name: 'StPeters',
  /* cells of the maps: how many, how many to a metre, and where the north-west corner lies */
  grid: { w: 1520, h: 1040, perMetre: 2, west: -380, north: 260 },
  heights: { file: 'Data/Terrain/StPetersSeabed_HeightTex.png', low: -13, span: 25 },
  splats: 'Data/Terrain/StPetersSplat', mix: 'Data/Resources/CliffFaceMixes/CliffFaceMix_StPeters.asset', scene: 'Scenes/StPeters.unity',
  /* the plan its maps are worked out from (null: a region with painted maps only), its plants set by hand, and a road whose line the game makes in code */
  plan: 'Data/Terrain/StPetersPlan', plants: 'Data/Plants5/StPetersPlantField.asset', codePaths: { SlipRoad: [[143.16, 2.81], [190, 0]] },
  /* the scene's group of finds and props */
  keyScenes: 'StPetersKeyScenes/',
  /* lead: the height a brow is looked for at, if a stretch names none. scarp: the height the old soft banks were traced at */
  lead: 5.35, scarp: 5.75,
  /* what the tools write: the list beside them, picture pages in Art/Terrain/ShoreBanks, the layout's folder, the ground. review: what the pictures' names begin with */
  list: 'StPetersBanks.json', pages: 'StPetersBanks', data: 'Data/Terrain/StPetersRocks', paint: 'Data/Terrain/StPetersShorePaint.json', review: '',

  edges({ height, knots, dist, clamp }) {
  const BANKS = {
    'main beach': { from: -5.2, to: 69.6, look: [-85, -40], skin: (x) => x < 5 ? 'red' : x < 61 ? 'soil' : 'tan', cuts: [{ x: 11.2, half: .97 }, { x: 14.9, half: .97, brook: true, front: true }], joinLeft: 9.5, joinRight: 10.4, stop: [[-4.7, 4, -70, -45], [60, 69.3, -90, -60]] },
    /* the brook comes down in two falls on its own line, with a shelf between them at 2.9 m: one tall ledge cannot follow a brook that drifts 6 m sideways as it drops */
    'west point': { from: -50.2, to: -42.9, look: [-32, -14], lengths: [68, 40, 46, 80], skin: () => 'red', openLeft: true, joinRight: 8.8, blend: 3, stop: [[-50, -42.75, -24.4, -10]] },
  };
  BANKS["the light's head, neck"] = (() => { const top = (x) => { const k = [[166, 6.6], [168, 7.2], [172, 8.8], [176, 10.6], [179, 11], [999, 11]]; let i = 1; while (k[i][0] < x) i++; const [a, b] = [k[i - 1], k[i]]; return a[1] + (b[1] - a[1]) * clamp((x - a[0]) / (b[0] - a[0]), 0, 1); }; /* the steep part only: it starts at nothing where the neck is a ramp and grows to the head's own height */
    const drop = (x) => { const k = [[168, 1.4], [170, 2.2], [172, 3.9], [174, 5.2], [176, 6.7], [180, 7.5], [184, 8]]; let i = 1; while (i < k.length - 1 && k[i][0] < x) i++; const [a, b] = [k[i - 1], k[i]]; return a[1] + (b[1] - a[1]) * clamp((x - a[0]) / (b[0] - a[0]), 0, 1); };
    return { from: 168.6, to: 183.6, look: [30, 46], drop, lengths: [58, 52, 60, 56, 66, 88, 100], brow: (x) => { for (let y = 36.5; y < 46; y += 1 / 32) if (height(x, y) >= top(x) - .8) return y; return null; }, high: top, lead: 5.6, skin: (x) => x < 175 ? 'soil' : 'red', joinRight: 10, blend: 4 }; })();
  /* the valley the Storm Brook runs out through is 3 m deep, between two fields at 6 m. Its north side faces the screen and is a bank like the others; its south side faces away */
  BANKS['the marsh, north side'] = (() => { const top = (x) => Math.min(6, height(x, -5)); return { from: -54.6, to: -38.2, look: [-14, -4], brow: (x) => { for (let y = -14; y < -4; y += 1 / 32) if (height(x, y) >= top(x) - .65) return y; return null; }, high: top, lead: 5, drop: knots([[-54.6, 2], [-53, 2.8], [-50, 3], [-46, 3], [-42, 2.5], [-40.6, 1.7], [-38, 1.5]]), skin: () => 'soil', cuts: [{ x: -41.8, half: .97 }], gentle: 0, openLeft: true, openRight: true }; })();
  const NORTH = {
    'north shore, west': { box: [-48, 5, 26, 66], lead: knots([[-40, 5.2], [-24, 5.3], [-20, 5.5]]), openings: [[3.7, 58.8, 1.4]] },
    /* the dune goes on down to the sand below the path: a second, lower edge along it, with a gap where a path goes through to the beach */
    'north shore, west, the dune': { kind: 'Low', lines: [{ line: [[-44, 36], [-43, 37.2], [-42, 38.4], [-41, 39.4], [-40, 40.4], [-39, 41.3], [-38.2, 42]], thin: [4, 1] }, { line: [[-35.8, 44], [-35, 44.7], [-34, 45.5], [-33, 46.3], [-32, 47], [-31, 47.7], [-30, 48.4], [-29, 49.1], [-28, 49.8], [-26, 51.1], [-24, 52.3]], thin: [1, 4] }] },
    'north shore, the knoll': { box: [15, 48, 56, 74], lead: knots([[15, 3.7], [20, 4.7], [24, 5.5]]), openings: [[43.2, 57.4, 2.3]] },
    'north shore, the point': { box: [54, 120, 52, 78], lead: (x) => x > 100 ? knots([[100, 4.6], [103.6, 3.8], [108.6, 3.8], [110, 4.5]])(x) : x > 88 ? 4.6 : x > 84 ? 5.5 - (x - 84) * .225 : 5.5, openings: [[65.5, 61.6, 1.2], [106.3, 60.8, 2, .8]] },     /* the last one is Alder Fall */
    /* the brook goes over a ledge of rock there, away from us. The game has the falling water and no rock: one low rock lip on each side of it */
    'Alder Fall': { kind: 'RockLow', lines: [{ line: [[103.8, 60.5], [104.4, 60.8], [105, 61], [105.75, 61.05]], thin: [.6, 0] }, { line: [[106.85, 61.05], [107.5, 61], [108.2, 60.8], [108.8, 60.4]], thin: [0, .6] }] },
    /* east of the point the ground goes on down below the first lip, to the marsh: a second edge, with a shelf of sedge two metres wide between them */
    'the point, lower edge': { kind: 'Low', line: [[85.2, 72.7], [86, 71.5], [86.4, 70.5], [86.6, 69.5], [86.6, 68.5], [86.8, 67.5], [87.3, 66.5], [88.1, 65.5], [89.7, 64.6], [91.6, 63.6], [93.1, 62.6]], thin: [2, 3] },
    'north shore, east': { box: [120, 157.6, 40, 66], lead: 5.5 },
    "the light's head, back": { box: [168.6, 219, 48, 74], openings: [[217, 59.4, 4], [213.7, 64, 1.05, .5]], tail: [[214.75, 63.49], [215.3, 63.2], [215.9, 62.8], [216.6, 62.3], [217.5, 61.3], [218, 60.6], [218.2, 60.1], [218.1, 59.7], [217.9, 59.1], [217.6, 58.2], [217.3, 57.2], [217, 56.2], [216.85, 55.7]], thin: [4, 1.6], high: 173, lead: knots([[160, 5.5], [168, 7.5], [172, 9], [177, 10.4], [216, 10.4]]) },
    'the hollow under the head': { box: [173, 188, 23.4, 33], lead: 5.5, thin: [6, .8] },                 /* its low end runs in behind the net loft */
    'the cove, far side': { box: [182, 192, -9, 1.6], lead: 5.4, min: 1.5, down: -.85, openings: [[183.9, .3, 1.1]], thin: [.6, .8] },       /* from the slip road round to the south. North of the road the wharf stands on it */
    /* the shingle under it is a ridge two and a half metres up, and drops to the water on its far side */
    'the cove, the shingle': { kind: 'RockLow', line: [[187.7, -2.7], [188.2, -3.2], [189, -3.7], [190, -4], [191, -4.05], [192, -4.1], [193, -4.2], [194, -4.35], [195, -4.5], [196, -4.65], [197, -4.75], [198, -4.8], [199, -4.75], [199.8, -4.6]], thin: [.5, 1.2] },
    /* the way up to the lighthouse climbs five metres in sixteen: two low steps, each with a gap where people walk, the first at its north end and the second at its south end */
    'the neck, two steps': { kind: 'Low', lines: [{ line: [[167.2, 41.4], [166.3, 42.6], [165.5, 44.2], [164.7, 45.8], [164.2, 47], [163.9, 48]], thin: [.4, 2.6] }, { line: [[169.9, 47.6], [169.2, 49.2], [168.5, 50.8], [168, 52.4], [167.8, 53.8], [167.9, 54.9], [168.4, 55.8], [169.3, 56.3], [170.6, 56.5], [172, 56.7]], thin: [2.6, 3] }] },
    /* the edge of the 6 m field round the neck: down beside the shore path, round the corner and along under the head, where the ground goes on down below the first lip */
    'the neck, outer edge': { box: [156.6, 175.4, 43.4, 64], lead: 5.5, steep: .5, thin: [1, 1], high: 170.6 },
    'the neck, by the shore path': { kind: 'Low', line: [[161, 42.9], [160.7, 43.6], [160.3, 44.4], [160.1, 45]], thin: [1.6, .4] },
    'the rock at the point': { kind: 'Rock', line: [[77.4, 74.9], [79, 74.9], [80, 74.7], [81.2, 74.3], [82.6, 74.2], [84.2, 74.4], [85.6, 73.9], [86.8, 73]], thin: [2, 2] },
    /* laid by hand: the ground falls away by half a metre at a time where the brook comes out */
    'the marsh, south side': { line: [[-50.4, -20.2], [-50.8, -19.1], [-50.3, -18.1], [-49.2, -17.3], [-48, -16.9], [-46.6, -16.3], [-45, -16], [-43.6, -16.2], [-42.6, -16.7], [-41.6, -17.3], [-40.6, -17.8], [-39.4, -17.9], [-38, -17.6], [-36.6, -17.4], [-35.4, -17.2]], thin: [.6, 4] },
  };
  /* a path that comes up through such a lip: the foot point is its high end */
  const RISES = [
    { at: 'the marsh, south side', form: 'Rise3', skin: 'soil', variant: 0, mirror: false, x: -39.4, y: -19.1, top: 5.5, ground: true },
    { at: 'north shore, west', form: 'Rise3', skin: 'soil', variant: 1, mirror: false, x: -36.7, y: 36.05, top: 5.5, ground: true },
    { at: 'north shore, the point', form: 'Rise3', skin: 'soil', variant: 0, mirror: true, x: 70.45, y: 70.6, top: 6, ground: true },
    { at: 'the cove, far side', form: 'Rise3', skin: 'soil', variant: 1, mirror: true, x: 186.7, y: -6.6, top: 6, ground: true },
    { at: 'north shore, the point', form: 'Rise3', skin: 'soil', variant: 1, mirror: false, x: 111.2, y: 60.9, top: 4.9, ground: true },
    { at: 'the cove, far side', form: 'Slip4', skin: 'soil', variant: 0, mirror: false, x: 185.9, y: -.72, top: 5.4, ground: true },
    { at: 'north shore, the point', form: 'Rise4', skin: 'soil', variant: 2, mirror: false, x: 98.4, y: 57.4, top: 5.6, ground: true },
    /* the only way off the ledges behind the lighthouse once the tide has covered both ends of them: steps cut in the rock beside the well, at the highest part, which is never more than a swimmer's depth under water. Whoever stands or swims there can climb them at every water */
    { at: "the light's head, back", form: 'Rise4', skin: 'red', variant: 0, mirror: false, x: 213.7, y: 62.56, top: 11, ground: true },
  ];
    return { BANKS, NORTH, RISES };
  },

  /* walls that are not there yet:
     the light's head     the brow is the island plan's own (Form_NeHead.asset, "its face is still to come"), from its east end to the neck
     the slit             one short piece from the last station of one run to the first of the next */
  walls({ height, dist, RUNS, D }) {
  const WALLS = (() => {
    const src = fs.readFileSync(path.join(D, module.exports.plan, 'Form_NeHead.asset'), 'utf8'), P = [...src.slice(src.indexOf('  Brow:'), src.indexOf('  TopInset:')).matchAll(/x: ([-\d.]+), y: ([-\d.]+)/g)].map(m => [+m[1], +m[2]]), TOPZ = +/\n  Top: ([\d.]+)/.exec(src)[1];
    const line = P.slice(0, P.reduce((k, p, i) => p[0] > P[k][0] ? i : k, 0) + 1), L = [0]; for (let i = 1; i < line.length; i++) L.push(L[i - 1] + dist(line[i], line[i - 1])); const on = (s) => { let i = 1; while (i < line.length - 1 && L[i] < s) i++; const u = (s - L[i - 1]) / (L[i] - L[i - 1]); return [0, 1].map(k => line[i - 1][k] + (line[i][k] - line[i - 1][k]) * u); };
    const head = []; for (let s = L[L.length - 1]; s >= 0; s -= .25) { const b = on(s); if (b[0] < 183.2) break; const p = on(Math.max(0, s - 1.5)), q = on(Math.min(L[L.length - 1], s + 1.5)), l = dist(p, q), n = [(q[1] - p[1]) / l, -(q[0] - p[0]) / l]; let o = .8; while (o < 2.4 && height(b[0] + n[0] * o, b[1] + n[1] * o) > 1.5) o += .1; const t = [b[0] + n[0] * o, b[1] + n[1] * o], z = Math.max(-1, height(t[0] + n[0] * .4, t[1] + n[1] * .4)); head.push({ b, t, n, d: TOPZ - z, keep: 1 }); }
    for (let k = 0; k < 3; k++) { const c = head.map(q => [q.d, ...q.t]); head.forEach((q, i) => { const a = c.slice(Math.max(0, i - 4), i + 5), m = [0, 1, 2].map(j => a.reduce((v, r) => v + r[j], 0) / a.length); q.d = m[0]; if (i > 4 && i < head.length - 5) q.t = [m[1], m[2]]; }); }
    const asp = (n) => { const a = Math.atan2(n[1], n[0]) * 180 / Math.PI; return a > -22.5 ? 'E' : a > -67.5 ? 'SE' : a > -112.5 ? 'S' : 'SW'; }; head.forEach(q => { q.name = `Cliff_${asp(q.n)}_steep`; q.skin = 'red'; });
    const a = RUNS.find(r => dist(r[r.length - 1].b, [124.21, -60.78]) < .1), b = RUNS.find(r => dist(r[0].b, [123.97, -61.69]) < .1), A = a && a[a.length - 1], B = b && b[0], mix = (p, q, u) => p.map((v, i) => v + (q[i] - v) * u), slit = A && B ? [0, .25, .5, .75, 1].map(u => ({ b: mix(A.b, B.b, u), t: mix(A.t, B.t, u), d: A.d + (B.d - A.d) * u, keep: 1, name: 'Cliff_E_steep', skin: 'tan' })) : [];
    return { "the light's head": head, 'the slit': slit };
  })();
  /* join pieces that stand on walls. Where the slit was, two walls meet at a corner: a gully is what the sea makes there */
  const STANDS = [{ form: 'Gully9', skin: 'tan', variant: 2, mirror: false, x: 125.4, y: -71.3 }];
    return { WALLS, STANDS };
  },

  ground({ belt, WALLS, hash2 }) {
  /* ground to paint again, in order: name, half width, line. The Gap Brook leaves its old line for a few metres only, the Heath Brook not at all.
     WATER: where the thread of fresh water runs. In the game that is the still water's; here it is laid flat, for the picture */
  const HEATH = [[16.03, -56.5], [15.6, -57.9], [15.1, -59.25], [14.9, -60.8]], HEATH0 = [[16.5, -55], [16.03, -56.53], [15.6, -57.9], [15.1, -59.25]], HEATH1 = [[13.8, -63.6], [13.75, -64.98], [13.7, -66.2], [13.1, -67.4], [12.5, -68.6], [12.9, -69.8], [13.3, -71], [12.67, -72.38], [12.1, -73.6], [12.4, -74.95], [12.55, -76.25], [12.2, -77.4], [11.62, -78.4], [11.75, -82.45]];
  const FAN = [[.55, [[164.9, -51.6], [165.8, -53], [167.2, -54.4], [168.9, -55.6]]], [.5, [[164.6, -52], [164.9, -53.8], [165.4, -55.6]]], [.4, [[164, -51.8], [163, -53.2], [162.3, -54.4]]]];
  const REPAINT = {
    'below the lips': [...belt('north shore, west', 'Marram'), ...belt('north shore, the knoll', 'Marram'), ...belt('north shore, the point', 'Marram', x => x < 103 || x > 111), ...belt('north shore, the point', 'Sedge', x => x > 102 && x < 112), ...belt('north shore, east', 'Marram'), ...belt('the hollow under the head', 'Marram'), ...belt('the neck, outer edge', 'Marram', x => x > 159.6 && x < 164),
      ...['north shore, the knoll', 'north shore, the point', 'north shore, east'].flatMap(k => ['Marsh', 'Sedge'].flatMap(m => belt(k, 'Grass', undefined, -1.6, 1.8, m)))],
    /* the mouth of Gap Brook keeps the island's own curved beach: no banks, no ledges, its path and bed as they were. All that is laid is the gravel the brook brings, a small fan */
    'brook mouth': FAN.map(([half, l]) => ['Shingle', half, l]),
    'main beach': [['Grass', 1.55, HEATH.slice(0, 3)], ['Path', .5, [[18, -56.9], [16.9, -56.5]]], ['Path', .5, [[15.1, -56.1], [14.2, -55.8]]], ['Grass', 1.4, [[11.4, -57.8], [11.2, -59.6]]], ['Mud', 1, HEATH], ['Silt', .45, HEATH], ['Path', .6, [[11.9, -56.8], [11.4, -58.2], [11.2, -59.2], [11.2, -60.4]]], ['Path', .6, [[11.2, -61.6], [11.1, -63.4], [10.7, -65]]], ['Grass', .6, [[65.4, -67.4], [65.5, -68.3], [65.7, -69.4]]]],
    'the marsh': [['Shingle', .7, [[-51.3, -17.2], [-51.2, -21]]], ['Mud', 1.15, [[-49.8, -16.3], [-48.4, -15.7], [-46, -15], [-43, -14.9], [-41, -15.3], [-37.6, -15.6], [-34, -15.9]]], ['Grass', 1.75, [[-51.4, -7.6], [-47, -7.5], [-43, -7.4], [-38.4, -7.6]]], ['Grass', 1.7, [[-48.6, -18.7], [-46, -17.7], [-43, -17.5], [-41, -17.9], [-40, -19]]], ['Grass', .7, [[-49.7, -17.8], [-49.7, -18.5]]], ['Grass', .6, [[-42, -16.7], [-41, -17]]], ['Grass', .9, [[-41, -9.7], [-38.6, -9.7], [-37.2, -10], [-36.2, -10.8]]], ['Grass', 1.2, [[-38, -18.8], [-37, -18], [-34.4, -17.8]]], ['Path', .5, [[-42.9, -6], [-42.2, -8.4], [-41.8, -9.8]]], ['Path', .5, [[-41.6, -11], [-41, -12.6], [-40.2, -14.8], [-39.6, -16]]], ['Path', .5, [[-39.4, -18.9], [-38.9, -19.5], [-37.4, -21.4]]]],
    'the north shore': [['Grass', .4, [[77.6, 71.3], [79, 71.1], [80, 70.8], [80.9, 70.3]]], ['Grass', .5, [[71.2, 71.4], [72.8, 71.4]]], ['Grass', .5, [[90.2, 61.3], [91.8, 60.4]]], ['Marram', 1.3, [[88.4, 63.6], [86.6, 65.8], [85.7, 68], [85.5, 70.2], [84.8, 71.8]]], ['Marram', 1.1, [[88.4, 63.6], [90.2, 62.6], [92, 61.7]]], ['Sedge', .5, [[99.4, 60.3], [99.8, 59.9]]], ['Shingle', 1, [[107.6, 63.9], [108.8, 64.6], [110.2, 64.9], [111.4, 64.6]]], ['Sedge', .8, [[108.6, 63], [109.6, 62.6], [110.2, 61.8]]], ['Path', .5, [[107.05, 64.06], [108.4, 64.7], [109.8, 64.9], [111.2, 64.2]]], ['Grass', 1, [[86.4, 61.2], [90, 60.3], [95, 59.4], [98.4, 60]]], ['Path', .5, [[85.4, 61.4], [87.6, 60.2], [91, 58.6], [94.6, 57.4], [97.8, 56.6]]], ['Path', .5, [[96.6, 55.8], [98.4, 57.2]]], ['Path', .5, [[98.4, 62], [99.2, 62.6], [100.4, 63.4]]], ['Path', .5, [[-38.6, 33], [-37.4, 34.1], [-36.7, 35.4]]], ['Marram', 1.1, [[-41.4, 36.8], [-39, 39.4], [-36.6, 41.8], [-33.4, 44.6], [-30.4, 47], [-27, 49.2]]], ['Grass', .4, [[87, 62.75], [88.2, 62.35], [89.4, 61.85], [90.4, 61.2]]], ['Marram', .75, [[-35.9, 38.1], [-34.3, 40.3], [-32.7, 42.4]]], ['Grass', .5, [[-35.6, 37.3], [-34.7, 38.2], [-33.4, 39.6], [-32.2, 40.8]]], ['Path', .5, [[-36.7, 38.8], [-36.2, 40], [-34.6, 41.5], [-32.2, 43.7], [-30, 45.5], [-26.5, 48.5], [-23, 51.5]]], ['Path', .4, [[-35.9, 40.4], [-36.6, 41.8], [-37.2, 43.2], [-37.8, 44.6]]], ['Grass', .7, [[-9, 57.3], [-4, 58.8], [2.4, 60.3]]], ['Path', .5, [[-12, 56.7], [-9.4, 57.8], [-6.8, 59.2], [-3.8, 60.5], [-1, 61.6], [1.4, 61.6], [3.6, 60.9], [5, 61]]]],
    'the shore path under the neck': [['Marram', 1.6, [[156.2, 53.6], [157, 52.8], [157.6, 52]]], ['Marram', .8, [[157, 55.4], [158.4, 54], [159.5, 52.9]]], ['Marram', .9, [[156.6, 52], [156.9, 50.2], [157.4, 48.4], [158.6, 45.4], [159.4, 43.6]]], ['Grass', .5, [[160.3, 47.6], [160.5, 46.2], [161, 44.8]]], ['Grass', .3, [[159.9, 47.2], [160, 46.4], [160.3, 45.6]]], ['Path', .5, [[151.6, 55.2], [155, 51], [156.4, 48.6], [157.1, 46.6], [157.9, 44.8], [159.1, 43.1], [160.3, 41.2], [160.9, 38]]]],
    'the way up to the lighthouse': [['Dirt', .6, [[161.1, 40.3], [161.95, 43], [162.8, 45.8], [163.6, 48.4]]], ['Dirt', .42, [[163.6, 48.2], [164.4, 49.1], [165.6, 48.7], [167, 46.9], [168.2, 45.3]]]],
    'the cove': [['Path', .5, [[186.7, -8.4], [186.7, -6.4]]], ['Path', .5, [[186.7, -3.5], [186.4, -2.4], [186.6, -1.2]]], ['Shingle', .85, [[188.6, 0], [190.4, 0]]], ['Shingle', .8, [[188.9, -5.3], [190, -6], [190.8, -6.7]]], ['Shingle', .7, [[185, -1.7], [185, -2.6], [185.6, -3.4]]]],
    "the light's head": [['Grass', .8, WALLS["the light's head"].filter((c, i, a) => i % 6 === 0 || i === a.length - 1).map((c, i, a) => { const k = i && i < a.length - 1 ? .4 : 1.3; return [+(c.b[0] - c.n[0] * k).toFixed(2), +(c.b[1] - c.n[1] * k).toFixed(2)]; })], ['Marram', .55, [[176.4, 35.3], [177.4, 35.1], [178.6, 34.6], [179.4, 34.1], [180.2, 33.4]]], ['Marram', .4, [[183.6, 34.4], [184, 33.6]]]],
  };
  const STORM = [[-27.5, -11], [-33, -12], [-40, -12.8], [-47, -13.8], [-53, -17], [-58, -19.5], [-63.5, -21.5]].flatMap((p, i, a) => i ? [1, 2, 3, 4].map(k => { const q = a[i - 1], w = k < 4 ? (hash2(i, k, 77) - .5) * .9 : 0; return [q[0] + (p[0] - q[0]) * k / 4 + w * .4, q[1] + (p[1] - q[1]) * k / 4 + w]; }) : [p]);
  const ALDER = [[107, 53.8], [106.93, 55.3], [106.78, 57.5], [106.62, 58.6], [106.42, 60], [106.28, 61.05], [106.1, 62.6], [105.8, 64.44], [105.5, 66], [105.22, 67.6], [105, 69]];
  const WATER = { today: [ALDER, [[154, -36], [155.5, -39], [156.6, -41.2], [158.1, -43.5], [159.9, -46.2], [161.1, -48.1], [163.5, -50.5], [167, -53.5], [170, -55.5]], [...HEATH0, [14.6, -60.6], [14.18, -62.18], ...HEATH1], STORM], new: [ALDER, STORM, [[154, -36], [155.5, -39], [156.6, -41.2], [158.1, -43.5], [159.9, -46.2], [161.1, -48.1], [163.5, -50.5], [167, -53.5], [170, -55.5]], [...HEATH0, [14.9, -60.7]], [[15.05, -62.5], [14.75, -63.7], ...HEATH1.slice(1)]] };
    /* a brook that goes over a ledge away from us: x, the ledge, how far out its foot is */
    const AWAY_FALLS = [[106.28, 61.05, 1.15]];
  /* what the light's head would hide: the finds go to the open beach just south of it, along the line the highest tides leave (2.2 m: below it the game would draw them on top of the water), and the rest is given up: the wall covers it whole. The director's decision, 2026-12-24 */
  const MOVES = { 'prop.stp_ne_find_0': [189.95, 30.85, 1], 'prop.stp_ne_find_1': [190.6, 30.05], 'prop.stp_ne_find_3': [191.95, 25.6], 'prop.stp_ne_find_4': [191.35, 27.8, 5], 'prop.stp_ne_find_5': [190.95, 29] };
  const DROPS = ['rock pool/Pool_StpNePlatform01', 'rock pool/Pool_StpNePlatform02', 'rock pool/Pool_StpNePlatform03', 'rock pool/Pool_StpNePlatform04', 'rock pool/Pool_StpNePlatform05', 'rock pool/Pool_StpNePlatform06', 'Shoreline/Rock_bs', 'ShorePlants/SugarKelp'];
  /* the two brooks whose beds move: from a point of its own line on, these points instead. Their still water has to be made again with them. The Heath Brook only straightens to come down in the middle of its ledge */
  const BROOKS = [{ name: 'HeathBrook', from: [15.1, -59.25], line: [[14.9, -60.7], [15.05, -62.5], [14.75, -63.7], ...HEATH1.slice(1)] }];
  const VIEWS = {
    'main beach, west end': [5, -63, 24, 17, { who: [[8.4, -67.6]] }],
    'main beach, east end': [65, -72, 24, 17, { who: [[56.5, -78.5]] }],
    'brook mouth': [163, -49, 24, 17, { who: [[165.8, -56.4]] }],
    'west point': [-46, -17, 24, 17, { who: [[-44.8, -12], [-43.5, -18.6], [-52, -14.6]] }],
    "the light's head, seen from the beach below it": [190, 36.4, 24, 17, { who: [[197.5, 31]] }],
    'where two walls meet, x 124': [124, -66, 24, 17, {}],
    'north shore, by the west beach': [-31, 41, 24, 17, { who: [[-34.6, 36.6], [-28.4, 47.6]] }],
    'the cove, its far side': [188, 0, 24, 17, { who: [[183.6, -5.6], [190.4, -5.2]] }],
    'the neck, the way up to the lighthouse': [167, 50, 24, 17, { who: [[164.6, 52.6], [172, 50.6]] }],
    'north shore, where the brook falls': [105, 60, 24, 17, { who: [[111.2, 59.6], [101.4, 63.6]] }],
  };
    /* places drawn big, today above new: the picture's name, its title, the view */
    const BIG = [['north-shore', 'the north shore, the point', [82, 63.5, 44, 27, { who: [[76.5, 70.4], [74.6, 76.6], [98.4, 60.4], [92, 57.9]] }]], ['light-head', "the light's head, 11 m", [196, 48, 52, 46, { who: [[197.5, 32.6], [211, 57], [200, 69.4]] }]], ['west-point', 'the west point and the marsh', [-45, -14, 34, 27, { who: [[-44.8, -12], [-43.5, -18.6], [-38.6, -6.6], [-52, -14.6]] }]]];
    return { REPAINT, WATER, AWAY_FALLS, BROOKS, MOVES, DROPS, VIEWS, BIG };
  },

  /* what the checks know of it: the whole of its high land (x0, x1, y0, y1); drops left bare on purpose, each in its box; its longest stretch; and the
     one track that must be found missed when grass is laid over it */
  checks: {
    land: [-200, 330, -120, 200],
    bare: { 'under the wharf deck': [183, 214, 2.4, 7], 'the cove, a corner': [193, 199, 4, 8], 'the way up by the woods track': [155, 162, 42, 57], 'the shore path, west end of the marsh': [5, 8, 60, 64], 'the saddle the shore path crosses': [121, 126, 62, 66] },
    longest: 'main beach',
    onlyTrack: { path: 'WoodsTrack', repaint: 'the way up to the lighthouse', over: ['Grass', 1, [[162.2, 45.4], [162.8, 43.8], [162.7, 42.2]]], says: 'grass laid over the only track to the lighthouse is found' },
  },

  game: {
    /* the light's head was laid in a step of its own */
    later: ["the light's head, neck", "the light's head, back", 'the hollow under the head', 'the neck, two steps', 'the neck, outer edge', 'the neck, by the shore path', "the light's head"],
    shape(pieces) {
    /* the drawn head's last bank comes nearer to its wall and has one more beside it: the wall ends where its face would lean flatter than the rock is drawn */
    { const p = pieces.find(o => o.group === "the light's head, neck" && o.form === 'Bank95' && Math.abs(o.x - 182.75) < .02); p.x += .4375; pieces.push({ ...p, variant: 'C', mirror: false, x: p.x + 1.4375, y: p.y + .5, top: p.top }); }
    /* the red headland at the west point is no block set on the grass: on its low side the rock comes down in two steps to the stones, on its high side the edge comes toward us in three */
    { const w = (form, variant, x, y, top, mirror) => pieces.push({ group: 'west point', kind: 'bank', form, skin: 'red', variant, mirror: !!mirror, x, y, top, ground: false });
      w('Bank65', 'A', -50.75, -24.1875, 5.6); w('Bank4', 'C', -52.1875, -23.71875, 4.1); w('Bank2', 'B', -53.40625, -23.28125, 2.9); w('Bank8', 'D', -45.1875, -27.3125, 6, true); }
    /* the long bank is one face now: its corner pieces, with a dark cheek, would stand in it like posts */
    pieces.forEach((p, i) => { if (p.group === 'main beach' && p.kind === 'bank' && p.skin === 'soil' && p.x > 18.2 && p.x < 57.5 && p.variant > 'B') p.variant = 'AB'[i % 2]; });
    },
    /* the dark gully where the two walls' rock changes is cut into the walls themselves (their mix's gully and teeth): a piece in front of it is not drawn */
    stands: { group: "the light's head", skip: 1 },
    /* the long bank behind the main beach goes in and out in shallow bends, top and foot together */
    wave: { group: 'main beach', at: [[18.2, 0], [20.4, .5], [23.6, -.15], [26.8, .35], [30.2, -.5], [33.8, .3], [37.6, -.35], [41.6, .4], [45.2, -.25], [49, 0]] },
    slump: { group: 'main beach', x: 22.7, half: 1.9, drop: 24, heap: 13 },
    /* rock beside the brook and at the west point stands in blocks a little before and behind each other, so neither its edge nor the foam at its foot is ruled */
    broken: ['brook mouth, west side', 'brook mouth, lower fall', 'brook mouth, east side', 'west point'],
    prune(pieces) {
    /* the lower fall's bank beside its steps is lower than the highest tide: at high water only its tufts stood out of the sea */
    for (let i = pieces.length; i--;) { const p = pieces[i]; if (p.group === 'brook mouth, lower fall' && p.kind === 'bank' && p.form === 'Bank2' && p.skin === 'soil') pieces.splice(i, 1); }
    /* the beach's last tan block stands narrow in front of the wall: a face without a dark slot down its middle */
    for (const p of pieces) if (p.group === 'main beach' && p.form === 'Bank65' && p.x === 64.5) p.variant = 'A';
    },
    runs: [
  { group: 'main beach', from: -6, to: 10.3, hold: [1, 1], wall: [[-59.6, -54], 0], bend: [.42, .14] },
  { group: 'main beach', from: 49, to: 70, hold: [1, 1], after: 47.34375, wall: [0, [-75.7, -69.95]], bend: [.3, .16], over: 3 },
  { group: 'west point', from: -60, to: -42, hold: [0, 1], wall: [0, [-33, -26.7]], end: -40.2, clear: 4.2, bend: [.3, .16], lead: [[-51.7, -20.5]], knots: [[-49.6, -23.9, 5.4, 1], [-50.4, -22.8, 4.3, 1], [-51, -21.7, 3.3, 1]] },          /* it ends where the land behind it goes under at high water */
  { group: 'the marsh, north side', from: -56, to: -43, hold: [0, 1], past: [0, .75], bend: [.4, .16], lead: [[-57.2, -11.9]] },
  { group: 'the marsh, north side', from: -40.6, to: -38, hold: [1, 0], past: [.8, 0], bend: [.2, .1], lead: [[-35.6, -10.9]] },
  /* the cliff west of Gap Brook runs out into the beach: rock, then a worn bank of earth and turf, then nothing */
  { group: 'brook mouth', from: 0, to: 0, hold: [1, 0], wall: [[-56.4, -50.3], 0], earth: [156.6, 999], bend: [.3, .12], lead: [[161.9, -51.7]], knots: [[154.2, -56, -50.2], [155.8, -54.9, -50.5], [157.6, -54.4, -51], [159.6, -53.6, -51.4]] },
  /* and the wall north of it comes down to one slanting point of rock and earth */
  { group: 'brook mouth', from: 0, to: 0, hold: [0, 1], wall: [0, [-45.3, -39.4]], earth: [-999, 165.6], bend: [.24, .12], lead: [[163.7, -44.4]], knots: [[164.7, -47.6, -43.6], [165.9, -47.8, -42.7], [167.4, -47, -41.2]], end: 168.8 },
  { group: "the light's head, neck", from: 168, to: 186, hold: [0, 1], bend: [.36, .16], lead: [[166, 40.3]], rise: [[182.6, 39.2], [183.6, 40], [184.6, 40.9], [185.6, 41.45]] },          /* its edge climbs to the brow of the wall beside it: a bank that stopped two metres short of it left the grass cut off in an upright line */
],
    /* where the walls stop, on their brows, and these runs go on. The west point's wall leans out to the left, so it stops early */
    wallEnds: { 'brook mouth': [[153.68, -50.17], [168.31, -40.14]], 'west point': [[-40.1, -27.8]] },
    /* groups that are a run and no stretch of the list */
    runsOnly: ['brook mouth'],
    loose: [
  ['block', 0, 166.3, -47.6], ['block', 1, 167.7, -47.1], ['scree', 2, 165.2, -47.2], ['scree', 0, 169.6, -47.3], ['cobbles', 2, 164.4, -46.5], ['cobbles', 1, 167.1, -48.4],
  ['block', 0, 159.6, -54.6], ['scree', 1, 158.1, -55.3], ['wedge', 1, 156.5, -56.3], ['cobbles', 0, 161.4, -53.9], ['cobbles', 2, 166.4, -53.7], ['cobbles', 1, 163.4, -54.3],
  ['scree', 1, -52.9, -21.7], ['block', 1, -51.6, -21.8], ['cobbles', 1, -51.9, -20.6], ['block', 1, 129.1, -68.7], ['block', 0, 125.6, -70.6], ['scree', 1, 124.7, -71.6], ['scree', 0, 130.1, -68.9], ['wedge', 2, -53.3, -21.3],
],
    looseGroup: (x) => x < -30 ? 'west point' : x < 80 ? 'main beach' : x < 140 ? 'the two walls' : 'brook mouth',
    settle(pieces) {
    /* two heaps nearly on one spot at the west point's bend made one square corner at low water: one of them stays */
    { const i = pieces.findIndex(p => p.group === 'west point' && p.form === 'Rockfall4' && Math.abs(p.x + 45.84) < .1); pieces.splice(i, 1); }
    },
    /* clear of the corner where the wall begins */
    aside(p) { if (Math.abs(p.x + 1.75) < .3) p.x -= .4; },
    corners: [
  /* the bank's own corner east of the south-west cliff, and a wall's end that ran out in brown threads on the grass: seen by eye */
  { x: -4.06, low: -55.5, high: -54.05, faces: 'left', sortY: -64 },
  { x: -14.25, low: -49.4, high: -47.1, faces: 'left', sortY: -60, back: .6 },
  { x: -25.9, low: -42.1, high: -39.3, faces: 'left', sortY: -53.2, back: .8 }, { x: -26.5, low: -42, high: -39.4, faces: 'left', sortY: -53.1, back: .8 }, { x: -27.1, low: -42, high: -39.5, faces: 'left', sortY: -53, back: .8 },
  { x: -33.406, low: -36.219, high: -34.688, faces: 'left', sortY: -46.405 },
  { x: -33.188, low: -36.688, high: -36.344, faces: 'left', sortY: -46.405 },
  { x: -32.688, low: -37.344, high: -36.563, faces: 'left', sortY: -47.255 },
  { x: -30.406, low: -40.031, high: -39.625, faces: 'left', sortY: -48.829 },
  { x: -27.938, low: -39.875, high: -39.281, faces: 'left', sortY: -48.829 },
  { x: -27.688, low: -39.875, high: -39.219, faces: 'left', sortY: -48.829 },
  { x: -27.281, low: -41.906, high: -39.688, faces: 'left', sortY: -48.829 },
  { x: -26.906, low: -42.5, high: -41.906, faces: 'right', sortY: -52.674 },
  { x: -26.813, low: -42.5, high: -41.719, faces: 'left', sortY: -52.674 },
  { x: -25.125, low: -43.563, high: -43.094, faces: 'left', sortY: -53.829 },
  { x: -24.969, low: -43.906, high: -43.094, faces: 'right', sortY: -53.829 },
  { x: -24.938, low: -44, high: -43.094, faces: 'left', sortY: -54.581 },
  { x: -24.563, low: -46.219, high: -44.031, faces: 'left', sortY: -54.581 },
  { x: -22.281, low: -46.563, high: -46.063, faces: 'left', sortY: -54.983 },
  { x: -19.719, low: -46.75, high: -46.25, faces: 'left', sortY: -54.946 },
  { x: -18.094, low: -47.469, high: -46.969, faces: 'left', sortY: -54.946 },
  { x: -15, low: -49.125, high: -47.438, faces: 'left', sortY: -58.218 },
  { x: -14.031, low: -49.938, high: -49.438, faces: 'left', sortY: -59.464 },
  { x: -12.625, low: -52.063, high: -51.406, faces: 'left', sortY: -60.396 },
  { x: -7.563, low: -53.188, high: -52.344, faces: 'left', sortY: -62.988 },
  { x: 95.969, low: -68.781, high: -68.406, faces: 'right', sortY: -76.988 },
  { x: 108, low: -66.875, high: -66.406, faces: 'right', sortY: -75.325 },
  { x: 108.031, low: -66.406, high: -65.656, faces: 'right', sortY: -75.325 },
  { x: 119.219, low: -66.188, high: -65.813, faces: 'right', sortY: -75.02 },
  { x: 119.25, low: -65.813, high: -65.281, faces: 'right', sortY: -75.02 },
  { x: 123.969, low: -62.719, high: -62.219, faces: 'right', sortY: -73.898 },
  { x: 128.25, low: -62, high: -61.188, faces: 'right', sortY: -70.033 },
  { x: 128.625, low: -61.5, high: -61.125, faces: 'right', sortY: -70.033 },
  { x: 138.719, low: -60.281, high: -59.125, faces: 'right', sortY: -67.069 },
  { x: 140.719, low: -59.938, high: -57.531, faces: 'right', sortY: -67.069 },
  { x: 140.969, low: -58.5, high: -56.25, faces: 'right', sortY: -67.069 },
  { x: 146.156, low: -54.313, high: -53.594, faces: 'right', sortY: -63.149 },
  { x: 149.156, low: -52.313, high: -51.563, faces: 'right', sortY: -62.335 },
  { x: 168.813, low: -39.594, high: -39.188, faces: 'right', sortY: -48.924 },
  { x: 169.125, low: -39.125, high: -38.781, faces: 'right', sortY: -48.924 },
  { x: 179.531, low: -28.781, high: -28.406, faces: 'right', sortY: -39.143 },
  { x: 181.094, low: -27.406, high: -26, faces: 'right', sortY: -38.137 },
  { x: 182.844, low: -24.625, high: -24.281, faces: 'right', sortY: -35.437 },
  { x: 183.406, low: -23.875, high: -22.656, faces: 'right', sortY: -34.582 },
  { x: 183.531, low: -22.5, high: -22.094, faces: 'right', sortY: -33.497 },
  { x: 184.406, low: -20.938, high: -20.531, faces: 'right', sortY: -32.617 },
  { x: 184.875, low: -19.781, high: -19.438, faces: 'right', sortY: -30.822 },
  { x: 185.031, low: -19.375, high: -19, faces: 'right', sortY: -30.822 },
  { x: 185.156, low: -19.281, high: -18.813, faces: 'right', sortY: -30.822 },
  { x: 187.125, low: -14.406, high: -13.75, faces: 'right', sortY: -25.17 },
  { x: 187.531, low: -13.313, high: -11.594, faces: 'right', sortY: -23.945 },
  { x: 188.438, low: -10.938, high: -10.313, faces: 'left', sortY: -19.376 },
  { x: 190.906, low: 43.469, high: 44.094, faces: 'right', sortY: 33.851 },
  { x: 194, low: 45.313, high: 45.75, faces: 'right', sortY: 35.326 },
  { x: 194.531, low: 45.969, high: 46.406, faces: 'right', sortY: 35.535 },
  { x: 201.625, low: 47.5, high: 48.063, faces: 'right', sortY: 38.212 },
  { x: 201.656, low: 48.063, high: 48.563, faces: 'right', sortY: 38.212 },
  { x: 203.5, low: 47.719, high: 48.063, faces: 'right', sortY: 38.796 },
  { x: 204.844, low: 48.219, high: 49.156, faces: 'right', sortY: 39.016 },
  { x: 211.313, low: 52.25, high: 52.844, faces: 'right', sortY: 41.877 },
  { x: 216.406, low: 56.625, high: 57.063, faces: 'right', sortY: 46.341 },
  { x: 216.5, low: 56.906, high: 57.281, faces: 'right', sortY: 46.755 },
],
    cornerGroup: "the light's head",
    /* the two ends of the light's wall (Wall_146 and Wall_079): full height, no taper, a bank stands on one and the shore's edge on the other */
    newWallEnds: [[217.74, 60.34], [185.32, 41.32]],
  },
};
