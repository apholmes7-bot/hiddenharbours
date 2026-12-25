// A stage for the kit's pictures: many things in one depth, the sea, and an evening light. For judging only: the game does its own water and light.
// World: x east, y north, z up, metres; the still water at z 0; 32 px a metre; the 40 degree camera, so a metre north is 20.6 px and a metre up 24.5 px.
import path from 'node:path'; import { createRequire } from 'node:module'; import { KIT, Img, draw, loadFile, rgb } from '../checks/draw.mjs';
const require = createRequire(import.meta.url), SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180), S = 32;
let _K = null; export const kits = () => _K || (_K = require('../../harbour-mouth-1/src/kits.cjs'));
const _r = {}; export const rig = (stem, sym) => _r[stem] || (_r[stem] = loadFile(path.join(KIT, 'rigs', stem + '.js'), sym));
const LIT = new Set(['glow', 'glowN']); export const COL = { warm: [255, 206, 138], pool: [96, 214, 226], sea: [70, 176, 226], white: [236, 240, 255], green: [96, 236, 150], red: [255, 96, 78] };
export class Stage {
  // w, h in px; at: the world point (x, y, z 0) that stands at px (ox, oy)
  constructor(w, h, ox, oy) { this.w = w; this.h = h; this.ox = ox; this.oy = oy; this.im = new Img(w, h); this.Z = new Float32Array(w * h).fill(Infinity); this.E = new Uint8Array(w * h); this.lamps = []; this.C = new Uint32Array(this.im.d.buffer); }
  P(x, y, z) { return [this.ox + x * S, this.oy - (y * SE + z * CE) * S]; }
  // faces in a craft's own frame; at: where her origin stands; dir 0..7 or deg; night: her lit paints shine
  add(faces, mats, o) { const [x, y, z] = o.at || [0, 0, 0], c = this.P(x, y, z); draw(faces, { dir: o.dir, deg: o.deg, roll: o.roll, pitch: o.pitch, mats, cull: o.cull, into: this, cx: c[0], cy: c[1], dz: y * CE - z * SE, emit: o.emit || (o.night ? (f) => LIT.has(f.mat) || f.mat === 'win' || /^w_|water|pool/.test(f.mat) ? 1 : 0 : (f) => LIT.has(f.mat) ? 1 : 0) }); return this; }
  // a rig of this kit whole: her outside, doors, water; she floats at her own line unless `z` is given (the height of her keel over the still water)
  craft(R, o) { const st = o.state || {}, night = !!o.night, mats = R.matsFor(o.scheme || undefined, { night }).MATS, z = o.z == null ? -R.DWL : o.z, f = [...R.faceList(st), ...R.doorFaces(o.door || 0), ...R.waterFaces()], th = (o.deg == null ? (o.dir || 0) * 45 : o.deg) * Math.PI / 180, at = [o.x || 0, o.y || 0, z]; this.add(f, mats, { at, dir: o.dir, deg: o.deg, roll: o.roll, pitch: o.pitch, night });
    const w = (p) => { const x = p[0] * Math.cos(th) - p[1] * Math.sin(th), y = p[0] * Math.sin(th) + p[1] * Math.cos(th); return [at[0] + x, at[1] + y, at[2] + p[2]]; };
    if (night && o.lamps !== false) for (const l of R.walk().anchors.lamps) { if (l.kind === 'room' && !o.rooms) continue; const p = w([l.x, l.y, l.z]), d = w([l.x + l.dir[0], l.y + l.dir[1], l.z + l.dir[2]]); this.lamp({ id: l.id, kind: l.kind, p, dir: [d[0] - p[0], d[1] - p[1], d[2] - p[2]], colour: l.colour, reach: l.reach }); }
    return { to: w, th, at, R }; }
  lamp(l) { this.lamps.push(l); return this; }
  // a finished sprite {w, h, d, px, py} stood at a world point, upright above its foot
  sprite(s, at, bias) { const c = this.P(...at), X = Math.round(c[0]) - s.px, Y = Math.round(c[1]) - s.py, q0 = at[1] * CE - at[2] * SE, b = bias == null ? 0.25 : bias; for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) { const j = (y * s.w + x) * 4; if (s.d[j + 3] < 128) continue; const gx = X + x, gy = Y + y; if (gx < 0 || gy < 0 || gx >= this.w || gy >= this.h) continue; const up = (s.py - y) / S, q = (up > 0 ? q0 - up / CE * SE : q0 + up / SE * CE) - b, i = gy * this.w + gx; if (q >= this.Z[i]) continue; this.Z[i] = q; this.E[i] = 0; this.C[i] = (0xff000000 | s.d[j + 2] << 16 | s.d[j + 1] << 8 | s.d[j]) >>> 0; } return this; }
  // someone of the cast. cell: the way they look, 0 north, 2 east, 4 south, 6 west (clockwise)
  person(who, clip, cell, frame, at, bias) { return this.sprite(kits().person(who, clip, ((cell % 8) + 8) % 8, frame || 0), at, bias); }
  // E: 0 a thing, 1 what shines by itself, 2 the sea, 3 the dry inside of an open boat that lies under the sea's own level
  // the still sea: flat, with a few long quiet strokes; what lies under it goes. o.hole(x, y) keeps a wet dock dry
  sea(o) { o = o || {}; const base = o.c || ['#3d6070', '#426676', '#395b6b'], c = base.map((h) => { const [r, g, b] = rgb(h); return (0xff000000 | b << 16 | g << 8 | r) >>> 0; }), W = this.w;
    for (let y = 0; y < this.h; y++) { const yr = -(y + 0.5 - this.oy) / S / SE, d = yr * CE; for (let x = 0, j = y * W; x < W; x++, j++) if (this.Z[j] > d && this.E[j] !== 3) { const xr = (x + 0.5 - this.ox) / S; this.Z[j] = d; this.E[j] = 2; this.C[j] = c[stroke(xr, yr)]; } } return this; }
  // white water: a list of [x, y, half length, half width, angle] laid flat on the sea in two tones; call after sea()
  foam(list, o) { o = o || {}; const A = rgb(o.a || '#dfe9e6'), B = rgb(o.b || '#8fb0b4'); for (const [x, y, a, b, t] of list) { const c = this.P(x, y, 0), C = Math.cos(t || 0), D = Math.sin(t || 0), r = Math.max(a, b) * S; for (let py = Math.floor(c[1] - r * SE); py <= c[1] + r * SE; py++) for (let px = Math.floor(c[0] - r); px <= c[0] + r; px++) { if (px < 0 || py < 0 || px >= this.w || py >= this.h) continue; const j = py * this.w + px; if (this.E[j] !== 2) continue; const u = (px + .5 - c[0]) / S, v = -(py + .5 - c[1]) / S / SE, q = Math.hypot((u * C + v * D) / a, (-u * D + v * C) / b); if (q < 1) { const k = q < 0.62 ? A : B; this.C[j] = (0xff000000 | k[2] << 16 | k[1] << 8 | k[0]) >>> 0; } } } return this; }
  // the evening: a flat grade, then each lamp's pool in four flat steps on whatever it falls on (from the picture's own depth)
  dusk(o) { o = o || {}; const G = o.grade || [.46, .53, .70], { w, h, Z, E } = this, d = this.im.d, L = new Float32Array(w * h * 3), st = [.62, .44, .27, .13];
    for (const l of this.lamps) { const [lx, ly, lz] = l.p, R = l.reach, c = COL[l.colour] || COL.warm, sea = l.kind === 'under', a = this.P(lx, ly, lz), r = R * S; const y0 = Math.max(0, Math.floor(a[1] - r * 1.1)), y1 = Math.min(h - 1, Math.ceil(a[1] + r * 1.6)), x0 = Math.max(0, Math.floor(a[0] - r)), x1 = Math.min(w - 1, Math.ceil(a[0] + r));
      for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const j = y * w + x; if (Z[j] === Infinity || Z[j] < -400) continue; if (sea ? E[j] !== 2 : E[j] === 2 && l.kind !== 'flood' && lz > 9) continue; const up = -(y + .5 - this.oy) / S, q = Z[j], yr = up * SE + q * CE, z = up * CE - q * SE, xr = (x + .5 - this.ox) / S; let t;
        if (sea) { const u = xr - (lx + l.dir[0] * R * .30), v = yr - (ly + l.dir[1] * R * .30); t = Math.hypot(u, v) / (R * .85); } else { if (l.kind === 'down' && (z > lz - .3 || z < lz - 2.7)) continue; if (l.kind === 'step' && Math.abs(z - lz) > .9) continue; if (l.kind === 'flood') { const u = [xr - lx, yr - ly, z - lz], m = Math.hypot(...u) || 1; if ((u[0] * l.dir[0] + u[1] * l.dir[1] + u[2] * l.dir[2]) / m < .45) continue; } t = Math.hypot(xr - lx, yr - ly, (z - lz) * (l.kind === 'down' ? .35 : 1)) / R; }
        if (t >= 1) continue; const s = st[Math.floor(t * 4)] * (l.k || 1); for (let n = 0; n < 3; n++) { const v = s * c[n] / 255; if (v > L[j * 3 + n]) L[j * 3 + n] = v; } } }
    for (let j = 0; j < w * h; j++) { if (E[j] === 1) continue; const i = j * 4, wet = E[j] === 2; for (let n = 0; n < 3; n++) d[i + n] = Math.min(255, d[i + n] * (G[n] + L[j * 3 + n]) + (wet ? L[j * 3 + n] * 46 : 0)); }
    return this; }
  // how many pools of light fall in a window of w x h px whose upper left corner is x, y
  pools(x, y, w, h) { const by = {}; let n = 0; for (const l of this.lamps) { const a = this.P(...l.p), r = l.reach * S * .6; if (a[0] + r < x || a[0] - r > x + w || a[1] + r < y || a[1] - r > y + h) continue; n++; by[l.kind] = (by[l.kind] || 0) + 1; } return { n, by }; }
  cut(x, y, w, h) { const o = new Img(w, h, '#000000'); o.blit(this.im, 0, 0, { x: Math.round(x), y: Math.round(y), w, h }); return o; }
}
// long flat swells: which of three tones the sea has at a point. Whole strokes, never single dots
function hash(a, b) { let n = Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263); n = Math.imul(n ^ (n >>> 13), 1274126177); return ((n ^ (n >>> 16)) >>> 0) / 4294967296; }
function stroke(x, y) { const r = Math.floor(y / 0.42), u = x / 3.1 + hash(r, 7) * 9, k = Math.floor(u), f = u - k, h = hash(k, r), a = 0.12 + 0.3 * hash(k, r + 991), l = 0.16 + 0.34 * hash(k + 57, r), v = y / 0.42 - r; if (v > 0.62 || f < a || f > a + l) return 0; return h < 0.13 ? 1 : h > 0.92 ? 2 : 0; }
