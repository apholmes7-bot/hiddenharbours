'use strict';
/* The ground and water of the region round the drawn waterfront (plan-region.cjs), in squares of 64 m. node groundRegion.cjs <dir> <i>/<n>
   Every square is made of 8 m cells, the size of a ground tile, and most cells are of one of two easy kinds: open ground, taken from tiles
   lit once, and deep water, lit where it lies over one bed tile. Only a cell with a shore or a road in it goes through the whole kit: ground pass 10
   and the river beds under road kit v4, lit in one pass by TerrainLight6. All of it is read at its place in the region, so squares and
   cells meet each other, and the waterfront's own blocks, without a line. Shore pictures (shore.cjs) must be there first.
   Writes wild-<hour>-<shade>-<k>.png and wild-land-<k>.png. */
const fs = require('fs'), path = require('path'), zlib = require('zlib');
const { kit, material: G10mat, roads, PAD, REL } = require('./ground.cjs'), plans = require('./plan.cjs'), L = require('./regionLand.cjs');
const { PxLang, TerrainLight6: TL6, RoadKit4: R4, WeatherSky } = kit, M = 32, S = 256, C = 8, mod = (a, n) => ((a % n) + n) % n, vn = TL6.vn, P = plans.region;
const HOURS = [['day', [0, 3]], ['dusk', [0]]], SKY = Object.fromEntries(HOURS.map(([h]) => [h, WeatherSky.at(plans.SKY[h])]));
/* PNG, three channels, lightly packed: these are working files */
const CRC = new Uint32Array(256).map((_, n) => { for (let k = 0; k < 8; k++) n = n & 1 ? 0xedb88320 ^ (n >>> 1) : n >>> 1; return n >>> 0; }), crc = (b) => { let q = 0xffffffff; for (const v of b) q = CRC[(q ^ v) & 255] ^ (q >>> 8); return (q ^ 0xffffffff) >>> 0; };
const pack = (w, h, d, n) => { const raw = Buffer.alloc((w * n + 1) * h); for (let y = 0; y < h; y++) raw.set(d.subarray(y * w * n, (y + 1) * w * n), y * (w * n + 1) + 1); const part = (t, b) => { const o = Buffer.alloc(b.length + 12); o.writeUInt32BE(b.length, 0); o.write(t, 4, 'latin1'); b.copy(o, 8); o.writeUInt32BE(crc(o.subarray(4, b.length + 8)), b.length + 8); return o; }, H = Buffer.alloc(13); H.writeUInt32BE(w, 0); H.writeUInt32BE(h, 4); H[8] = 8; H[9] = n === 3 ? 2 : 0; return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), part('IHDR', H), part('IDAT', zlib.deflateSync(raw, { level: 1 })), part('IEND', Buffer.alloc(0))]); };

/* ground pass 10's kinds, coast 11's shingle, and pass 9's mud, which the harbour's bed is made of, and its sand for the links */
const more = new Map(), material = (key, step, v) => { if (key !== 'mud' && key !== 'shingle' && key !== 'sand') return G10mat(key, step, v); const id = key + step; if (more.has(id)) return more.get(id); let t, relief = 1.2, cls;
  if (key !== 'shingle') { const s = kit.PxKit.build(key, 1, { N: S }).tile; t = s; cls = s.pals.map(p => TL6.classify(p[2])); } else { const b = require('../../coast-11/coastRig11.js').floor('shingle', step); t = b.tile; relief = b.relief; cls = t.pals.map(p => TL6.classify(p[2])); }
  const o = { id: 40 + more.size, t, relief, pals: t.pals, cls }; more.set(id, o); return o; };
/* the banks as shore.cjs drew them: which pixels are land inside each bank's box */
const shores = [];
function banks(dir) { const { read } = require('../../coast-11/png11.js'); for (const s of P.shores) { const m = read(path.join(dir, `shore-${s.name}-mask.png`)), a = new Uint8Array(m.w * m.h); for (let i = 0; i < a.length; i++) a[i] = m.d[i * 4 + 3]; shores.push({ x: Math.round(s.box[0] * M), y: Math.round(s.box[1] * M), w: m.w, h: m.h, a }); } }
const onBank = (X, Y, no) => { for (const s of shores) { const x = X - s.x, y = Y - s.y; if (x >= 0 && y >= 0 && x < s.w && y < s.h) return s.a[y * s.w + x] > 0; } return no; };

