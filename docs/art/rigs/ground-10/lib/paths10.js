/* Hidden Harbours, ground pass 10: the village paths, 24 x 16 m, and the seven pavings side by side. The kit's own order of work:
   network, soft routes into the ground, paint, light, faces. Review only. */
'use strict';
const L = require('./load10.js'), S = require('./scene10.js'), V = require('./village10.js');
const M = 32, W = 24 * M, H = 16 * M, m = (a) => a.map(p => [p[0] * M, p[1] * M, p[2]]);
let ready = false;
function kit() { if (ready) return; L.kit(['groundRig10.js']); S.props(); L.rig('road-path-kit-v4/roadPathRig4.js'); L.rig('yard-landscaping-kit/yardIsoRig.js'); L.kit(['villagePaths10.js']); S.kit(); ready = true; }
/* routes on a floor. at(x, y, earth): earth is true under a soft route. set 9 lays every way as today's one strip of earth */
function lay(w, h, routes, at, things, o) {
  kit(); const RK = globalThis.RoadKit4, set = o.set || 10, season = o.season || 'summer', net = RK.network(routes, { w, h, seed: 11 }), zone = new Uint8Array(w * h); RK.zones(net, zone, { dirt: 1, path: 1, grass: 2, sedge: 2 });
  const fl = S.floor(w, h, (x, y) => { const i = y * w + x; return set === 9 && net.role[i] ? ['path', .5] : at(x, y, zone[i] === 1, net, i); }, { set, season }), sk = S.sky(o.hour || 'noon');
  if (set === 9) return S.render(fl, sk, things);
  RK.paint(fl.t, net, {}); globalThis.VillagePaths10.paint(fl.t, net, { season });
  const G = S.gbuf(fl); RK.patchG(G, net); RK.faces(net, fl.t, G);
  return S.render(fl, sk, things, { G, over: (lit, lv, g) => { RK.weather(g, net, sk, lit, { lv }); return RK.composite(net, lit, RK.relightFaces(net, sk, { lv })); } });
}

// ---- seven strips --------------------------------------------------------------------------------------------------------------
const STRIPS = [['setts', 'setts'], ['shell', 'shell'], ['stones', 'stepping stones'], ['slab', 'slab'], ['gravel', 'gravel'], ['cobble', 'beach cobble'], ['flag', 'flagstone']], STRIP_H = 9 * M;
const stripRoutes = () => { const step = 24 / 7; return STRIPS.map(([surf], k) => { const x = step * (k + .5); return { id: surf, cls: 'walk', surf, w: surf === 'stones' ? .9 : 1.5, pts: m([[x - .25, -1], [x + .3, 2.5], [x - .3, 6], [x + .1, 10]]) }; }); };
function strips(o) {
  return lay(W, STRIP_H, stripRoutes(), (x, y) => y / M < 4.5 + S.ragged(x, y, 9) * .05 ? ['lawn', .5] : ['grass', .5], [], o);
}

// ---- the village ---------------------------------------------------------------------------------------------------------------
/* A cobbled street that runs out into the earth lane at the west end. East: a cottage behind a picket fence, a flagged walk from the
   gate to its door. West: a cottage with stepping stones to its door and a way worn across the corner of its grass. */
