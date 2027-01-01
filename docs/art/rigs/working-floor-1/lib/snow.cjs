'use strict';
/* snow.cjs: where snow lies on Plant and Works and in what order it goes. The game's own form (Resources/HouseSnow, tools/rig-recipes/house-snow.cjs), the same law
   and the same numbers as its roofs: one grey byte a pixel, the low six bits the cover at which the pixel turns white (0 never), the top two its tone.
   Snow falls straight down: what stands under a roof, a canopy or a floor gets none, so a lifted roof never shows a white room. */
const fs = require('fs'), path = require('path'), zlib = require('zlib'), D = require('./draw.cjs'), BD = require('./buildings.cjs'), fl = Math.floor;
const sc = (x, y) => { let n = Math.imul(x, 374761393) + Math.imul(y, 668265263); n = Math.imul(n ^ (n >>> 13), 1274126177); return ((n ^ (n >>> 16)) >>> 0) / 4294967296; };
const keep = (x, y) => { const a = fl(x), b = fl(y), u = x - a, v = y - b, m = (l, r, t) => l + t * (r - l); return m(m(sc(a, b), sc(a + 1, b), u), m(sc(a, b + 1), sc(a + 1, b + 1), u), v); };
/* the way a face looks, turned upward */
function normal(w) { let x = 0, y = 0, z = 0; for (let i = 0; i < w.length; i++) { const a = w[i], b = w[(i + 1) % w.length]; x += (a[1] - b[1]) * (a[2] + b[2]); y += (a[2] - b[2]) * (a[0] + b[0]); z += (a[0] - b[0]) * (a[1] + b[1]); } const l = (Math.hypot(x, y, z) || 1) * (z < 0 ? -1 : 1); return [x / l, y / l, z / l]; }
const within = (P, x, y) => { let s = 0; for (let i = 0; i < P.length; i++) { const a = P[i], b = P[(i + 1) % P.length], c = (b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0]); if (Math.abs(c) < 1e-9) continue; if (s && Math.sign(c) !== s) return false; s = Math.sign(c); } return true; };
/* the wide faces that keep snow off what is below them; a rafter or a rung does not */
const COVERS = (bags) => bags.flatMap((C) => C.faces).map((f) => { const N = normal(f.v); if (N[2] < 0.3) return null; let a = 0; f.v.forEach((p, i) => { const q = f.v[(i + 1) % f.v.length]; a += p[0] * q[1] - q[0] * p[1]; }); return Math.abs(a) / 2 > 1.2 ? { P: f.v, N, d: N[0] * f.v[0][0] + N[1] * f.v[0][1] + N[2] * f.v[0][2] } : null; }).filter(Boolean);
const under = (K, e, n, z) => K.some((k) => (k.d - k.N[0] * e - k.N[1] * n) / k.N[2] > z + 0.05 && within(k.P, e, n));
/* im: the picture as it is delivered, C: its bag, K: what covers it, no(e, n, z): what stays bare for a reason of its own */
function of(im, C, h, K, no) { const W = im.w + 2, out = new Uint8Array(im.w * im.h), N = C.faces.map((f) => { const q = normal(f.v), [x, y] = D.turn(q[0], q[1], h); return [x, y, q[2]]; });
  const big = { f: new Int32Array(W * (im.h + 2)).fill(-1), p: new Float32Array(W * (im.h + 2) * 3) }; D.render(C, h, { w: W, h: im.h + 2, px: im.px + 1, py: im.py + 1 }, { clip: true, clean: false, seen: big });
  const up = new Uint8Array(W * (im.h + 2)); for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const i = (y + 1) * W + x + 1, f = big.f[i]; if (f < 0 || !im.rgba[(y * im.w + x) * 4 + 3] || N[f][2] <= 0.3) continue; const [e, n, z] = big.p.subarray(i * 3, i * 3 + 3); if (!under(K, e, n, z) && !(no && no(e, n, z, C.faces[f]))) up[i] = 1; }
  for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const i = (y + 1) * W + x + 1; if (!up[i]) continue; const X = x - im.px + 4096, Y = y - im.py + 4096, q = N[big.f[i]], e = big.p[i * 3], f = C.faces[big.f[i]], grain = sc(X, Y), run = sc(X >> 3, Y >> 2), edge = 1 + fl(3 * sc(X >> 2, 7) + 2 * grain), down = y + edge < im.h ? up[i + W * edge] : 0;
    const thin = !(up[i - W] && up[i + W]) && !(up[i - W] && up[i - 2 * W]) && !(up[i + W] && up[i + 2 * W]), lip = !thin && (!down || !up[i - W] || !up[i + 1] || !up[i - 1]); if (thin ? run < 0.22 : lip && run + grain < 0.92) continue;
    /* the standing seams of the tin show through as lighter lines; what faces us or the east is in shade, as on the game's roofs */
    const seam = f.mat === 'shTin' && ((e % 0.5) + 0.5) % 0.5 < 0.06, shade = -q[1] + q[0] * 0.7; let t = q[2] > 0.97 ? (f.mat === 'shEarth' || (f.mat === 'wfFloor' && keep(X / 20, Y / 9) > 0.55) ? 1 : 0) : shade > 0.12 ? 2 : 1; if (lip) t = 3; else if (seam && run > 0.24) t = Math.max(0, t - 1);
    out[y * im.w + x] = t * 64 + Math.min(63, Math.max(1, Math.round(4 + 13 * (1 - q[2]) + 25 * keep(X / 34, Y / 16) + 8 * run + 4 * grain + (lip || seam ? 12 : 0)))); }
  return out.some(Boolean) ? out : null; }
