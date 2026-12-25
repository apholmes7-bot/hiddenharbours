'use strict';
/* land.cjs: the ground and the sea of the strait and of Burnt Point Shore as pictures at 32 px a metre, from the same places, heights and kinds the plan is made of.
     const { G, HOURS } = require('./land.cjs'); G.picture([x0, y0, x1, y1], hour, season, tide, shade)      metres in the shared frame */
const P = require('../ground/places.cjs'), F = require('../ground/field.cjs'), KD = require('../ground/kinds.cjs'), GR = require('./ground.cjs'), { vn, sm, lined, clamp } = F, C = P.cove;
P.X0 = 380; P.Y1 = 1100; P.PICTURE_TIDE = P.TIDE.pictures;          // one origin for all four regions, so that every picture joins every other to the pixel
/* the height, asked for four to eight times a pixel: kept on a grid of a quarter metre and read between its corners */
/* the bird rock is a piece that stands on the bed (pieces/birdrock.cjs): under it the ground is painted as the kelp shelf it rises from */
const sunk = (x, y, z) => z > -4.5 && Math.hypot((x - P.birdrock.at[0]) / 1.5, y - P.birdrock.at[1]) < 26 ? Math.min(z, -2.7 + (z < -2.7 ? 0 : -.02 * z)) : z;
const GRID = new Map(), corner = (i, j) => { const k = (i + 32768) * 65536 + j + 32768; let v = GRID.get(k); if (v === undefined) GRID.set(k, v = sunk(i / 4, j / 4, F.world(i / 4, j / 4))); return v; };
const height = (x, y) => { const X = x * 4, Y = y * 4, i = Math.floor(X), j = Math.floor(Y), a = corner(i, j), b = corner(i + 1, j), c = corner(i, j + 1), d = corner(i + 1, j + 1), u = X - i, v = Y - j; return (a + (b - a) * u) * (1 - v) + (c + (d - c) * u) * v; };
const kind = (x, y, z) => { const k = KD.kindAt(x, y, z); return [k[2], k[3]]; };
const routes = [...KD.ways.map(r => ({ id: r.id, cls: 'footpath', w: r.w, pts: r.pts })), { id: KD.road.id, cls: 'lane', w: KD.road.w, pts: KD.road.pts }];
/* how open the water is: 0 inside the hook, 1 out in the lane; the fog lies on quieter water */
const lee = (x, y) => Math.hypot((x - P.birdrock.at[0]) / 30, (y - P.birdrock.at[1]) / 22);
const fetch = (x, y) => { if (y < -1480) return x > 1240 && x < 1400 && y < -1770 ? clamp(.08 + .5 * sm(-1826, -1786, y) * sm(1322, 1350, x) + (y > -1794 ? .3 : 0), .08, .7) : .62; if (x > 1900 && x < 3320 && y < -460) return .62 - .3 * F.fog(x, y, 7); return .95 - .45 * sm(1.7, 1.1, lee(x, y)); };
/* where feet keep the snow down in winter: the ways, the slip and the dooryard's step. Nobody drives the wood road in winter: its ruts lie under the snow */
const walked = (x, y) => { if (y > -1780 || x < 1190 || x > 1345) return false; const n = vn(x / 2.6, y / 2, 406); for (const r of KD.ways) if (KD.near(x, y, r.pts, 2) && lined(x, y, r.pts) < r.w * .42 + (n - .5) * .3) return true; return Math.abs(x - C.slip.head[0]) < C.slip.width * .42 && y < C.slip.head[1] + 1.4 && y > C.slip.foot[1] || Math.abs(x - C.house.door[0]) < 1.6 && y < C.house.at[1] + .1 && y > C.house.at[1] - 1.7 - n; };
const G = GR.make({ hgt: height, kind, routes, lines: [], fetch, tide: P.TIDE.pictures, high: P.TIDE.high, originX: P.X0, originY: P.Y1, walked, form: 1.4, cast: false, zone: { dirt: 'brown:dirt', path: 'brown:path' } });
module.exports = { walked, G, height, P, F, kind, routes, fetch, GR };
