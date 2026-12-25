'use strict';
/* land.cjs: East Point's ground and sea as pictures at 32 px a metre, from the same places, heights and kinds the plan is made of.
     const { G, HOURS } = require('./land.cjs'); G.picture([x0, y0, x1, y1], hour, season, tide, shade) */
const P = require('../ground/places.cjs'), F = require('../ground/field.cjs'), KD = require('../ground/kinds.cjs'), GR = require('./ground.cjs'), { vn } = F;
/* the height, asked for four to eight times a pixel: kept on a grid of a quarter metre and read between its corners; where the corners lie apart, a wall or a cliff, asked again exactly */
const GRID = new Map(), corner = (i, j) => { const k = (i + 32768) * 65536 + j + 32768; let v = GRID.get(k); if (v === undefined) GRID.set(k, v = F.height(i / 4, j / 4)); return v; };
const height = (x, y) => { const X = x * 4, Y = y * 4, i = Math.floor(X), j = Math.floor(Y), a = corner(i, j), b = corner(i + 1, j), c = corner(i, j + 1), d = corner(i + 1, j + 1); if (Math.max(a, b, c, d) - Math.min(a, b, c, d) > .5) return F.height(x, y); const u = X - i, v = Y - j; return (a + (b - a) * u) * (1 - v) + (c + (d - c) * u) * v; };
/* the plan's kind -> the picture's kind and its strength, 0 to 1 */
const TO = { Grass: 'grass', Marram: '9:marram', Sand: '9:sand', Shingle: '11:shingle', Ripple: 'ripple', Shelf: '11:shelf', Silt: '9:silt', Dirt: '9:dirt', Marsh: 'marsh', Sedge: '9:sedge', Foreshore: 'foreshore', Talus: '11:talus', Ledge: '11:ledge', Rockweed: 'red:rockweed', Musselbed: '11:musselbed', Oysterreef: '11:oysterreef', Eelgrass: '9:eelgrass', Irishmoss: '11:irishmoss', Lawn: 'lawn', Mud: '9:mud', Path: '9:path', Woodsfloor: 'woodsfloor', Heath: 'heath', Tilled: 'tilled' };
const kind = (x, y, z) => { const s = Math.abs(height(x + .4, y) - height(x - .4, y)) + Math.abs(height(x, y + .4) - height(x, y - .4)), [k, v] = KD.kindAt(x, y, z, s); return [TO[k], .12 + .76 * (v / 255)]; };
const inn = (l, x, y) => l.some(q => F.inside(x, y, q.poly || q)), W = P.apron[0];
/* ways, in the road kit's classes. Wharf and quay tops are laid by the scenes in the wharf's own planks and concrete, so no road is drawn on them */
const cls = { asphalt: { cls: 'paved', bands: [{ role: 'shoulder', w: .5 }], marks: { edge: 1 } }, gravel: { cls: 'lane', surf: 'gravel' }, 'plank and concrete': null, concrete: null };
const deck = (x, y) => F.inside(x, y, W) && y > -44 && y < -28 && x < 146, routes = [];
for (const r of P.roads) { const c = r.id === 'road.epw.back' ? cls.asphalt : cls[r.surface]; if (c) routes.push(Object.assign({ id: r.id, w: r.width, pts: r.pts }, c, r.surface === 'gravel' ? { cls: 'street', bands: [{ role: 'shoulder', w: .4 }] } : {})); }
for (const r of P.lanes) routes.push({ id: r.id, cls: 'lane', w: r.width, pts: r.pts });
for (const r of P.paths) { if (r.surface === 'stair' || /breakwater_[ns]$/.test(r.id)) continue; if (r.surface === 'plank') { routes.push({ id: r.id, cls: 'boardwalk', w: r.width, lift: .12, pts: r.pts }); continue; } const pts = r.pts.filter(([x, y]) => !(F.inside(x, y, W) && y < 80 && x < 178)); if (pts.length > 1) routes.push({ id: r.id, cls: r.surface === 'gravel' ? 'walk' : 'footpath', surf: r.surface === 'gravel' ? 'gravel' : undefined, w: r.width, pts }); }
/* the crest of the breakwater: cast slabs from shore to head */
for (const [id, pts] of [['crest.epw_south', P.breakwater.south], ['crest.epw_north', P.breakwater.north]]) routes.push({ id, cls: 'walk', surf: 'concrete', w: 5.2, rag: 0, pts });
for (const r of routes) for (const k in r) if (r[k] === undefined) delete r[k];
/* how open the water is to the sea: 0 inside, 1 off the point */
const { sm, lined } = F, BW = [P.breakwater.south, P.breakwater.north];
const fetch = (x, y) => { const inHar = x > -236 && x < 182 && y > -160 && y < 64; if (inHar && F.sdf(x, y, P.coast) < 2) { const gap = Math.hypot(x + 234, y); return .05 + .34 * sm(80, 6, gap) + .06 * sm(60, -200, x); } return .3 + .68 * sm(-20, 60, Math.hypot(x + 234, y) - 10 + (x < -236 ? 60 : 0)); };
/* where feet and wheels go every winter day, beside the ways themselves */
const WAYS = P.roads.map(r => [r.pts, r.width * .33]).concat(P.lanes.concat(P.paths).map(r => [r.pts, r.width / 2])), walked = (x, y) => { if (F.inside(x, y, W)) { const n = vn(x / 7, y / 5, 401), u = vn(x / 2.6, y / 2, 406); for (const [p, w] of WAYS) if (F.near(x, y, p, 4) && lined(x, y, p) < w + (n - .5) * 1.4) return true; if ((y < 31.9 + u && y > 29) || (y < -42 + u && y > -45) || (y > -29.6 + u * .7 && y < -27)) return n > .38; if (Math.hypot((x - 33.5) / 7.5, (y - 33) / 3.2) < .8 + u * .4) return true; if (P.lots.some(l => Math.abs(x - l.at[0]) < l.size[0] * .42 && y < l.at[1] + .2 && y > l.at[1] - 1.4 - n * 2.6)) return true; return Math.abs(vn(x / 15, y / 7, 405) - .5) < .035 + u * .02; } if (P.beach && F.inside(x, y, P.beach.poly)) return false; return P.lots.some(l => Math.abs(x - l.at[0]) < l.size[0] * .36 && y < l.at[1] + .2 && y > l.at[1] - 1.7 - vn(x / 3, 1, 402)); };
/* the height the pictures use: a quay's top is cut straight, so nothing of the sea bed's rounding shows at its lip */
const ground = GR.make({ hgt: height, kind, routes, lines: [], fetch, level: (x, y) => { for (const p of P.ponds) if (Math.hypot((x - p.c[0]) / p.r[0], (y - p.c[1]) / p.r[1]) < 1.02) return p.surface; return null; }, tide: 1.1, high: 2.2, originX: P.X0, originY: P.Y1, walked });
module.exports = { walked, G: ground, height, P, F, kind, routes, fetch, GR };
