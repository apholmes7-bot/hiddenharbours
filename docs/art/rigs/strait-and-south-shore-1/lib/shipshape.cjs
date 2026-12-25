'use strict';
/* shipshape.cjs: a whole ship as one true solid, drawn at any heading with every layer the game takes. It stands on solid.cjs (the same metres, camera and light) and adds what a vessel needs:
   her own frame, a red that is hers, snow and ice, lit glass, the lantern's flash, what stands in front of her people, and what lies under the water line.

     const N = require('./shipshape.cjs'), m = N.ship();
     her own frame: f metres forward of amidships, p metres to port, z metres above the still water. m.box / cyl / rod ... of solid.cjs all speak it
     m.skin([a, b, c, d], mat, o, out)     a face made to look `out`        m.both(v, mat, o)   a sheet seen from both sides
     m.snowy(fn)                           what fn makes is there in Hard Winter only
     N.draw(name, m, { heading, floor, crew }) -> a finished cell with day, snow, night, flash, front, below, normal, height

   A face may carry   tex(q)   as in solid.cjs, with q.f, q.p, q.z in her own frame      snow: false | (q) => step | [ramp, step]      (faces that look up are snowed on by themselves)
                      lit: [ramp, step] | (q) => ...    burning glass, for `night`       flash: the same, for the lantern's glass      front: true | (q) => bool   stands before her people      near: [f, p, z]   the same, but only at headings where that way is towards the eye
   heading: degrees against the clock from the east, as her bow points (0 east, 180 west, 135 north-west, 225 south-west). */
const S = require('./solid.cjs'), { A, V, EYE, SUN, tone, Mesh } = S, { K, c, PX, GY, UZ } = A;

/* ---- colours the painter has not: the red of a ship that must be seen, and old deck paint. Added once, whoever asks first */
function ramp(name, steps) { if (K.ID[name]) return; K.NAMES.push(name); K.ID[name] = []; steps.forEach((h, s) => { K.ID[name].push(K.RGB.length); K.RGB.push([0, 2, 4].map(i => parseInt(h.slice(i, i + 2), 16))); K.RAMP_OF.push(K.NAMES.length - 1); K.STEP_OF.push(s); }); K.RAMPS[name] = steps; }
ramp('shipred', ['4d1a18', '66201c', '842720', '9f2f25', 'b83a2b', 'c94c39', 'd76a52', 'e08a70']);
ramp('ls_barked', ['2c1c17', '43291f', '5c3828', '754a33', '8f6042', 'a97a57']);   // its own name: another file has a 'barked' with other tones, and whichever came first won
ramp('lens', ['24423f', '3a645e', '5a8a80', '8db4a6', 'c3dccd', 'eef5e6']);

/* ---- quiet noise over a sheet: metres in, 0..1 out; and a list of runs that hang down from somewhere */
const patch = (key) => { const R = A.rng(key), N = 64, t = Array.from({ length: N * N }, () => R()); const at = (i, j) => t[((j % N) + N) % N * N + ((i % N) + N) % N], s = (v) => v * v * (3 - 2 * v); return (x, y) => { const i = Math.floor(x), j = Math.floor(y), a = s(x - i), b = s(y - j); return (at(i, j) * (1 - a) + at(i + 1, j) * a) * (1 - b) + (at(i, j + 1) * (1 - a) + at(i + 1, j + 1) * a) * b; }; };

