'use strict';
/* The city's buildings, out of the kit's own rigs and its own plan:   node tools/finnigans-landing/buildings.cjs <workDir>
   Draws each building once, letters the invented names over with plain trade words, takes away the lit glass another building stands in
   front of (the game draws lit glass over everything), and works out what is solid and where a street-level window throws its light.
   Writes the pictures into Art/Sprites/FinnigansLanding/Buildings and FinnigansBuildings.json beside them. */
const fs = require('fs'), path = require('path'), ROOT = path.resolve(__dirname, '../..'), KIT = path.join(ROOT, 'docs/art/rigs/main-port-city-kit'), OUT = path.join(ROOT, 'Assets/_Project/Art/Sprites/FinnigansLanding/Buildings');
const P = require(path.join(ROOT, 'docs/art/rigs/harbour-mouth-1/lib/png.cjs')), work = path.resolve(process.argv[2]);
const M = 32, UP = 32 * Math.cos(40 * Math.PI / 180), DEPTH = Math.sin(40 * Math.PI / 180), at = (x, y) => [+(x - 420).toFixed(3), +(98 - y).toFixed(3)];
fs.mkdirSync(work, { recursive: true }); fs.mkdirSync(OUT, { recursive: true });

/* ---- the signs: a working name becomes what the place is ---- */
const F = require(path.join(KIT, 'frontages.cjs')), word = (b, w) => { b.bays[0].s.word = w; };
word(F.tap, 'TAP ROOM'); word(F.grocer, 'GENERAL STORES'); word(F.draper, 'HARDWARE');
const MARKS = [["'SOUNDINGS HOUSE'", "'HARBOUR HOTEL'"], ["'TIDE EXCHANGE'", "'EXCHANGE'"]], read = fs.readFileSync;
fs.readFileSync = function (f, ...a) { let t = read.call(fs, f, ...a); if (typeof f === 'string' && f.endsWith('cityLandmarks.js') && typeof t === 'string') for (const [from, to] of MARKS) { if (!t.includes(from)) throw new Error('no sign ' + from); t = t.split(from).join(to); } return t; };
for (const d of require(path.join(KIT, 'scene/townBlocks.cjs'))) if (d.name === 'doubleShop') { const s = JSON.stringify(d.opts.bays).split('"BOOTS"'); if (s.length !== 2) throw new Error('no sign BOOTS'); d.opts.bays = JSON.parse(s.join('"SHOES"')); }

/* ---- which rows, and what the game calls each building ---- */
const ROWS = [{ prefab: 'FinnigansFrontRow', y: [45, 62] }, { prefab: 'FinnigansUpperStreet', y: [28, 31] }, { prefab: 'FinnigansBackRow', y: [12, 15] }], BLOCK = [268, 411];
const CALLED = { latch: 'PublicHouse', kettle: 'GeneralStore', bolt: 'Hardware', hotel: 'HarbourHotel', portPost: 'PostOffice', portChandlery: 'Chandlery', cornerPilot: 'ChartShop', taylorFlats: 'GableFlats', pilotFlats: 'StairFlats', shed: 'FreightShed', crane: 'QuayCrane' };
const called = (c) => CALLED[c] || c[0].toUpperCase() + c.slice(1);
const plan = require(path.join(KIT, 'scene/plan.cjs')).region, scene = require(path.join(KIT, 'scene/scene.cjs')), { write } = require(path.join(KIT, 'scene/cells.cjs'));
const drawnBy = (c) => { try { return scene.home(c).n; } catch { return ''; } };
const placed = plan.items.filter(i => i.x >= BLOCK[0] && i.x <= BLOCK[1] && i.y > 0 && i.y < 66 && !/^._/.test(i.c) && /^(front|town)$/.test(drawnBy(i.c)))
  .map(i => ({ c: i.c, x: i.x, y: i.y, row: ROWS.find(r => i.y >= r.y[0] && i.y <= r.y[1]) }));
for (const b of placed) if (!b.row) throw new Error(b.c + ' stands in no row');

const cells = {}; for (const c of new Set(placed.map(b => b.c))) { const f = path.join(work, c); if (!fs.existsSync(f + '.json')) write(work, scene.draw(c));
  const j = JSON.parse(read(f + '.json', 'utf8')); cells[c] = { ...j, front: c === 'crane' ? j.py : j.front ?? j.py, im: P.read(f + '.png'), lit: j.glow ? P.read(f + '-glow.png') : null }; }
/* the pixel of the whole picture a building's own pixel lies on: its foot is its place */
for (const b of placed) { const k = cells[b.c]; b.k = k; b.x0 = Math.round(b.x * M) - k.px; b.y0 = Math.round(b.y * M) - k.front; }

