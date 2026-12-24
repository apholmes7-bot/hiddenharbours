'use strict';
/* Hull half of harbour.cjs: runs a fleet hull rig UNEDITED on disk, patches its source text in memory only, and
   returns the rig's own picture plus a G-buffer, a waterline mask, a dusk exposure and lamp masks.

   In-memory patch (every fleet hull shares one rasteriser: `if(deff<zbuf[i]){`):
     · the paint loop also draws `__HG.extra` faces (lamp fittings, deck cargo) with the hull's own shader and z-buffer
     · every winning pixel reports its face and depth to `__HG`
     · BAYER thresholds become 0.5 (no dither), which is what the rigs' own dith:0 / flat:true does
   Nothing else in the rig changes; with extra=[] and a dith-0 rig the picture is byte-identical to the rig's own. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const RIGS = path.resolve(__dirname, '../..'), ROOT = path.resolve(RIGS, '../../..');
const WG = require(path.join(RIGS, 'nmc-warm-glass/warmGlass.cjs'));
const DEG = Math.PI / 180, SE = Math.sin(40 * DEG), CE = Math.cos(40 * DEG), S = 32;
const h2r = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
const clamp = (v, a, b) => v < a ? a : v > b ? b : v;
const readRig = (f) => fs.readFileSync(path.isAbsolute(f) ? f : path.join(RIGS, f), 'utf8').replace(/^\uFEFF/, '');

function patch(src, name) {
  /* New Scotland: the ships of cargo-fleet-1 have a painter of their own; the same three taps are set into it, in memory only */
  if (src.includes('for(const [faces,push,front] of lists) for(const f of faces){')) return src.replace('for(const [faces,push,front] of lists) for(const f of faces){', 'for(const [faces,push,front] of lists) for(const f of (globalThis.__HG?globalThis.__HG.with(faces):faces)){').replace('m=M[f.mat], i=', 'm=f.__M||M[f.mat], i=').replace('db=(f.db||0)+push;', 'db=(f.db||0)+push; if(globalThis.__HG&&f!==globalThis.__HG.last)globalThis.__HG.see(f,m);').replace('if(d<Z[j]){ Z[j]=d;', 'if(d<Z[j]){ if(globalThis.__HG)globalThis.__HG.hit(j,d,f); Z[j]=d;');
  const re = /if\s*\(\s*deff\s*<\s*zbuf\[i\]\s*\)\s*\{/g; let m, out = '', at = 0, n = 0;
  while ((m = re.exec(src))) {
    let seg = src.slice(at, m.index);
    const loop = [...seg.matchAll(/for\s*\(\s*const f of faces\s*\)/g)].pop(); if (!loop) throw new Error(name + ': no paint loop');
    let head = seg.slice(0, loop.index), body = seg.slice(loop.index);
    body = body.replace(/for\s*\(\s*const f of faces\s*\)/, 'for(const f of (globalThis.__HG?globalThis.__HG.with(faces):faces))').replace(/MATS\[f\.mat\]/g, '(f.__M||MATS[f.mat])');
    out += head + body + 'if(globalThis.__HG&&f!==globalThis.__HG.last)globalThis.__HG.see(f,M); if(deff<zbuf[i]){ if(globalThis.__HG)globalThis.__HG.hit(i,deff,f);';
    at = m.index + m[0].length; n++;
  }
  if (!n) throw new Error(name + ': no fleet rasteriser found');
  return (out + src.slice(at)).replace(/BAYER\[x\s*&\s*3\]\[y\s*&\s*3\]/g, '(globalThis.__HG?0.5:$&)');
}
/* The gas tanker is authored at 16 px to the metre, half the fleet's scale. Her mesh is in metres, so she is drawn here at 32 by changing
   the two constants her projection reads, in memory only. */
