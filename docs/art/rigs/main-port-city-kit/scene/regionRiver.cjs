'use strict';
/* River life for the region round Finnigan's Landing: what grows, stands, floats and is moored along the three tidal rivers.
   node regionRiver.cjs <outDir> [names...]      require('./regionRiver.cjs').list() / .make(name)
   Every piece is a rig of the repository, called and not copied:
     plants-shore-6 (salt marsh, eelgrass, wrack), coast-11 (bank rocks), heronIsoRig, oysterSkiffIsoRig, leaseScowIsoRig, musselBoatIsoRig,
     paddleCraftIsoRig (through harbourHull.cjs, as every boat here), nmc-street-and-shore-pieces-kit and nmc-shore-kit (boats hauled out),
     pot-float-kit (lease marks), nmc-set-pieces-kit creekDock and wharfRig2 (landings), carry-shellfish-kit (beds), wharf decor (gear).
   New here: the lease lines (the mussel boat's own floats set out in a row), the docks' lengths and the laying of their boards, the drums
   under the float's edge, and the slipway's side walls.
   On the water the pivot is at the drawn waterline and `below` marks what is under it. The river stands 2.3 m under the bank's top. */
const fs = require('fs'), path = require('path'), vm = require('vm'), cp = require('child_process');
const { RIGS, trim, write } = require('./cells.cjs'), L = require('./life.cjs'), HB = require('./harbour.cjs'), { ctx: wharfCtx } = require('./harbourWharf.cjs');
const { DECK, TIDE, RANGE, H: HULL } = HB, SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180), S = 32, Q = SE;
const lazy = (f) => { let v, d; return () => { if (!d) { v = f(); d = 1; } return v; }; };
const read = (f) => fs.readFileSync(path.join(RIGS, f), 'utf8').replace(/^\uFEFF/, ''), rig = (files, glob, patch) => lazy(() => { const c = vm.createContext({ console }); for (const f of files) vm.runInContext(patch ? patch(read(f)) : read(f), c, { filename: f }); return c[glob]; });
const VERS = {}, version = (f) => { if (VERS[f] === undefined) { try { VERS[f] = cp.execFileSync('git', ['-C', RIGS, 'log', '-1', '--format=%h %as', '--', f], { encoding: 'utf8' }).trim(); } catch (e) { VERS[f] = null; } } return VERS[f]; };
const hard = (p) => { for (let i = 3; i < p.length; i += 4) if (p[i] < 128) p[i - 3] = p[i - 2] = p[i - 1] = p[i] = 0; else p[i] = 255; return p; }, r2 = (v) => +v.toFixed(2);

/* the dusk sky with its last level sun taken off, as harbour.cjs has it: on thin rails and boards that sun leaves only stray orange points */
const late = lazy(() => { const k = HULL.skies().dusk; return Object.assign({}, k, { sunV: [k.sunV[0], k.sunV[1], 0] }); });

