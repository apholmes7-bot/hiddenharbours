'use strict';
/* land.cjs: Port St. Aubin's ground and river as pictures at 32 px a metre, from the same places, heights and kinds the plan is made of.
     const { G, HOURS } = require('./land.cjs'); G.picture([x0, y0, x1, y1], hour, season, tide, shade, { melt }) */
const P = require('../ground/places.cjs'), F = require('../ground/field.cjs'), KD = require('../ground/kinds.cjs'), GR = require('./ground.cjs'), { vn, sm, lined, near, inside } = F;
/* the height, asked for four to eight times a pixel: kept on a grid of a quarter metre and read between its corners; where the corners lie apart, a wall or a rock face, asked again exactly */
const GRID = new Map(), corner = (i, j) => { const k = (i + 32768) * 65536 + j + 32768; let v = GRID.get(k); if (v === undefined) GRID.set(k, v = F.height(i / 4, j / 4)); return v; };
const height = (x, y) => { const X = x * 4, Y = y * 4, i = Math.floor(X), j = Math.floor(Y), a = corner(i, j), b = corner(i + 1, j), c = corner(i, j + 1), d = corner(i + 1, j + 1); if (Math.max(a, b, c, d) - Math.min(a, b, c, d) > .5) return F.height(x, y); const u = X - i, v = Y - j; return (a + (b - a) * u) * (1 - v) + (c + (d - c) * u) * v; };
/* the plan's kind -> the picture's kind and its strength, 0 to 1. Every rock here is grey */
const TO = { Grass: 'grass', Marram: '9:marram', Sand: '9:sand', Shingle: '11:shingle', Ripple: 'ripple', Shelf: '11:shelf', Silt: '9:silt', Dirt: '9:dirt', Marsh: 'marsh', Sedge: '9:sedge', Foreshore: 'foreshore', Talus: '11:talus', Ledge: '11:ledge', Rockweed: '11:rockweed', Musselbed: '11:musselbed', Oysterreef: '11:oysterreef', Eelgrass: '9:eelgrass', Irishmoss: '11:irishmoss', Lawn: 'lawn', Mud: '9:mud', Path: '9:path', Woodsfloor: 'woodsfloor', Heath: 'heath', Tilled: 'tilled' };
const kind = (x, y, z) => { const s = Math.abs(height(x + .4, y) - height(x - .4, y)) + Math.abs(height(x, y + .4) - height(x, y - .4)), [k, v] = KD.kindAt(x, y, z, s); return [TO[k], .12 + .76 * (v / 255)]; };
/* ways, in the road kit's classes. The setts and the flags are not ways: they are laid by lib/paving.cjs wherever the plan says the stone lies */
const routes = [], GRAVEL = { cls: 'street', surf: 'gravel', bands: [{ role: 'shoulder', w: .4 }] };
for (const r of P.roads) if (!/setts/.test(r.surface)) routes.push(Object.assign({ id: r.id, w: r.width, pts: r.pts }, GRAVEL));
for (const r of P.lanes) routes.push({ id: r.id, cls: 'lane', surf: r.surface === 'gravel' ? 'gravel' : undefined, w: r.width, pts: r.pts });
for (const r of P.paths) { if (r.surface === 'stair' || r.surface === 'setts') continue; routes.push({ id: r.id, cls: r.surface === 'gravel' ? 'walk' : 'footpath', surf: r.surface === 'gravel' ? 'gravel' : undefined, w: r.width, pts: r.pts }); }
for (const r of routes) for (const k in r) if (r[k] === undefined) delete r[k];
/* the ramp to the river and the ice is paved too */
const paved = (x, y) => { const R = P.ramp; if (Math.abs(x - R.x) < R.half && y > R.foot.y && y < R.head.y + 1.2) return 'setts'; return KD.paved(x, y); };
/* a river has no sea running: a little chop in mid stream, next to none under the walls */
const fetch = (x, y) => { const d = F.shore(x, y); return .04 + .17 * sm(4, 40, d); };
/* how hard it runs, 0 to 1: hardest in the channel, slack behind the church point and in the reeds */
const WAY = P.way.pts.slice().sort((a, b) => a[0] - b[0]), wayY = (x) => F.lineY(WAY, x), lean = (x) => (wayY(x - 30) + wayY(x) + wayY(x + 30)) * .11;   /* the marks on the water lean with the channel, but only a little */
const flow = (x, y) => { const c = Math.abs(y - wayY(x)), s = F.shore(x, y); if (s < 1) return 0; const lee = x < -161 && x > -232 && y > 14 ? .25 : 1; return lee * sm(1, 16, s) * (1 - .68 * sm(24, 74, c)); };
/* the river in deep winter: [what, metres from the ice road's middle]. 0 not ice; 1 open ice; 2 the road; 3 open water; 4 cut and drawn; 5 heaved along the shore */
const ICE = P.ice, HOLE = ICE.holes, ice = (x, y, z) => { if (z > 2.6) return [0, 9]; const d = near(x, y, ICE.road.pts, 6) ? lined(x, y, ICE.road.pts) : 9; const c = ICE.cut.poly; if (near(x, y, c, 1) && inside(x, y, c)) { const e = Math.min(x - c[3][0], c[1][0] - x); return [x < c[0][0] + 9.5 && y < c[0][1] - 1.4 ? 3 : 4, d]; } for (const [a, b] of ICE.fishing) if (Math.hypot(x - a, (y - b) * 1.2) < .24) return [3, d];
  if (d < ICE.road.width / 2) return [2, d]; const wob = (vn(x / 6, y / 5, 71) - .5) * 1.1, edge = F.wallD(x, y); if (z > -.2 + wob || (F.shore(x, y) > 0 && edge < 4.2 + wob && edge > 2 && y < 58)) return [5, d]; return [1, d]; };