const RESCALE = { 'tankerIsoRig.js': (s) => { const t = s.replace('const PX = 16, S = 16;', 'const PX = 32, S = 32;').replace('const W = 1920, H = 1600, cx = 960, cy = 880;', 'const W = 3840, H = 3200, cx = 1920, cy = 1760;').replace("tubeF([0,53.4,1.7],[0,57.2,1.7],1.05,'boot',-0.2);", "tubeF([0,53.4,0.9],[0,55.6,0.9],1.0,'boot',-0.2);").replace("G:['110',", "G:['111',"); if (t === s) throw new Error('tankerIsoRig.js: its scale constants have moved'); return t; } };
const CTX = new Map();
function hullCtx(file) { let c = CTX.get(file); if (c) return c; let src = readRig(file); if (RESCALE[file]) src = RESCALE[file](src); c = vm.createContext({ console }); vm.runInContext(patch(src, file), c, { filename: path.basename(file) }); CTX.set(file, c); return c; }

let _kit = null;   // the light law and the lamp bodies
function kit() { if (_kit) return _kit; const c = vm.createContext({ console });
  for (const f of ['nmc-set-pieces-kit/lib/weatherSky.js', 'nmc-set-pieces-kit/lib/coastalPass.js', 'deck-loop-kit/Art/isoSolid.js', 'boat-lamp-kit/boatLampRig.js']) vm.runInContext(readRig(f), c, { filename: f });
  _kit = c; return c; }
const skies = () => { const W = kit().WeatherSky; return { day: W.at({ time: 14, cloud: .1, wind: .3 }), dusk: W.at({ time: 20.75, cloud: .18, wind: .3 }) }; };

// ---- the hull data in the game's assets (read only): lamp table, flush mounts, work lights, resting draft
const asset = (n) => fs.readFileSync(path.join(ROOT, 'Assets/_Project', n), 'utf8').replace(/\r\n/g, '\n');
const V3 = (s) => { const m = s.match(/x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)/); return [+m[1], +m[2], +m[3]]; };
function hullData(assetName) { if (!assetName) return null; const t = asset('Data/Boats/HullMeshes/' + assetName + 'HullMesh.asset'), id = t.match(/\n  Id: (\S+)/)[1], draft = +t.match(/RestingDraftMeters: ([\d.]+)/)[1];
  const L = (t.match(/\n  Lamps:\n([\s\S]*?)\n  [A-Z]/) || [, ''])[1], lamps = [...L.matchAll(/Kind: (\d+)\n\s+RigLocalMetres: \{(.*?)\}/g)].map(m => ({ kind: +m[1], p: V3(m[2]) }));
  const f = asset('Resources/BoatLampFittings.asset'), mounts = [];
  for (const m of f.matchAll(/- HullId: (\S+)\n    Row: (\d+)\n    Mount: (\d+)\n    SurfaceMetres: \{(.*?)\}\n    NormalMetres: \{(.*?)\}\n    LensMetres: \{(.*?)\}/g)) if (m[1] === id) mounts.push({ row: +m[2], mount: +m[3], n: V3(m[5]), lens: V3(m[6]) });
  const work = []; for (const m of f.matchAll(/- HullId: (\S+)\n    Kind: (\d+)\n    MountMetres: \{(.*?)\}\n    LensMetres: \{(.*?)\}/g)) if (m[1] === id) work.push({ kind: +m[2], mount: V3(m[3]), lens: V3(m[4]) });
  return { id, draft, lamps, mounts, work }; }
const KINDS = ['port', 'starboard', 'stern', 'masthead', 'cabin', 'searchlight', 'anchor'];
const LAMPCOL = { port: WG.MARKER.red, starboard: WG.MARKER.green, stern: WG.MARKER.white, masthead: WG.MARKER.white, searchlight: '#fff0c2', deckLight: '#ffdb9e', lantern: '#ffc77a' };
/* an overlay layer the rigs keep in its own cell (outboards, oars): run it once and keep its faces and paints, so the hull's
   own z-buffer sorts them with the boat instead of a layer order */
function capture(file, call) { const c = hullCtx(file), got = []; c.__HG = { last: null, with: (q) => q, see(f, M) { if (this.last !== f) { this.last = f; got.push(Object.assign({}, f, { __M: Object.assign({}, M, { dith: 0 }) })); } }, hit() {} };
  try { call(c); } finally { c.__HG = null; } return [...new Set(got)]; }
