'use strict';
/* land.cjs: the ground and the sea of Hollett's Harbour as pictures at 32 px a metre, from the same places, heights and kinds the plan is made of.
     const { G } = require('./land.cjs'); G.picture([x0, y0, x1, y1], hour, season, tide, shade) */
const P = require('../ground/places.cjs'), F = require('../ground/field.cjs'), KD = require('../ground/kinds.cjs'), GR = require('./ground.cjs'), { vn, sm, lined } = F;
/* the height, asked for four to eight times a pixel: kept on a grid of a quarter metre and read between its corners; where the corners lie apart, a wall or a cliff, asked again exactly */
const GRID = new Map(), corner = (i, j) => { const k = (i + 32768) * 65536 + j + 32768; let v = GRID.get(k); if (v === undefined) GRID.set(k, v = F.height(i / 4, j / 4)); return v; };
const height = (x, y) => { const X = x * 4, Y = y * 4, i = Math.floor(X), j = Math.floor(Y), a = corner(i, j), b = corner(i + 1, j), c = corner(i, j + 1), d = corner(i + 1, j + 1); if (Math.max(a, b, c, d) - Math.min(a, b, c, d) > .5) return F.height(x, y); const u = X - i, v = Y - j; return (a + (b - a) * u) * (1 - v) + (c + (d - c) * u) * v; };
/* the plan's kind -> the picture's kind. Six of them are this place's own dark stone */
const TO = { Grass: 'cold:grass', Marram: '9:marram', Sand: '9:sand', Shingle: 'dark:shingle', Ripple: 'ripple', Shelf: 'dark:shelf', Silt: '9:silt', Dirt: 'peat:dirt', Marsh: 'marsh', Sedge: '9:sedge', Foreshore: 'foreshore', Talus: 'dark:talus', Ledge: 'dark:ledge', Rockweed: 'dark:rockweed', Musselbed: '11:musselbed', Oysterreef: '11:oysterreef', Eelgrass: '9:eelgrass', Irishmoss: 'dark:irishmoss', Lawn: 'lawn', Mud: '9:mud', Path: '9:path', Woodsfloor: 'woodsfloor', Heath: 'heath', Tilled: 'peat:tilled' };
const kind = (x, y, z) => { const s = Math.abs(height(x + .4, y) - height(x - .4, y)) + Math.abs(height(x, y + .4) - height(x, y - .4)), [k, v] = KD.kindAt(x, y, z, s); return [TO[k], .12 + .76 * (v / 255)]; };
/* the footpaths. Boards and decks are pieces of their own and are laid by the scenes */
const routes = P.paths.map(r => ({ id: r.id, cls: 'footpath', w: +(r.width * .66).toFixed(2), pts: r.pts }));
/* how open the water is: 1 in the swell outside, falling away through the gap, black glass in the bowl */
const fetch = (x, y) => { if (y > 82 || x < 20 && y > 40) return .02; if (y > 26) return .05; if (y > -16 && x > 40 && x < 84) return .05 + .33 * sm(10, -16, y); return .38 + .6 * sm(-14, -60, y); };
/* where feet go every winter day */
const LANES = P.paths.filter(p => !/berries|gulls|goats|lookout/.test(p.id)).map(r => [r.pts, r.width / 2 + .1]);
const walked = (x, y) => { const n = vn(x / 7, y / 5, 401); for (const [p, w] of LANES) if (F.near(x, y, p, 3) && lined(x, y, p) < Math.min(w, .8) + (n - .5) * .5) return true; return P.lots.some(l => { const [dx, dy] = l.door || [l.at[0], l.at[1] - .8]; return Math.abs(x - dx) < 1.1 && y < l.at[1] + .1 && y > dy - .6 - n * 1.1; }); };
/* where a face, a wall or a deck's piles stand in the water, foam gathers along it: only where there is a sea */
const CLIFFS = (() => { try { return require('../ground/cliffs.json').cliffs; } catch (e) { return []; } })(), solid = (x, y, tide) => { for (const q of CLIFFS) { const p = q.points, k = Math.round((x - p[0][0]) * 4); if (k < 0 || k >= p.length) continue; if (y <= p[k][1] && y > p[k][1] - (q.lip[k] - Math.max(tide - .2, q.foot[k])) * .766) return true; } return false; };
const ground = GR.make({ solid, hgt: height, kind, routes, lines: [], fetch, level: (x, y) => { for (const p of P.ponds) if (F.pondQ(p, x, y) < 1.03) return p.surface; return null; }, tide: 1.1, high: 2.2, originX: P.X0, originY: P.Y1, walked, scour: .6, peat: true, joints: true, body: [GR.COLD, GR.GLASS] });
module.exports = { walked, G: ground, height, P, F, kind, routes, fetch, GR };