/* a leg, a wall, and whatever stands more than a step out before the wall, metres from the foot of the front */
function solid(c, k) { const w = k.metres.w, d = k.metres.d * DEPTH;
  if (c === 'crane') return [-1, 1].flatMap(s => [-1, 1].map(t => [s * (w / 2 - .5) - .6, t * (d / 2 - .4) - .5, s * (w / 2 - .5) + .6, t * (d / 2 - .4) + .5].map(v => +v.toFixed(2))));
  const boxes = [[-w / 2, 0, w / 2, d]]; let deep = 0, a = 1e9, z = -1e9;
  for (let y = k.front + 16; y < k.h; y++) { let l = -1, r = -1; for (let x = 0; x < k.w; x++) if (k.im.d[(y * k.w + x) * 4 + 3]) { if (l < 0) l = x; r = x; } if (r - l < 2 * M) continue; deep = y - k.front; a = Math.min(a, l - k.px); z = Math.max(z, r - k.px); }
  if (deep > .8 * M) boxes.push([a / M, -deep / M, z / M, 0]); return boxes.map(b => b.map(v => +v.toFixed(2))); }

/* a street that runs behind a building is kept clear, walk and all: the solid stops short of it, whatever the roof covers on the screen */
const ROUTES = JSON.parse(read(path.join(ROOT, 'Assets/_Project/Data/Terrain/FinnigansLandingRoads/FinnigansLandingRoadNetwork.json'), 'utf8')).routes.filter(r => !/^walk/.test(r.id) && r.w < 8);
function clearOfStreets(b, [X, Y], c) { if (c === 'crane') return b; const [x0, y0, x1, y1] = b; let top = y1; for (const r of ROUTES) for (let i = 1; i < r.pts.length; i++) { const [p, q] = [r.pts[i - 1], r.pts[i]], n = Math.ceil(Math.hypot(q[0] - p[0], q[1] - p[1]) * 2) || 1;
    const half = r.w / 2 + (r.bands || []).reduce((s, k) => s + k.w, 0); for (let k = 0; k <= n; k++) { const x = p[0] + (q[0] - p[0]) * k / n - X, y = p[1] + (q[1] - p[1]) * k / n - Y; if (x > x0 - .5 && x < x1 + .5 && y > (y0 + y1) / 2) top = Math.min(top, y - half); } }
  return [x0, y0, x1, +Math.max(y0 + 1, top).toFixed(2)]; }

/* the street's share of the lit windows: glass no higher than the shop front, joined where it is nearly one window, a pool at most every five metres */
const SHOP = 3.4, JOIN = 1.4 * M, STEP = 5 * M;
function spills(k, lit) { const top = k.front - Math.round(SHOP * UP), col = new Int32Array(k.w); for (let y = Math.max(0, top); y < Math.min(k.h, k.front + 8); y++) for (let x = 0; x < k.w; x++) if (lit[(y * k.w + x) * 4 + 3]) col[x]++;
  const runs = []; for (let x = 0; x < k.w; x++) if (col[x] > 2) { const q = runs[runs.length - 1]; if (q && x - q[1] <= JOIN) { q[1] = x; q[2] += col[x]; } else runs.push([x, x, col[x]]); }
  return runs.filter(r => r[2] > 180).flatMap(([a, b, n]) => { const m = Math.max(1, Math.round((b - a) / STEP)); return Array.from({ length: m }, (_, i) => ({ x: +((a + (b - a) * (i + .5) / m - k.px) / M).toFixed(2), glass: +(n / m / M / M).toFixed(2) })); }); }