class Ship extends Mesh {
  constructor() { super(); this.list = this.f; this.winter = []; }
  /* a face whose good side looks towards `out` */
  skin(v, mat, o, out) { const n = V.cross(V.sub(v[1], v[0]), V.sub(v[2], v[0])); return this.face(V.dot(n, out) < 0 ? v.slice().reverse() : v, mat, o); }
  both(v, mat, o) { this.face(v, mat, o); return this.face(v.slice().reverse(), mat, o); }
  snowy(fn) { const was = this.f; this.f = this.winter; fn(this); this.f = was; return this; }
  /* a ring lying in an upright plane: at its middle, its axis along `ax` ('f', 'p' or [f, p]) */
  ring(at, R, r, ax, mat, o = {}) { const n = o.n || 14, d = ax === 'f' ? [0, 1] : ax === 'p' ? [1, 0] : [-ax[1], ax[0]], q = (i) => { const a = i / n * Math.PI * 2; return [at[0] + d[0] * Math.cos(a) * R, at[1] + d[1] * Math.cos(a) * R, at[2] + Math.sin(a) * R]; }; for (let i = 0; i < n; i++) this.rod(q(i), q(i + 1), r, typeof mat === 'function' ? mat(i, n) : mat, Object.assign({ n: 6 }, o)); return this; }
  /* a ball: nu round, nv up */
  ball(at, R, mat, o = {}) { const nu = o.nu || 18, nv = o.nv || 10, P = (i, j) => { const a = i / nu * Math.PI * 2, b = j / nv * Math.PI - Math.PI / 2; return [at[0] + Math.cos(a) * Math.cos(b) * R, at[1] + Math.sin(a) * Math.cos(b) * R, at[2] + Math.sin(b) * R]; }; for (let j = 0; j < nv; j++) for (let i = 0; i < nu; i++) { const v = [P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1)], w = j === 0 ? [v[0], v[2], v[3]] : j === nv - 1 ? [v[0], v[1], v[2]] : v; this.face(w, mat, Object.assign({ cu: i / nu, cv: j / nv }, o)); } return this; }
  /* a trumpet or a cowl: a tube that opens along the forward axis. rs: [[along, radius, height], ...] */
  horn(at, rs, mat, mouth, o = {}) { const n = o.n || 14, P = (k, i) => { const [x, r, z] = rs[k], a = (i + .5) / n * Math.PI * 2; return [at[0] + x, at[1] + Math.cos(a) * r, at[2] + (z || 0) + Math.sin(a) * r]; }; for (let k = 0; k + 1 < rs.length; k++) for (let i = 0; i < n; i++) this.skin([P(k, i), P(k, i + 1), P(k + 1, i + 1), P(k + 1, i)], k === rs.length - 2 && o.lip ? o.lip : mat, o, V.sub(P(k, i + .5), [at[0] + rs[k][0], at[1], at[2] + (rs[k][2] || 0)])); const e = rs.length - 1; this.skin(Array.from({ length: n }, (_, i) => { const q = P(e, i); return [q[0] - .02, q[1], q[2]]; }), mouth, { tone: 0, snow: false, tex: o.lip ? (q) => { const R = rs[e][1]; return Math.hypot(q.u - q.U / 2, q.v - q.V / 2) > R * .84 ? [o.lip[0], o.lip[1] + 1, 1] : undefined; } : undefined }, [1, 0, 0]); for (let i = 0; i < n; i++) this.skin([P(e, i), P(e, i + 1), P(e - 1, i + 1), P(e - 1, i)], mouth, { tone: 1, snow: false }, V.sub([at[0] + rs[e][0], at[1], at[2] + (rs[e][2] || 0)], P(e, i + .5))); return this; } }
const ship = () => new Ship(), sx = (p) => p[0] * PX, sy = (p) => -p[1] * GY - p[2] * UZ, deep = (p) => V.dot(p, EYE);