/* ramp, platform and step, swept down to a strip along their sides */
const swept = (b) => (e, n) => { if (n > -b.W - BD.T - 0.02) return false; for (const [c, w] of [[b.rec, b.big.w / 2 + 0.05], [b.ship, b.big.w / 2 + 0.5], [b.staff, 0.75]]) if (Math.abs(e - c) < w - 0.16) return true; return false; };
/* every mask of one building at one heading: { layer: bytes }. pics: what bake.building gives */
const OUT = ['floor', 'far', 'front', 'near', 'shut', 'open', 'roof'];
function masks(key, h, pics, G) { G = G || BD.parts(key, h); const b = BD.B[key], o = {}, K = COVERS([G.floor, G.far, G.near, G.roof]), warm = b.stack == null ? null : (e, n, z) => z > 8 && Math.abs(e - b.stack) < 0.7 && Math.abs(n - b.W - BD.T - 0.55) < 0.7;
  for (const l of OUT) if (pics[l]) { const m = of(pics[l], G[l], h, K, warm); if (m) o[l] = m; }
  /* a lit pane stays clear */
  for (const g of ['glowOut', 'glowOpen']) if (pics[g]) for (const l of ['near', 'open', 'roof']) if (o[l]) { const a = pics[g], p = pics[l]; for (let i = 0; i < a.w * a.h; i++) { const x = i % a.w - a.px + p.px, y = fl(i / a.w) - a.py + p.py; if (a.rgba[i * 4 + 3] && x >= 0 && y >= 0 && x < p.w && y < p.h) o[l][y * p.w + x] = 0; } }
  { const m = of(pics.floor, G.floor, h, K, swept(b)); if (m) o.floorSwept = m; }
  for (const s of BD.STAGES) { const C = BD.stageOf(key, s), m = of(pics['stage_' + s], C, h, COVERS([C]), (e, n, z, f) => f.mat === 'shDim'); if (m) o['stage_' + s] = m; } return o; }
/* what the game's shader shows at a cover of 0 to 1, for the sheets */
const WHITE = [[236, 241, 245], [214, 224, 232], [186, 201, 215], [160, 178, 197]], lay = (a, m, cover) => { const o = new Uint8Array(a.rgba); for (let i = 0; i < m.length; i++) { const v = m[i] & 63; if (v && v <= cover * 63 && o[i * 4 + 3]) o.set(WHITE[m[i] >> 6], i * 4); } return Object.assign({}, a, { rgba: o }); };
/* an 8 bit grey picture, as the game's own masks are */
function png(w, h, m) { const ch = (t, d) => { const b = Buffer.concat([Buffer.from(t), d]), o = Buffer.alloc(8 + b.length); o.writeUInt32BE(d.length); b.copy(o, 4); o.writeUInt32BE(crc(b), 4 + b.length); return o; }, H = Buffer.alloc(13), r = Buffer.alloc((w + 1) * h); H.writeUInt32BE(w); H.writeUInt32BE(h, 4); H[8] = 8; for (let y = 0; y < h; y++) Buffer.from(m.buffer, m.byteOffset + y * w, w).copy(r, y * (w + 1) + 1); return Buffer.concat([Buffer.from('89504e470d0a1a0a', 'hex'), ch('IHDR', H), ch('IDAT', zlib.deflateSync(r, { level: 9 })), ch('IEND', Buffer.alloc(0))]); }
const TAB = Array.from({ length: 256 }, (_, n) => { for (let k = 0; k < 8; k++) n = n & 1 ? 0xedb88320 ^ (n >>> 1) : n >>> 1; return n >>> 0; }), crc = (b) => { let c = 0xffffffff; for (const v of b) c = TAB[(c ^ v) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
/* reads back only what png() wrote */
function read(f) { const b = fs.readFileSync(f), w = b.readUInt32BE(16), h = b.readUInt32BE(20); if (b[24] !== 8 || b[25] !== 0) throw new Error(path.basename(f) + ' is not an 8 bit grey picture'); const n = b.readUInt32BE(33), r = zlib.inflateSync(b.subarray(41, 41 + n)), m = new Uint8Array(w * h); for (let y = 0; y < h; y++) m.set(r.subarray(y * (w + 1) + 1, (y + 1) * (w + 1)), y * w); return { w, h, m }; }
module.exports = { masks, lay, png, read, COVERS, under, normal };
