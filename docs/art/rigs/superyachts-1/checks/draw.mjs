// The kit's own raster, for sheets and checks: the painter of docs/art/hull-layout-spec.md §3 with typed arrays (from cargo-fleet-1/checks/draw.mjs).
// Added here: a paint with `alpha` (the pool water) is laid thinned over what lies under it; pass such faces last.
// Flat tones only: what it draws is the faces and their ramps, never a finish of its own. Plain Node, no packages.
import fs from 'node:fs';
import zlib from 'node:zlib';
import path from 'node:path';
import vm from 'node:vm';
import { fileURLToPath } from 'node:url';
export const KIT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
export const ROOT = path.resolve(KIT, '..', '..', '..', '..');
export function loadFile(file, sym) { const c = {}; vm.createContext(c); vm.runInContext(fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n'), c, { filename: path.basename(file) }); return c[sym]; }

export class Img {
  constructor(w, h, bg) { this.w = w; this.h = h; this.d = new Uint8Array(w * h * 4); if (bg) this.fill(0, 0, w, h, bg); }
  fill(x0, y0, w, h, c) { const [r, g, b] = rgb(c); for (let y = Math.max(0, y0 | 0); y < Math.min(this.h, y0 + h); y++) for (let x = Math.max(0, x0 | 0); x < Math.min(this.w, x0 + w); x++) { const i = (y * this.w + x) * 4; this.d[i] = r; this.d[i + 1] = g; this.d[i + 2] = b; this.d[i + 3] = 255; } }
  blit(src, dx, dy, o) { o = o || {}; const sx0 = o.x || 0, sy0 = o.y || 0, sw = o.w || src.w, sh = o.h || src.h, k = o.k || 1;
    for (let y = 0; y < sh; y++) for (let x = 0; x < sw; x++) { const i = ((sy0 + y) * src.w + sx0 + x) * 4; if (sy0 + y < 0 || sx0 + x < 0 || sy0 + y >= src.h || sx0 + x >= src.w || !src.d[i + 3]) continue;
      for (let b = 0; b < k; b++) for (let a = 0; a < k; a++) { const X = (dx | 0) + x * k + a, Y = (dy | 0) + y * k + b; if (X < 0 || Y < 0 || X >= this.w || Y >= this.h) continue; const j = (Y * this.w + X) * 4;
        this.d[j] = src.d[i]; this.d[j + 1] = src.d[i + 1]; this.d[j + 2] = src.d[i + 2]; this.d[j + 3] = 255; } } }
  bbox() { let x0 = this.w, y0 = this.h, x1 = -1, y1 = -1; for (let y = 0; y < this.h; y++) for (let x = 0; x < this.w; x++) if (this.d[(y * this.w + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } return { x: x0, y: y0, w: x1 - x0 + 1, h: y1 - y0 + 1 }; }
  // whole-step shrink: a pixel is the average of k x k (the camera pulled back), alpha by majority
  shrink(k) { const o = new Img(Math.floor(this.w / k), Math.floor(this.h / k)); for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) { let r = 0, g = 0, b = 0, n = 0;
    for (let v = 0; v < k; v++) for (let u = 0; u < k; u++) { const i = ((y * k + v) * this.w + x * k + u) * 4; if (this.d[i + 3]) { r += this.d[i]; g += this.d[i + 1]; b += this.d[i + 2]; n++; } }
    if (n * 2 >= k * k) { const j = (y * o.w + x) * 4; o.d[j] = r / n; o.d[j + 1] = g / n; o.d[j + 2] = b / n; o.d[j + 3] = 255; } } return o; }
  text(s, x, y, c, k) { k = k || 2; for (const ch of String(s).toUpperCase()) { const g = FONT[ch === '’' ? "'" : ch]; if (g) for (let r = 0; r < 5; r++) for (let q = 0; q < 3; q++) if (g >> (14 - r * 3 - q) & 1) this.fill(x + q * k, y + r * k, k, k, c); x += 4 * k; } return x; }
  png(file) { if (this.w > 4096 || this.h > 4096) throw new Error(file + ' is ' + this.w + ' x ' + this.h + ': over 4096'); const raw = Buffer.alloc((this.w * 4 + 1) * this.h);
    for (let y = 0; y < this.h; y++) Buffer.from(this.d.buffer, y * this.w * 4, this.w * 4).copy(raw, y * (this.w * 4 + 1) + 1);
    const ch = (t, b) => { const o = Buffer.alloc(12 + b.length); o.writeUInt32BE(b.length, 0); o.write(t, 4, 'latin1'); b.copy(o, 8); o.writeUInt32BE(zlib.crc32(o.subarray(4, 8 + b.length)) >>> 0, 8 + b.length); return o; };
    const h = Buffer.alloc(13); h.writeUInt32BE(this.w, 0); h.writeUInt32BE(this.h, 4); h[8] = 8; h[9] = 6;
    fs.mkdirSync(path.dirname(file), { recursive: true });
    fs.writeFileSync(file, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), ch('IHDR', h), ch('IDAT', zlib.deflateSync(raw, { level: 7 })), ch('IEND', Buffer.alloc(0))])); }
}
export const rgb = (c) => [parseInt(c.slice(1, 3), 16), parseInt(c.slice(3, 5), 16), parseInt(c.slice(5, 7), 16)];
const FONT = {}; { const s = { A: '010101111101101', B: '110101110101110', C: '011100100100011', D: '110101101101110', E: '111100110100111', F: '111100110100100', G: '011100101101011', H: '101101111101101', I: '111010010010111', J: '001001001101010', K: '101101110101101', L: '100100100100111', M: '101111111101101', N: '110101101101101', O: '010101101101010', P: '110101110100100', Q: '010101101011001', R: '110101110101101', S: '011100010001110', T: '111010010010010', U: '101101101101111', V: '101101101101010', W: '101101111111101', X: '101101010101101', Y: '101101010010010', Z: '111001010100111', 0: '111101101101111', 1: '010110010010111', 2: '110001010100111', 3: '110001010001110', 4: '101101111001001', 5: '111100110001110', 6: '011100111101111', 7: '111001010010010', 8: '111101111101111', 9: '111101111001110', '.': '000000000000010', _: '000000000000111', ',': '000000000010100', '-': '000000111000000', '/': '001001010100100', ':': '000010000010000', '%': '101001010100101', '(': '010100100100010', ')': '010001001001010', "'": '010010000000000', '+': '000010111010000', '=': '000111000111000' }; for (const k in s) FONT[k] = parseInt(s[k], 2); }