/* one pixel of the lie of the land: what grows or lies there, how full, and how high it stands over the drawn water */
const T = { key: '', v: 0, e: 0 }, put = (k, v, e) => { T.key = k; T.v = v; T.e = e; };
function terrain(X, Y, r) {
  const x = X / M, y = Y / M, d = L.sd(x, y); if (d < -30) { const e = Math.max(-6, L.bars(x, y)); return e > -.3 ? put('ripple', .4, e) : put('mud', .5, e); } if (d > 24) { const g = P.ground(x + r * 14 / M, y + r * 10 / M); return put(g[0], g[1], 2.3); }
  const f = L.fall(x, y), m = L.marsh(x, y) * (1 - f), w0 = L.wave(x, y, f) + r * .3 * (1 - f); let fr = 0, n = 0;
  /* where a bank gives way to marsh both are read a few metres off their place, so that they fray into each other */
  if (f || m) { const u = x + (L.soft(x / 6, y / 5, 86) - .5) * 9 + (L.soft(x / 1.9, y / 1.6, 88) - .5) * 3.4 + r * .5, v = y + (L.soft(x / 5, y / 6, 87) - .5) * 9 + (L.soft(x / 1.7, y / 1.8, 90) - .5) * 3.4 + r * .5; fr = L.fall(u, v); n = m && L.marsh(u, v) * (1 - fr); }
  if (f > L.STAND ? onBank(X, Y, d > 0) : d + w0 > 0) {
    const D = Math.max(0, d + w0), g = P.ground(x + r * 14 / M, y + r * 10 / M); if (f > .35 || (fr > .1 && (f > 0 || D > 3))) return put(g[0], g[1], 2.3);
    const wm = (3 + 13 * m) * L.ss(.08, .6, n) * (.75 + .5 * L.soft(x / 6, y / 5, 89)); if (D < wm && g[0] !== 'lawn' && g[0] !== 'sand') return put('marsh', .08 + .9 * D / wm + .2 * (L.soft(x / 3, y / 3, 84) - .5), .37 + .8 * D / wm);
    return D < 1.6 ? put('grass', .1 + .2 * D, .4 + D * .4) : put(g[0], g[1], 1.2 + Math.min(1.1, D * .1)); }
  const south = f > 0 ? Math.max(0, L.sd(x, y - .5) - L.sd(x, y + .5)) : 0, a = P.apron ? P.apron(x, y) : 1, q = Math.max(.01, -(d + w0)) / a, w = 2.8 + 3.6 * L.soft(x / 13, y / 11, 83) + 4.5 * m + f * P.bankAt(x, y) * .766 * south, k = q - w;          // apron: the beach is drawn in to nothing where the waterfront's own picture begins
  let e = k < -.15 ? .36 - .3 * q / (w - .15) : k < .15 ? -.4 * k : k < 5 ? -.06 - .74 * (k - .15) / 4.85 : Math.max(-6, -.8 - .7 * (k - 5)); if (e < .16) { const b = L.bars(x, y); if (b > e && (b > 0 || e < -.1)) { e = b; if (e > -.3) return put('ripple', .4, e); } }
  return e < -.3 ? put('mud', .5, e) : q < w * .4 * L.ss(.3, .9, n) ? put('marsh', .12, e) : put(n > .15 && q + r * .9 + (L.soft(x / 1.9, y / 1.6, 88) - .5) * 1.6 > w * (1 - .55 * L.ss(.15, .85, n)) ? 'ripple' : 'foreshore', .22 + .5 * L.soft(x / 5, y / 4, 85), e);
}
const rag = (x, y) => (vn(x / 9, y / 7, 43) - .5) * 1.3 + (vn(x / 3.2, y / 2.6, 53) - .5) * .9, stepOf = (v, r) => { const f = v + r * .16; return f < .28 ? 0 : f < .75 ? 1 : 2; };
const tile = (key, step, X, Y) => material(key, key === 'mud' || key === 'sand' ? 1 : step, key === 'grass' ? Math.floor(PxLang.hash2(Math.floor(X / S), Math.floor(Y / S), 77) * 3) : 0);