const DOOR = { w: [5.2, 9.05], e: [17.6, 9.05] };
const ROUTES = [
  { id: 'lane', cls: 'lane', w: 2.9, crown: 0, ruts: null, wv: .1, pts: m([[-2, 13.5], [3, 13.3], [8.2, 13.25]]) },
  { id: 'street', cls: 'lane', surf: 'cobble', w: 3.1, zone: null, crown: 0, ruts: null, rag: .02, snow: 'trodden', fray: [3.4, 0], pts: m([[6.4, 13.25], [11, 13.1], [17, 13.3], [26, 13]]) },
  { id: 'flagwalk', cls: 'walk', surf: 'flag', sills: [2.92], pts: m([[DOOR.e[0], 8.7, 2.1], [DOOR.e[0], 9.4, 1.9], [DOOR.e[0] + .04, 10.3, 1.35], [DOOR.e[0], 11.6, 1.2], [DOOR.e[0], 12.3, 1.7]]) },
  { id: 'stones', cls: 'walk', surf: 'stones', w: .9, pts: m([[DOOR.w[0], 9.1], [DOOR.w[0] + .15, 10.2], [DOOR.w[0] - .1, 12.1]]) },
  { id: 'corner', cls: 'footpath', w: .62, wv: .3, pts: m([[DOOR.w[0] + .3, 9.6], [6.5, 10.5], [8.4, 11.5], [10.4, 12.1]]) },
];
function at(x, y, earth, net, i) {
  const X = x / M, Y = y / M, r = S.ragged(x, y, 1), slow = (S.vn(x / 70, y / 60, 5) - .5) * 2;
  if (earth) return ['path', .5];
  /* under the cobble's frayed end the earth lane goes on */
  if (X < 10.4 + S.ragged(x, y, 4) * .5 && net && net.role[i] && net.routes[net.rid[i]].id === 'street') return ['path', .5];
  const yard = V.box(X, Y, 12.3, 3.6, 23.2, 11.5, .5) + r * .05; if (yard < 0) return ['lawn', .97];
  const plot = V.box(X, Y, .8, 4, 9.8, 11.3, 1.2) + r * .12; if (plot < 0) return ['lawn', .12 + .2 * Math.min(1, -plot)];
  const road = Math.min(Math.abs(Y - 13.2) - 1.6, 9), near = Math.max(0, road);
  return ['grass', Math.min(1, .14 + near * .34 + slow * .1 + (Y < 3 ? .5 : 0) + (X > 10 && X < 12 ? .1 : 0))];
}
const house = (d, x, body) => ({ kind: 'house', opts: { era: 'plain', body, roof: 'asphaltBrown', shape: 'saltbox', siding: 'shingle', size: 0, porch: 'none', dormers: 0, chimneys: 1, bay: false, attic: 'gable', weather: .3 }, dir: 6, x: x * M, y: 6.55 * M, w: 7 * M, d: 4 * M, up: 110 });
const yard = (key, x, y, opts, dir) => ({ kind: 'yard', key, x: x * M, y: y * M, dir: dir || 0, opts });
const THINGS = () => [house(6, DOOR.w[0], 'greyShingle'), house(6, DOOR.e[0], 'white'), ...FENCE, { kind: 'person', build: 'fisher', dir: 4, x: 14.4 * M, y: 13.2 * M }, { kind: 'tree', key: 'WhiteBirch', x: 11.1 * M, y: 9.6 * M, variant: 0, u: .5 }];
const FENCE = [];
for (const x of [13.5, 15.75, 19.45, 21.7]) FENCE.push(yard('picketPanel', x, 11.62, { paint: 'white', kept: .8, phase: 'green', snow: 0 }));
FENCE.push(yard('picketGate', DOOR.e[0], 11.62, { paint: 'white', kept: .8, variant: 1, phase: 'green', snow: 0 }));
const scene = (o) => lay(W, H, ROUTES, at, THINGS().filter(q => !o.bare || q.kind === 'house' || q.key === 'picketGate'), o);      // bare: without the fence, to see the ground
/* the same strips in their own colours, no light: what checkPaths10.js measures. -> {rgba, kind: which strip each texel is, -1 for none} */
function flat(season) {
  kit(); const RK = globalThis.RoadKit4, net = RK.network(stripRoutes(), { w: W, h: STRIP_H, seed: 11 }), fl = S.floor(W, STRIP_H, () => ['grass', .5], { set: 10, season: season || 'summer' }), was = Uint8Array.from(fl.t.pal);
  RK.paint(fl.t, net, {}); globalThis.VillagePaths10.paint(fl.t, net, { season: season || 'summer' });
  const kind = new Int8Array(W * STRIP_H).fill(-1); for (let i = 0; i < kind.length; i++) if (net.role[i] && fl.t.pal[i] !== was[i] && (net.SKA[i] || fl.t.mark[i])) kind[i] = net.rid[i];
  return { rgba: globalThis.TerrainLight6.view(S.gbuf(fl), 'unlit'), kind, tile: fl.t, net };
}
module.exports = { W, H, M, STRIP_H, STRIPS, strips, flat, scene, lay, kit, ROUTES, FENCE, yard };