/* the fittings of HullLampFittings.cs: BoatLamp bodies, lens on the lamp's own point; sidelights turned flush onto the
   surface the bake measured; the deck light under the roof's after edge. onBoard = which kinds are lit. */
function fittings(data) { if (!data) return []; const BL = kit().BoatLamp, M = BL.mats(), out = [], done = [];
  const put = (kind, faces, tf, name, lens) => { const id = name; for (const f of faces) out.push({ v: f.v.map(tf), mat: f.mat, b: f.b || 0, db: (f.db || 0) + 0.02, __M: Object.assign({ dith: 0 }, M[f.mat]), __lens: /LENS|RED|GREEN/.test(f.mat) ? id : null, __fit: id, lv: 'lamps' }); done.push({ kind: name, p: lens }); };
  const V = (a) => a, sub = (p) => (q) => [q[0] + p[0], q[1] + p[1], q[2] + p[2]];
  data.lamps.forEach((l, row) => { const k = KINDS[l.kind]; if (k === 'cabin' || k === 'anchor') return;
    if (l.kind <= 1) { const m = data.mounts.find(q => q.row === row);
      if (m) { const L = Math.hypot(...m.n), n = m.n.map(v => v / L), s = l.kind ? 1 : -1, xr = n.map(v => v * s), d = n[1]; let bow = [-d * n[0], 1 - d * n[1], -d * n[2]]; const bl = Math.hypot(...bow); bow = bow.map(v => v / bl);
        const zr = [xr[1] * bow[2] - xr[2] * bow[1], xr[2] * bow[0] - xr[0] * bow[2], xr[0] * bow[1] - xr[1] * bow[0]];
        put(k, BL.faces(l.kind ? 'flushStar' : 'flushPort'), (q) => [0, 1, 2].map(i => m.lens[i] + q[0] * xr[i] + q[1] * bow[i] + q[2] * zr[i]), k, m.lens); }
      else put(k, BL.faces(l.kind ? 'sidelightStar' : 'sidelightPort'), sub(l.p), k, l.p); return; }
    put(k, BL.faces(k === 'searchlight' ? 'searchlight' : 'lantern'), sub(l.p), k, l.p); });
  for (const w of data.work) put('w', BL.faces(['deckLight', 'lantern', 'poleFlood'][w.kind]), sub(w.lens), ['deckLight', 'lantern', 'deckLight'][w.kind], w.lens);
  out.lamps = done; return out; }

function planes(faces) { const ids = new Map(); return faces.map((f, k) => { const v = f.v; let n = [0, 0, 0]; for (let i = 0; i < v.length; i++) { const a = v[i], b = v[(i + 1) % v.length]; n[0] += (a[1] - b[1]) * (a[2] + b[2]); n[1] += (a[2] - b[2]) * (a[0] + b[0]); n[2] += (a[0] - b[0]) * (a[1] + b[1]); }
    const L = Math.hypot(...n) || 1; n = n.map(q => q / L); const d = n[0] * v[0][0] + n[1] * v[0][1] + n[2] * v[0][2], key = n.map(q => Math.round(q * 12)).join() + '|' + Math.round(d * 6) + '|' + f.mat; if (!ids.has(key)) ids.set(key, ids.size); return ids.get(key); }); }
/* spec.patch: a small gap the rig leaves INSIDE the boat (no plate at all: the tug's quarter, where bulwark and transom do not
   meet) would show water through her deck. Gaps up to that many pixels take the deck beside them, one step darker. */