/* open ground: tiles lit once, by hour and shade */
const lit = new Map();
function litTile(s) { let o = lit.get(s); if (o) return o; const t = new PxLang.Tile(S, S); t.pals = s.pals; t.live = s.pals.map(() => 0); t.mark = Uint32Array.from(s.t.mark); for (let i = 0; i < S * S; i++) { t.pal[i] = s.t.pal[i]; t.band[i] = s.t.band[i]; t.h[i] = s.t.h[i] * s.relief / REL; } const G = TL6.gbuf(t, { relief: REL, cls: s.cls, wrap: true }); o = {}; for (const [h, sh] of HOURS) for (const l of sh) o[h + l] = TL6.relight(G, SKY[h], { frame: 0, lv: l ? new Uint8Array(S * S).fill(l) : null }); lit.set(s, o); return o; }
/* deep water over one mud tile. A cell lies on the tile's own grid, so the tile's arrays serve as the cell's */
let bed = null;
function deepCell(cx, cy) { if (!bed) { const s = material('mud', 1, 0), t = new PxLang.Tile(S, S); t.pals = s.pals; t.mark = s.t.mark; t.pal = s.t.pal; t.band = s.t.band; t.h = s.t.h; bed = TL6.gbuf(t, { relief: 1.2, wrap: true, elev: new Float32Array(S * S).fill(-6), far: () => 0, fetch: new Float32Array(S * S) }); }
  const X0 = cx * S, Y0 = cy * S; for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) bed.fetch[y * S + x] = P.fetch((X0 + x) / M, (Y0 + y) / M);
  const o = {}; for (const [h, sh] of HOURS) for (const l of sh) o[h + l] = TL6.relight(bed, SKY[h], { frame: 0, tide: 0, tideHigh: .35, x0: X0, y0: Y0, w: S, h: S, lv: l ? new Uint8Array(S * S).fill(l) : null }); return o; }
/* a shore or a road: the whole kit */
function full(box) {
  const OX = box[0] * M - PAD, OY = box[1] * M - PAD, W = (box[2] - box[0]) * M + 2 * PAD, H = (box[3] - box[1]) * M + 2 * PAD, N = W * H, t = new PxLang.Tile(W, H), cls = [], base = new Map(), elev = new Float32Array(N), fetch = new Float32Array(N), land = new Uint8Array(N); t.mark = new Uint32Array(N); t.live = []; let wet = false;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const X = x + OX, Y = y + OY, r = rag(X, Y), i = y * W + x; terrain(X, Y, r); const s = tile(T.key, stepOf(T.v, r), X, Y); elev[i] = T.e; land[i] = T.e > 0 ? 255 : 0; if (T.e < .6) { wet = true; if (T.e < 0) fetch[i] = P.fetch(X / M, Y / M); }
    let b = base.get(s); if (b == null) { b = t.pals.length; base.set(s, b); s.pals.forEach((p, k) => { t.pals.push(p); cls.push(s.cls[k]); t.live.push(0); }); }
    const j = mod(Y, S) * S + mod(X, S), k = s.t.mark[j]; t.pal[i] = b + s.t.pal[j]; t.band[i] = s.t.band[j]; t.h[i] = s.t.h[j] * s.relief / REL; t.mark[i] = k ? ((s.id * 64 + mod(Math.floor(Y / S), 8) * 8 + mod(Math.floor(X / S), 8)) * 65536 + k) >>> 0 : 0; }
  const net = roads(P, box, OX, OY, W, H, true); if (net) R4.paint(t, net);
  if (net) for (let i = 0; i < N; i++) { const p = t.pal[i]; if (p === net.PA.conc3) t.pal[i] = net.PA.conc; if ((p === net.PA.conc || p === net.PA.conc2 || p === net.PA.conc3) && t.band[i] > 2) t.band[i] = 2; }
  const G = TL6.gbuf(t, { relief: REL, cls: cls.concat(t.pals.slice(cls.length).map(() => null)), wrap: false, ...(wet ? { elev, far: () => 0, fetch } : {}) }); if (net) { R4.patchG(G, net); R4.faces(net, t, G); }
  const out = {}, ix = G.ix; for (const [h, sh] of HOURS) for (const l of sh) { const lv = l ? new Uint8Array(N).fill(l) : null; let r;
    if (wet) { G.ix = (x, y) => ix(x - OX, y - OY); r = TL6.relight(G, SKY[h], { frame: 0, tide: 0, tideHigh: .35, x0: OX, y0: OY, w: W, h: H, lv }); G.ix = ix; } else r = TL6.relight(G, SKY[h], { frame: 0, lv });
    if (net) { const o = { frame: 0, lv }; R4.weather(G, net, SKY[h], r, o); const q = R4.composite(net, r, R4.relightFaces(net, SKY[h], o)); r = q.rgba || q; } out[h + l] = r; }
  return { W, H, out, land };
}
/* ---- one square */
const near = (r, x0, y0, x1, y1) => { const w = (r.w || 6) / 2 + (r.reach || 3.6); for (let i = 0; i + 1 < r.pts.length; i++) { const [ax, ay] = r.pts[i], [bx, by] = r.pts[i + 1]; if (Math.max(ax, bx) + w < x0 || Math.min(ax, bx) - w > x1 || Math.max(ay, by) + w < y0 || Math.min(ay, by) - w > y1) continue; const n = Math.ceil(Math.hypot(bx - ax, by - ay) / 1.5) || 1; for (let k = 0; k <= n; k++) { const x = ax + (bx - ax) * k / n, y = ay + (by - ay) * k / n; if (Math.hypot(Math.max(x0 - x, 0, x - x1), Math.max(y0 - y, 0, y - y1)) < w) return true; } } return false; };
function kindOf(x0, y0) { const x1 = x0 + C, y1 = y0 + C; if (P.drawn.some(([a, b, c, d]) => x0 >= a && y0 >= b && x1 <= c && y1 <= d)) return 'none';
  if (P.routes.some(r => near(r, x0, y0, x1, y1))) return 'full'; let lo = 99, hi = -99, f = 0, m = 0, u = -9; for (let j = -1; j <= 5; j++) for (let i = -1; i <= 5; i++) { const x = x0 + i * 2, y = y0 + j * 2, s = L.sd(x, y); lo = Math.min(lo, s); hi = Math.max(hi, s); f = Math.max(f, L.fall(x, y)); m = Math.max(m, L.marsh(x, y)); if (s < 0) u = Math.max(u, L.bars(x, y)); }
  return lo > (f > 0 ? (lo > 9 ? 0 : 2) : m > .05 ? 20 : 6.5) ? 'open' : hi < -(16 + 5 * m + 5 * f) && u < -.9 ? 'deep' : 'full'; }