/* where feet, runners and hooves go every winter day, beside the ways themselves */
const RUTS = P.roads.map(r => [r.pts, r.width]), TROD = P.lanes.concat(P.paths.filter(p => p.surface !== 'stair')).map(r => [r.pts, r.width / 2]), TRACKS = [[[108, 66], [104, 72], [96, 76.4]], [[-47, 65], [-47, 74]], [[-47, 64.6], [-60, 62], [-84, 61.4]], [[-72, 91.6], [-74, 84], [-73, 77]], [[-91, 83], [-86, 78]], [[68, 81], [68, 77]], [[-99.4, 72], [-101, 62], [-102.4, 40]]];
const walked = (x, y) => { const u = vn(x / 2.6, y / 2, 406), n = vn(x / 7, y / 5, 401); for (const [p, w] of RUTS) if (near(x, y, p, 4)) { const d = Math.abs(lined(x, y, p) - .84); if (d < .3 + (u - .5) * .3) return true; if (lined(x, y, p) < .3 && u > .45) return true; }
  for (const [p, w] of TROD) if (near(x, y, p, 3) && lined(x, y, p) < Math.min(w, .75) + (n - .5) * .5) return true; for (const p of TRACKS) if (near(x, y, p, 3) && lined(x, y, p) < .5 + (u - .5) * .5) return true;
  if (Math.abs(x - P.ramp.x) < 2.6 && y > P.ramp.foot.y && y < P.ramp.head.y) { const d = Math.abs(Math.abs(x - P.ramp.x) - .82); return d < .3 + (u - .5) * .3; }
  return P.lots.some(l => Math.abs(x - l.at[0]) < Math.min(3.4, l.size[0] * .28) && y < l.at[1] + .2 && y > l.at[1] - 1 - n * 1.5); };
/* where a wall's or a rock's drawn face stands in the water: foam gathers along it */
const CLIFFS = (() => { try { return require('../ground/cliffs.json').cliffs; } catch (e) { return []; } })(), FACED = P.quays.filter(q => q.a[1] === q.b[1]);
const solid = (x, y, tide) => { for (const q of FACED) if (x > q.a[0] && x < q.b[0] && y <= q.a[1] && y > q.a[1] - (q.top - tide) * .766) return true; for (const q of CLIFFS) { const p = q.points, k = Math.round(x - p[0][0]); if (k < 0 || k >= p.length) continue; if (y <= p[k][1] && y > p[k][1] - (q.lip[k] - Math.max(tide - .2, q.foot[k])) * .766) return true; } return false; };
/* the kits' earth is home's red earth and their ledge is a warm stone. Up this river the earth is brown and the rock is grey: tone for tone, only the hue moves */
const tone = (p, c, CL) => c === CL.ROCK ? p.map(([r, g, b]) => { const l = .3 * r + .59 * g + .11 * b, warm = r - b; return warm < 6 ? [r, g, b] : [l * .985 + warm * .06, l * 1.004, l * 1.0 - warm * .05].map(v => Math.max(0, Math.min(255, Math.round(v)))); }) : c === CL.SOIL || c === CL.SAND || c === CL.MUD ? p.map(([r, g, b]) => { if (r - b < 26) return [r, g, b]; const l = .3 * r + .59 * g + .11 * b, u = [l * 1.135, l * .975, l * .765]; return [r, g, b].map((v, i) => Math.max(0, Math.min(255, Math.round(v + (u[i] - v) * .86)))); }) : p;
const ground = GR.make({ tone, solid, hgt: height, kind, routes, lines: [], fetch, flow, lean, ice, paved, level: F.still, tide: 1.1, high: 2.2, originX: P.X0, originY: P.Y1, walked });
module.exports = { walked, G: ground, height, P, F, kind, routes, fetch, flow, ice, paved, GR };