function fillHoles(day, face, faces, mats, dep, Z, W, H, C, spec) { if (!spec.patch) return 0; const N = W * H, out = new Uint8Array(N), q = []; for (let x = 0; x < W; x++) q.push(x, (H - 1) * W + x); for (let y = 0; y < H; y++) q.push(y * W, y * W + W - 1);
  while (q.length) { const i = q.pop(); if (out[i] || day[i * 4 + 3]) continue; out[i] = 1; const x = i % W; if (x) q.push(i - 1); if (x < W - 1) q.push(i + 1); if (i >= W) q.push(i - W); if (i + W < N) q.push(i + W); }
  let n = 0; for (let i = 0; i < N; i++) { if (out[i] || day[i * 4 + 3]) continue; const st = [i], hole = []; out[i] = 1; while (st.length) { const k = st.pop(); hole.push(k); for (const j of [k - 1, k + 1, k - W, k + W]) if (!out[j] && !day[j * 4 + 3]) { out[j] = 1; st.push(j); } }
    if (hole.length > spec.patch) continue; const near = new Map(); for (const k of hole) for (const j of [k - 1, k + 1, k - W, k + W]) if (day[j * 4 + 3] && face[j] >= 0 && faces[face[j]].mat === spec.patchMat) near.set(face[j], (near.get(face[j]) || 0) + 1);
    if (!near.size) continue; const f = [...near].sort((a, b) => b[1] - a[1])[0][0], M = mats[f], at = hole.find(k => 1), ref = [...Array(N).keys()].find(k => face[k] === f && day[k * 4 + 3]); let j = 1; const hex = '#' + [0, 1, 2].map(b => day[ref * 4 + b].toString(16).padStart(2, '0')).join(''), at2 = M.ramp.findIndex(h => h.toLowerCase() === hex); j = Math.max(0, (at2 < 0 ? 2 : at2) - 1); const c = h2r(M.ramp[j]);
    for (const k of hole) { day.set([c[0], c[1], c[2], 255], k * 4); face[k] = f; Z[k] = 99; n++; } }
  return n; }

/* The rigs leave thin gaps in the shell where a plate stands edge on (a punt's transom) or two plates do not meet (the stem, seen from ahead),
   and the water finds its way in. So a patch of under-water pixels on faces that look INTO the boat, with dry boat round most of its edge, is
   her own dry inside. Where it lies between the port and the starboard plates it is the open stem, and each half takes the plate beside it. */
function inward(faces, C) { let B = 0, L = 0; for (const f of faces) for (const p of f.v) { B = Math.max(B, Math.abs(p[0])); L = Math.max(L, Math.abs(p[1])); }
  return faces.map(f => { const v = f.v, n = [0, 0, 0]; let x = 0, y = 0; for (let i = 0; i < v.length; i++) { const a = v[i], b = v[(i + 1) % v.length]; n[0] += (a[1] - b[1]) * (a[2] + b[2]); n[1] += (a[2] - b[2]) * (a[0] + b[0]); n[2] += (a[0] - b[0]) * (a[1] + b[1]); x += a[0] / v.length; y += a[1] / v.length; }
    const q = (n[2] * SE < (n[0] * C.st + n[1] * C.ct) * CE ? -1 : 1) / (Math.hypot(...n) || 1); return n[2] * q > .77 || q * (n[0] * x / B + n[1] * y / L) < -.02; }); }
function dryInside(day, face, faces, below, Z, W, N, C) { const into = inward(faces, C), on = (i) => below[i] && face[i] >= 0 && into[face[i]], dry = (i) => day[i * 4 + 3] && !below[i], seen = new Uint8Array(N), clear = [], fill = [];
  for (let s = 0; s < N; s++) { if (seen[s] || !on(s)) continue; const st = [s], set = []; seen[s] = 1; let d = 0, e = 0; while (st.length) { const i = st.pop(); set.push(i); for (const j of [i - 1, i + 1, i - W, i + W]) if (!on(j)) { e++; if (dry(j)) d++; } else if (!seen[j]) { seen[j] = 1; st.push(j); } }
    if (set.length < 12 || d < e * .6) continue; const has = new Set(set);
    for (const i of set) if (!has.has(i - 1)) { let r = i; while (has.has(r + 1)) r++; const l = i - 1, k = r + 1; if (!dry(l) && !dry(k)) continue; for (let j = i; j <= r; j++) clear.push(j);
      if (dry(l) && dry(k) && face[l] >= 0 && face[k] >= 0 && !into[face[l]] && !into[face[k]]) for (let j = i; j <= r; j++) fill.push([j, j - l <= k - j ? l : k]); } }
  for (const i of clear) below[i] = 0; for (const [i, j] of fill) { day.copyWithin(i * 4, j * 4, j * 4 + 4); face[i] = face[j]; Z[i] = Z[j]; } return clear.length; }

