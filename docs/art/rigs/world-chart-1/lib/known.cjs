'use strict';
/* known.cjs: the heights of the regions that have a height picture on main, read from those pictures and never written.
   South Water ships as a sum and East Water as a level bed; both are repeated here. */
const path = require('path'), { read } = require('../../island-map-1/lib/png.cjs'), { R } = require('../world.cjs'), { ss, CITY } = require('./land.cjs');
const ROOT = path.resolve(__dirname, '../../../../..'), T = 'Assets/_Project/Data/Terrain/', RIG = 'docs/art/rigs/';
const FILES = {
  NMC: [T + 'NineMileCreekGround/NineMileCreekGround_Height.png', -6, 6], STP: [T + 'StPetersSeabed_HeightTex.png', -13, 12], RIC: [T + 'RicePointGround/RicePointSeabed_HeightTex_plan.png', -10, 6],
  CUM: [T + 'CumberlandGround/CumberlandSeabed_HeightTex_plan.png', -6, 6], HBM: [RIG + 'harbour-mouth-1/ground/HarbourMouthSeabed_HeightTex_plan.png', -13, 12],
  WSR: [RIG + 'west-river-1/ground/WestRiverSeabed_HeightTex_plan.png', -6, 6], NSC: [RIG + 'new-scotland-1/ground/NewScotlandSeabed_HeightTex_plan.png', -24, 24],
};
const pics = {};
/** the height a picture gives at a place in the shared frame, held at its own edge */
function pic(id, x, y) { const [f, lo, hi] = FILES[id], r = R[id].rect, p = pics[id] || (pics[id] = read(path.join(ROOT, f))), k = p.w / (r[2] - r[0]);
  const c = Math.max(0, Math.min(p.w - 1, Math.floor((x - r[0]) * k))), q = Math.max(0, Math.min(p.h - 1, Math.floor((r[3] - y) * k))); return lo + p.v[(q * p.w + c) * p.n] / (p.deep ? 65535 : 255) * (hi - lo); }
/* South Water's own sum: a floor at -70 and shelves that rise to a rectangle; the highest wins */
const SHELF = [[0, 600, 1200, 120, -20, 320], [-500, -150, 160, 90, -35, 150], [-900, 600, 130, 40, -7, 90], [250, 600, 130, 40, -4, 90], [950, 600, 130, 40, -4, 90]];
function south(x, y) { const u = x + 820, v = y + 880; let z = -70; for (const [cx, cy, hx, hy, top, fall] of SHELF) { const d = Math.hypot(Math.max(0, Math.abs(u - cx) - hx), Math.max(0, Math.abs(v - cy) - hy)); z = Math.max(z, top + (-70 - top) * ss(0, fall, d)); } return z; }
const within = (P, x, y) => { let c = false; for (let i = 0, j = P.length - 1; i < P.length; j = i++) if ((P[i][1] > y) !== (P[j][1] > y) && x < (P[j][0] - P[i][0]) * (y - P[i][1]) / (P[j][1] - P[i][1]) + P[i][0]) c = !c; return c; };
/* the city's plan (a proposal on its own branch) digs a way 76 m wide to -10.2, a turning circle of 220 m and the water before its Long Quay and its Passenger Mole;
   the rest of its water is taken as a level bed until it has heights of its own */
const DUG = [[1040, 498], [1052, 554], [1070, 618], [1084, 710], [1140, 798], [1220, 852]];
const dug = (x, y) => { for (let i = 0; i + 1 < DUG.length; i++) { const [a, b] = DUG[i], [c, d] = DUG[i + 1], t = Math.max(0, Math.min(1, ((x - a) * (c - a) + (y - b) * (d - b)) / ((c - a) ** 2 + (d - b) ** 2))); if (Math.hypot(x - a - (c - a) * t, y - b - (d - b) * t) <= 38) return true; } return Math.hypot(x - 1084, y - 710) <= 110 || (x > 1100 && x < 1345 && y > 820 && y < 875.6) || (x > 644 && x < 1084 && y > 680 && y < 719); };
const cityZ = (x, y) => Object.values(CITY).some(P => within(P, x, y)) ? 4 : dug(x, y) ? -10.2 : -7;
/* East Point is drawn on a branch of its own: its artist's planned heights, one figure to four metres, copied here until that branch is on main */
let EP = null; function east(x, y) { if (!EP) { const j = require('./eastpoint.json'); EP = { ...j, v: new Int16Array(new Uint8Array(Buffer.from(j.centimetres, 'base64')).buffer) }; } const r = R.EPT.rect, c = Math.max(0, Math.min(EP.w - 1, Math.floor((x - r[0]) / EP.step))), q = Math.max(0, Math.min(EP.h - 1, Math.floor((r[3] - y) / EP.step))); return EP.v[q * EP.w + c] / 100; }
/** the height of a region that stands or is drawn, or null for one that has none */
function known(id, x, y) { if (FILES[id]) return pic(id, x, y); if (id === 'SOW') return south(x, y); if (id === 'EAW') return -4; if (id === 'CTY') return cityZ(x, y); if (id === 'EPT') return east(x, y); return null; }
module.exports = { known, FILES, ROOT, within, has: id => !!FILES[id] || id === 'SOW' || id === 'EAW' || id === 'CTY' || id === 'EPT' };