/* ---- drawing */
const drift = patch('snow on deck');
/* snow where nothing else is said: it lies on what looks up, thin and broken in the lee of things, a step greyer at its edges */
const lies = (q) => { const v = drift(q.f * .9 + 40, q.p * 1.5 + 9) * .7 + drift(q.f * 2.1, q.p * 2.6 + 30) * .3; return v < .15 ? null : v < .2 ? ['snow', 3] : ['snow', v > .62 ? 5 : 4]; };
function draw(name, m, o = {}) {
  const pad = 4, floor = o.floor == null ? -.3 : o.floor, h0 = (o.heading || 0) * Math.PI / 180, C = Math.round(Math.cos(h0) * 1e9) / 1e9, Sn = Math.round(Math.sin(h0) * 1e9) / 1e9, turn = (p) => [p[0] * C - p[1] * Sn, p[0] * Sn + p[1] * C, p[2]], all = m.list.concat(m.winter);
  const F = all.map(f => Object.assign({}, f, f.line ? { line: f.line.map(turn) } : { v: f.v.map(turn) })), nDay = m.list.length; let X0 = 1e9, X1 = -1e9, Y0 = 1e9, Y1 = -1e9;
  for (const f of F) for (const q of f.v || f.line) { const p = q[2] < floor ? [q[0], q[1], floor] : q; X0 = Math.min(X0, sx(p)); X1 = Math.max(X1, sx(p)); Y0 = Math.min(Y0, sy(p)); Y1 = Math.max(Y1, sy(p)); }
  const px = Math.ceil(-X0) + pad, py = Math.ceil(-Y0) + pad, w = px + Math.ceil(X1) + pad, h = py + Math.ceil(Y1) + pad, N = w * h, cv = () => { const k = new K.Canvas(w, h); k.d = new Uint16Array(N); return k; };
  const buf = () => ({ z: new Float32Array(N).fill(-1e9), who: new Int32Array(N).fill(-1), hi: new Float32Array(N), c: cv() }), B = buf(), W = buf(), own = (p) => ({ f: p[0] * C + p[1] * Sn, p: -p[0] * Sn + p[1] * C });
  const face = (f) => { if (f.nn) return f; const v = f.v; let n = null; for (let i = 0; i + 2 < v.length && !n; i++) { const q = V.cross(V.sub(v[i + 1], v[0]), V.sub(v[i + 2], v[0])); if (V.len(q) > 1e-9) n = V.unit(q); } f.nn = n || [0, 0, -1]; const u = f.uu = V.unit(V.sub(v[1], v[0])), q = f.qq = V.cross(f.nn, u), us = v.map(p => V.dot(V.sub(p, v[0]), u)), vs = v.map(p => V.dot(V.sub(p, v[0]), q)); f.u0 = Math.min(...us); f.v0 = Math.min(...vs); f.U = Math.max(...us) - f.u0; f.W = Math.max(...vs) - f.v0; f.kk = V.dot(f.nn, v[0]); f.tt = f.tone == null ? tone(f.nn) : f.tone; return f; };
  /* where the eye's line through a pixel meets a face */
  const hit = (f, x, y) => { const n = f.nn, X = (x + .5 - px) / PX, r = py - y - .5, Z = (f.kk - n[0] * X - n[1] * r / GY) / (n[2] - n[1] * UZ / GY); return [X, (r - Z * UZ) / GY, Z]; };
  const ask = (f, p) => { const e = V.sub(p, f.v[0]); return Object.assign(own(p), { x: p[0], y: p[1], z: p[2], u: V.dot(e, f.uu) - f.u0, v: V.dot(e, f.qq) - f.v0, U: f.U, V: f.W, n: f.nn, cu: f.cu, cv: f.cv }); };
  const lay = (b, f, id) => {
    if (f.line) { const [a, e] = f.line, n = Math.max(1, Math.ceil(Math.max(Math.abs(sx(e) - sx(a)), Math.abs(sy(e) - sy(a))))), steep = Math.abs(sy(e) - sy(a)) > Math.abs(sx(e) - sx(a)); for (let k = 0; k <= n; k++) { const t = k / n, p = a.map((v, q) => v + (e[q] - v) * t); if (p[2] < floor) continue; const x = Math.floor(px + sx(p)), y = Math.floor(py + sy(p)); for (let g = 0; g < f.w; g++) { const X = x + (steep ? g : 0), Y = y + (steep ? 0 : g); if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const i = Y * w + X, d = deep(p) + .02 + (f.o.lift || 0); if (d <= b.z[i]) continue; b.z[i] = d; b.who[i] = id; b.hi[i] = p[2]; b.c.d[i] = c(f.mat[0], f.mat[1] + (g ? -1 : 0)); } } return; }
    face(f); if (V.dot(f.nn, EYE) <= .015) return; const P = f.v.map(p => [px + sx(p), py + sy(p)]), lo = Math.max(0, Math.floor(Math.min(...P.map(p => p[1])))), hi = Math.min(h - 1, Math.ceil(Math.max(...P.map(p => p[1])))), base = f.mat[1] + f.tt;
    for (let y = lo; y <= hi; y++) { const xs = [], yy = y + .5; for (let i = 0; i < P.length; i++) { const [x1, y1] = P[i], [x2, y2] = P[(i + 1) % P.length]; if ((y1 <= yy) !== (y2 <= yy)) xs.push(x1 + (yy - y1) / (y2 - y1) * (x2 - x1)); } xs.sort((a, e) => a - e); for (let k = 0; k + 1 < xs.length; k += 2) for (let x = Math.max(0, Math.ceil(xs[k] - .5)); x < Math.min(w, xs[k + 1] - .5); x++) {
      const p = hit(f, x, y), i = y * w + x, d = deep(p) + (f.lift || 0); if (p[2] < floor || d <= b.z[i]) continue; let col = c(f.mat[0], base); if (f.tex) { const g = f.tex(ask(f, p)); if (g === false) continue; if (Array.isArray(g)) col = c(g[0], g[1] + (g[2] ? 0 : f.tt)); else if (g) col = c(f.mat[0], base + g); } b.z[i] = d; b.who[i] = id; b.hi[i] = p[2]; b.c.d[i] = col; } } };
  F.forEach((f, i) => { if (i < nDay) lay(B, f, i); }); F.forEach((f, i) => { if (i >= nDay) lay(W, f, i); });
  /* ---- the layers laid over the day */
  const snow = cv(), night = cv(), flash = cv(), front = new Uint8Array(N), below = new Uint8Array(N); let under = 0;
  const pick = (r, q) => { const g = typeof r === 'function' ? r(q) : r; return g ? c(g[0], g[1]) : 0; };
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = y * w + x, f = F[B.who[i]]; if (!f) { if (W.who[i] >= 0) snow.d[i] = W.c.d[i]; continue; } if (B.hi[i] < 0) { below[i] = 1; under++; }
    if (f.line) { if (f.o.ice) snow.d[i] = c('ice', f.o.ice === true ? 4 : f.o.ice); if (f.o.front) front[i] = 1; } else { const p = hit(f, x, y), q = ask(f, p); if (f.snow === undefined) { if (f.nn[2] > .55) snow.d[i] = pick(lies, q); } else if (f.snow) snow.d[i] = pick(f.snow, q); if (f.lit) night.d[i] = pick(f.lit, q); if (f.flash) { flash.d[i] = pick(f.flash, q); if (flash.d[i]) night.d[i] = flash.d[i]; } if (f.front === true || f.front && f.front(q) || f.near && turn(f.near)[1] < -.1 * V.len(f.near)) front[i] = 1; }
    if (W.who[i] >= 0 && W.z[i] > B.z[i]) { snow.d[i] = W.c.d[i]; night.d[i] = flash.d[i] = 0; } }
  /* people: whatever of her lies nearer to the eye than the upright sheet a person stands in */
  for (const k of o.crew || []) { const g = turn([k.at[0], k.at[1], 0]), cx = px + sx(g), cy = py + sy([g[0], g[1], k.at[2]]); k.px = [Math.round(cx) - px, Math.round(cy) - py]; const wide = k.wide || 30, tall = k.tall || 58; for (let y = Math.max(0, Math.round(cy) - tall); y < Math.min(h, Math.round(cy) + 6); y++) for (let x = Math.max(0, Math.round(cx) - wide); x < Math.min(w, Math.round(cx) + wide); x++) { const i = y * w + x; if (B.who[i] < 0) continue; const Z = (py - y - .5 - g[1] * GY) / UZ; if (B.z[i] > deep([0, g[1], Z]) + .12) front[i] = 1; } }
  B.c.clean(2); B.c.clean(2); snow.clean(2); snow.clean(1); night.clean(1); const day = B.c.rgba(), normal = Buffer.alloc(N * 4), height = Buffer.alloc(N * 4), sq = GY / PX, sk = UZ / PX;
  for (let i = 0; i < N; i++) { const a = i * 4, f = F[B.who[i]]; if (!f) { normal[a] = normal[a + 1] = 128; normal[a + 2] = 255; continue; } const [e, n, u] = f.line ? [0, -.94, .34] : f.nn; normal[a] = Math.round((e * .5 + .5) * 255); normal[a + 1] = Math.round(((n * sq + u * sk) * .5 + .5) * 255); normal[a + 2] = Math.round(((-n * sk + u * sq) * .5 + .5) * 255); normal[a + 3] = 255; const t = Math.max(0, Math.min(65535, Math.round((B.hi[i] + 10) * 1000))); height[a] = t >> 8; height[a + 1] = t & 255; height[a + 3] = 255; }
  const fr = Buffer.alloc(N * 4), frS = Buffer.alloc(N * 4), sn = snow.rgba(); for (let i = 0; i < N; i++) if (front[i]) { day.copy(fr, i * 4, i * 4, i * 4 + 4); sn.copy(frS, i * 4, i * 4, i * 4 + 4); }
  let cell = { name, w, h, px, py, day, snow: sn, night: night.rgba(), flash: flash.ink() ? flash.rgba() : null, front: fr, frontSnow: frS, below: under ? below : null, normal, height, at: (q) => { const p = turn(q); return [Math.round(sx(p)), Math.round(sy(p))]; } };
  return trim(cell); }