/* ---- a cell: trimmed to its ink, the under-water mask with it */
function fit(c) { const { w, px, py, below } = c, t = trim(Object.assign({ glow: null, shadow: null, lamps: [] }, c)); if (below) { const x0 = px - t.px, y0 = py - t.py; t.below = new Uint8Array(t.w * t.h); for (let y = 0; y < t.h; y++) for (let x = 0; x < t.w; x++) t.below[y * t.w + x] = below[(y + y0) * w + x + x0]; } else t.below = null; return t; }
/* a kit's shade levels as a mask cut to its ink; `keep(dx, dy)`, in pixels from the pivot, says where it may fall */
function mask(s, px, py, o = {}) { const { w, h } = s, a = s.lv || s.a || s.mask; let on = new Uint8Array(w * h), x0 = w, x1 = -1, y0 = h, y1 = -1; for (let i = 0; i < a.length; i++) if (a[i] >= (o.least || 2) && (!o.keep || o.keep(i % w - px, (i / w | 0) - py))) on[i] = 1;
  /* loose dots along the edge of a cast shade are taken off and pin holes closed */
  if (o.even) for (let k = 0; k < 2; k++) { const b = on.slice(); for (let y = 1; y < h - 1; y++) for (let x = 1; x < w - 1; x++) { const i = y * w + x, n = b[i - 1] + b[i + 1] + b[i - w] + b[i + w] + b[i - w - 1] + b[i - w + 1] + b[i + w - 1] + b[i + w + 1]; if (b[i] ? n < 3 : n > 5) on[i] = b[i] ^ 1; } }
  /* slits of light under `close` rows high, between one timber's shade and the next, are shut */
  if (o.close) for (let x = 0; x < w; x++) for (let y = 0, n = 99; y < h; y++) if (on[y * w + x]) { if (n && n < o.close) for (let k = 1; k <= n; k++) on[(y - k) * w + x] = 1; n = 0; } else n++;
  /* specks of shade that touch nothing, under `dust` pixels, are taken off */
  if (o.dust) { const seen = new Uint8Array(w * h); for (let i = 0; i < on.length; i++) { if (!on[i] || seen[i]) continue; const g = [i]; seen[i] = 1; for (let k = 0; k < g.length; k++) { const x = g[k] % w, y = g[k] / w | 0; for (let v = Math.max(0, y - 1); v <= Math.min(h - 1, y + 1); v++) for (let u = Math.max(0, x - 1); u <= Math.min(w - 1, x + 1); u++) { const j = v * w + u; if (on[j] && !seen[j]) { seen[j] = 1; g.push(j); } } } if (g.length < o.dust) for (const j of g) on[j] = 0; } }
  for (let i = 0; i < a.length; i++) if (on[i]) { const x = i % w, y = i / w | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  if (x1 < 0) return null; const W = x1 - x0 + 1, Hh = y1 - y0 + 1, m = new Uint8Array(W * Hh); for (let y = 0; y < Hh; y++) for (let x = 0; x < W; x++) m[y * W + x] = on[(y + y0) * w + x + x0] ? 255 : 0; return { w: W, h: Hh, px: px - x0, py: py - y0, mask: m }; }

/* only what stands over the water throws a shade on it: a model's faces cut at the height z. (Left whole, the thin parts under water,
   legs and braces and a rung, draw shade on the sunny side as well.) */
const over = (faces, z) => faces.map(f => { const v = []; f.v.forEach((a, i) => { const b = f.v[(i + 1) % f.v.length], A = a[2] >= z, B = b[2] >= z; if (A) v.push(a); if (A !== B) { const t = (z - a[2]) / (b[2] - a[2]); v.push([a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, z]); } }); return Object.assign({}, f, { v }); }).filter(f => f.v.length > 2), dryModel = (m, z) => Object.assign({}, m, { faces: over(m.faces, z), ao: null, sun: new Map() });
/* what is one flat by day stays one flat at dusk: a small patch of another evening tone inside it (the last level sun between two reels) goes back */
function settle(day, dusk, w, h) { const col = (p, i) => p[i * 4] << 16 | p[i * 4 + 1] << 8 | p[i * 4 + 2], seen = new Uint8Array(w * h); for (let s = 0; s < w * h; s++) { if (seen[s] || !day[s * 4 + 3]) continue; const c = col(day, s), g = [s], n = new Map(); seen[s] = 1; for (let k = 0; k < g.length; k++) { const i = g[k], e = col(dusk, i); n.set(e, (n.get(e) || 0) + 1); for (const j of [i % w ? i - 1 : -1, i % w < w - 1 ? i + 1 : -1, i - w, i + w]) if (j >= 0 && j < w * h && !seen[j] && day[j * 4 + 3] && col(day, j) === c) { seen[j] = 1; g.push(j); } }
    if (n.size < 2) continue; const [t] = [...n].sort((a, b) => b[1] - a[1])[0]; for (const i of g) if (n.get(col(dusk, i)) < g.length * .25) { dusk[i * 4] = t >> 16; dusk[i * 4 + 1] = t >> 8 & 255; dusk[i * 4 + 2] = t & 255; } } return dusk; }

/* ============================ WHAT GROWS: shore plant rig 6 ================================================================== */
const PLANT = 'plants-shore-6/shorePlantRig6.js', PL = rig(['weatherSky.js', PLANT], 'ShorePlantRig6');
const plantCell = (fr, o) => { const P = PL(), pv = fr.mdl.pivot, s = o.flat ? null : P.castShadow(fr, L.DAY()); return { w: fr.v.w, h: fr.v.h, px: pv.x, py: pv.y, day: hard(new Uint8ClampedArray(P.relight(fr, L.DAY()))), dusk: hard(new Uint8ClampedArray(P.relight(fr, L.DUSK()))), shadow: s && s.w ? mask(s, pv.x - s.x0, pv.y - s.y0, { dust: 9 }) : null, rig: PLANT, version: 'rig 6', metres: { W: r2(fr.v.w / S), D: r2(fr.v.w / S * .6), H: r2(fr.mdl.hmax / S) } }; };
const grow = (key, variant) => () => plantCell(PL().frame(key, { variant, season: 'summer', stage: 'mature', water: 0 }), {});
/* weed wholly under water keeps its own colour in the rig, and the water over it does the rest. The scene's water is a picture, so that is
   done here: every tone goes most of the way to the river's own colour (the flat of the scene's sea at the two hours) */
const RIVER = { day: [76, 115, 115], dusk: [64, 90, 101] };       // the shallows, where the grass grows
const sunk = (p, w, k) => { for (let i = 0; i < p.length; i += 4) if (p[i + 3]) for (let c = 0; c < 3; c++) p[i + c] = Math.round(p[i + c] * (1 - k) * .8 + w[c] * k); return p; };
const eelgrass = (variant) => () => { const c = plantCell(PL().frame('Eelgrass.bed5', { variant, season: 'summer', stage: 'mature', water: 1 }), { flat: true }); sunk(c.day, RIVER.day, .74); sunk(c.dusk, RIVER.dusk, .74); return c; };
const wrack = (i) => () => plantCell(PL().loose('line', i, { variant: 0, season: 'summer' }), { flat: true });

/* ============================ ROCKS OF THE BANK: coast rig 11 ================================================================= */
/* the shade is the rock's own: every visible point of it, at the height the kit gives it, thrown along the day's sun to the ground */
const COAST = lazy(() => require(path.join(RIGS, 'coast-11/coastRig11.js')));
const foot = (p, w, h) => { let i = w * h - 1; while (!p[i * 4 + 3]) i--; return (i / w | 0) + 1; };
const rock = (form, variant, tide) => () => { const b = COAST().rock(form, { variant, stone: 'sandstone', tide }), g = globalThis.PxRockIso2.build(form, { variant, stone: 'sandstone', tide }).geo, day = hard(new Uint8ClampedArray(b.albedo)), px = Math.round(b.pivot[0]), py = Math.min(Math.round(b.pivot[1]), foot(day, b.w, b.h)), sun = L.DAY().sunW, kx = -sun[0] / sun[2], ky = -sun[1] / sun[2] * SE, pad = 60, w = b.w + 2 * pad, h = b.h + 2 * pad, lv = new Uint8Array(w * h);
  for (let y = 0; y < b.h; y++) for (let x = 0; x < b.w; x++) { const i = y * b.w + x; if (!day[i * 4 + 3]) continue; const z = Math.max(0, g.wz[i]), n = Math.max(1, Math.ceil(z * Math.max(kx, ky) * 1.5)); for (let k = 0; k <= n; k++) { const X = Math.round(x + kx * z * k / n) + pad, Y = Math.round(y + CE * z + ky * z * k / n) + pad; if (X >= 0 && Y >= 0 && X < w && Y < h) lv[Y * w + X] = 3; } }
  let top = 0, x0 = b.w, x1 = 0, y0 = b.h, y1 = 0; for (let i = 0; i < g.wz.length; i++) if (day[i * 4 + 3]) { const x = i % b.w, y = i / b.w | 0; top = Math.max(top, g.wz[i]); x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
  return { w: b.w, h: b.h, px, py, day, dusk: L.duskMap(day), shadow: mask({ w, h, lv }, px + pad, py + pad), rig: 'coast-11/rocks11.js', version: 11, metres: { W: r2((x1 - x0 + 1) / S), D: r2(Math.max(.4, ((y1 - y0 + 1) - top * CE) / S / SE)), H: r2(top / S) } }; };

/* ============================ HERONS ========================================================================================== */
/* turns clockwise (2 east, 6 west). Its ordered dither is held at the half step, which is the flat-tone switch the other birds ship */
const HERON = rig(['heronIsoRig.js'], 'HeronIso', (s) => s.replace(/BAYER\[x&3\]\[y&3\]/g, '0.5').replace('root.HeronIso = {', 'root.HeronIso = { __faces: facesOf,'));
const heron = (anim, frame, dir, wade) => () => { const A = HERON(), o = { anim, frame }, px = (z) => new Uint8ClampedArray(A.render(dir, Object.assign({ waterZ: z }, o))), raw = px(null), W = A.BODY.wade, below = wade ? new Uint8Array(A.W * A.H) : null; if (wade) { const wet = px(W); for (let i = 0; i < below.length; i++) if (raw[i * 4 + 3] && (wet[i * 4 + 3] !== 255 || wet[i * 4] !== raw[i * 4] || wet[i * 4 + 1] !== raw[i * 4 + 1])) below[i] = 1; }
  const day = hard(raw), air = anim === 'fly' || anim === 'glide', up = wade ? W : 0, faces = A.__faces(A.resolve(o)).F.map(f => ({ v: f.v.map(p => [p[0], p[1], p[2] - up]) }));
  return { w: A.W, h: A.H, px: A.pivot.x, py: A.pivot.y - Math.round(up * CE * S), day, dusk: L.duskMap(day), below, shadow: air ? null : L.meshShadow(faces, (8 - dir) % 8), alt: air ? A.MOTION[anim].alt : undefined, rig: 'heronIsoRig.js', version: version('heronIsoRig.js'), metres: air ? { W: A.BODY.wingspan_m, L: A.BODY.length_m } : { W: .4, L: A.BODY.length_m, H: A.BODY.stands_m } }; };

/* ============================ BOATS AFLOAT, as harbour.cjs has them ============================================================ */
const BOW = ['N', 'NW', 'W', 'SW', 'S', 'SE', 'E', 'NE'];
const BOATS = {
  oysterskiff: { file: 'oysterSkiffIsoRig.js', g: 'OysterSkiffIso', asset: 'OysterSkiffIso', m: [5.5, 2] }, leasescow: { file: 'leaseScowIsoRig.js', g: 'LeaseScowIso', asset: 'LeaseScowIso', m: [8, 3] },
  musselboat: { file: 'musselBoatIsoRig.js', g: 'MusselBoatIso', draft: .45, m: [10.5, 4.5], glass: true }, canoe: { file: 'paddleCraftIsoRig.js', g: 'PaddleCraftIso', api: (c) => c.PaddleCraftIso.byId('canoe'), asset: 'CanoeIso', m: [4.9, .9] } };
/* a deck is one evening tone, whichever way she lies: of the tones that one day colour takes on level planks, the darkest that has an eighth of them */
function decks(q) { const { day, dusk } = q, N = q.W * q.H, col = (p, i) => p[i * 4] << 16 | p[i * 4 + 1] << 8 | p[i * 4 + 2], lum = (c) => (c >> 16) + (c >> 8 & 255) + (c & 255), level = q.faces.map(f => { const [a, b, c] = f.v, u = b.map((v, k) => v - a[k]), t = c.map((v, k) => v - a[k]), n = [u[1] * t[2] - u[2] * t[1], u[2] * t[0] - u[0] * t[2], u[0] * t[1] - u[1] * t[0]]; return Math.abs(n[2]) > .95 * Math.hypot(...n); }), by = new Map(), on = (i) => day[i * 4 + 3] && q.face[i] >= 0 && level[q.face[i]];
  for (let i = 0; i < N; i++) if (on(i)) { const c = col(day, i), e = col(dusk, i); let m = by.get(c); if (!m) by.set(c, m = new Map()); m.set(e, (m.get(e) || 0) + 1); }
  for (const m of by.values()) { const n = [...m.values()].reduce((a, b) => a + b, 0); m.to = [...m].filter(t => t[1] >= n / 8).map(t => t[0]).sort((a, b) => lum(a) - lum(b))[0]; }
  for (let i = 0; i < N; i++) if (on(i)) { const c = by.get(col(day, i)).to; dusk[i * 4] = c >> 16; dusk[i * 4 + 1] = c >> 8 & 255; dusk[i * 4 + 2] = c & 255; } return settle(day, dusk, q.W, q.H); }
const boat = (key, dir, opts) => (name) => { const b = BOATS[key], q = HULL.render({ name, file: b.file, api: b.api || ((c) => c[b.g]), asset: b.asset, draft: b.draft, dir, opts, lit: { glass: b.glass } }), wy = q.cy - Math.round(q.draft * CE * S); let top = 0; for (const f of q.faces) for (const v of f.v) if (v[2] > top) top = v[2];
  const light = HULL.kit().CoastalPass.light, ex = Math.ceil(top * .66 * S) + 8, ey = Math.ceil(top * .24 * S) + 8, dry = dryModel(q.mdl, q.draft), west = Math.floor(Math.min(...dry.faces.flatMap(f => f.v.map(p => p[0] * q.C.ct - p[1] * q.C.st))) * S), s = light.castShadow({ mdl: dry, C: q.C, W: q.W + ex, H: q.H + ey }, q.sk.day, { z: q.draft });
  return { w: q.W, h: q.H, px: q.cx, py: wy, day: q.day, dusk: decks(q), glow: q.glow, below: q.below, shadow: mask(s, q.cx - (s.x0 || 0), wy - (s.y0 || 0), { least: 1, even: true, keep: (dx) => dx >= west }), rig: b.file, version: version(b.file), dir, bow: BOW[dir], scheme: opts.scheme, state: 'moored', waterline: { kind: 'mask', draftM: q.draft }, metres: { L: b.m[0], W: b.m[1], H: r2(top - q.draft) },
    lamps: q.lamps.filter(l => l.px).map(l => Object.assign(onInk(q, l), { kind: l.kind, lit: false, colour: l.colour })) }; };
/* a lamp lies on the nearest drawn pixel: its own point can fall just past the rail it is fixed to */
const onInk = (q, l) => { let b = null; for (let v = -4; v <= 4; v++) for (let u = -4; u <= 4; u++) { const x = l.x + u, y = l.y + v; if (x >= 0 && y >= 0 && x < q.W && y < q.H && q.day[(y * q.W + x) * 4 + 3] && (!b || u * u + v * v < b.d)) b = { d: u * u + v * v, x, y }; } return b ? { x: b.x, y: b.y } : { x: l.x, y: l.y }; };

/* ============================ BOATS HAULED OUT ================================================================================= */
const KIT = { ss: lazy(() => require(path.join(RIGS, 'nmc-street-and-shore-pieces-kit/lib/host.cjs')).load()), shore: lazy(() => require(path.join(RIGS, 'nmc-shore-kit/lib/host.cjs')).load()) }, look = lazy(() => require(path.join(RIGS, 'nmc-street-and-shore-pieces-kit/lib/look.cjs')));
const ashore = (kit, kind, dir, opts, src) => () => { const c = KIT[kit](), fr = c.NmcStores.frame(kind, dir, Object.assign({ weather: 0 }, opts)), light = c.CoastalPass.light, at = (h) => { const p = new Uint8ClampedArray(light.relight(fr, h, { emit: () => 0, lights: [], outline: false })); look().flatten({ w: fr.W, h: fr.H, rgba: p, fr }, { minor: .4 }); return hard(p); }, V = fr.mdl.faces.flatMap(f => f.v), ext = (k) => Math.max(...V.map(p => p[k])) - Math.min(...V.map(p => p[k]));
  const pad = 80, s = light.castShadow({ mdl: fr.mdl, W: fr.W + 2 * pad, H: fr.H + 2 * pad, C: Object.assign({}, fr.C, { ox: fr.C.ox + pad, oy: fr.C.oy + pad }) }, L.DAY(), { z: 0 }), a = ext(0), b = ext(1);
  const day = at(L.DAY()); return { w: fr.W, h: fr.H, px: fr.C.ox, py: fr.C.oy, day, dusk: settle(day, at(late()), fr.W, fr.H), shadow: mask(s, fr.C.ox + pad - (s.x0 || 0), fr.C.oy + pad - (s.y0 || 0), { even: true }), rig: src + ' ' + kind, version: version(src), metres: { L: r2(Math.max(a, b)), W: r2(Math.min(a, b)), H: r2(Math.max(...V.map(p => p[2]))) } }; };
const SHOREBOATS = 'nmc-street-and-shore-pieces-kit/boats.js';

/* ============================ THE LEASE ======================================================================================== */
/* the mussel boat carries a length of backbone with its floats; one float of hers, set on the water, makes a line. The plan's ground is
   not foreshortened and a line belongs to the ground, so every line is 12 m of the plan, whichever way it runs. */
const MUSSEL = rig(['musselBoatIsoRig.js'], 'MusselBoatIso'), PAINTER = rig(['road-fleet-kit-2/stake/stakeIsoRig.js'], 'StakeIso', (s) => s.replace('W=480, H=416, pivot={x:240,y:246}', 'W=480, H=480, pivot={x:240,y:240}'));
const float = lazy(() => { const M = MUSSEL(), all = M.partFaces('backbone', { backbone: true, boom: 0 }).filter(f => f.mat === 'buoy'), mid = (f) => [0, 1, 2].map(k => f.v.reduce((s, p) => s + p[k], 0) / f.v.length), c0 = mid(all[0]), one = all.filter(f => { const c = mid(f); return Math.hypot(c[0] - c0[0], c[1] - c0[1]) < .36; }), V = one.flatMap(f => f.v), e = [0, 1, 2].map(k => [Math.min(...V.map(p => p[k])), Math.max(...V.map(p => p[k]))]), o = [(e[0][0] + e[0][1]) / 2, (e[1][0] + e[1][1]) / 2, e[2][0]];
  return { faces: one.map(f => Object.assign({}, f, { v: f.v.map(p => p.map((v, k) => v - o[k])) })), h: e[2][1] - e[2][0], w: e[0][1] - e[0][0] }; });
const FLOATS = 10, GAP = 12 / FLOATS;
const leaseLine = (turn) => () => { const R = PAINTER(), M = MUSSEL().matsFor('island-white').MATS, F = float(), a = turn * Math.PI / 4, ux = Math.cos(a), uy = Math.sin(a) / SE, sink = .16, day = new Uint8ClampedArray(R.W * R.H * 4), below = new Uint8Array(R.W * R.H), rope = [], floats = [];
  const at = (t) => { const b = .09 * Math.sin(t * 1.7 + 1) * Math.sin(Math.PI * (t / 12 + .5)); return [ux * t - Math.sin(a) * b, uy * t + Math.cos(a) * b / SE]; };
  for (let k = 0; k < FLOATS; k++) { const [x, y] = at((k - (FLOATS - 1) / 2) * GAP); for (const f of F.faces) floats.push(Object.assign({}, f, { v: f.v.map(p => [p[0] + x, p[1] + y, p[2] - sink]) })); }
  for (let t = -6; t < 5.99; t += .4) { const p = at(t), q = at(t + .4), l = Math.hypot(q[0] - p[0], (q[1] - p[1]) * SE), nx = -(q[1] - p[1]) * SE / l * .03, ny = (q[0] - p[0]) / l * .03 / SE; rope.push({ v: [[p[0] - nx, p[1] - ny, 0], [q[0] - nx, q[1] - ny, 0], [q[0] + nx, q[1] + ny, 0], [p[0] + nx, p[1] + ny, 0]], mat: 'rope', b: 0, db: 0 }); }
  const lay = (faces, wet) => { const p = R.raster(0, faces, M); if (wet) sunk(p, RIVER.day, .55); for (let i = 0; i < p.length; i += 4) if (p[i + 3]) { day.set([p[i], p[i + 1], p[i + 2], 255], i); below[i / 4] = 0; } }; lay(rope, true); lay(floats);
  /* the ring of each float that is under: what it draws lower than the water's edge round it */
  const dry = R.raster(0, floats.map(f => Object.assign({}, f, { v: f.v.map(p => [p[0], p[1], Math.max(0, p[2])]) })), M); const all = R.raster(0, floats, M); for (let i = 0; i < below.length; i++) if (all[i * 4 + 3] && !dry[i * 4 + 3]) below[i] = 1;
  return { w: R.W, h: R.H, px: R.pivot.x, py: R.pivot.y, day, dusk: L.duskMap(day), below, shadow: L.meshShadow(floats, 0), rig: 'musselBoatIsoRig.js floats, set out here', version: version('musselBoatIsoRig.js'), metres: { L: 12, W: r2(F.w), H: r2(F.h - sink) } }; };
const POT = lazy(() => { const c = vm.createContext({ console }); for (const f of ['deck-loop-kit/Art/isoSolid.js', 'pot-float-kit/potFloatRig.js']) vm.runInContext(read(f), c, { filename: f }); return c.PotFloat; });
/* a mark's shade on the water, from the rig's own sizes: the round body, and the high-flyer's pole and flag */
const markFaces = (shape, m) => { const r = m.bodyDiameter / 2, top = shape === 'spar' ? .3 : m.freeboard, n = 10, at = (k, z) => [r * Math.cos(k * 2 * Math.PI / n), r * Math.sin(k * 2 * Math.PI / n), z], o = [{ v: Array.from({ length: n }, (_, k) => at(k, top)) }]; for (let k = 0; k < n; k++) o.push({ v: [at(k, 0), at(k + 1, 0), at(k + 1, top), at(k, top)] }); if (shape === 'spar') o.push({ v: [[0, -.05, 0], [0, .05, 0], [0, .05, 1.56], [0, -.05, 1.56]] }, { v: [[.02, -.05, 1.34], [.28, -.05, 1.34], [.28, .05, 1.48], [.02, .05, 1.48]] }); return o; };
const mark = (shape) => () => { const P = POT(), r = P.render(shape, 0, { body: '#d75e26', band: '#d75e26' }), day = hard(Uint8ClampedArray.from(r.rgba || r.data || r)), below = new Uint8Array(P.W * P.H), m = P.META[shape], row = P.cy + Math.round(m.waterRadius * SE * S); for (let i = row * P.W; i < below.length; i++) if (day[i * 4 + 3]) below[i] = 1;
  return { w: P.W, h: P.H, px: P.cx, py: P.cy, day, dusk: L.duskMap(day), below, shadow: L.meshShadow(markFaces(shape, m), 0), rig: 'pot-float-kit/potFloatRig.js ' + shape, version: version('pot-float-kit/potFloatRig.js'), metres: { W: m.bodyDiameter, D: m.bodyDiameter, H: shape === 'spar' ? 1.6 : m.freeboard } }; };

/* ============================ LANDINGS ========================================================================================= */
/* a light-pass frame by day and dusk: what the bank hides taken out (gone), what is under water marked (z < wl), its shade on the water.
   x east and n north of the pivot are read back from every pixel's own height z */
const FOAM = [[109, 138, 144], [154, 180, 182], [198, 215, 214]], NIGHT = [.5, .56, .72], mix = (p, i, c, k) => { for (let j = 0; j < 3; j++) p[i * 4 + j] = Math.round(p[i * 4 + j] * (1 - k) + c[j] * k); };
const hash = (a, b) => { let h = Math.imul(a, 374761393) ^ Math.imul(b, 668265263); h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0) % 1000 / 1000; };
const veil = (d) => d < .11 ? .34 : d < .23 ? .62 : .84;
function landing(fr, C, relight, cast, wl, o) { const sk = HULL.skies(), flat = late(), { w, h, px, py } = C, day = hard(new Uint8ClampedArray(relight(fr, sk.day))), dusk = hard(new Uint8ClampedArray(relight(fr, flat))), below = new Uint8Array(w * h), Z = fr.gb.Z, wy = py - Math.round(wl * CE * S);
  if (o.boards) for (const p of [day, dusk]) timbers(p, fr, w, h, o.boards);
  for (let i = 0; i < w * h; i++) { if (!day[i * 4 + 3]) continue; const z = Z[i], x = (i % w + .5 - px) / S, v = (py - (i / w | 0) - .5) / S, n = (v - z * CE) / SE, d = wl - z; if (o.gone(x, n, z, v) || d > .4) { day[i * 4 + 3] = dusk[i * 4 + 3] = 0; continue; } if (d <= 0) continue;
    if (!o.ramp || n < -o.ramp) { below[i] = 1; continue; }
    /* a ramp goes under along its length, and the scene fades what is below by rows: so here the water comes over it in the same three steps, with its lace */
    const k = veil(d), q = d < .035 && hash(i / w / 5 | 0, i % w >> 3) * .55 + hash(i / w / 13 | 0, 7) * .45 > .42 ? FOAM[Math.min(2, hash(i % w, i / w / 4 | 0) * 3 | 0)] : null; mix(day, i, RIVER.day, k); mix(dusk, i, RIVER.dusk, k); if (q) { mix(day, i, q, .75); mix(dusk, i, q.map((c, j) => c * NIGHT[j]), .75); } }
  /* the scene counts how far under a point is by the rows of the piece over it. That holds for a post or a wall, not for a thin brace or a rung: those go under here */
  for (let x = 0; x < w; x++) for (let y = 0, r = 0; y < h; y++) { const i = y * w + x, d = wl - Z[i]; r = below[i] ? r + 1 : 0; if (r && r < d * CE * S - 2.5) { below[i] = 2; mix(day, i, RIVER.day, veil(d)); mix(dusk, i, RIVER.dusk, veil(d)); } }
  for (let i = 0; i < w * h; i++) if (below[i] === 2) below[i] = 0;
  const s = cast(fr, sk.day, wl); return { w, h, px, py: wy, day, dusk, below, shadow: mask(s, px - (s.x0 || 0), wy - (s.y0 || 0), { keep: o.shade, even: true, close: 5, dust: 12 }), rig: o.rig, version: o.version, waterline: { kind: 'mask', showingM: 2.3 }, metres: o.metres }; }
/* the dock's boards and timbers in flat tones. The rig's seams are thinner than a pixel and come out in bunches: they are laid here again,
   one every `pitch` pixels from the shore end; the crack between boards and stringer, where the braces under it showed through, is
   closed; each side of the stringers, caps and posts, and the braces, keep one tone */
function timbers(p, fr, w, h, o) { const gb = fr.gb, Z = gb.Z, T = fr.mdl.TAGS, tag = new Uint8Array(w * h), KIND = { 'dock.deck': 1, 'dock.stringer': 2, 'dock.brace': 3, 'dock.post': 4, 'dock.cap': 5, 'dock.bumper': 6 }; for (let i = 0; i < w * h; i++) if (gb.a[i]) tag[i] = KIND[T[gb.tg[i]]] || 9;
  const col = (i) => p[i * 4] << 16 | p[i * 4 + 1] << 8 | p[i * 4 + 2], put = (i, c) => { p[i * 4] = c >> 16; p[i * 4 + 1] = c >> 8 & 255; p[i * 4 + 2] = c & 255; p[i * 4 + 3] = 255; }, lum = (c) => (c >> 16) + (c >> 8 & 255) + (c & 255), modes = (on) => { const n = new Map(); for (let i = 0; i < w * h; i++) if (on(i)) n.set(col(i), (n.get(col(i)) || 0) + 1); return [...n].sort((a, b) => b[1] - a[1]).map(q => q[0]); };
  const boards = modes(i => tag[i] === 1), A = boards.slice(0, 2).sort((a, b) => lum(b) - lum(a)), crack = []; let first = 1e9, last = -1; for (let i = 0; i < w * h; i++) if (tag[i] === 1) { const k = o.ns ? i / w | 0 : i % w; if (k < first) first = k; if (k > last) last = k; }
  for (let i = 0; i < w * h; i++) if (![1, 2, 6, 9].includes(tag[i])) for (const d of o.ns ? [1, -1] : [w, -w]) if ((tag[i - d] === 1 || tag[i - 2 * d] === 1) && (tag[i + d] === 2 || tag[i + 2 * d] === 2)) { crack.push(i); break; } for (const i of crack) { tag[i] = 1; put(i, A[0]); Z[i] = o.deck; }
  /* a rail's shade on the boards is one tone, and under nine pixels it is none */
  const dim = (i) => tag[i] === 1 && !A.includes(col(i)), shade = boards.find(c => !A.includes(c)), seen = new Uint8Array(w * h); for (let i = 0; i < w * h; i++) { if (seen[i] || !dim(i)) continue; const g = [i]; seen[i] = 1; for (let k = 0; k < g.length; k++) for (const d of [-1, 1, -w, w, -w - 1, w + 1, 1 - w, w - 1]) { const j = g[k] + d; if (j >= 0 && j < w * h && !seen[j] && dim(j)) { seen[j] = 1; g.push(j); } } for (const j of g) put(j, g.length < 9 ? A[0] : shade); }
  for (let i = 0; i < w * h; i++) if (tag[i] === 1 && A.includes(col(i))) { const k = o.ns ? i / w | 0 : i % w; put(i, A[(o.back ? last - k : k - first) % o.pitch === o.pitch - 1 ? 1 : 0]); }
  const C = fr.C, side = (i) => { const n = gb.nx[i] * C.ct - gb.ny[i] * C.st; return gb.nz[i] > .9 ? 0 : n < -.5 ? 1 : n > .5 ? 2 : 3; }, key = (i) => tag[i] > 1 && tag[i] < 7 ? tag[i] === 3 ? 12 : tag[i] * 4 + side(i) : 0, tone = {}; for (let k = 8; k < 28; k++) { const m = modes(i => key(i) === k); tone[k] = k === 8 ? m.slice(0, 2).sort((a, b) => lum(b) - lum(a))[0] : m[0]; }
  for (let i = 0; i < w * h; i++) if (key(i)) put(i, tone[key(i)]); }
/* the creek dock. Its deck lies level with the bank's top; the last LAP metres of ground at the shore end lie on the bank, and there
   nothing is seen of what is under the boards. north and south docks are drawn longer, so that they too cover 9 m of the plan. */
const MSL = RANGE / 2, WL = r2(TIDE - MSL), BANK = r2(DECK - MSL), LAP = .5, ACROSS = 9;
/* for the shade the deck reaches over the crack to its stringers, so that no line of light comes through */
const deckModel = (m, ns) => { m.faces = m.faces.map(f => m.TAGS[f.ti] === 'dock.deck' ? Object.assign({}, f, { v: f.v.map(p => ns ? [p[0] * 1.08, p[1], p[2]] : [p[0], p[1] * 1.08, p[2]]) }) : f); return m; };
const dock = (side) => () => { const c = wharfCtx(), A = c.NmcSetPieces, ns = side === 'n' || side === 's', len = ns ? ACROSS / SE : ACROSS, yaw = { e: 0, n: 90, w: 180, s: -90 }[side], op = { flat: true, flatPass: true, lit: 0, outline: false, len, width: 1.5, deck: BANK, yaw, cleats: 2, chairs: 0, ground: [BANK, 1.7, .5, .1, -.3, -.6, -.9, -1.1, -1.2, -1.2] };
  const r = A.render('creekDock', 0, Object.assign({ sky: HULL.skies().day }, op)), out = { e: [1, 0], w: [-1, 0], n: [0, 1], s: [0, -1] }[side], shore = -len / 2 + (ns ? LAP / SE : LAP), edge = ACROSS / 2 - LAP, pad = 90, K = r.frame.C, lift = BANK * CE;
  const cell = { w: r.w, h: r.h, px: r.px, py: r.py }, wide = Object.assign({}, r.frame, { mdl: deckModel(dryModel(r.frame.mdl, WL), ns), C: Object.assign({}, K, { ox: K.ox + pad, oy: K.oy + pad }), W: r.w + 2 * pad, H: r.h + 2 * pad });
  return landing(r.frame, cell, (f, k) => A.relight(f, k, { lit: 0, flatPass: true }), (f, k, z) => { const s = c.CoastalPass.light.castShadow(wide, k, { z }); return { w: s.w, h: s.h, lv: s.lv, x0: (s.x0 || 0) - pad, y0: (s.y0 || 0) - pad }; }, WL, { boards: { deck: BANK, ns, back: side === 'w' || side === 'n', pitch: ns ? 6 : 9 }, gone: (x, n, z, v) => z < BANK - .03 && (x * out[0] + n * out[1] < shore || side === 'n' && (v - lift) / SE < shore),
    shade: { e: (dx) => dx > -edge * S, w: (dx) => dx < edge * S, n: (dx, dy) => dx > -.75 * S && dy < edge * S - 2.3 * CE * S, s: (dx) => dx > -.75 * S }[side], rig: 'nmc-set-pieces-kit creekDock', version: A.VERSION, metres: ns ? { L: r2(len), W: 1.5, H: 2.3, ground: ACROSS } : { L: len, W: 1.5, H: 2.3, ground: ACROSS } }); };
/* wharf rig 2's slipway. The rig stops its side walls half a metre down and leaves the rest to its harbour's ground; here they go on to the
   river bed, in the rig's own dry, wet and barnacled concrete, each at its own height up the wall */
const RUN = 12, TOE = 2.3, BED = 1.6;
function wall(faces, hw) { const side = faces.filter(f => f.v.length === 4 && f.v.every(p => Math.abs(p[1] - f.v[0][1]) < 1e-6 && Math.abs(Math.abs(p[1]) - hw) < 1e-6) && f.v.some(p => p[0] > -RUN / 2 + .1)), at = side.map(f => [Math.max(...f.v.map(p => p[2])) - .4, f.mat]).sort((a, b) => b[0] - a[0]), bands = []; for (const [z, m] of at) { const l = bands[bands.length - 1]; if (l && l.m === m) l.lo = z; else { if (l) l.lo = z; bands.push({ m, hi: l ? z : 99, lo: z }); } } bands[bands.length - 1].lo = -99;
  const clip = (P, s, z) => { const o = []; P.forEach((a, i) => { const b = P[(i + 1) % P.length], A = s * (a[2] - z) >= 0, B = s * (b[2] - z) >= 0; if (A) o.push(a); if (A !== B) { const t = (z - a[2]) / (b[2] - a[2]); o.push([a[0] + (b[0] - a[0]) * t, a[1], z]); } }); return o; };
  for (const f of side) { const top = f.v.slice().sort((a, b) => b[2] - a[2]), cut = Math.min(...f.v.map(p => p[2])), xs = [...new Set(f.v.map(p => p[0]))], hi = (x) => Math.max(...f.v.filter(p => p[0] === x).map(p => p[2])), P = f.v.map(p => p[2] === hi(p[0]) ? p : [p[0], p[1], BED]); faces.splice(faces.indexOf(f), 1); for (const b of bands) { const q = clip(clip(P, 1, b.lo), -1, b.hi); if (q.length > 2) faces.push(Object.assign({}, f, { v: q, mat: b.m, b: -.15, uv: q.map(p => [p[0] + RUN / 2, DECK - p[2]]) })); } } }
const slip = (side) => () => { const c = wharfCtx(), W = c.WharfRig2, fam = c.WharfGeo2.FAMILIES.slipway, old = fam.build, hw = 1.6, dir = side === 'e' ? 1 : -1; let fr;
  fam.build = function (out, s, T) { const own = []; old.call(this, own, s, T); wall(own, s.W / 2); for (const f of own) out.push(f); };
  try { fr = W.frame('slipway', { dir: side === 'e' ? 0 : 4, ppu: 32, flat: true, bed: BED, tideRange: RANGE, tide: TIDE, run: RUN, width: 2 * hw, deckZ: DECK, toeZ: TOE, stage: 'seasoned', fittings: { cleat: 0, ring: 0 }, variant: 1 }); } finally { fam.build = old; }
  return landing(fr, { w: fr.w, h: fr.h, px: fr.px, py: fr.py }, (f, k) => W.relight(f, k, { flat: true, outline: false }), (f, k) => W.castShadow(f, k, {}), TIDE, { ramp: hw - .05, gone: (x) => x * dir < -RUN / 2, shade: (dx) => dx * dir > -RUN / 2 * S, rig: 'wharf-rig-kit-v2/wharfRig2 slipway', version: W.VERSION || 'wharf rig 2', metres: { L: RUN, W: 2 * hw, H: 2.3 } }); };
const wharf = (spec) => (name) => { HB.WHARF[name] = spec; try { return HB.make(name); } finally { delete HB.WHARF[name]; } };

/* the timber float rides on three drums set so far in under its frame that the camera sees none of them, and the frame's edge ends 14 cm
   over the water: it read as hanging in the air. Here the drums (their own lengths and colour) are carried out to the near edge and go on
   down into the water, which gives the float its waterline. */
const DRUM = [31, 45, 53], DRUMS = [[-2.89, -1.11], [-.89, .89], [1.11, 2.89]], drummed = (cell, hw) => (name) => { const c = cell(name), { w, px, py } = c, wl = py + Math.round(hw * SE * S), h = wl + 7, grow4 = (b) => { const o = new Uint8ClampedArray(w * h * 4); o.set(b.subarray(0, w * Math.min(h, c.h) * 4)); return o; }, day = grow4(c.day), dusk = grow4(c.dusk), below = new Uint8Array(w * h); below.set(c.below.subarray(0, w * Math.min(h, c.h)));
  const night = L.duskMap(new Uint8ClampedArray([...DRUM, 255])); for (const [a, b] of DRUMS) for (let x = px + Math.round(a * S); x < px + Math.round(b * S); x++) for (let y = h - 1; y > py && !day[(y * w + x) * 4 + 3]; y--) { const i = y * w + x; day.set([...DRUM, 255], i * 4); dusk.set(night, i * 4); if (y >= wl) below[i] = 1; }
  return Object.assign(c, { h, day, dusk, below, glow: null }); };

/* ============================ BEDS AND GEAR ==================================================================================== */
const BEDS = rig(['carry-shellfish-kit/shellfishBeds.js'], 'ShellfishBeds');
const bed = (kind, v) => () => { const r = BEDS().render(kind, 'full', v), day = hard(Uint8ClampedArray.from(r.rgba)); return { w: r.w, h: r.h, px: r.px, py: r.py, day, dusk: L.duskMap(day), rig: 'carry-shellfish-kit/shellfishBeds.js', version: version('carry-shellfish-kit/shellfishBeds.js'), metres: { W: 2, D: 1.25 } }; };
const gear = (key, dir, o) => () => { const c = L.decor(L.WDF, key, dir, o || {}); return Object.assign(c, { metres: { W: c.metres[0], D: c.metres[1], H: c.metres[2] } }); };

/* ============================ THE LIST ========================================================================================= */
const LIST = {}, put = (n, what, fn) => { LIST[n] = { what, fn }; };
for (const [n, k, vs] of [['cord', 'Cordgrass.stand3', [0, 1, 2, 3]], ['cordlow', 'Cordgrass.stand2', [0, 1]], ['rush', 'BlackRush.stand3', [0, 1]], ['salthay', 'SaltmeadowHay.stand3', [0, 1]], ['lavender', 'SeaLavender.stand3', [0, 1]], ['glasswort', 'Glasswort.stand3', [0]], ['cattail', 'Cattail.stand3', [0, 1]], ['threesq', 'Threesquare.stand3', [0, 1]]]) vs.forEach((v, i) => put('w_' + n + '_' + 'abcd'[i], k + ', drawing ' + (v + 1), grow(k, v)));
[0, 1].forEach(v => put('w_eelgrass_' + 'ab'[v], 'eelgrass under a metre of water, drawing ' + (v + 1), eelgrass(v)));
[0, 3, 4].forEach((v, i) => put('w_wrack_' + 'abc'[i], ['a wrack line, 3.0 m, east', 'a wrack line, 2.2 m, bending south-east', 'a wrack line, 2.6 m, bending north-east'][i], wrack(v)));
for (const [n, f, v, t] of [['cobbles_dry_a', 'cobbles', 0, 'dry'], ['cobbles_dry_b', 'cobbles', 1, 'dry'], ['slab_dry_a', 'slab', 0, 'dry'], ['erratic_dry_a', 'erratic', 0, 'dry'], ['block_dry_a', 'block', 0, 'dry'], ['scree_a', 'scree', 0, 'wet']]) put('r_' + n, f + ', sandstone, ' + t, rock(f, v, t));
put('b_heron_stand_e', 'heron standing', heron('stand', 0, 2)); put('b_heron_stand_w', 'heron standing', heron('stand', 1, 6)); put('b_heron_stalk_e', 'heron wading', heron('stalk', 1, 2, true)); put('b_heron_stalk_w', 'heron wading', heron('stalk', 4, 6, true)); put('b_heron_fly_e', 'heron flying', heron('fly', 1, 2)); put('b_heron_fly_w', 'heron flying', heron('fly', 5, 6));
const skiff = (o) => Object.assign({ scheme: 'river-blue', tongs: 0 }, o), scow = (o) => Object.assign({ scheme: 'lease-grey', davit: 0 }, o), mussel = { scheme: 'island-white', backbone: true };
put('oysterskiff_e', 'oyster skiff', boat('oysterskiff', 6, skiff())); put('oysterskiff_w', 'oyster skiff', boat('oysterskiff', 2, skiff())); put('oysterskiff_ne', 'oyster skiff', boat('oysterskiff', 7, skiff())); put('oysterskiff_sw', 'oyster skiff', boat('oysterskiff', 3, skiff())); put('oysterskiff_red_se', 'oyster skiff, barn red', boat('oysterskiff', 5, skiff({ scheme: 'barn-red' })));
put('leasescow_e', 'lease scow', boat('leasescow', 6, scow())); put('leasescow_w', 'lease scow', boat('leasescow', 2, scow({ anchorsLaid: .5 }))); put('leasescow_nw', 'lease scow', boat('leasescow', 1, scow({ davit: 1, anchorsLaid: .5 })));
put('musselboat_e', 'mussel boat, the backbone line over her rail', boat('musselboat', 6, mussel)); put('musselboat_sw', 'mussel boat, the backbone line over her rail', boat('musselboat', 3, mussel));
put('canoe_e', 'canoe afloat', boat('canoe', 6, { scheme: 'canvas-green' })); put('canoe_ne', 'canoe afloat', boat('canoe', 7, { scheme: 'canvas-red' }));
put('haul_dory', 'a buff dory on skids', ashore('ss', 'ssBuffDory', 5, { state: 'hauled', haul: 'skids' }, SHOREBOATS)); put('haul_punt', 'a plank punt keel up on two horses', ashore('ss', 'ssPunt', 2, { state: 'hauled', haul: 'keelUp' }, SHOREBOATS));
put('haul_canoe', 'a canoe drawn up', ashore('shore', 'canoe', 3, {}, 'nmc-shore-kit/nmcShorePieces.js')); put('haul_skiff_trailer', 'an aluminium skiff on her trailer', ashore('ss', 'ssAluSkiff', 2, { state: 'hauled', haul: 'trailer' }, SHOREBOATS));
[0, 1, 2, 3].forEach(k => put('lease_line_' + k, 'ten floats on a line, 12 m, ' + ['east to west', 'south-west to north-east', 'north to south', 'north-west to south-east'][k], leaseLine(k)));
put('lease_spar', 'a flagged corner pole', mark('spar')); put('lease_ball', 'a ball float', mark('ball'));
for (const d of 'snew') put('river_dock_' + d, 'a creek dock, 9 m of ground, running out ' + { s: 'south', n: 'north', e: 'east', w: 'west' }[d], dock(d));
put('river_float', 'a timber float, 6 x 2 m, east to west', drummed(wharf({ fam: 'timberFloat', dir: 4, o: { bays: 2, bayLen: 3, width: 2, stage: 'seasoned', chain: false, swimLadder: false, fixtures: false, faces: ['water'] } }), 1)); put('river_slip_e', 'a concrete slipway, its foot east', slip('e')); put('river_slip_w', 'a concrete slipway, its foot west', slip('w'));
for (const k of ['mussel', 'oyster']) for (const v of 'ab') put('bed_' + k + '_' + v, 'a ' + k + ' bed on a drying bar', bed(k, v));
put('f_netreel', 'a net reel', gear('netReel', 4)); put('f_tidestaff', 'a tide staff', gear('tideStaff', 4));
/* the hung net and the bushel baskets of a landing are life.cjs's c_net_frame and c_baskets */
const list = () => Object.keys(LIST), make = (n) => { const d = LIST[n]; if (!d) throw new Error('regionRiver: no cell ' + n); return Object.assign(fit(Object.assign({ name: n }, d.fn(n), { name: n })), { note: d.what }); };
module.exports = { list, make };
if (require.main === module) { const out = process.argv[2], ns = process.argv.slice(3); if (!out) { console.log(list().join(' ')); process.exit(0); } fs.mkdirSync(out, { recursive: true }); for (const n of ns.length ? ns : list()) { const t = Date.now(), c = make(n); write(out, c); console.log(n, c.w + 'x' + c.h, 'pivot', c.px, c.py, JSON.stringify(c.metres), c.shadow ? 'shade ' + c.shadow.w + 'x' + c.shadow.h : 'no shade', c.below ? 'below ' + c.below.reduce((a, b) => a + b, 0) : '', Date.now() - t, 'ms'); } }