function square(k) { const [x0, y0] = P.wilds[k], n = 8, W = n * S, day = {}; for (const [h, sh] of HOURS) for (const l of sh) day[h + l] = new Uint8Array(W * W * 3); const land = new Uint8Array(W * W), kinds = [], todo = []; let tally = {};
  for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) { const q = kindOf(x0 + i * C, y0 + j * C); kinds.push(q); tally[q] = (tally[q] || 0) + 1; }
  const lay = (src, sw, sx, sy, dx, dy, w, h, key) => { const o = day[key]; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const a = ((sy + y) * sw + sx + x) * 4, b = ((dy + y) * W + dx + x) * 3; o[b] = src[a]; o[b + 1] = src[a + 1]; o[b + 2] = src[a + 2]; } };
  for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) { const q = kinds[j * n + i], X0 = (x0 + i * C) * M, Y0 = (y0 + j * C) * M;
    if (q === 'deep') { const o = deepCell(X0 / S, Y0 / S); for (const h in o) lay(o[h], S, 0, 0, i * S, j * S, S, S, h); }
    else if (q === 'open') for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) { const X = X0 + x, Y = Y0 + y, r = rag(X, Y); terrain(X, Y, r); const o = litTile(tile(T.key, stepOf(T.v, r), X, Y)), a = (y * S + x) * 4, b = ((j * S + y) * W + i * S + x); land[b] = 255; for (const h in o) { const s = o[h], z = day[h]; z[b * 3] = s[a]; z[b * 3 + 1] = s[a + 1]; z[b * 3 + 2] = s[a + 2]; } } }
  /* full cells, taken together in rectangles */
  const free = kinds.map(q => q === 'full'); for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) { if (!free[j * n + i]) continue; let w = 1; while (i + w < n && free[j * n + i + w]) w++; let h = 1; while (j + h < n && [...Array(w)].every((_, u) => free[(j + h) * n + i + u])) h++; for (let v = 0; v < h; v++) for (let u = 0; u < w; u++) free[(j + v) * n + i + u] = false; todo.push([i, j, w, h]); }
  for (const [i, j, w, h] of todo) { const f = full([x0 + i * C, y0 + j * C, x0 + (i + w) * C, y0 + (j + h) * C]); for (const q in f.out) lay(f.out[q], f.W, PAD, PAD, i * S, j * S, w * S, h * S, q); for (let y = 0; y < h * S; y++) for (let x = 0; x < w * S; x++) land[(j * S + y) * W + i * S + x] = f.land[(y + PAD) * f.W + x + PAD]; }
  return { W, day, land, tally }; }
if (require.main === module) { const [, , dir, share] = process.argv, [i, n] = share.split('/').map(Number), only = process.env.ONLY ? process.env.ONLY.split(',').map(Number) : null; banks(dir);
  (only || P.wilds.map((_, k) => k)).forEach((k, j) => { if (j % n !== i || (!process.env.FORCE && fs.existsSync(path.join(dir, `wild-land-${k}.png`)))) return; const b = P.wilds[k], t = Date.now(), q = square(k); for (const h in q.day) fs.writeFileSync(path.join(dir, `wild-${h.replace(/(\d)/, '-$1')}-${k}.png`), pack(q.W, q.W, q.day[h], 3)); fs.writeFileSync(path.join(dir, `wild-land-${k}.png`), pack(q.W, q.W, q.land, 1)); console.log('square', k, b.join(), JSON.stringify(q.tally), ((Date.now() - t) / 1000).toFixed(1) + 's'); }); }
module.exports = { square, kindOf, full, banks, pack };