/* THE DUSK. The hull rigs carry one authored day key and no sky. The kits' light (CoastalPass.light, the same law as
   WharfRig2 and NmcSetPieces) is run on the hull's own faces under both skies; what comes back per pixel is only the
   BAND the law puts there. dusk tone = the rig's own ramp, moved by (dusk band - day band), then the dusk sky's grade.
   So the hull keeps its drawing and its flat steps, and drops exactly as far as a relit kit piece does. */
function bands(L, mdl, C, W, H, sky) {
  const enc = Object.assign({}, sky, { kc: '#ffffff', ka: 1, aa: 0, wa: 0, fog: 0, wet: 0, snow: 0 }), fr = L.frame(mdl, C, W, H, {}); fr.flatLight = true;
  const px = L.relight(fr, enc, {}), N = W * H, band = new Int8Array(N), lit = new Uint8Array(N), rim = new Uint8Array(N), dec = new Map();
  for (let j = 0; j < 8; j++) { dec.set(Math.round(255 * j / 7), [j, 1]); dec.set(Math.round(255 * j / 7 * .3), [j, 0]); } dec.set(0, [0, 0]);
  for (let i = 0; i < N; i++) { if (!px[i * 4 + 3]) { band[i] = -100; continue; } const v = px[i * 4], d = dec.get(v); if (d) { band[i] = d[0] - 3; lit[i] = d[1]; } else { rim[i] = 1; band[i] = 1; lit[i] = 1; } }
  return { band, lit, rim, fr }; }