export const GAIN = 3.0, BIAS = 2.7, LN = (() => { const v = [-0.42, 0.72, 0.52], m = Math.hypot(...v); return v.map((c) => c / m); })();
// faces -> picture. o: { dir | deg, elev, PX, water (z of the sea plane), waterHex, mats, only (fn), black, W,H,cx,cy }
export function draw(faces, o) {
  const PX = o.PX || 32, th = o.deg != null ? o.deg * Math.PI / 180 : (o.dir || 0) * Math.PI / 4, e = (o.elev == null ? 40 : o.elev) * Math.PI / 180;
  const ct = Math.cos(th), st = Math.sin(th), se = Math.sin(e), ce = Math.cos(e);
  const cr = Math.cos((o.roll || 0) * Math.PI / 180), sr = Math.sin((o.roll || 0) * Math.PI / 180), cq = Math.cos((o.pitch || 0) * Math.PI / 180), sq = Math.sin((o.pitch || 0) * Math.PI / 180);
  const P = (p) => { const x1 = p[0] * cr + p[2] * sr, z1 = -p[0] * sr + p[2] * cr, y2 = p[1] * cq - z1 * sq, z2 = p[1] * sq + z1 * cq, xr = x1 * ct - y2 * st, yr = x1 * st + y2 * ct; return [xr * PX, -(yr * se + z2 * ce) * PX, yr * ce - z2 * se, xr, yr, z2]; };
  const V = faces.map((f) => f.v.map(P));
  let { W, H, cx, cy } = o;
  const I = o.into; if (I) { W = I.w; H = I.h; }                    // into: a stage {w, h, im, Z, E} shared by many things; cx, cy, dz place this one
  if (W == null) { let a = Infinity, b = -Infinity, c = Infinity, d = -Infinity; for (const v of V) for (const p of v) { a = Math.min(a, p[0]); b = Math.max(b, p[0]); c = Math.min(c, p[1]); d = Math.max(d, p[1]); }
    const m = o.margin == null ? 8 : o.margin; W = Math.ceil(b - a) + 2 * m; H = Math.ceil(d - c) + 2 * m; cx = Math.round(-a) + m; cy = Math.round(-c) + m; }
  const im = I ? I.im : new Img(W, H), Z = I ? I.Z : new Float32Array(W * H).fill(Infinity), E = I ? I.E : null, dz = o.dz || 0, C = new Uint32Array(im.d.buffer), T = o.ids ? new Int32Array(W * H).fill(-1) : null;
  for (let k = 0; k < faces.length; k++) { const f = faces[k], v = V[k], db = (o.noDb ? 0 : f.db || 0) - dz, em = E ? (o.emit ? o.emit(f) : 0) : 0;
    const A = v[0], B = v[1], Q = v[2], ux = B[3] - A[3], uy = B[4] - A[4], uz = B[5] - A[5], wx = Q[3] - A[3], wy = Q[4] - A[4], wz = Q[5] - A[5];
    let nx = uy * wz - uz * wy, ny = uz * wx - ux * wz, nz = ux * wy - uy * wx; const m = Math.hypot(nx, ny, nz) || 1; nx /= m; ny /= m; nz /= m;
    if ((o.cull || f.front) && -ny * ce + nz * se <= 1e-6) continue;
    const S = (s) => s * (nx * LN[0] + (ny * se + nz * ce) * LN[1] + (-ny * ce + nz * se) * LN[2]);
    let sh = S(1); if (sh < 0 && (f.b || 0) <= -1) sh = S(-1) * 0.9;
    let col = 0xff000000, al = 0;
    if (!o.black) { const M = o.mats[f.mat]; if (!M) throw new Error('no paint ' + f.mat); const x = sh * GAIN + BIAS + (f.b || 0), base = Math.floor(x), i = base + (x - base >= 0.5 ? 1 : 0) + (M.off || 0), c = rgb(M.ramp[Math.max(0, Math.min(M.ramp.length - 1, i))]); col = (0xff000000 | c[2] << 16 | c[1] << 8 | c[0]) >>> 0; al = M.alpha || 0; }
    for (let t = 1; t + 1 < v.length; t++) { const a = v[0], b = v[t], c = v[t + 1], ax = a[0] + cx, ay = a[1] + cy, bx = b[0] + cx, by = b[1] + cy, gx = c[0] + cx, gy = c[1] + cy;
      const area = (bx - ax) * (gy - ay) - (gx - ax) * (by - ay); if (Math.abs(area) < 1e-6) continue;
      const y0 = Math.max(0, Math.floor(Math.min(ay, by, gy))), y1 = Math.min(H - 1, Math.ceil(Math.max(ay, by, gy)));
      const x0 = Math.max(0, Math.floor(Math.min(ax, bx, gx))), x1 = Math.min(W - 1, Math.ceil(Math.max(ax, bx, gx)));
      const i0 = (by - gy) / area, i1 = (gy - ay) / area;     // d(w0)/dx, d(w1)/dx
      for (let y = y0; y <= y1; y++) { const py = y + 0.5, px = x0 + 0.5; let w0 = ((bx - px) * (gy - py) - (gx - px) * (by - py)) / area, w1 = ((gx - px) * (ay - py) - (ax - px) * (gy - py)) / area;
        for (let x = x0, j = y * W + x0; x <= x1; x++, j++, w0 += i0, w1 += i1) { const w2 = 1 - w0 - w1; if (w0 < -0.001 || w1 < -0.001 || w2 < -0.001) continue;
          const d = w0 * a[2] + w1 * b[2] + w2 * c[2] - db; if (d < Z[j]) { Z[j] = d; if (al && C[j]) { const e = C[j], q = (s) => Math.round(((e >>> s) & 255) * (1 - al) + ((col >>> s) & 255) * al); C[j] = (0xff000000 | q(16) << 16 | q(8) << 8 | q(0)) >>> 0; } else C[j] = col; if (T) T[j] = k; if (E) E[j] = em; } } } } }
  // the sea: a level plane; what lies behind it is water (true depth of the plane at a pixel)
  if (o.water != null) { const c = rgb(o.waterHex || '#2b5468'), col = (0xff000000 | c[2] << 16 | c[1] << 8 | c[0]) >>> 0;
    for (let y = 0; y < H; y++) { const yr = (-(y + 0.5 - cy) / PX - o.water * ce) / se, d = yr * ce - o.water * se; for (let x = 0, j = y * W; x < W; x++, j++) if (Z[j] > d && Z[j] < Infinity) C[j] = o.waterFill ? col : 0; else if (Z[j] === Infinity && o.waterFill) C[j] = col; } }
  im.cx = cx; im.cy = cy; im.Z = Z; im.T = T; im.P = (p) => { const q = P(p); return [q[0] + cx, q[1] + cy]; };
  return im;
}
// one floor as the player sees it while he stands there: everything above lifted, the rooms of that floor laid open
export function cutList(R, key, st) { const c = R.cutFaces(key, st || {}); return [...c.outside, ...c.rooms.map((f) => Object.assign({}, f, { db: (f.db || 0) + 500, front: true })), ...c.water]; }
export const man = (x, y, z, mat) => { const o = [], b = (cx, cy, cz, hx, hy, hz, m) => { const p = (a, e, c) => [x + cx + a * hx, y + cy + e * hy, z + cz + c * hz], f = (v) => o.push({ v, mat: m, b: 0.3, db: 0 });
  f([p(-1, -1, 1), p(1, -1, 1), p(1, 1, 1), p(-1, 1, 1)]); f([p(-1, 1, 1), p(1, 1, 1), p(1, 1, -1), p(-1, 1, -1)]); f([p(1, -1, 1), p(-1, -1, 1), p(-1, -1, -1), p(1, -1, -1)]); f([p(1, 1, 1), p(1, -1, 1), p(1, -1, -1), p(1, 1, -1)]); f([p(-1, -1, 1), p(-1, 1, 1), p(-1, 1, -1), p(-1, -1, -1)]); };
  b(0, 0, 0.42, 0.15, 0.13, 0.42, 'man_leg'); b(0, 0, 1.16, 0.22, 0.15, 0.32, 'man_coat'); b(0, 0, 1.64, 0.12, 0.12, 0.16, 'man_skin'); return o; };
export const MAN = { man_leg: { ramp: ['#1b2530', '#243140', '#2d3c4d', '#36485c', '#42566c'], off: 0 }, man_coat: { ramp: ['#7a5a10', '#a37a18', '#c99a24', '#e4b83a', '#f0cc66'], off: 0 }, man_skin: { ramp: ['#7a4f38', '#99694c', '#b88564', '#cf9f7e', '#e0b898'], off: 0 } };
// today's rigs publish no matsFor: their ramps by name
export function oldMats(G) { const m = {}, r = { hull: G.HULL, boot: G.BOOT, lime: G.LIME, white: G.WHITE, deck: G.DECKF || G.DECKG, mint: G.MINT, glas: G.GLAS, steel: G.STEEL, iron: G.IRON, orng: G.ORNG, grey: G.GREY, navy: G.NAVY, yell: G.YELL }; for (const k in r) if (r[k]) m[k] = { ramp: r[k], off: 0 }; m.blk = { ramp: G.IRON, off: -1 }; m.dark = { ramp: G.IRON, off: -2 }; return m; }
