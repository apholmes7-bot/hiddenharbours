'use strict';
/* others.cjs: the heights of the whole world as every artist has them today, in one small picture, so that depth, shelter and room for boats can be measured from this folder alone.
   node lib/others.cjs        reads the other artists' height pictures from their own branches (git, read only) and writes chart/world-heights.png, and lib/soundings.json: the water in every
                               berth of marinas.cjs, measured in their pictures at half a metre. Only needed again when their plans, our floor or the berths move. --berths does the second alone.
   Four metres to a dot, north at the top. Height in metres about mean sea = (code - 2000) / 10. Every dot holds the HIGHEST ground under it, so a depth read here is never too good.
   Where nobody has drawn yet it is this chart's own planned sea floor (lib/bed.cjs). */
const path = require('path'), fs = require('fs'), os = require('os'), zlib = require('zlib'), { execSync } = require('child_process'), { read } = require('../../island-map-1/lib/png.cjs');
const STEP = 4, X0 = -4440, X1 = 5900, Y0 = -2320, Y1 = 3000, W = (X1 - X0) / STEP, H = (Y1 - Y0) / STEP, FILE = path.join(__dirname, '../chart/world-heights.png'), RIG = 'docs/art/rigs/', STR = RIG + 'strait-and-south-shore-1/ground/';
/* region: the commit it was read from (25 December 2026), the file, the heights its darkest and lightest dots stand for, its rectangle in world metres */
const THEIRS = {
  CTY: ['c890d9c52', 'Assets/_Project/Data/Terrain/FinnigansLandingGround/FinnigansLandingSeabed_HeightTex_plan.png', -13, 12, [380, 498, 1660, 1218]],
  EPT: ['b0dde0e73', RIG + 'east-point-1/ground/EastPointSeabed_HeightTex_plan.png', -24, 24, [1900, -460, 2860, 60]],
  NSC: ['f6232dc6b', RIG + 'new-scotland-2/ground/NewScotland_HeightTex_plan.png', -24, 24, [4360, -1212, 5320, -652]],
  NSG: ['f6232dc6b', RIG + 'new-scotland-2/ground/NewScotlandUpper_HeightTex_plan.png', -48, 80, [4360, -652, 5320, -372]],
  KNG: ['abfe5f147', RIG + 'kingsbridge-1/ground/KingsbridgeSeabed_HeightTex_plan.png', -24, 24, [-4180, -800, -3060, -160]],
  GTD: ['dce4a5aea', RIG + 'port-harding-1/ground/PortHardingSeabed_HeightTex_plan.png', -24, 24, [-4020, -1820, -3220, -1260]],
  RIV: ['77fed9ab8', RIG + 'port-st-aubin-1/ground/PortStAubinSeabed_HeightTex_plan.png', -24, 24, [-4020, -160, -3060, 400]],
  OUT: ['26d646adc', RIG + 'holletts-harbour-1/ground/HollettsHarbourSeabed_HeightTex_plan.png', -64, 64, [3640, 2200, 4440, 2760]],
  SAN: ['bae5b4c1e', RIG + 'martin-islands-1/ground/MartinIslandsSeabed_HeightTex_plan.png', -28, 28, [2280, 1100, 3320, 2300]],
  STW: ['aa05d791c', STR + 'StraitWest_HeightTex_plan.png', -72, 24, [2280, 60, 3520, 1100]], STE: ['aa05d791c', STR + 'StraitEast_HeightTex_plan.png', -72, 24, [3320, -1180, 4360, 60]],
  SMO: ['aa05d791c', STR + 'BellBank_HeightTex_plan.png', -72, 24, [1900, -1480, 3320, -460]], SSH: ['aa05d791c', STR + 'BurntPointShore_HeightTex_plan.png', -72, 24, [380, -2000, 2280, -1480]],
};
/** a sixteen-bit grey picture as PNG bytes, each row kept as its difference from the row above */
function grey(v, w, h) { const T = Array.from({ length: 256 }, (_, n) => { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; return c >>> 0; }), crc = b => { let c = 0xffffffff; for (const q of b) c = T[(c ^ q) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
  const chunk = (t, d) => { const b = Buffer.concat([Buffer.from(t), d]), l = Buffer.alloc(4), c = Buffer.alloc(4); l.writeUInt32BE(d.length); c.writeUInt32BE(crc(b)); return Buffer.concat([l, b, c]); }, raw = Buffer.alloc((w * 2 + 1) * h), at = (x, y) => (y < 0 ? 0 : v[y * w + x]);
  for (let y = 0; y < h; y++) { const o = y * (w * 2 + 1); raw[o] = 2; for (let x = 0; x < w; x++) { const a = at(x, y), b = at(x, y - 1); raw[o + 1 + x * 2] = (a >> 8) - (b >> 8); raw[o + 2 + x * 2] = (a & 255) - (b & 255); } }
  const hd = Buffer.alloc(13); hd.writeUInt32BE(w); hd.writeUInt32BE(h, 4); hd[8] = 16; return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', hd), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]); }
let P = null; function fetchAll() { if (P) return P; const root = path.resolve(__dirname, '../../../../..'), tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'heights-')); P = {};
  for (const [id, [c, f]] of Object.entries(THEIRS)) { const t = path.join(tmp, id + '.png'); execSync(`git show ${c}:${f} | git lfs smudge > "${t}"`, { cwd: root, stdio: ['ignore', 'ignore', 'ignore'] }); P[id] = read(t); } return P; }
const whose = (x, y) => Object.keys(THEIRS).find(id => { const r = THEIRS[id][4]; return x > r[0] && x < r[2] && y > r[1] && y < r[3]; });
/** the height at one place, in the picture of the artist who draws it, or this chart's own */
function at(x, y) { const id = whose(x, y); if (!id) return require('./bed.cjs').world(x, y); const [, , lo, hi, r] = THEIRS[id], p = fetchAll()[id], k = p.w / (r[2] - r[0]), c = Math.floor((x - r[0]) * k), q = Math.floor((r[3] - y) * k); return lo + p.v[(q * p.w + c) * p.n] / 65535 * (hi - lo); }
/** is a place inside a box */
const holds = (b, x, y) => { const h = b.heading * Math.PI / 180, u = Math.sin(h), v = Math.cos(h), p = x - b.at[0], q = y - b.at[1]; return Math.abs(p * u + q * v) <= b.long / 2 && Math.abs(p * v - q * u) <= b.wide / 2; };
/** water in every berth at the lowest tide, and what must be dug where a berth should have more. A buoy counts for one place, its own; the way dug to a berth is counted without the berth */
function soundings() { const M = require('../marinas.cjs'), { rise } = require('./water.cjs'), o = {}, two = n => +n.toFixed(2), box = (b, want, but) => { const h = b.heading * Math.PI / 180, u = Math.sin(h), v = Math.cos(h); let least = 1e9, sum = 0, n = 0, dig = 0, cut = 0; for (let s = -b.long / 2 + .25; s < b.long / 2; s += .5) for (let t = -b.wide / 2 + .25; t < b.wide / 2; t += .5) { const x = b.at[0] + s * u + t * v, y = b.at[1] + s * v - t * u, z = -rise(x, y) - at(x, y); if (but && holds(but, x, y)) continue; least = Math.min(least, z); sum += z; n++; if (z < want) { dig += (want - z) * .25; cut = Math.max(cut, want - z); } } return { least: two(least), mean: two(sum / n), want, dig: Math.round(dig), cut: two(cut) }; };
  for (const [id, p] of Object.entries(M.PLACES)) for (const b of p.berths.concat(p.until ? { id: 'until', ...p.until } : [])) o[id + '.' + b.id] = b.box ? { box: b.box, ...box(b.box, b.want), ...(b.lane ? { lane: { box: b.lane, ...box(b.lane, b.want, b.box) } } : {}) } : { buoy: b.buoy, least: two(-rise(...b.buoy) - at(...b.buoy)) }; return o; }
function build() { const B = require('./bed.cjs'), F = require('./frame.cjs'), P = fetchAll(), o = new Uint16Array(W * H), code = z => Math.max(0, Math.min(4000, Math.round(z * 10) + 2000));
  for (let j = 0; j < H; j++) for (let i = 0; i < W; i++) { const x = X0 + i * STEP, y = Y1 - (j + 1) * STEP, id = whose(x + 2, y + 2); let top = -1e9;
    if (id) { const [, , lo, hi, r] = THEIRS[id], p = P[id], k = p.w / (r[2] - r[0]), n = Math.max(1, Math.round(k * STEP)); for (let b = 0; b < n; b++) for (let a = 0; a < n; a++) { const c = Math.floor((x - r[0]) * k + a), q = Math.floor((r[3] - y - STEP) * k + b); if (c >= 0 && q >= 0 && c < p.w && q < p.h) top = Math.max(top, lo + p.v[(q * p.w + c) * p.n] / 65535 * (hi - lo)); } }
    else if (F.where(x + 2, y + 2)) for (const [a, b] of [[1, 1], [3, 1], [1, 3], [3, 3]]) top = Math.max(top, B.world(x + a, y + b)); else top = B.world(x + 2, y + 2);
    o[j * W + i] = code(top); }
  return grey(o, W, H); }
const BERTHS = path.join(__dirname, 'soundings.json');
module.exports = { at, STEP, X0, X1, Y0, Y1, W, H, FILE, THEIRS, BERTHS };
if (require.main === module) { if (!process.argv.includes('--berths')) { const b = build(); fs.writeFileSync(FILE, b); console.log(W, H, Math.round(b.length / 1024) + ' KB'); }
  const s = soundings(); fs.writeFileSync(BERTHS, '{\n' + Object.entries(s).map(([k, v]) => `  ${JSON.stringify(k)}: ${JSON.stringify(v)}`).join(',\n') + '\n}\n'); console.log(Object.keys(s).length + ' berths'); }