function render(spec) {
  const c = hullCtx(spec.file), api = spec.api(c), W = api.W, H = api.H, cx = api.pivot.x, cy = api.pivot.y, N = W * H;
  const data = hullData(spec.asset), draft = spec.draft != null ? spec.draft : data ? data.draft : api.DWL;
  const fit = spec.fittings === false ? [] : fittings(data), extra = fit.concat(spec.cargo ? spec.cargo() : []).concat(spec.overlay ? capture(spec.overlay.file || spec.file, spec.overlay.call) : []);
  const fids = new Map(), faces = [], mats = [], face = new Int32Array(N).fill(-1), dep = new Float32Array(N).fill(1e9);
  /* spec.nudge(face): a rig's own face moved a little in the depth test, for a plate that shows through another; see harbour.cjs */
  /* spec.back: shell plates on the far side (their outside is turned from the camera) pushed 0.3 m back in the depth test. The
     tug's own render lets that skin through the inside of her bulwark in dark teeth at dirs 1-3; pushed back it only fills gaps. */
  const th0 = spec.dir * Math.PI / 4, away = (f) => { const x = f.v.reduce((q, p) => q + p[0], 0) / f.v.length; return Math.abs(x) > 0.3 && Math.sign(x) * Math.sin(th0) > 0.3; };
  const pushed = (q) => spec.back ? q.map(f => spec.back.includes(f.mat) && away(f) ? Object.assign({}, f, { db: (f.db || 0) - 0.3 }) : f) : q;
  c.__HG = { last: null, with: (fs2) => (spec.nudge ? pushed(fs2).map(spec.nudge) : pushed(fs2)).concat(extra), see(f, M) { this.last = f; if (!fids.has(f)) { fids.set(f, faces.length); faces.push(f); mats.push(M); } }, hit(i, d, f) { face[i] = fids.get(f); dep[i] = d; } };
  let day; try { day = new Uint8ClampedArray(api.render(spec.dir, Object.assign({ outline: false, keyline: false, flat: true }, spec.opts))); } finally { c.__HG = null; }
  const th = spec.dir * Math.PI / 4, C = { ct: Math.cos(th), st: Math.sin(th), se: SE, ce: CE, S, ox: cx, oy: cy };
  // height of every pixel above the keel datum, from the rig's own depth: v = up-screen metres, d = depth along the view
  const Z = new Float32Array(N).fill(-99); for (let i = 0; i < N; i++) if (face[i] >= 0 && day[i * 4 + 3]) { const v = (cy - ((i / W | 0) + .5)) / S, d = dep[i] + (faces[face[i]].db || 0); Z[i] = v * CE - d * SE; }
  // older hulls (Cape Islander, lobster variants, punt, sport skiff, tender) always draw a 1 px ring OUTSIDE the boat: those
  // pixels belong to no face. They are cleared, which is what outline:false does on the newer rigs.
  let ring = 0; for (let i = 0; i < N; i++) if (day[i * 4 + 3] && face[i] < 0) { day[i * 4] = day[i * 4 + 1] = day[i * 4 + 2] = day[i * 4 + 3] = 0; ring++; }
  const holes = fillHoles(day, face, faces, mats, dep, Z, W, H, C, spec);
  // under water = lower than the draft AND open to the sea (reached from outside the picture): a sole or a well below the
  // waterline inside her own planking is dry and stays drawn
  const below = new Uint8Array(N); let nb = 0; { const st = []; const ok = (i) => day[i * 4 + 3] && Z[i] < draft && !below[i];
    const open = new Uint8Array(N), q = []; for (let x = 0; x < W; x++) q.push(x, (H - 1) * W + x); for (let y = 0; y < H; y++) q.push(y * W, y * W + W - 1);
    while (q.length) { const i = q.pop(); if (open[i] || day[i * 4 + 3]) continue; open[i] = 1; const x = i % W, y = i / W | 0; if (x) q.push(i - 1); if (x < W - 1) q.push(i + 1); if (y) q.push(i - W); if (y < H - 1) q.push(i + W); }
    for (let i = 0; i < N; i++) if (ok(i)) { const x = i % W; if ((x && open[i - 1]) || (x < W - 1 && open[i + 1]) || (i >= W && open[i - W]) || (i + W < N && open[i + W])) { below[i] = 1; st.push(i); } }
    while (st.length) { const i = st.pop(), x = i % W; nb++; for (const j of [x ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W]) if (j >= 0 && j < N && ok(j)) { below[j] = 1; st.push(j); } }
    nb -= dryInside(day, face, faces, below, Z, W, N, C); }
  // ---- dusk
  const L = kit().CoastalPass.light, sk = skies(), enc = { x: { ramp: Array(8).fill('#000000') } }, mdl = L.model(faces.map(f => ({ v: f.v, mat: 'x', b: 0, db: f.db || 0 })), enc);
  const bd = bands(L, mdl, C, W, H, sk.day), bn = bands(L, mdl, C, W, H, sk.dusk), dusk = new Uint8ClampedArray(N * 4), tones = new Map(), where = new Map(), sky = sk.dusk;
  for (const M of mats) M.ramp.forEach((h, j) => { if (!where.has(h.toLowerCase())) where.set(h.toLowerCase(), [M.ramp, j]); });
  const kc = h2r(sky.kc), ac = h2r(sky.ac), wc = h2r(sky.wash);
  const tone = (ramp, j, lit, rim) => { const key = ramp.join() + j + lit + rim; let t = tones.get(key); if (t) return t; const n = ramp.length, r = h2r(ramp[j]), top = h2r(ramp[n - 1]); if (rim) for (let k = 0; k < 3; k++) r[k] = top[k] + (kc[k] - top[k]) * .55;
    const u = n <= 3 && !rim ? (j + 1.5) / (n + 1) : (rim ? n - 1 : j) / Math.max(1, n - 1), ta = sky.aa * (1 - u) * (1 - sky.amb * .35), tk = sky.ka * u * (lit ? 1 : .3); for (let k = 0; k < 3; k++) { r[k] += (ac[k] - r[k]) * ta; r[k] += (kc[k] - r[k]) * tk; r[k] += (wc[k] - r[k]) * sky.wa; } t = r.map(v => clamp(Math.round(v), 0, 255)); tones.set(key, t); return t; };
  /* one tone step per flat: the light's per-pixel sky occlusion draws islands on a hull's big plain panels, so the band drop
     and the lit flag are voted over each plane (same normal, same offset, same paint) - the hull's own flat stepped tones */
  const plane = planes(faces), vote = new Map(); for (let i = 0; i < N; i++) if (day[i * 4 + 3] && bd.band[i] > -100 && bn.band[i] > -100) { const p = plane[face[i]]; let v = vote.get(p); if (!v) vote.set(p, v = { d: [0, 0, 0], l: 0, n: 0 }); v.d[-clamp(bn.band[i] - bd.band[i], -2, 0)]++; v.l += bn.lit[i]; v.n++; }
  for (const v of vote.values()) { v.dl = -v.d.indexOf(Math.max(...v.d)); v.lit = v.l * 2 > v.n ? 1 : 0; }
  let drop = 0, dropN = 0, strays = 0;
  for (let i = 0; i < N; i++) { const o = i * 4; if (!day[o + 3]) continue; const hex = '#' + [0, 1, 2].map(k => day[o + k].toString(16).padStart(2, '0')).join(''), M = face[i] >= 0 ? mats[face[i]] : null;
    let ramp = null, j = M ? M.ramp.findIndex(h => h.toLowerCase() === hex) : -1; if (j >= 0) ramp = M.ramp; else { const w = where.get(hex); if (w) [ramp, j] = w; else { strays++; ramp = [hex]; j = 0; } }
    let dl = 0, lit = 0, rim = 0; if (bd.band[i] > -100) { const v = vote.get(plane[face[i]]); dl = v.dl; lit = v.lit; rim = spec.rim ? bn.rim[i] : 0; } else dl = -1;
    drop += dl; dropN++;
    if (ramp.length <= 3) dl = Math.max(dl, -1);   // the fleet cargo's three-step ramps start two steps up from a hull's darkest
    const t = tone(ramp, clamp(j + dl, 0, ramp.length - 1), lit, rim); dusk[o] = t[0]; dusk[o + 1] = t[1]; dusk[o + 2] = t[2]; dusk[o + 3] = 255; }
  // ---- glow: lenses the fittings draw, and wheelhouse glass by the warm-glass rule
  const glow = new Uint8ClampedArray(N * 4), litSet = spec.lit || {}, seen = {}; let any = false;
  if (litSet.glass) { const mask = new Uint8Array(N), g = litSet.glass; for (let i = 0; i < N; i++) if (day[i * 4 + 3] && face[i] >= 0 && !below[i]) { const f = faces[face[i]]; if (/^gla/i.test(f.mat || '') && (g === true || g(f, Z[i]))) mask[i] = 1; }
    const w = WG.fromMask(spec.name, W, H, mask); for (let i = 0; i < N * 4; i += 4) if (w.rgba[i + 3]) { glow.set(w.rgba.subarray(i, i + 4), i); any = true; } }
  for (let i = 0; i < N; i++) if (day[i * 4 + 3] && face[i] >= 0) { const k = faces[face[i]].__lens; if (!k) continue; seen[k] = (seen[k] || 0) + 1; if (litSet.lamps && litSet.lamps.includes(k)) { const col = h2r(LAMPCOL[k] || '#ffffff'); glow.set([col[0], col[1], col[2], 255], i * 4); any = true; } }
  const lamps = (fit.lamps || []).map(l => { const xr = l.p[0] * C.ct - l.p[1] * C.st, yr = l.p[0] * C.st + l.p[1] * C.ct; return { kind: l.kind, x: Math.round(cx + xr * S), y: Math.round(cy - (yr * SE + l.p[2] * CE) * S), lit: !!(litSet.lamps && litSet.lamps.includes(l.kind)), px: seen[l.kind] || 0, colour: LAMPCOL[l.kind] }; });
  // ---- trim to the drawn pixels, pivot kept on the keel datum's projection, then moved to the WATER plane
  return { W, H, cx, cy, day, dusk, glow: any ? glow : null, below, Z, face, faces, mdl, C, draft, lamps, api, data, sk, stats: { nb, ring, holes, strays, meanBandDrop: +(drop / Math.max(1, dropN)).toFixed(2), mismatch: 0 } };
}
module.exports = { render, capture, kit, skies, fittings, hullData, hullCtx, readRig, RIGS, ROOT, SE, CE, S, WG, h2r, clamp, KINDS, LAMPCOL };