/* empty margins off, all layers alike; two pixels stay */
function trim(q) { let a = q.w, b = q.h, e = -1, g = -1; for (let y = 0; y < q.h; y++) for (let x = 0; x < q.w; x++) { const i = (y * q.w + x) * 4 + 3; if (q.day[i] || q.snow && q.snow[i]) { if (x < a) a = x; if (x > e) e = x; if (y < b) b = y; if (y > g) g = y; } } a = Math.max(0, a - 2); b = Math.max(0, b - 2); const w = Math.min(q.w, e + 3) - a, h = Math.min(q.h, g + 3) - b; for (const k of ['day', 'snow', 'night', 'flash', 'front', 'frontSnow', 'normal', 'height']) if (q[k]) { const o = Buffer.alloc(w * h * 4); for (let y = 0; y < h; y++) q[k].copy(o, y * w * 4, ((y + b) * q.w + a) * 4, ((y + b) * q.w + a + w) * 4); q[k] = o; } if (q.below) { const o = new Uint8Array(w * h); for (let y = 0; y < h; y++) o.set(q.below.subarray((y + b) * q.w + a, (y + b) * q.w + a + w), y * w); q.below = o; } q.w = w; q.h = h; q.px -= a; q.py -= b; return q; }

/* ---- block letters, in metres on a plate: is there paint at (u, v) of a letter w wide, h high, t thick? */
const WIDE = { I: .3 };
function glyph(ch, u, v, w, h, t) { if (u < 0 || v < 0 || u > w || v > h) return false; const k = t * .62, tv = t * 1.12; switch (ch) {
  case 'L': return u < t || v < tv; case 'I': return true; case 'H': return u < t || u > w - t || Math.abs(v - h / 2) < tv / 2; case 'T': return v > h - tv || Math.abs(u - w / 2) < t / 2;
  case 'G': { if (u + v < k || w - u + v < k || u + h - v < k || w - u + h - v < k) return false; const ring = u < t || v < tv || v > h - tv || u > w - t; if (u > w - t && v > h * .5 && v < h * .7) return false; return ring || u > w * .52 && v > h * .5 - tv && v < h * .5; } } return false; }
