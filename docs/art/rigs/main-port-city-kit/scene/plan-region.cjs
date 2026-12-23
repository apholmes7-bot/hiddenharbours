'use strict';
/* The capital's whole region, 1,280 by 720 m, in the waterfront's own metres (regionLand.cjs): the joined waterfront exactly as plan-port.cjs lays it,
   and round it what the first chart promised. The north river with Route 91's bridge, the west river, Rocky Point with its light and its links, the east
   river with its bridge, the far bank, and behind the harbour the old streets, the farm fields and the racetrack.
   Everything the port's plan holds stands where it stood. This file adds the 51 buildings that were still to place. */
module.exports = (port, { DROP, SLAB, street, setts, paving, I, W }) => {
  const L = require('./regionLand.cjs'), { hash, ss, sd, fall, BOX } = L, cos = Math.cos(.7), sin = Math.sin(.7), soft = (x, y, s) => { const u = x * cos + y * sin, v = y * cos - x * sin; return .58 * L.soft(u, v, s) + .42 * L.soft(v * 1.9 + 5, u * 1.9, s + 31); },          // patches that lie across the grid
    [BX0, BY0, BX1, BY1] = BOX, many = (n, f) => [...Array(n)].map((_, i) => f(i));
  const out = { items: [], water: [], sheets: [], sky: [], lines: [] }, put = (k, ...a) => out[k].push(...a.flat());
  const X4 = { boatyard: 166.6, spindle: 300.55, cooper: 413.2, cold: 550.6 }, YA = -22, YB = -58, YC = -94, R91 = -187, LOW = -50, NB = -71.5, LB = 887, RAMP = 84;       // each bridge climbs from the street 84 m either side of its middle (regionBridge.cjs)

  /* ================================================================ ROADS */
  const route = (id, cls, pts, o) => Object.assign({ id: 'finnigans.' + id, cls, pts }, o), gravel = (id, pts, w) => route(id, 'lane', pts, { surf: 'gravel', w: w || 3.5 }), foot = (id, pts, w) => route(id, 'footpath', pts, { surf: 'shell', ...(w ? { w } : {}) });
  const POINT = [[-234, 378], [-180, 377], [-110, 373], [-40, 377], [40, 385], [120, 393], [200, 397], [262, 400], [300, 399.6], [326, 398]];
  const FAR = [[1066, -246], [1044, -186], [1018, -124], [997, -78], [988, -50], [991, 0], [998, 60], [988, 118], [982, 170], [999, 226], [1004, 290], [990, 350], [952, 420], [934, 468]];
  const WALK = [[23.6, 47.2], [12, 34], [-6, 10], [-7, -26], [-20, -64], [-28, -100], [-29, -128], [-20, -156], [-11, -172], [1, -177.8], [10.4, -180], [13.6, -181.6], [13.7, -184.2]];
  /* the shore road runs on round the head of the yards and up to the East River bridge. Its first bend is laid over the waterfront road's end as a group of its own, or the road kit would round the two together into a bulge */
  const BEND = L.bend([[744, 34.2], [747, 34.2], [760, 32], [771, 24], [778, 11], [781.6, -6], [782.6, -22], [784.6, -36], [790, -45], [796.6, -49.2], [LB - RAMP + 1, LOW]]);
  const EDGE = [{ role: 'shoulder', w: .5 }];          // a gravel edge and no ditch
  const turn = (x, y) => many(7, k => [x - 7.2 + 7.2 * Math.sin(k * Math.PI / 12), y + 7.2 - 7.2 * Math.cos(k * Math.PI / 12)]);          // a street that comes from the west and turns south at (x, y)
  const more = [
    route('route_91', 'route', [[-236, -196], [-196, -194], [-176, -189.4], [-164, -187.3], [NB - RAMP + 1, R91]], { ends: 'flat' }), route('route_91_e', 'route', [[NB + RAMP - 1, R91], [22, -187.2], [48, -189], [96, -189], [140, R91 - .6], [150, R91], [157, R91]], { ends: 'flat', str: 9 }),
    street('old_street_a', [[168, YA], [781, YA]], { w: 4.8, bands: SLAB }), street('old_street_b', [[168, YB], [536, YB], ...turn(X4.cold, YB), [X4.cold, YB + 14], [X4.cold, 30]], { w: 4.8, stop: true, bands: SLAB }), street('old_street_c', [[168, YC], [399, YC], ...turn(X4.cooper, YC), [X4.cooper, YC + 14], [X4.cooper, 30]], { w: 4.8, stop: true, bands: SLAB }),
    street('shore_bend', BEND.slice(0, 22), { w: 5.2, bands: SLAB, ends: 'flat', group: 'bend', str: 9 }), street('bridge_road', BEND.slice(20), { crosswalk: 0, w: 5.2, bands: SLAB, ends: 'flat', str: 4 }),
    route('bridge_road_e', 'paved', [[LB + RAMP - 1, LOW], [988, LOW]], { w: 5.2, ends: 'flat', bands: EDGE }), route('far_road', 'paved', FAR, { bands: EDGE }), route('station_road', 'paved', [[988, LOW], [1066, LOW]], { w: 5.2, bands: EDGE }), route('far_lane', 'street', [[991, -8], [1066, -8]], { w: 4.6, bands: EDGE }),
    route('point_road', 'paved', POINT, { bands: EDGE }), foot('light_path', [[326, 398], [336, 397.2], [342, 395.4]], 1.4),
    gravel('farm_lane_w', [[-166, -187.6], [-162, -168], [-156, -146], [-156, -90], [-160, -40], [-166, -12], [-169, 10], [-169, 18.4]]), gravel('spindle_lane', [[X4.spindle, YC], [299, -130], [306, -180], [302, -268]]), gravel('farm_lane_c', [[X4.boatyard, YC], [110, -95], [40, -93], [4, -96], [-10, -90], [-19, -80], [-27.4, -78]]), gravel('court_lane', [[X4.boatyard, -6.6], [X4.spindle, -6.6]]), gravel('north_lane', [[X4.boatyard, R91], [170, -224], [164, -268]]),
    gravel('race_lane', [[X4.cold, YB], [551, -100], [556, -140], [566, -186], [560, -226], [566, -268]]), gravel('race_gate', [[558.6, -146], [570, -146.6], [576, -148.6]]), gravel('yard_lane', [[700, YA], [702, -60], [698, -92], [690, -120], [684, -146]]), gravel('far_farm', [[998, 60], [1030, 62], [1066, 60]]), gravel('far_field', [[1004, 290], [1036, 294], [1066, 292]]),
    foot('river_walk', WALK), foot('bay_path', [[-60, 376], [-56, 352], [-40, 338], [-34.6, 333.8]]), foot('school_path', [[500, -61], [500, -76], [497.6, -83]]),
    paving('bank_corner', 'slab', [[171.8, -28.1], [175, -28.1]], 2.2, [], 'corners'), paving('school_foot', 'slab', [[470, -62.6], [498, -62.6]], 2.2), paving('row_foot', 'slab', [[172.2, -26.4], [254, -26.4]], 1.6), paving('row_foot_e', 'slab', [[306, -26.4], [405, -26.4]], 1.6), paving('gym_foot', 'slab', [[270.4, -27.7], [285.6, -27.7]], 2.8),
    ...[182.1, 203.1, 224.4, 242.4, 263.9, 285.1].map((x, k) => paving('path_b' + k, 'slab', [[x, -65], [x, -62.2]], 1.2)), ...[316.8, 353.3, 372.9, 396].map((x, k) => paving('path_e' + k, 'slab', [[x, -65], [x, -62.2]], 1.2)), ...[187.1, 210, 235.6, 259.2, 283.1, 322.8, 353].map((x, k) => paving('path_c' + k, 'slab', [[x, -101], [x, -98.2]], 1.2)),
    setts('lumber_yard', [[562, -31], [634, -31]], 10, 'flat'), setts('rail_yard', [[634, -31], [691, -31]], 10, 'flat'), setts('dealer_yard', [[709, -31.8], [745.4, -31.8]], 10.6, 'flat'),
    route('station_court', 'walk', [[1002, -58.6], [1034, -58.6]], { group: 'walk', surf: 'slab', w: 12, ends: 'flat', bands: [] }), route('dealer_lot', 'walk', [[1038, -54.6], [1063, -54.6]], { group: 'walk', surf: 'slab', w: 6, ends: 'flat', bands: [] }), route('box_yard', 'walk', [[620, -41.3], [698.4, -41.3]], { group: 'walk', surf: 'shell', w: 10.6, rag: .35, ends: 'flat', bands: [] }), route('race_yard', 'walk', [[684, -147], [690, -147]], { group: 'walk', surf: 'shell', w: 8.4, rag: .35, bands: [], str: 9 }), route('light_yard', 'walk', [[320, 398.4], [331, 398]], { group: 'walk', surf: 'shell', w: 8.4, rag: .35, bands: [] }), route('race_park', 'walk', [[573, -149.6], [585, -149.6]], { group: 'walk', surf: 'shell', w: 12, rag: .35, bands: [], str: 9 }),
  ];
  const TOP = { boatyard_hill: { ends: 'flat', pts: [[156.4, R91], ...turn(X4.boatyard, R91), [X4.boatyard, R91 + 14], [X4.boatyard, 32.4]] }, spindle_hill: { pts: [[X4.spindle, YC + 1.4], [X4.spindle, 52]] } }, routes = [...port.routes.filter(r => !/(cooper_street|cold_store_hill)$/.test(r.id)).map(r => /(back_lane|trailer_yard)$/.test(r.id) ? { ...r, pts: [r.pts[0], [775, r.pts[0][1]]] } : { ...r, ...TOP[r.id.slice(10)] }), ...more], off = (pts, x, y) => { let b = 1e9; for (let i = 0; i + 1 < pts.length; i++) { const [x0, y0] = pts[i], [x1, y1] = pts[i + 1], t = Math.max(0, Math.min(1, ((x - x0) * (x1 - x0) + (y - y0) * (y1 - y0)) / ((x1 - x0) ** 2 + (y1 - y0) ** 2))); b = Math.min(b, Math.hypot(x - x0 - t * (x1 - x0), y - y0 - t * (y1 - y0))); } return b; };
  /* metres from the edge of the nearest road, walk or yard */
  const clear = (x, y) => { let b = 1e9; for (const r of more.concat(port.routes.filter(r => /hill|street/.test(r.id)))) b = Math.min(b, off(r.pts, x, y) - (r.w || { route: 5.8, paved: 5.6, street: 5, town: 5.6, lane: 2.6, footpath: 1.2 }[r.cls] || 2) / 2 - (r.cls === 'town' ? 2 : 0)); return b; };

  /* ================================================================ THE GROUND. Fields as boxes [kind, x0, y0, x1, y1]; the links as bent strips */
  const FIELDS = [
    ['hay', -224, -262, -132, -206], ['drill', -224, -180, -166, -132], ['pasture', -224, -124, -168, -76], ['hay', -224, -68, -174, -22], ['pasture', -144, -178, -128, -120],
    ['orchard', 24, -86, 94, -42], ['pasture', 100, -86, 156, -42], ['hay', -6, -176, 72, -104], ['drill', 80, -176, 156, -104], ['hay', 2, -262, 84, -201], ['wood', 92, -262, 156, -201],
    ['plots', 180, -172, 289.4, -128.4], ['hay', 178, -262, 290, -182], ['pasture', 314, -176, 404, -130], ['hay', 316, -262, 404, -184], ['orchard', 424, -178, 540, -134], ['play', 424, -126, 542, -82], ['hay', 424, -262, 546, -186],
    ['race', 588, -178, 684, -124], ['hay', 580, -262, 684, -200], ['pasture', 566, -116, 686, -72], ['wood', 700, -262, 880, -92], ['pasture', 724, -88, 800, -58],
    ['wood', 1000, -262, 1066, -90], ['pasture', 1008, 72, 1066, 128], ['drill', 1006, 136, 1066, 206], ['hay', 1012, 214, 1066, 282], ['wood', 1000, 300, 1066, 462], ['pasture', 956, 80, 978, 150], ['pasture', 948, 262, 990, 340], ['plots', 424, -49, 544, -28]];
  const at = (x, y) => FIELDS.find(([, a, b, c, d]) => x >= a && y >= b && x < c && y < d);
  const HOLES = [ // tee, the bends, the green, half the fairway's width
    { p: [[-262, 287], [-240, 288.6], [-216, 289], [-196, 287], [-178, 286]], w: 10.5 }, { p: [[-160, 320], [-178, 316], [-200, 312.4], [-226, 311.6], [-262, 311]], w: 10 }, { p: [[-206, 120], [-202, 160], [-194, 200], [-200, 226], [-204, 250]], w: 10 }, { p: [[-160, 262], [-154, 240], [-158, 210], [-168, 186], [-176, 160]], w: 8.6 }, { p: [[-206, 348], [-176, 350], [-140, 340], [-112, 322], [-104, 300]], w: 9 }, { p: [[-208, 398], [-160, 404], [-100, 398], [-42, 404]], w: 10.5 },
    { p: [[-30, 446], [-90, 440], [-150, 444], [-206, 440]], w: 10 }, { p: [[-8, 408], [50, 420], [110, 424], [168, 418]], w: 10 }, { p: [[156, 364], [104, 356], [50, 346], [2, 352]], w: 8.4 }];
  for (const h of HOLES) { h.q = L.bend(h.p); h.s = [0]; for (let i = 1; i < h.q.length; i++) h.s.push(h.s[i - 1] + Math.hypot(h.q[i][0] - h.q[i - 1][0], h.q[i][1] - h.q[i - 1][1])); h.tee = h.p[0]; h.green = h.p[h.p.length - 1]; h.box = [Math.min(...h.q.map(p => p[0])) - 16, Math.min(...h.q.map(p => p[1])) - 16, Math.max(...h.q.map(p => p[0])) + 16, Math.max(...h.q.map(p => p[1])) + 16]; }
  const BUNKERS = HOLES.flatMap((h, k) => { const [x, y] = h.green, a = h.q[h.q.length - 6], m = h.q[Math.floor(h.q.length * .55)], d = Math.hypot(x - a[0], y - a[1]) || 1, u = [(x - a[0]) / d, (y - a[1]) / d]; return [[x - u[1] * 13.4 - u[0] * 4, y + u[0] * 11 - u[1] * 3, 5 + k % 2], [m[0] + (k % 2 ? 1 : -1) * 3, m[1] + (k % 3 ? 1 : -1) * (h.w + 3.4), 5 + (k + 1) % 3]]; }).filter(([x, y]) => x > -226 && sd(x, y) > 9);
  const GLADES = [[-9, 38, 8], [-13, 122, 10], [-14, 196, 7]];
  const inPort = (x, y) => (x >= 0 && y >= 0 && x <= 753 && y <= 264);
  /* mown ground stops along a wandering line, never a ruled one */
  const wander = (x, y, k) => (soft(x / 13, y / 11, k) - .5) * 15 + (soft(x / 3.6, y / 3, k + 1) - .5) * 3.4, town = (x, y) => y > (x < 560 ? -124 : -50) && y < 60 && x > 154 && x < 803, near = (x, y) => x > -36 && x < 803 && y > -30 && y < 264;
  function golf(x, y) {
    for (const [bx, by, r] of BUNKERS) if (Math.hypot((x - bx) / r, (y - by) / (r * .643)) < 1.08) return ['sand', .4];          // the ring of turf round it is a piece of its own
    for (const h of HOLES) { if (x < h.box[0] || y < h.box[1] || x > h.box[2] || y > h.box[3]) continue; const g = Math.hypot((x - h.green[0]) / 7.6, (y - h.green[1]) / 6.4) + (soft(x / 5, y / 5, 132) - .5) * .3; if (g < 1) return ['green', .5]; if (g < 1.2) return ['lawn', .3]; if (Math.abs(x - h.tee[0]) < 3.4 && Math.abs(y - h.tee[1]) < 2.6) return ['green', .5];
      let b = 1e9, n = 0; for (let i = 0; i < h.q.length; i++) { const d = (h.q[i][0] - x) ** 2 + (h.q[i][1] - y) ** 2; if (d < b) { b = d; n = i; } } b = Math.sqrt(b) - (soft(x / 9, y / 8, 133) - .5) * 5; if (h.s[n] > 12 && b < h.w) { const i = Math.min(n, h.q.length - 2), a = h.q[i], c = h.q[i + 1], l = h.s[i + 1] - h.s[i] || 1; return ['fairway', h.s[i] + ((x - a[0]) * (c[0] - a[0]) + (y - a[1]) * (c[1] - a[1])) / l]; } if (b < h.w + 4) return ['lawn', .3]; }
    return ['grass', .35 + .6 * soft(x / 9, y / 7, 134)]; }
  /* what the ground is, by kinds of our own; paint() below turns them into ground pass 10's */
  function kind(x, y) {
    const u = x + wander(x, y, 141), w = y + wander(x, y, 143), f = at(x, y); if (inPort(x, y) || (near(u, w) && !(f && f[0] === 'plots'))) return port.ground(x, y);
    if (y > 100 && x < 420) return x > 236 ? ['grass', .35 + .5 * soft(x / 7, y / 6, 135)] : golf(x, y);
    if (f) { const [k, x0, y0, x1, y1] = f, e = Math.min(x - x0, y - y0, x1 - x, y1 - y); if (e < 1.6 && k !== 'wood' && k !== 'race' && k !== 'play' && k !== 'plots') return ['grass', .55]; const v = soft(x / 9, y / 7, 136);
      if (k === 'hay') return ['grass', .82 + .12 * v]; if (k === 'pasture') return ['grass', .22 + .34 * v]; if (k === 'orchard') return ['grass', .3 + .2 * v]; if (k === 'wood') return e < 4 + 5 * v ? ['grass', .4 + .4 * v] : ['woodsfloor', .1 + .9 * soft(x / 6, y / 5, 42)];
      if (k === 'play') return ['lawn', Math.floor((x - x0) / 5) % 2 ? .5 : .9]; if (k === 'drill') return ['tilled', Math.abs(((y - y0) % .9) - .45) < .24 ? .5 : .16]; if (k === 'plots') { const px = (x - x0) % 12, py = (y - y0) % 10.5; return px < 1.4 || py < 1.6 ? ['lawn', .5] : hash(Math.floor((x - x0) / 12) + x0 - 180, Math.floor((y - y0) / 10.5), 137) < .72 ? ['tilled', .4 + .3 * v] : ['grass', .6]; }
      if (k === 'race') { const u = Math.max(0, Math.abs(x - 636) - 20), q = Math.hypot(u, y + 150); return q > 15.2 && q < 22.5 ? ['tilled', q % 1.5 < .75 ? .46 : .6] : q <= 15.2 ? ['lawn', .75] : ['grass', .3 + .55 * soft(x / 10, y / 8, 138)]; } }
    if (town(u, w)) return ['lawn', .15 + .7 * soft(x / 7, y / 6, 43)];
    return ['grass', .3 + .55 * soft(x / 10, y / 8, 138)]; }
  /* the course kit's rule: fairways mown in 4 m bands square to the play, one band paler than the next; greens and tees in the closest lawn */
  const ground = (x, y) => { const g = kind(x, y); return g[0] === 'green' ? ['lawn', .95] : g[0] === 'fairway' ? (Math.floor(g[1] / 4 + 40) % 2 ? ['lawn', .9] : ['lawn', .3]) : g; };

  /* ================================================================ THE GROUND'S SQUARES, THE BANKS */
  const drawn = [[0, 0, 741, 264], [741, 0, 753, 80.4]], inside = (x, y) => x >= 0 && y >= 0 && x + 64 <= 741 && y + 64 <= 264, wilds = [];
  for (let y = -264; y < BY1; y += 64) for (let x = -224; x < BX1; x += 64) if (!inside(x, y)) wilds.push([x, y]);
  const P = Object.assign(out, {
    w: 1280, h: 720, land: 720 - DROP / 32, drop: DROP, seed: 97, routes, box: BOX, drawn, wilds, ground, kind, golf: { HOLES, BUNKERS },
    lands: [[0, 0, 753, 66.4], [519, 65.4, 753, 80.4], [44, 203, 224, 237]], shore: port.shore, floors: [...port.floors, [741, 0, 753, 81]], waters: port.waters, dark: port.dark,
    shores: [{ name: 'headland', box: [-52, 22, 0, 264] }, { name: 'bridge-foot', box: [-62, -126, 6, -22] }, { name: 'west', box: [-224, -24, -122, 66], skin: 'soil' }, { name: 'point', box: [240, 368, 424, 458] }, { name: 'bridgehead', box: [741, 18, 824, 116], skin: 'soil' }, { name: 'far', box: [842, 162, 956, 278], skin: 'soil' },
      { name: 'north-w', box: [-134, -210, -94, -164], skin: 'soil' }, { name: 'north-e', box: [-50, -210, -8, -164], skin: 'soil' }, { name: 'low-w', box: [794, -76, 862, -22], skin: 'soil' }, { name: 'low-e', box: [912, -76, 978, -22], skin: 'soil' }],
    bankAt: (x, y) => x < -100 ? 3 : y > 300 ? 2.3 + 2.1 * ss(262, 330, x) : 2.3,
    apron: (x, y) => y > 225 && y < 280 && x > -24 && x < 70 ? Math.max(.06, 1 - ss(-24, -3, x)) : 1,
    fetch: (x, y) => { const s = Math.max(ss(230, 430, x) * ss(76, 150, y), ss(236, 262, y) * .8); return .14 + .72 * s * ss(-150, 0, x) * (1 - .55 * ss(790, 930, x)) * (1 - .7 * ss(264, 312, y) * (1 - ss(60, 220, x))); },
  });
  P.plot = { X4, YA, YB, YC, clear, off, at, FIELDS, sd, fall, FAR, POINT, WALK };
  const life = require('./regionLife.cjs')(P, port, { I, W, more, HOLES, BUNKERS, GLADES }); P.homes = life.homes;
  /* the port's own pieces stand first, as they stood; its lawns give up what the new streets and yards need */
  for (const k of ['items', 'water', 'sheets', 'sky', 'lines']) out[k] = [...port[k], ...life[k]];
  out.items = out.items.filter(i => !(/^[yl]_/.test(i.c) && i.x > 0 && i.x < 24 && off(WALK, i.x, i.y) < 1.2));          // the wood stands back from the river walk
  /* the pictures cut at full size: the waterfront's eight, and nine more of the rivers and the country round it */
  P.regions = Object.assign({}, port.regions, { 'north-bridge': [-140, -224, -4, -132], 'west-river': [-212, 0, -76, 100], 'river-shore': [-76, 0, 0, 136], 'old-streets': [160, -92, 296, 0], 'freight-yards': [600, -92, 784, 0], 'east-bridge': [784, -92, 944, 0], 'far-bank': [944, -92, 1060, 0], 'rocky-point': [248, 352, 392, 452], racetrack: [568, -198, 704, -106] });
  return P;
};