const put = (name, im) => { P.write(path.join(OUT, name + '.png'), im); return name + '.png'; }, cut = (im, b) => { const d = new Uint8ClampedArray(b.w * b.h * 4); for (let y = 0; y < b.h; y++) d.set(im.d.subarray(((y + b.y) * im.w + b.x) * 4, ((y + b.y) * im.w + b.x + b.w) * 4), y * b.w * 4); return { w: b.w, h: b.h, d }; };
const box = (im) => { let x0 = im.w, x1 = -1, y0 = im.h, y1 = -1; for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.d[(y * im.w + x) * 4 + 3]) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); } return x1 < 0 ? null : { x: x0, y: y0, w: x1 - x0 + 1, h: y1 - y0 + 1 }; };
for (const f of fs.readdirSync(OUT)) if (f.endsWith('.png')) fs.unlinkSync(path.join(OUT, f));
const pictures = {}, rows = ROWS.map(r => ({ prefab: r.prefab, buildings: [] })), seen = {}; let bytes = 0, hidden = 0;
for (const b of placed.sort((p, q) => q.y - p.y || p.x - q.x)) { const k = b.k, name = called(b.c), n = seen[name] = (seen[name] || 0) + 1, id = name + (n > 1 ? n : '');
  if (!pictures[name]) { pictures[name] = { file: put('Finnigans' + name, k.im), w: k.w, h: k.h, px: k.px, py: k.front, metres: k.metres, rig: k.rig }; bytes += k.w * k.h * 4; }
  const row = { id: 'building.finnigans_' + id.replace(/(?<!^)([A-Z])/g, '_$1').toLowerCase(), picture: name, at: at(b.x, b.y), solid: solid(b.c, k).map(s => clearOfStreets(s, at(b.x, b.y), b.c)) };
  if (b.c === 'crane') row.sort = -+(k.metres.d * DEPTH / 2).toFixed(2);
  if (k.lit) { const im = { w: k.w, h: k.h, d: Uint8ClampedArray.from(k.lit.d) }, before = placed.filter(o => o !== b && o.y > b.y + .5); let gone = 0;
    for (let y = 0; y < k.h; y++) for (let x = 0; x < k.w; x++) { const a = (y * k.w + x) * 4 + 3; if (!im.d[a]) continue; const X = b.x0 + x, Y = b.y0 + y;
      if (before.some(o => { const u = X - o.x0, v = Y - o.y0; return u >= 0 && v >= 0 && u < o.k.w && v < o.k.h && o.k.im.d[(v * o.k.w + u) * 4 + 3]; })) { im.d[a] = 0; gone++; } }
    hidden += gone; const c = box(im); if (c) { const own = gone || n > 1 ? id : name; row.glass = { file: put(`Finnigans${own}Glass`, cut(im, c)), w: c.w, h: c.h, px: k.px - c.x, py: k.front - c.y }; bytes += c.w * c.h * 4; row.spills = spills(k, im.d); } }
  row.lamps = (k.lamps || []).map(l => { const z = l.z ?? (k.front - l.y) / UP; return { kind: l.kind, x: +((l.x - k.px) / M).toFixed(2), y: +((k.front - l.y - z * UP) / M).toFixed(2), z: +z.toFixed(2) }; });
  /* what a building in front covers lights nothing: the game lays its light over whatever is drawn there */
  const covered = (x, y) => { const X = Math.round((b.x + x) * M), Y = Math.round((b.y - y) * M); return placed.some(o => { const u = X - o.x0, v = Y - o.y0; return o !== b && o.y > b.y + .5 && u >= 0 && v >= 0 && u < o.k.w && v < o.k.h && o.k.im.d[(v * o.k.w + u) * 4 + 3]; }); };
  row.lamps = row.lamps.filter(l => !covered(l.x, l.y + l.z * UP / M)); if (row.spills) row.spills = row.spills.filter(s => !covered(s.x, -.7));
  rows.find(r => r.prefab === b.row.prefab).buildings.push(row); }
/* pools nearer than this become one between them, so that two never add up to a hot spot; along a row, over the party walls too */
const APART = 4.2; for (const r of rows) { const all = r.buildings.flatMap(b => (b.spills || []).map(s => ({ b, s }))).sort((p, q) => p.b.at[1] - q.b.at[1] || p.b.at[0] + p.s.x - q.b.at[0] - q.s.x);
  for (let i = 1; i < all.length;) { const p = all[i - 1], q = all[i], gap = q.b.at[0] + q.s.x - p.b.at[0] - p.s.x; if (Math.abs(p.b.at[1] - q.b.at[1]) > 2.5 || gap > APART || gap < 0) { i++; continue; }
    const w = q.s.glass / (p.s.glass + q.s.glass); p.s.x = +(p.s.x + gap * w).toFixed(2); p.s.glass = +(p.s.glass + q.s.glass).toFixed(2); q.b.spills.splice(q.b.spills.indexOf(q.s), 1); all.splice(i, 1); } }
/* a sign's lamp lights its sign. A lamp by a door, on the shed or on the crane lights the ground too, unless a window already does there */
for (const b of rows.flatMap(r => r.buildings)) for (const l of b.lamps) l.ground = (l.kind !== 'gooseneck' || b.picture === 'FreightShed') && l.z < 14 && !(l.kind === 'wall lamp' && l.z > 4) && !(b.spills || []).some(s => Math.abs(s.x - l.x) < 3.2);
fs.writeFileSync(path.join(OUT, 'FinnigansBuildings.json'), JSON.stringify({ schema: 'hidden-harbours/finnigans-buildings@1', source: 'tools/finnigans-landing/buildings.cjs', note: 'at: the foot of the front wall in the region\'s metres. px, py: that foot in the picture, from the top left. solid, spills, lamps: metres from that foot, x east, y north, z up', pictures, rows }, null, 1) + '\n');
console.log(placed.length + ' buildings, ' + Object.keys(pictures).length + ' pictures, ' + (bytes / 1048576).toFixed(1) + ' MiB, ' + hidden + ' lit pixels behind other buildings, ' + rows.map(r => r.buildings.length + ' in ' + r.prefab).join(', ') + ', ' + rows.flatMap(r => r.buildings).reduce((s, b) => s + (b.spills || []).length, 0) + ' window pools, ' + rows.flatMap(r => r.buildings).reduce((s, b) => s + b.lamps.length, 0) + ' lamps');