/* a word: [{ ch, at, w }], the first letter's left edge at 0 */
function word(s, w, t, gap) { let x = 0; const out = []; for (const ch of s) { const k = ch === 'I' ? t : w; out.push({ ch, at: x, w: k }); x += k + gap; } out.wide = x - gap; return out; }
const wordAt = (W, u, v, h, t) => { for (const l of W) if (u >= l.at && u <= l.at + l.w) return glyph(l.ch, u - l.at, v, l.w, h, t); return false; };

/* ---- a small open boat: L long, B wide, D deep amidships, its keel's middle at `at`, its bow along +f, turned by `yaw`. o: { sharp, out, trim, inside, cover, oars, name } */
function boat(m, at, yaw, L, B, D, o = {}) { const n = 14, wet = o.wet, P = (i, s, k) => { const t = i / n, e = 2 * t - 1, full = o.sharp ? Math.pow(Math.max(0, 1 - Math.pow(Math.abs(e), 2.3)), .8) : Math.pow(Math.max(0, 1 - Math.pow(Math.abs(e - .06) / (e > .06 ? .94 : 1.12), 2.5)), .85), stern = o.sharp ? 0 : Math.max(0, 1 - t * 6) * .16, g = B / 2 * Math.max(full, stern), low = k === 0 ? (o.sharp ? .3 : .5) : k === 1 ? (o.sharp ? .86 : .8) : 1, z = k === 0 ? D * (.1 * e * e) : k === 1 ? D * (.5 + .16 * e * e) : D * (1 + .32 * e * e), over = (k === 0 ? 1 - .1 * L / 5 * (1.1 + (e > 0 ? .3 : 0)) : k === 1 ? .955 : 1); return [e * L / 2 * over, s * g * low, z]; };
  m.move(at, yaw, () => { const skin = (o.out || ['white', 5]), ins = o.inside || ['ochre', 3], G = o.trim || ['brine', 3], T = 'tex' in o ? o.tex : (q) => q.v < 0 ? 0 : undefined;
    for (const s of [1, -1]) for (let i = 0; i < n; i++) { for (let k = 0; k < 2; k++) { const v = [P(i, s, k), P(i + 1, s, k), P(i + 1, s, k + 1), P(i, s, k + 1)]; m.skin(v, k ? skin : [skin[0], skin[1] - 1], { tex: o.lap ? (q) => q.v > q.V - .06 ? -1 : undefined : undefined, snow: false, front: o.front }, [0, s, k ? .2 : -.4]); const j = v.map(([x, y, z]) => [x * .97, y * .9, Math.max(z, .1)]); m.skin(j, ins, { snow: k ? false : undefined, front: o.front }, [0, -s, .5]); }
      const a = P(i, s, 2), b = P(i + 1, s, 2), out = .05, w = .1; m.skin([[a[0], a[1] + s * out, a[2]], [b[0], b[1] + s * out, b[2]], [b[0], b[1] - s * w * .6, b[2]], [a[0], a[1] - s * w * .6, a[2]]], [G[0], G[1] + 0], { front: o.front, lift: .01 }, [0, 0, 1]); m.skin([[a[0], a[1] + s * out, a[2]], [b[0], b[1] + s * out, b[2]], [b[0], b[1] + s * out, b[2] - .09], [a[0], a[1] + s * out, a[2] - .09]], G, { front: o.front, snow: false, lift: .01 }, [0, s, 0]); }
    if (!o.sharp) { const a = [0, 1, 2].map(k => P(0, 1, k)), b = [0, 1, 2].map(k => P(0, -1, k)); m.skin([a[0], a[1], a[2], b[2], b[1], b[0]], skin, { snow: false, front: o.front }, [-1, 0, 0]); }
    for (let i = 1; i < n - 1; i++) { const f = (j, s) => { const q = P(j, s, 0); return [q[0], q[1] * .95, .1]; }; m.skin([f(i, 1), f(i + 1, 1), f(i + 1, -1), f(i, -1)], [ins[0], ins[1] - 1], { front: o.front, tex: (q) => Math.floor(q.p / .26) % 2 ? -1 : 0 }, [0, 0, 1]); }
    if (o.cover) { const top = (i) => { const e = 2 * i / n - 1; return [P(i, 1, 2)[0], 0, D * (1.42 + .2 * e * e) * (Math.abs(e) > .95 ? .93 : 1)]; }; for (const s of [1, -1]) for (let i = 0; i < n; i++) { const e = (j) => { const q = P(j, s, 2); return [q[0], q[1] + s * .07, q[2] - .1]; }; m.skin([e(i), e(i + 1), top(i + 1), top(i)], o.cover, { front: o.front, lift: .02, tex: (q) => (i % 3 === 1 && q.u < .07) ? -1 : undefined }, [0, s * .4, 1]); } }
    else { for (const t of [.27, .5, .72]) { const i = Math.round(t * n), q = P(i, 1, 1); m.box([q[0], 0, D * .52], [.24, q[1] * 1.86, .05], [ins[0], ins[1] + 1], { front: o.front }); } if (o.oars) for (const s of [.16, -.2]) m.rod([-L * .36, s * 1.3, D * .72], [L * .33, s, D * .78], .045, ['wood', 6], { front: o.front }); } }); return m; }

module.exports = { ship, Ship, draw, trim, patch, ramp, word, wordAt, glyph, boat, S, A, V, EYE, SUN, tone };
