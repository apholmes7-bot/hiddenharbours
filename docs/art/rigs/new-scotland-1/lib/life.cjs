'use strict';
/* life.cjs : the LIFE of the scene (people, vehicles, cargo, stalls, street furniture, birds, trees, planting) as sprite cells.
   It reads the repository's rigs and changes none of them.
     const L = require('.../life.cjs'); L.list(); L.make(name);
     node life.cjs <outDir> [names...]      (no names = every cell)
   A cell: {name,w,h,px,py,day,dusk,glow|null,shadow|null,rig,version,metres,lamps:[{x,y,kind}],group,note}. (px,py) is the ground pivot
   from the cell's top-left. 32 px/m, camera from the south at 40 degrees. */
const fs = require('fs'), vm = require('vm'), path = require('path');
const REPO = path.resolve(__dirname, '../../../../..') + '/', R = REPO + 'docs/art/rigs/';
const lazy = (f) => { let v, d = 0; return () => { if (!d) { v = f(); d = 1; } return v; }; };
const read = (f) => fs.readFileSync(R + f, 'utf8');
const loadInto = (ctx, files) => { for (const f of files) vm.runInContext(read(f), ctx, { filename: f }); return ctx; };
const clamp = (v, a, b) => v < a ? a : v > b ? b : v;
const hex = (s) => [parseInt(s.slice(1, 3), 16), parseInt(s.slice(3, 5), 16), parseInt(s.slice(5, 7), 16)];

/* ---- the two skies --------------------------------------------------------------------------------------------------------- */
const WS = lazy(() => loadInto(vm.createContext({ console }), ['weatherSky.js']).WeatherSky);
const DAY = lazy(() => WS().at({ time: 14, cloud: .1, wind: .3 })), DUSK = lazy(() => WS().at({ time: 20.75, cloud: .18, wind: .3 }));

/* ---- pictures --------------------------------------------------------------------------------------------------------------- */
const pngLib = lazy(() => require(R + 'nmc-main-street-plaza-kit/lib/host.cjs'));
function binary(px) { for (let i = 3; i < px.length; i += 4) { if (px[i] < 128) px[i - 3] = px[i - 2] = px[i - 1] = px[i] = 0; else px[i] = 255; } return px; }
/* cut every layer to the ink of the day picture (and glow) and keep the pivot */
function trim(c) { const { w, h } = c; let x0 = w, y0 = h, x1 = -1, y1 = -1;
  for (const L of [c.day, c.glow]) if (L) for (let y = 0, i = 3; y < h; y++) for (let x = 0; x < w; x++, i += 4) if (L[i]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  if (x1 < 0) throw new Error('empty cell ' + c.name);
  x0--; y0--; x1++; y1++; const W = x1 - x0 + 1, H = y1 - y0 + 1;
  const cut = (L) => { if (!L) return null; const o = new Uint8ClampedArray(W * H * 4); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const X = x + x0, Y = y + y0; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const a = (Y * w + X) * 4, b = (y * W + x) * 4; o[b] = L[a]; o[b + 1] = L[a + 1]; o[b + 2] = L[a + 2]; o[b + 3] = L[a + 3]; } return o; };
  const g = cut(c.glow); return Object.assign({}, c, { w: W, h: H, px: c.px - x0, py: c.py - y0, day: cut(c.day), dusk: cut(c.dusk), winter: cut(c.winter), glow: g && g.some((v, i) => i % 4 === 3 && v) ? g : null, lamps: (c.lamps || []).map(l => ({ x: Math.round(l.x - x0), y: Math.round(l.y - y0), kind: l.kind })) }); }
/* lay cells over one another about their pivots, moved by true world metres [east, north, up]; later parts are in front */
const S40 = Math.sin(40 * Math.PI / 180) * 32, C40 = Math.cos(40 * Math.PI / 180) * 32;
function compose(parts) { let x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9; const P = parts.map(([c, m]) => { m = m || [0, 0, 0]; const dx = Math.round(m[0] * 32) - c.px, dy = Math.round(-m[1] * S40 - (m[2] || 0) * C40) - c.py; x0 = Math.min(x0, dx); y0 = Math.min(y0, dy); x1 = Math.max(x1, dx + c.w); y1 = Math.max(y1, dy + c.h); return { c, dx, dy }; });
  const w = x1 - x0, h = y1 - y0, mk = () => new Uint8ClampedArray(w * h * 4), day = mk(), dusk = mk(), glow = mk(); let any = false; const lamps = [];
  for (const { c, dx, dy } of P) { const X0 = dx - x0, Y0 = dy - y0;
    for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) { const a = (y * c.w + x) * 4, b = ((y + Y0) * w + x + X0) * 4; if (c.day[a + 3]) { for (let k = 0; k < 4; k++) { day[b + k] = c.day[a + k]; dusk[b + k] = c.dusk[a + k]; glow[b + k] = 0; } } if (c.glow && c.glow[a + 3]) { any = true; for (let k = 0; k < 4; k++) glow[b + k] = c.glow[a + k]; } }
    for (const l of c.lamps || []) lamps.push({ x: l.x + X0, y: l.y + Y0, kind: l.kind }); }
  return { w, h, px: -x0, py: -y0, day, dusk, glow: any ? glow : null, lamps, shadow: null }; }

/* ---- day to dusk for a picture with no light of its own (fitted below) ---- */
let DK = null; const duskOf = (c) => DK ? DK(c) : c;

/* ---- the painter for face lists ---------------------------------------------------------------------------------------------
   Rig 12's own C.paint: one flat step per face, no dither, no keyline, graded by the sky. The older prop rigs (wharf decor, the
   St Peters cart, traps) paint with an ordered dither, so their FACES are used and rig 12 paints them. */
const CH12 = lazy(() => { const ctx = loadInto(vm.createContext({ console }), ['character/rig12/Art/characterIsoRig12.js', 'character/rig12-tavern-clips/Art/characterIsoRig12.tavern.js', 'character/rig12/Art/characterIsoRig12.keyed.js', 'character/rig12/Art/characterIsoRig12.poses.js', 'character/rig12-tavern-clips/Art/tavernProps.js']);
  const C = ctx.CharacterIso12, OF = JSON.parse(read('villager-outfits-kit/outfits.json')), PR = JSON.parse(read('character/rig12/data/villagers.proposal.json'));
  for (const r of OF.castRamps) { const T = { outfit: 'OUTFITS', shirt: 'SHIRTS', hatCol: 'HATCOLS', apronCol: 'APRONS' }[r.axis]; C.palettes[T][r.key] = r.ramp; const O = C.OPTIONS[r.axis]; if (Array.isArray(O) && !O.includes(r.key)) O.push(r.key); }
  return { C, TP: ctx.TavernProps, OF, PR }; });
/* character rig 13 (merged after the first scenes were drawn): the same clips and the same people, with new hair, faces, clothes and feet.
   Its load order is its own tools/load.cjs. The cells named q_... are the p_... cells drawn by it; the first scenes keep rig 12. */
const CH13 = lazy(() => { const A = 'character/rig13/Art/', ctx = loadInto(vm.createContext({ console }), ['', '.castPalette', '.keyed', '.stow', '.tavern', '.tavernHold', '.closing', '.life', '.helm', '.dance', '.work', '.poses', '.weather'].map(n => A + 'characterIsoRig13' + n + '.js').concat(A + 'tavernProps.js'));
  const C = ctx.CharacterIso13, OF = JSON.parse(read('villager-outfits-kit/outfits.json')), RAMP = { outfit: 'OUTFITS', shirt: 'SHIRTS', hatCol: 'HATCOLS', apronCol: 'APRONS' };
  for (const r of OF.castRamps || []) if (!C.OPTIONS[r.axis].includes(r.key)) { C.palettes[RAMP[r.axis]][r.key] = r.ramp.slice(); C.OPTIONS[r.axis].push(r.key); }
  return { C, TP: ctx.TavernProps, people: JSON.parse(read('character/rig13/data/people.v13.json')).people }; });
let CAST = 12; const CH = () => CAST === 13 ? CH13() : CH12();
const WD = lazy(() => { const src = read('iso-rig-pack/wharf-decor-iso/wharfDecorRig.js').replace('root.WharfDecor = {', 'root.WharfDecor = { __mats: makeMats, __resolve: resolve, __parts: { box, tube, beam, prismT, toteShell, heap, ropeRun },'); const ctx = vm.createContext({ console }); vm.runInContext(src, ctx, { filename: 'wharfDecorRig.js' }); return ctx.WharfDecor; });
const SP = lazy(() => { const src = read('st-peters-dock-props-kit/stPetersDockProps.js').replace(/root\.StPetersDockProps\s*=\s*API;/, 'API.__mats=makeMats; root.StPetersDockProps=API;'); const ctx = vm.createContext({ console }); vm.runInContext(src, ctx, { filename: 'stPetersDockProps.js' }); return ctx.StPetersDockProps; });
const TRAP = lazy(() => { const src = read('deck-loop-kit/Art/trapIsoRig.js').replace('root.TrapIso = {', 'root.TrapIso = { __faces: facesOf, __mats: MATS_FOR,'); const ctx = vm.createContext({ console }); vm.runInContext(read('deck-loop-kit/Art/isoSolid.js'), ctx); vm.runInContext(src, ctx, { filename: 'trapIsoRig.js' }); return ctx.TrapIso; });
const PG = { gain: 2.6, bias: 2.3 };
const matsFor = (pre, M, g) => { const o = {}; for (const k of Object.keys(M)) { const r = M[k].ramp; o[pre + k] = { ramp: r, gain: (g || PG).gain * r.length / 6, bias: (g || PG).bias * r.length / 6 }; } return o; };
/* faces moved: turn (degrees, counter-clockwise from above), then shift, material names prefixed */
const turned = (faces, deg, at, pre) => { const a = deg * Math.PI / 180, c = Math.cos(a), s = Math.sin(a); at = at || [0, 0, 0]; return faces.map(f => ({ v: f.v.map(p => [p[0] * c - p[1] * s + at[0], p[0] * s + p[1] * c + at[1], p[2] + at[2]]), mat: (pre || '') + f.mat, b: f.b || 0, db: f.db || 0 })); };
function paintFaces(faces, mats, dir, sky, size, snap, flat) { const { C } = CH(), cam = C.camOf({ dir }); [cam.W, cam.H, cam.cx, cam.cy] = size || [160, 176, 80, 130]; return { cam, r: C.paint(faces, cam, mats, { snap: snap || null, grade: C.skyGrade(sky), flat: flat || null }) }; }

/* ---- PEOPLE : character rig 12.4 -------------------------------------------------------------------------------------------- */
function villager(who, wear) { if (CAST === 13) { const { C, people } = CH(), r = people.find(p => p.key === who), w = Object.assign({}, wear), f = {}; for (const k of ['footwear']) if (w[k]) f[k] = w[k]; return Object.assign(C.normBuild(Object.assign({ label: who }, r.build, w), Object.assign({}, r.person, f)), { preset: null }); }
  const { C, OF, PR } = CH(), c = OF.characters.find(x => x.key === who); let base = c ? c.base : who, fit = c && c.outfit !== 'current' ? c.outfit : {};
  if (who === 'basil') { base = PR.basilBody.base; fit = PR.basilBody.outfit; } if (who === 'hubert') { base = PR.hubertBody.base; fit = PR.hubertBody.outfit; }
  const p = PR.people[who] || {}; return C.normBuild(Object.assign({}, C.BUILDS[base], fit, wear || {}, { label: who }), { headSize: 'big', stance: p.stance }); }
const mul3 = (A, v) => [A[0] * v[0] + A[1] * v[1] + A[2] * v[2], A[3] * v[0] + A[4] * v[1] + A[5] * v[2], A[6] * v[0] + A[7] * v[1] + A[8] * v[2]];
const fkp = (W, p) => { const R0 = W.R, a = mul3(R0, p); return [a[0] + W.p[0], a[1] + W.p[1], a[2] + W.p[2]]; };
function person(d) { const { C, TP } = CH(), b = villager(d.who, d.wear), B = C.buildOf(b), S = C.evalClip(d.clip, d.u || 0, B, d.opts, null, d.look), P = C.pinsOf(S), faces = C.posed(S, B, d.face), mats = Object.assign({}, B.mats, TP.MATS), lines = [];
  if (!d.empty) for (const pr of (P.tavern && P.tavern.props) || []) faces.push(...TP.placed(pr.piece, pr.R, pr.p));
  for (const f of d.props || []) { const q = f(P, S, B); faces.push(...q.faces); Object.assign(mats, q.mats || {}); if (q.lines) lines.push(...q.lines); }
  if (d.lift) for (const f of faces) f.v = f.v.map(p => [p[0], p[1], p[2] + d.lift]);
  const size = d.size || [176, 200, 88, 146], paint = (sky) => { const cam = C.camOf({ dir: d.dir, yaw: d.yaw }); [cam.W, cam.H, cam.cx, cam.cy] = size; const hq = C.proj(fkp(S.W[B.sk.ix.head], B.D.headMid), cam), snap = [Math.round(hq.sx - .5) + .5 - hq.sx, Math.round(hq.sy - .5) + .5 - hq.sy];
    return C.paint(faces, cam, mats, { snap, grade: C.skyGrade(sky), flat: (S.I && S.I.meta && S.I.meta.folded) ? C.FOLD_FLAT : null }).rgba; };
  const inkLines = (px, dusk) => { const cam = C.camOf({ dir: d.dir, yaw: d.yaw }); [cam.W, cam.H, cam.cx, cam.cy] = size; for (const l of lines) { let c = hex(l.col); if (dusk) c = duskOf(c); const Q = l.pts.map(p => C.proj([p[0], p[1], p[2] + (d.lift || 0)], cam)); for (let i = 0; i + 1 < Q.length; i++) { const a = Q[i], b = Q[i + 1], n = Math.max(1, Math.ceil(Math.max(Math.abs(b.sx - a.sx), Math.abs(b.sy - a.sy)))); for (let k = 0; k <= n; k++) { const x = Math.floor(a.sx + (b.sx - a.sx) * k / n), y = Math.floor(a.sy + (b.sy - a.sy) * k / n); for (let t = 0; t < (l.thick || 1); t++) { const X = x + t; if (X < 0 || y < 0 || X >= size[0] || y >= size[1]) continue; const j = (y * size[0] + X) * 4; if (l.under && px[j + 3]) continue; px[j] = c[0]; px[j + 1] = c[1]; px[j + 2] = c[2]; px[j + 3] = 255; } } } } return px; };
  let shadow = null; try { const s = C.shadow({ build: b, clip: d.clip, u: d.u || 0, dir: d.dir, yaw: d.yaw, opts: d.opts, sky: DAY(), maxLen: 4 }); const m = new Uint8Array(s.W * s.H); for (let i = 0; i < m.length; i++) m[i] = s.mask[i] === 1 ? 1 : 0; const pv = C.pivot; shadow = { w: s.W, h: s.H, px: pv.x - s.x0, py: pv.y - s.y0, mask: m }; } catch (e) { shadow = null; }
  return { w: size[0], h: size[1], px: size[2], py: size[3], day: inkLines(new Uint8ClampedArray(paint(DAY())), false), dusk: inkLines(new Uint8ClampedArray(paint(DUSK())), true), glow: null, shadow, lamps: [], metres: [0.6, 0.4, +B.D.heightM.toFixed(2)], rig: CAST === 13 ? 'character/rig13 characterIsoRig13.js' : 'character/rig12 characterIsoRig12.js', version: C.revision }; }


/* ---- things in the hands. Each is a function (pins, solved, body) -> {faces, mats} in the figure's own frame (x right, y ahead, z up). */
const wdMats = lazy(() => { const W = WD(); return (s) => matsFor('w_', W.__mats(W.__resolve('pallet', s || {}))); });
const wdProp = (name, o) => { const W = WD(), s = W.__resolve(name, o), out = []; W.PROPS[name].build(out, s); return { faces: out, mats: matsFor('w_', W.__mats(s)) }; };
const spCart = (o) => { const S = SP(), g = S.geometry('dockCart', o); return { faces: g.faces, mats: matsFor('s_', S.__mats(g.s)) }; };
const parts = () => WD().__parts;
const slatCrate = (out, c, h) => { const { box } = parts(), [x, y, z] = c, [a, b, d] = h; box(out, x - a + .012, x + a - .012, y - b + .012, y + b - .012, z - d, z + d - .03, 'iron', -.4);
  for (let i = 0; i < 3; i++) { const z0 = z - d + i * (2 * d) / 3, z1 = z0 + 2 * d / 3 - .045; box(out, x - a, x + a, y - b, y + b, z0, z1, 'wood', .35); } };
const H = {
  crate: (goods) => (P) => { const out = [], c = P.load.c; slatCrate(out, c, [.25, .2, .175]); if (goods) parts().box(out, c[0] - .21, c[0] + .21, c[1] - .16, c[1] + .16, c[2] + .1, c[2] + .19, goods, .3); return { faces: turned(out, 0, null, 'w_'), mats: wdMats()({}) }; },
  tote: (paint, goods) => (P) => { const out = [], c = P.load.c; parts().toteShell(out, c[0], c[1] + .02, c[2] - .17, .56, .42, .3, 'body', .1, null, true); if (goods) parts().box(out, c[0] - .23, c[0] + .23, c[1] - .14, c[1] + .18, c[2] + .02, c[2] + .1, goods, .4); return { faces: turned(out, 0, null, 'w_'), mats: wdMats()({ paint }) }; },
  parcel: () => (P) => { const out = [], c = P.load.c; parts().box(out, c[0] - .15, c[0] + .15, c[1] - .11, c[1] + .11, c[2] - .12, c[2] + .12, 'rope', .3); parts().box(out, c[0] - .152, c[0] + .152, c[1] - .02, c[1] + .02, c[2] - .122, c[2] + .122, 'canvas', .2); return { faces: turned(out, 0, null, 'w_'), mats: wdMats()({}) }; },
  pail: (hand, paint) => (P) => { const out = [], p = P[hand || 'handR'], T = parts().tube; T(out, [p[0], p[1], p[2] - .4], [p[0], p[1], p[2] - .14], .12, 10, 'body', .1); T(out, [p[0], p[1] - .11, p[2] - .15], [p[0], p[1], p[2]], .014, 5, 'iron', .2); T(out, [p[0], p[1] + .11, p[2] - .15], [p[0], p[1], p[2]], .014, 5, 'iron', .2); return { faces: turned(out, 0, null, 'w_'), mats: wdMats()({ paint: paint || null }) }; },
  trap: (build, colour) => (P) => { const T = TRAP(), D = T.DIMS[build], c = P.load ? P.load.c : [(P.handL[0] + P.handR[0]) / 2, P.handL[1] + .2, P.handL[2]], M = T.__mats(build, colour || (Array.isArray(T.COLOURS) ? T.COLOURS[0] : Object.keys(T.COLOURS)[0]), false); return { faces: turned(T.__faces(build, false), 0, [c[0], c[1] + D.w / 2 - .2, c[2] - .18], 't_'), mats: matsFor('t_', M, { gain: 3, bias: 2.7 }) }; },
  cart: (loaded) => (P) => { const q = spCart({ loaded, weather: .2 }); return { faces: turned(q.faces, 90, [0, P.handL[1] + .65, 0], 's_'), mats: q.mats }; },
  barrow: (o) => (P) => { const q = wdProp('wheelbarrow', Object.assign({ weather: .2 }, o)); return { faces: turned(q.faces, 180, [0, .62, .06], 'w_'), mats: q.mats }; },
  truck: () => (P) => { const q = wdProp('handTruck', { loaded: true, weather: .2 }), t = 22 * Math.PI / 180, c = Math.cos(t), s = Math.sin(t); for (const f of q.faces) f.v = f.v.map(([x, y, z]) => { const Y = y - .04, Z = z - .14; return [x, Y * c - Z * s + .04, Z * c + Y * s + .14]; }); return { faces: turned(q.faces, 0, [0, P.handL[1] + .646, 0], 'w_'), mats: q.mats }; },
  /* a shaft through both palms, run on to height zEnd; fit(out, foot, dir) puts the head on */
  shaft: (zEnd, back, r, mat, fit, first) => (P) => { const out = [], a = P[first || 'handL'], b = P[first === 'handR' ? 'handL' : 'handR'], d = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], n = Math.hypot(...d), u = d.map(v => v / n), t = (zEnd - a[2]) / u[2], e = a.map((v, i) => v + u[i] * t), s = a.map((v, i) => v - u[i] * back); parts().tube(out, s, e, r, 6, mat, .3); if (fit) fit(out, e, u); return { faces: turned(out, 0, null, 'w_'), mats: wdMats()({}) }; },
  broomHead: (out, e) => { const { box } = parts(); box(out, e[0] - .17, e[0] + .17, e[1] - .035, e[1] + .035, e[2] - .02, e[2] + .035, 'wood', .4); box(out, e[0] - .165, e[0] + .165, e[1] - .03, e[1] + .05, 0, e[2] - .02, 'rope', .1); },
  mopHead: (out, e) => { const { box } = parts(); box(out, e[0] - .13, e[0] + .13, e[1] - .06, e[1] + .06, e[2] - .02, e[2] + .03, 'galv', .3); box(out, e[0] - .17, e[0] + .17, e[1] - .11, e[1] + .13, 0, .05, 'canvas', .8); },
  hookHead: (out, e, u) => { const { tube } = parts(); const q = e.map((v, i) => v + u[i] * .1); tube(out, e, q, .02, 6, 'iron', .3); tube(out, [e[0], e[1], e[2]], [e[0], e[1] + .1, e[2] + .02], .02, 6, 'iron', .3); },
  floorPail: (x, y, paint) => () => { const out = [], T = parts().tube; T(out, [x, y, 0], [x, y, .27], .14, 10, 'body', .1); T(out, [x, y, .24], [x, y, .275], .115, 10, 'ice', -.6); return { faces: turned(out, 0, null, 'w_'), mats: wdMats()({ paint: paint || null }) }; },
  rope: (dy, dz, coil) => (P) => { const out = [], R0 = parts().ropeRun, a = P.handR[1] > P.handL[1] ? P.handR : P.handL, b = a === P.handR ? P.handL : P.handR; R0(out, [[a[0], a[1] + dy, dz], [a[0], a[1], a[2]], [b[0], b[1], b[2]], [b[0] + .12, b[1] - .1, .75], [b[0] + .22, b[1] - .22, .06]], .024, 'poly', .2, 6);
    if (coil) for (let k = 0; k < 2; k++) { const pts = []; for (let i = 0; i <= 12; i++) { const t = i / 12 * 2 * Math.PI, r = .26 - k * .05; pts.push([b[0] + .22 + Math.cos(t) * r, b[1] - .4 + Math.sin(t) * r, .03 + k * .05]); } R0(out, pts, .026, 'poly', .2, 5); } return { faces: turned(out, 0, null, 'w_'), mats: wdMats()({}) }; },
  paper: () => (P) => { const L = P.handL, y = L[1] + .06, z = L[2], q = (x0, x1, y0, y1) => ({ v: [[x0, y0, z - .12], [x1, y1, z - .12], [x1, y1 + .1, z + .22], [x0, y0 + .1, z + .22]], mat: 'w_paper', b: 2, db: 0 }); const f = [q(-.23, 0, y - .06, y), q(0, .23, y, y - .06)], g = f.map(k => ({ v: k.v.slice().reverse(), mat: k.mat, b: k.b, db: 0 })); return { faces: f.concat(g), mats: wdMats()({}) }; },
  clip: () => (P) => { const L = P.handL, out = []; parts().box(out, L[0] - .02, L[0] + .22, L[1] - .02, L[1] + .25, L[2] + .01, L[2] + .035, 'wood', .2); parts().box(out, L[0], L[0] + .2, L[1], L[1] + .22, L[2] + .035, L[2] + .045, 'paper', .5); return { faces: turned(out, 0, null, 'w_'), mats: wdMats()({}) }; },
  fish: (hand) => (P) => { const p = P[hand || 'handL'], out = []; parts().tube(out, [p[0], p[1] + .02, p[2] - .05], [p[0], p[1] + .02, p[2] - .42], .065, 7, 'fish', .3); parts().tube(out, [p[0], p[1] + .02, p[2] - .42], [p[0], p[1] + .02, p[2] - .52], .03, 6, 'fish', 0); return { faces: turned(out, 0, null, 'w_'), mats: wdMats()({}) }; },
  basket: (goods) => (P) => { const p = P.handR, out = [], T = parts().tube; T(out, [p[0] + .06, p[1], p[2] - .34], [p[0] + .06, p[1], p[2] - .13], .17, 10, 'rope', .1); T(out, [p[0] + .06, p[1], p[2] - .16], [p[0] + .06, p[1], p[2] - .08], .145, 8, goods || 'sage', .6); T(out, [p[0] + .06, p[1] - .16, p[2] - .14], [p[0], p[1], p[2]], .014, 5, 'wood', .1); T(out, [p[0] + .06, p[1] + .16, p[2] - .14], [p[0], p[1], p[2]], .014, 5, 'wood', .1); return { faces: turned(out, 0, null, 'w_'), mats: wdMats()({}) }; },
};
const RD = lazy(() => { const src = read('rodIsoRig.js').replace('root.RodIso = {', 'root.RodIso = { __faces: facesOf, __mats: makeMats, __at: atFn,'); const ctx = vm.createContext({ console }); vm.runInContext(src, ctx, { filename: 'rodIsoRig.js' }); return ctx.RodIso; });
/* a rod of tier `t` from the right palm; the blank and the line are pixel lines, as RodIso draws them */
H.rod = (tier, pitchDeg, drop, out) => { const f = (P) => { const D = RD(), T = D.TIERS[tier], at0 = D.__at(T, pitchDeg * Math.PI / 180, 0, .3, 0), g = P.handR, at = (s) => at0(s).map((v, i) => v + g[i]); at.D = at0.D; const M = D.__mats(T).MATS, mats = {}; for (const k of Object.keys(M)) mats['r_' + k] = { ramp: M[k].ramp, gain: 3, bias: 2.7, off: M[k].off };
    const tip = at(T.len), pts = []; for (let i = 0; i <= 8; i++) pts.push(at(.2 + (T.len - .2) * i / 8)); return { faces: D.__faces(T, at).map(q => Object.assign({}, q, { mat: 'r_' + q.mat })), mats, lines: [{ pts, col: T.blank[T.blankIdx], thick: T.thick }, { pts: [tip, [tip[0], tip[1] + out, drop]], col: D.LINE, thick: 1 }] }; }; return f; };


/* ---- STREET FURNITURE, STALLS : the coastal light pass (NmcStores 1.1 + NmcTownProps 1.2 + NmcMainStreet; NmcSetPieces; NmcFishPlant).
   Relit for each sky by the pass itself, then held to flat tones with the plaza kit's own clean-up (draw.cjs) after the port city
   kit's one-tone-per-face step. */
const DRAW = lazy(() => require(R + 'nmc-main-street-plaza-kit/lib/draw.cjs'));
const HOST = lazy(() => { const h = pngLib().load(); addStalls(h); return h; });
const BAKE = lazy(() => require(R + 'nmc-buildings-bake/bake.cjs').load());
function materialSteps(frame, rgba) { const counts = new Map(), fid = frame.gb.fid, on = frame.gb.a, N = fid.length; for (let i = 0; i < N; i++) { if (!on[i]) continue; const id = fid[i] * 16 + frame.gb.sb[i]; let f = counts.get(id); if (!f) counts.set(id, f = new Map()); const j = 4 * i, t = (rgba[j] << 16) | (rgba[j + 1] << 8) | rgba[j + 2]; f.set(t, (f.get(t) || 0) + 1); }
  const tones = new Map(); for (const [id, f] of counts) { let b = -1, bt = 0; for (const [t, n] of f) if (n > b) { b = n; bt = t; } tones.set(id, bt); }
  for (let i = 0; i < N; i++) if (on[i]) { const t = tones.get(fid[i] * 16 + frame.gb.sb[i]), j = 4 * i; rgba[j] = t >> 16; rgba[j + 1] = (t >> 8) & 255; rgba[j + 2] = t & 255; } return rgba; }
function clean(fr, rgba) { const D = DRAW(), im = { w: fr.W, h: fr.H, rgba }, keep = D.wordMask(fr); materialSteps(fr, rgba); D.flatten(im, keep, fr); D.oneTone(im, keep, fr); for (let k = 0; k < 6 && (D.dots(im, keep) || D.trimTones(im, keep, fr) > 1); k++) { D.oneTone(im, keep, fr); D.flatten(im, keep, fr); } return binary(im.rgba); }
/* bulbs and lenses only: the pixels of a face the rig itself marks as an emitter (string bulbs, lantern glass). Three flat steps of the light pass's warm ramp. */
const WARM = [[0xc8, 0x8b, 0x3d], [0xe6, 0xb3, 0x5a], [0xf6, 0xd6, 0x8b]];
function lensGlow(fr) { const gb = fr.gb, EM = fr.mdl.EM, N = fr.W * fr.H, out = new Uint8ClampedArray(N * 4); let any = false;
  for (let i = 0; i < N; i++) { if (!gb.a[i] || !gb.em[i]) continue; const e = EM[gb.em[i]] || ''; if (/^(neon|led)/.test(e)) continue; const cool = /cool|green/.test(e), up = gb.nz[i] > .6; const c = cool ? [0xe8, 0xf4, 0xff] : WARM[up ? 1 : 2]; out.set([c[0], c[1], c[2], 255], i * 4); any = true; } return any ? out : null; }
const lampPx = (fr) => (fr.mdl.lamps || []).map(l => { const C = fr.C, p = l.p, xr = p[0] * C.ct - p[1] * C.st, yr = p[0] * C.st + p[1] * C.ct; return { x: C.ox + xr * C.S, y: C.oy - (yr * C.se + p[2] * C.ce) * C.S, kind: l.c === '#fff1d8' ? 'inside' : 'lamp ' + l.c }; });
/* the pass's own ground shadow, on a frame widened so a tall piece's shadow is not cut at its picture's edge */
const shadowOf = (light, fr) => { let zt = 0; for (const f of fr.mdl.faces) for (const p of f.v) if (p[2] > zt) zt = p[2]; const M = Math.min(150, Math.ceil(zt * 1.1 * 32) + 8), big = Object.assign(Object.create(Object.getPrototypeOf(fr)), fr, { W: fr.W + 2 * M, H: fr.H + 2 * M, C: Object.assign({}, fr.C, { ox: fr.C.ox + M, oy: fr.C.oy + M }) }), s = light.castShadow(big, DAY()); let n = 0; const m = new Uint8Array(s.w * s.h); for (let i = 0; i < m.length; i++) if (s.lv[i] > 0) { m[i] = 1; n++; } return n ? cutMask({ w: s.w, h: s.h, px: big.C.ox, py: big.C.oy, mask: m }) : null; };
const cutMask = (s) => { let x0 = s.w, y0 = s.h, x1 = -1, y1 = -1; for (let i = 0; i < s.mask.length; i++) if (s.mask[i]) { const x = i % s.w, y = (i / s.w) | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } if (x1 < 0) return null; const w = x1 - x0 + 1, h = y1 - y0 + 1, m = new Uint8Array(w * h); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) m[y * w + x] = s.mask[(y + y0) * s.w + x + x0]; return { w, h, px: s.px - x0, py: s.py - y0, mask: m }; };
const size3 = (d, w, dd, h) => [w || (d && d.w) || 0, dd || (d && d.d) || 0, h || (d && d.h) || 0].map(v => +(+v).toFixed(2));
function stores(kind, dir, opts, o) {  o = o || {}; const h = HOST(), NS = h.NmcStores, CP = h.CoastalPass.light, op = Object.assign({}, opts), fr = NS.frame(kind, dir, op), rl = (sky) => clean(fr, new Uint8ClampedArray(CP.relight(fr, sky, { emit: () => 0, lights: [], outline: false })));
  const C = { s: NS.resolve(kind, op), out: [], lamps: [], st: [], dir, floor: 0, indoor: null, win: 0 }; NS.B[kind](C);
  return { w: fr.W, h: fr.H, px: fr.C.ox, py: fr.C.oy, day: rl(DAY()), dusk: rl(DUSK()), glow: lensGlow(fr), shadow: o.noShadow ? null : shadowOf(CP, fr), lamps: lampPx(fr), metres: sizeOf3(fr), rig: o.rig || 'plaza-stores/nmcStores.js + nmc-main-street-plaza-kit', version: NS.revision || '1.1' }; }
function piece(api, key, dir, opts, o) { o = o || {}; const A = api(), op = { ...opts, flat: true, flatPass: true, lit: 0, outline: false, despeckle: true }, r = A.render(key, dir, op), fr = r.frame, L = (r.frame && (HOST().CoastalPass.light));
  const rl = (sky) => clean(fr, new Uint8ClampedArray(A.relight(fr, sky, { lit: 0, outline: false }))); const s = shadowOf({ castShadow: (f, sky) => A.castShadow ? A.castShadow(f, sky) : L.castShadow(f, sky) }, fr);
  let dims = null; try { const b = A.built(key, op); dims = (b.b && b.b.dims) || b.dims || null; } catch (e) { }
  const g = lensGlow(fr); return { w: r.w, h: r.h, px: r.px, py: r.py, day: rl(DAY()), dusk: rl(DUSK()), glow: g, shadow: s, lamps: lensLamps(A, key, dir, opts, r, g), metres: o.metres || sizeOf3(fr), rig: o.rig, version: A.revision || A.VERSION || o.version }; }
const lensLamps = (A, key, dir, opts, r, g) => { if (!g) return []; let n = 0, sx = 0, sy = 0; for (let i = 0; i < r.w * r.h; i++) if (g[i * 4 + 3]) { n++; sx += i % r.w; sy += (i / r.w) | 0; } return n ? [{ x: sx / n, y: sy / n, kind: 'lamp' }] : []; };
const sizeOf3 = (fr) => { const V = fr.mdl.faces.flatMap(f => f.v), q = (i) => Math.max(...V.map(p => p[i])) - Math.min(...V.map(p => p[i])); return [q(0), q(1), Math.max(...V.map(p => p[2]))].map(v => +v.toFixed(2)); };
const setP = (k, d, op, o) => piece(() => BAKE().NmcSetPieces, k, d, op, Object.assign({ rig: 'nmc-set-pieces-kit NmcSetPieces' }, o)), plantP = (k, d, op, o) => piece(() => BAKE().NmcFishPlant, k, d, op, Object.assign({ rig: 'nmc-fish-plant-kit NmcFishPlant' }, o));

/* ---- market stalls. No kit draws a street market stall, so these are ARRANGED here from the stores builder's own parts: its posts, boards,
   crates of produce (TEX.produce), galvanised buckets, enamel and the main street's striped awning cloth with its valance; the coastal
   pass lights them like the shops. Nothing in them is painted by hand. */
function addStalls(host) { const NS = host.NmcStores, { F, box, flat, stick, cyl, lamp, TEX, letters } = NS.lib, B = NS.B, K = NS.KINDS;
  const def = (n, label, foot, fn) => { B[n] = fn; K[n] = { label, foot }; };
  const cloth = (C, e0, e1, n0, n1, z0, z1, ms, sw) => { const vh = .26; for (let e = e0, k = 0; e < e1 - 1e-6; e += sw, k++) { const f = Math.min(e1, e + sw), m = ms[k % ms.length]; F(C, [[e, n0, z0], [f, n0, z0], [f, n1, z1], [e, n1, z1]], m, { tag: 'awning' }); F(C, [[e, n0, z0 - vh], [f, n0, z0 - vh], [f, n0, z0], [e, n0, z0]], m, { tag: 'awning.valance' }); F(C, [[f, n1, z0 + .1], [e, n1, z0 + .1], [e, n1, z1], [f, n1, z1]], m, { tag: 'awning.back' }); }
    for (const s of [0, 1]) { const e = s ? e1 : e0, P = [[e, n0, z0 - .02], [e, n1, z0 - .02], [e, n1, z1]]; F(C, s ? P : P.slice().reverse(), ms[s ? (Math.ceil((e1 - e0) / sw) - 1) % ms.length : 0], { tag: 'awning.end' }); } };
  const crateOf = (C, e, n, z, w, d, m, tilt) => { box(C, e - w / 2, e + w / 2, n - d / 2, n + d / 2, z, z + .16, 'wood', { tag: 'crate', tex: TEX.boards, noTop: true }); F(C, [[e - w / 2 + .03, n - d / 2 + .03, z + .15], [e + w / 2 - .03, n - d / 2 + .03, z + .15], [e + w / 2 - .03, n + d / 2 - .03, z + .15 + (tilt || .06)], [e - w / 2 + .03, n + d / 2 - .03, z + .15 + (tilt || .06)]], m, { tag: 'crate.produce', tex: TEX.produce, uv: [[e, 0], [e + w, 0], [e + w, d], [e, d]] }); };
  const frame = (C, w, d, zf, zb, ms, o) => { for (const [x, y, z] of [[-w / 2, -d / 2 + .3, zf - .02], [w / 2, -d / 2 + .3, zf - .02], [-w / 2, d / 2, zb - .1], [w / 2, d / 2, zb - .1]]) stick(C, [x, y, 0], [x, y, z - .02], .07, o.post || 'wood', { tag: 'stall.post' }); cloth(C, -w / 2 - .18, w / 2 + .18, -d / 2 + .1, d / 2 + .1, zf, zb, ms, o.sw || .4);
    if (o.bulbs !== false) for (let i = 0; i < (o.nb || 3); i++) { const e = -w / 2 + w * (i + .5) / (o.nb || 3); stick(C, [e, -d / 2 + .16, zf + .02], [e, -d / 2 + .16, zf - .3], .02, 'dark', { tag: 'stall.flex' }); box(C, e - .055, e + .055, -d / 2 + .1, -d / 2 + .21, zf - .44, zf - .32, 'cream', { tag: 'stall.bulb', em: 'glow:amber' }); lamp(C, e, -d / 2 + .16, zf - .4, '#ffcf8a', .35, 2.4); } };
  const counter = (C, w, n0, n1, h, m, skirt) => { box(C, -w / 2 + .05, w / 2 - .05, n0, n1, h - .07, h, m || 'wood', { tag: 'stall.counter', tex: TEX.boards }); if (skirt) { box(C, -w / 2 + .08, w / 2 - .08, n0 + .04, n0 + .08, .08, h - .07, skirt, { tag: 'stall.skirt' }); for (const s of [-1, 1]) box(C, s * (w / 2 - .1) - .02, s * (w / 2 - .1) + .02, n0 + .06, n1 - .04, .08, h - .07, skirt, { tag: 'stall.side' }); } else for (const s of [-1, 1]) for (const y of [n0 + .08, n1 - .08]) stick(C, [s * (w / 2 - .15), y, 0], [s * (w / 2 - .15), y, h - .07], .06, 'wood', { tag: 'stall.leg' }); };
  def('lf_stall', 'Market stall', [-1.6, 1.6, -1.2, 1], function (C) { const o = C.s.o, w = o.w || 2.6, d = o.d || 1.7, ms = o.ms || ['awnG', 'cream'], k = o.k || 'produce'; frame(C, w, d, 2.2, 2.5, ms, o);
    if (k === 'produce') { counter(C, w, -d / 2, -.05, .72, 'wood', o.skirt); const g = o.goods || ['prodR', 'prodO', 'prodG', 'prodY']; g.forEach((m, i) => { const cw = (w - .2) / g.length, e = -w / 2 + .1 + cw * (i + .5); crateOf(C, e, -d / 2 + .3, .72, cw - .05, .5, m); }); counter(C, w, .05, .55, 1.02, 'wood'); const g2 = o.goods2 || ['prodP', 'prodG', 'prodR']; g2.forEach((m, i) => { const cw = (w - .3) / g2.length, e = -w / 2 + .15 + cw * (i + .5); crateOf(C, e, .3, 1.02, cw - .06, .42, m); }); for (const [e, m] of [[-w / 2 + .3, 'prodO'], [w / 2 - .35, 'prodG']]) crateOf(C, e, -d / 2 - .32, 0, .5, .4, m); }
    else if (k === 'fish') { counter(C, w, -d / 2, .1, .82, 'steel', o.skirt || 'white'); F(C, [[-w / 2 + .1, -d / 2 + .05, .84], [w / 2 - .1, -d / 2 + .05, .84], [w / 2 - .1, .05, 1.02], [-w / 2 + .1, .05, 1.02]], 'white', { tag: 'fish.ice' }); const nf = o.nf || 6; for (let i = 0; i < nf; i++) for (let r = 0; r < 2; r++) { const e = -w / 2 + .28 + i * (w - .56) / (nf - 1), n = -d / 2 + .24 + r * .34, z = .9 + r * .085; stick(C, [e - .1, n - .09, z], [e + .1, n + .09, z + .03], .1, (i + r) % 3 === 0 ? 'rose' : (i + r) % 3 === 1 ? 'slate' : 'steel', { tag: 'fish.fish' }); }
      box(C, w / 2 - .42, w / 2 - .12, .2, .45, .82, 1.15, 'enamel', { tag: 'fish.scale' }); box(C, -w / 2 + .1, w / 2 - .1, d / 2 - .06, d / 2, 0, 1.0, 'blue', { tag: 'fish.back', noTop: true }); box(C, -w / 2 + .05, -w / 2 + .65, -d / 2 - .55, -d / 2 - .12, 0, .32, 'blue', { tag: 'fish.tote', top: 'white' }); }
    else if (k === 'bread') { counter(C, w, -d / 2, 0, .8, 'wood', o.skirt || 'cream'); for (let i = 0; i < 4; i++) { const cw = (w - .2) / 4, e = -w / 2 + .1 + cw * (i + .5); box(C, e - cw / 2 + .03, e + cw / 2 - .03, -d / 2 + .06, -d / 2 + .56, .8, .9, 'cord', { tag: 'bread.tray' }); for (let r = 0; r < 2; r++) cyl(C, e, -d / 2 + .2 + r * .22, .12, .9, 1.0, 7, i % 2 ? 'prodBr' : 'cord', { tag: 'bread.loaf', top: i % 2 ? 'cord' : 'cream' }); } for (const z of [1.05, 1.4]) { box(C, -w / 2 + .12, w / 2 - .12, .25, .55, z - .04, z, 'wood', { tag: 'bread.shelf' }); for (let e = -w / 2 + .3, i = 0; e < w / 2 - .2; e += .3, i++) box(C, e - .1, e + .1, .28, .5, z, z + .14, i % 3 === 1 ? 'cord' : 'prodBr', { tag: 'bread.loaf' }); } for (const s of [-1, 1]) stick(C, [s * (w / 2 - .15), .4, 0], [s * (w / 2 - .15), .4, 1.4], .05, 'wood', { tag: 'bread.upright' }); }
    else if (k === 'flowers') { const BL = ['pink', 'red', 'yel', 'prodP', 'white', 'rose']; for (let t = 0; t < 3; t++) { box(C, -w / 2 + .08, w / 2 - .08, -d / 2 + t * .36, d / 2 - .1, t * .3, (t + 1) * .3, 'wood', { tag: 'stand.step', tex: TEX.boards }); const nn = o.n || 6; for (let i = 0; i < nn; i++) { const e = -w / 2 + .3 + i * (w - .6) / (nn - 1), n = -d / 2 + .18 + t * .36, z = (t + 1) * .3; cyl(C, e, n, .11, z, z + .24, 7, 'galv', { tag: 'stand.bucket', top: 'leaf' }); cyl(C, e, n, .16, z + .24, z + .46, 7, 'leaf', { tag: 'stand.bunch', top: BL[(i + t * 2) % 6] }); } } }
    else { counter(C, w, -d / 2, .05, .78, 'wood', o.skirt || 'navy'); const M = o.goods || ['teal', 'red', 'cream', 'yel', 'navy']; for (let i = 0; i < 9; i++) { const e = -w / 2 + .3 + (i % 5) * (w - .6) / 4 + (i > 4 ? .2 : 0), n = i > 4 ? -.15 : -d / 2 + .22, r = i % 3 === 0 ? .1 : .075, h = i % 2 ? .22 : .14; if (e < w / 2 - .1) cyl(C, e, n, r, .78, .78 + h, 7, M[i % M.length], { tag: 'ware.pot', top: M[(i + 1) % M.length] }); }
      stick(C, [-w / 2, .5, 1.75], [w / 2, .5, 1.75], .04, 'wood', { tag: 'ware.rail' }); for (let i = 0; i < 5; i++) { const e = -w / 2 + .3 + i * (w - .6) / 4; F(C, [[e - .18, .48, 1.15], [e + .18, .48, 1.15], [e + .18, .48, 1.73], [e - .18, .48, 1.73]], M[(i + 2) % M.length], { tag: 'ware.cloth' }); F(C, [[e + .18, .5, 1.15], [e - .18, .5, 1.15], [e - .18, .5, 1.73], [e + .18, .5, 1.73]], M[(i + 2) % M.length], { tag: 'ware.cloth' }); } }
    if (o.word) { box(C, -w / 2 + .2, w / 2 - .2, -d / 2 + .06, -d / 2 + .09, 1.92, 2.2, o.sm || 'navy', { tag: 'sign.board' }); letters(C, o.word, 0, -d / 2 + .06, 1.97, 1, 'trimW', { d: .02 }); }
    C.dims = { w: w + .36, d: d + .5, h: 2.65, floor: 0 }; });
  def('lf_bunting', 'Bunting on two poles', [-3, 3, -.2, .2], function (C) { const o = C.s.o, w = o.w || 5, h = o.h || 3.4, ms = ['red', 'cream', 'navy', 'yel', 'teal']; for (const s of [-1, 1]) { stick(C, [s * w / 2, 0, 0], [s * w / 2, 0, h], .07, 'trimW', { tag: 'bunting.pole' }); } const n = Math.round(w / .36); let p = null; for (let i = 0; i <= n; i++) { const t = i / n, q = [-w / 2 + w * t, 0, h - .08 - .45 * Math.sin(Math.PI * t)]; if (p) { stick(C, p, q, .02, 'dark', { tag: 'bunting.line' }); const a = p[0] + .04, b = q[0] - .04, z = (p[2] + q[2]) / 2 - .02; F(C, [[(a + b) / 2, -.01, z - .34], [b, -.01, z], [a, -.01, z]], ms[i % 5], { tag: 'bunting.flag' }); F(C, [[(a + b) / 2, .01, z - .34], [a, .01, z], [b, .01, z]], ms[i % 5], { tag: 'bunting.flag' }); } p = q; } C.dims = { w, d: .2, h, floor: 0 }; });
  def('lf_string', 'String lights on two poles', [-3, 3, -.2, .2], function (C) { const o = C.s.o, w = o.w || 6, h = o.h || 3.2; for (const s of [-1, 1]) stick(C, [s * w / 2, 0, 0], [s * w / 2, 0, h], .07, 'iron', { tag: 'string.pole' }); const nn = Math.round(w / .75); let p = null; for (let i = 0; i <= nn; i++) { const t = i / nn, q = [-w / 2 + w * t, 0, h - .05 - .4 * Math.sin(Math.PI * t)]; if (p) stick(C, p, q, .02, 'dark', { tag: 'string' }); p = q; if (i && i < nn) { box(C, q[0] - .045, q[0] + .045, -.045, .045, q[2] - .13, q[2] - .02, 'cream', { tag: 'string.bulb', em: 'glow:amber' }); lamp(C, q[0], 0, q[2] - .12, '#ffcf8a', .22, 2); } } C.dims = { w, d: .2, h, floor: 0 }; }); }


/* ---- day to dusk for rigs with a fixed key. The vehicle rigs, the bird rig and the baked street sprites are drawn in one light. Their dusk
   is a per-pixel, per-channel map fitted by least squares on the coastal pass's own day and dusk of the same pixels (14 pieces from the
   plaza and grocery walk incl. four msCar, three facings each, 185 colour pairs): R' = .4417 R + 27.9, G' = .4431 G + 27.8,
   B' = .4368 B + 40.9. RMS error 15 / 12 / 9 of 255, no bias. (A bare multiply, .641 .667 .783, misses the haze the pass adds: rms 20/16/20.) */
const DKM = [[.4417, 27.94], [.4431, 27.77], [.4368, 40.89]];
DK = (c) => c.map((v, k) => Math.round(clamp(v * DKM[k][0] + DKM[k][1], 0, 255)));
function duskMap(day) { const o = new Uint8ClampedArray(day.length); for (let i = 0; i < day.length; i += 4) if (day[i + 3]) { for (let k = 0; k < 3; k++) o[i + k] = Math.round(day[i + k] * DKM[k][0] + DKM[k][1]); o[i + 3] = 255; } return o; }
/* a mesh's shadow on level ground from the day sun (the projection rig 12 uses for its people): faces in metres, x right, y ahead, z up */
/* headings of the vehicle, cargo and wharf-decor rigs run counter-clockwise: 0 north (tail to the camera), 2 WEST, 4 south, 6 EAST */
/* the sky counts its y toward the camera: shadows run east and a little south, as every kit that casts its own does */
function meshShadow(faces, dir) { const sky = DAY(), a = (dir * 45) * Math.PI / 180, c = Math.cos(a), s = Math.sin(a), k = sky.shear || [.859, .201], tris = []; let x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
  for (const f of faces) { const P = f.v.map(p => { const e = p[0] * c - p[1] * s, n = p[0] * s + p[1] * c, z = Math.max(0, p[2]), q = [(e - sky.sunW[0] / sky.sunW[2] * z) * 32, -(n + sky.sunW[1] / sky.sunW[2] * z) * S40]; if (q[0] < x0) x0 = q[0]; if (q[0] > x1) x1 = q[0]; if (q[1] < y0) y0 = q[1]; if (q[1] > y1) y1 = q[1]; return q; }); for (let t = 1; t + 1 < P.length; t++) tris.push([P[0], P[t], P[t + 1]]); }
  const X0 = Math.floor(x0) - 1, Y0 = Math.floor(y0) - 1, w = Math.ceil(x1) - X0 + 2, h = Math.ceil(y1) - Y0 + 2, m = new Uint8Array(w * h);
  for (const [A, B, C] of tris) { const ar = (B[0] - A[0]) * (C[1] - A[1]) - (C[0] - A[0]) * (B[1] - A[1]); if (Math.abs(ar) < 1e-6) continue; const bx0 = Math.max(0, Math.floor(Math.min(A[0], B[0], C[0])) - X0), bx1 = Math.min(w - 1, Math.ceil(Math.max(A[0], B[0], C[0])) - X0), by0 = Math.max(0, Math.floor(Math.min(A[1], B[1], C[1])) - Y0), by1 = Math.min(h - 1, Math.ceil(Math.max(A[1], B[1], C[1])) - Y0);
    for (let y = by0; y <= by1; y++) for (let x = bx0; x <= bx1; x++) { const px = X0 + x + .5, py = Y0 + y + .5, u = ((B[0] - px) * (C[1] - py) - (C[0] - px) * (B[1] - py)) / ar, v = ((C[0] - px) * (A[1] - py) - (A[0] - px) * (C[1] - py)) / ar; if (u >= -1e-6 && v >= -1e-6 && 1 - u - v >= -1e-6) m[y * w + x] = 1; } }
  return cutMask({ w, h, px: -X0, py: -Y0, mask: m }); }

/* ---- VEHICLES ---------------------------------------------------------------------------------------------------------------- */
const rigIn = (file, glob, patch) => lazy(() => { const ctx = vm.createContext({ console }); let src = read(file); if (patch) src = patch(src); vm.runInContext(src, ctx, { filename: file }); return ctx[glob]; });
const open4 = (glob) => (src) => { const n = src.replace(`root.${glob} = {`, `root.${glob} = { __build: build, __mats: makeMats, __draw: (dir, o, xf, xm) => { const s = resolve(o), B = camBasis({ dir, elev: o.elev, yaw: s.yaw }); return toRGBA(post(paint(build(s).concat(xf || []), B, Object.assign(makeMats(s), xm || {}), s), s)); },`); if (n === src) throw new Error('patch ' + glob); return n; };
const CARS = { sedan: rigIn('sedan-kit/sedanIsoRig.js', 'SedanIso', open4('SedanIso')), suv: rigIn('suv-kit/suvIsoRig.js', 'SuvIso', open4('SuvIso')), van: rigIn('family-van-kit/familyVanIsoRig.js', 'FamilyVanIso', open4('FamilyVanIso')), forklift: rigIn('forklift-kit/forkliftIsoRig.js', 'ForkliftIso', open4('ForkliftIso')) };
/* the modern pickup still ships an ordered dither: switched to the nearest step like its fleet-mates' FLAT_TONES */
const MT = rigIn('modern2500-kit/modern2500.rig.js', 'ModernTruck2500', (src) => noDither(src));
const FL2 = {}; for (const [k, f, g] of [['cube', 'cube/cubeIsoRig.js', 'CubeIso'], ['fish', 'fish/landingsReeferIsoRig.js', 'LandingsReeferIso'], ['oil', 'oil/oilIsoRig.js', 'OilIso'], ['panel', 'panel/panelIsoRig.js', 'PanelIso'], ['stake', 'stake/stakeIsoRig.js', 'StakeIso'], ['service', 'service/serviceIsoRig.js', 'ServiceIso'], ['highroof', 'highroof/highroofIsoRig.js', 'HighroofIso'], ['pickup', 'pickup/pickupIsoRig.js', 'PickupIso']]) FL2[k] = rigIn('road-fleet-kit-2/' + f, g);
const CARGO = lazy(() => { const ctx = vm.createContext({ console }); for (const f of ['carry-shellfish-kit/solid.js', 'carry-shellfish-kit/containers.js']) vm.runInContext(read(f), ctx, { filename: f }); try { for (const f of ['deck-loop-kit/Art/isoSolid.js', 'deck-crate-kit/deckPotRig.js']) vm.runInContext(read(f), ctx, { filename: f }); } catch (e) { } vm.runInContext(read('fleet-cargo-kit/fleetCargoIsoRig.js'), ctx, { filename: 'fleetCargoIsoRig.js' }); return { A: ctx.FleetCargoIso, loads: JSON.parse(read('fleet-cargo-kit/loads.json')) }; });
const cargoFaces = (key, at, head) => { const { A } = CARGO(); return A.place(A.cargo(key), at || { x: 0, y: 0, z: 0 }, head || 0).map(f => ({ ...f, mat: 'cg_' + f.mat })); };
const cargoMats = () => { const { A } = CARGO(), o = {}; for (const k of Object.keys(A.MATS)) o['cg_' + k] = A.MATS[k]; return o; };
/* the lit lenses: the pixels the rig's own night render paints in its lamp ramps */
const HEADC = ['#c09a2c', '#efd06a', '#fdf0b6', '#eef6f4', '#d6eaf2', '#ffffff', '#eef7f6', '#cfe3ea'], TAILC = ['#c93c2a', '#e4573f', '#a52a1d', '#7d1c14', '#e44a29'], AMBC = ['#e8b23a', '#efb951', '#b0771f', '#cc9633', '#e5b455'];
function lenses(day, night, w, h) { const out = new Uint8ClampedArray(day.length), kind = new Uint8Array(w * h), hx = (i) => '#' + [night[i], night[i + 1], night[i + 2]].map(v => v.toString(16).padStart(2, '0')).join('').toLowerCase(); let any = 0;
  for (let j = 0; j < w * h; j++) { const i = j * 4; if (!night[i + 3]) continue; const c = hx(i), k = HEADC.includes(c) ? 1 : TAILC.includes(c) ? 2 : AMBC.includes(c) ? 3 : 0; if (!k) continue; const v = k === 1 ? [0xfd, 0xf0, 0xb6] : k === 2 ? [0xe4, 0x57, 0x3f] : [0xe8, 0xb2, 0x3a]; out.set([...v, 255], i); kind[j] = k; any++; }
  const seen = new Uint8Array(w * h), lamps = []; for (let j = 0; j < w * h; j++) { if (!kind[j] || seen[j]) continue; const k = kind[j], st = [j]; seen[j] = 1; let n = 0, sx = 0, sy = 0; while (st.length) { const q = st.pop(), x = q % w, y = (q / w) | 0; n++; sx += x; sy += y; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const r = Y * w + X; if (kind[r] === k && !seen[r]) { seen[r] = 1; st.push(r); } } } if (n >= 2) lamps.push({ x: sx / n, y: sy / n, kind: k === 1 ? 'headlamp' : k === 3 ? 'amber marker' : 'tail lamp' }); }
  return { glow: any ? out : null, lamps }; }
const rgbaOf = (r) => new Uint8ClampedArray(r.rgba || r);
function vehicle(d) { let r, day, night, faces, rig, version, metres, W, HH, pv;
  if (CARS[d.rig]) { r = CARS[d.rig](); const o = Object.assign({}, r.PRESETS[d.preset] || {}, d.opts || {}), xf = d.extra ? d.extra(r, o) : [], xm = xf.length ? cargoMats() : {}; day = rgbaOf(r.__draw(d.dir, o, xf, xm)); night = rgbaOf(r.__draw(d.dir, Object.assign({}, o, { night: true }), xf, xm)); faces = r.__build(r.resolve(o)).concat(xf); rig = { sedan: 'sedan-kit/sedanIsoRig.js', suv: 'suv-kit/suvIsoRig.js', van: 'family-van-kit/familyVanIsoRig.js', forklift: 'forklift-kit/forkliftIsoRig.js' }[d.rig]; version = 'fleet, newest of its body'; }
  else if (d.rig === 'modern') { r = MT(); const o = Object.assign({}, r.PRESETS[d.preset] || {}, d.opts || {}); day = rgbaOf(r.render(d.dir, o)); night = rgbaOf(r.render(d.dir, Object.assign({}, o, { night: true }))); faces = r.mesh(o).faces.map(f => ({ v: f.vertices })); rig = 'modern2500-kit/modern2500.rig.js'; version = r.version + ', dither off'; patches(r.W, r.H, binary(day), 4); }
  else { r = FL2[d.rig](); const o = Object.assign({ variant: d.variant }, d.paint ? { paint: d.paint } : {}, d.opts || {}), base = r.mesh(o); let xf = [];
    if (d.load) { const sc = JSON.parse(read('road-fleet-kit-2/' + d.rig + '/' + d.variant + '.gameplay.json')), bay = sc.cargo.bays[0], slots = d.load.box ? bay.containerSlots : bay.palletSlots; slots.forEach((q, i) => { const k = d.load.keys[i % d.load.keys.length]; if (k) for (let n = 0; n < (d.load.stack || 1); n++) xf.push(...cargoFaces(k, { x: q.anchor.x, y: q.anchor.y, z: q.anchor.z + n * (CARGO().loads[k] || { height: .3 }).height }, q.heading)); }); }
    const draw = (oo) => rgbaOf(r.raster(d.dir, r.mesh(oo).concat(xf), Object.assign({}, r.makeMats(r.resolve(oo)), cargoMats()), oo.yaw)); day = draw(o); night = draw(Object.assign({}, o, { night: true })); faces = base.concat(xf); rig = 'road-fleet-kit-2/' + d.rig; version = 'kit 2 (12-13)'; }
  W = r.W; HH = r.H; pv = r.pivot; const V = faces.flatMap(f => f.v), sp = (i) => Math.max(...V.map(p => p[i])) - Math.min(...V.map(p => p[i])); metres = [sp(0), sp(1), Math.max(...V.map(p => p[2]))].map(v => +v.toFixed(2)); binary(day); binary(night); const L = lenses(day, night, W, HH);
  return { w: W, h: HH, px: pv.x, py: pv.y, day, dusk: duskMap(day), glow: L.glow, shadow: meshShadow(faces, d.dir), lamps: L.lamps, metres, rig, version }; }
/* a dropped trailer on its landing gear (trailer-kit-2, 12-13). THIS kit turns CLOCKWISE (2 = nose east), unlike the trucks. Unhitched, it has no power: no glow */
const TR2 = lazy(() => { const o = {}; for (const f of ['reefer', 'dry_van']) { const c = vm.createContext({ console }); vm.runInContext(noDither(read('trailer-kit-2/' + f + '/' + f + '.rig.js')), c); o[f] = c[f === 'reefer' ? 'ReeferTrailerIso' : 'DryVanTrailerIso']; } return o; });
function trailer(f, body, dir, paint) { const T = TR2()[f], o = { body, paint, gear: 1 }, C = T.cellOf(body), day = binary(rgbaOf(T.render(dir, o))), faces = T.assembly(T.resolve(o)).faces, V = faces.flatMap(q => q.v), sp = (i) => Math.max(...V.map(p => p[i])) - Math.min(...V.map(p => p[i]));
  return { w: C.W, h: C.H, px: C.pivot.x, py: C.pivot.y, day, dusk: duskMap(day), glow: null, lamps: [], shadow: meshShadow(faces, (8 - dir) % 8), metres: [sp(0), sp(1), Math.max(...V.map(p => p[2]))].map(v => +v.toFixed(2)), rig: 'trailer-kit-2/' + f, version: 'kit 2 (12-13)' }; }
/* ---- CARGO : FleetCargoIso (fleet-cargo-kit, 12-21), painted by the road fleet's own flat raster ------------------------------- */
function cargoCell(list, dir) { const r = FL2.stake(), faces = list.flatMap(([k, x, y, z, h]) => cargoFaces(k, { x: x || 0, y: y || 0, z: z || 0 }, h || 0)), day = binary(rgbaOf(r.raster(dir == null ? 4 : dir, faces, cargoMats()))); const V = faces.flatMap(f => f.v), sp = (i) => Math.max(...V.map(p => p[i])) - Math.min(...V.map(p => p[i]));
  return { w: r.W, h: r.H, px: r.pivot.x, py: r.pivot.y, day, dusk: duskMap(day), glow: null, lamps: [], shadow: meshShadow(faces, dir == null ? 4 : dir), metres: [sp(0), sp(1), sp(2)].map(v => +v.toFixed(2)), rig: 'fleet-cargo-kit/fleetCargoIsoRig.js', version: '12-21' }; }


/* ---- older prop kits (wharf decor, utility) : no newer kit draws these things. Their painter's ordered dither is switched to the nearest
   ramp step, the mechanism the vehicle, bird and trap rigs already ship as FLAT_TONES, then lone pixels take their neighbours' tone. ------- */
function noDither(src) { return src.replace('let idx; if(flat){ idx=Math.round(fi); }', 'let idx; if(true){ idx=Math.round(fi); }'); }
const WDF = lazy(() => { const ctx = vm.createContext({ console }); vm.runInContext(noDither(read('iso-rig-pack/wharf-decor-iso/wharfDecorRig.js')).replace('root.WharfDecor = {', 'root.WharfDecor = { __resolve: resolve,'), ctx); return ctx.WharfDecor; });
const UTF = lazy(() => { const ctx = vm.createContext({ console }); let s = noDither(read('iso-rig-pack/utility-iso/utilityIsoRig.js')); const g = /root\.(\w+) *= *\{/.exec(s)[1]; vm.runInContext(s.replace(`root.${g} = {`, `root.${g} = { __resolve: resolve,`), ctx); return ctx[g]; });
function despeck(w, h, rgba) { DRAW().flatten({ w, h, rgba }, null, null); return rgba; }
/* a lone texture speck: a patch under n px walled by one other tone takes that tone */
function patches(w, h, px, n) { const N = w * h, c = (i) => px[i * 4 + 3] ? (px[i * 4] << 16 | px[i * 4 + 1] << 8 | px[i * 4 + 2]) : -1; for (let pass = 0; pass < 3; pass++) { const seen = new Uint8Array(N); let ch = 0; for (let s = 0; s < N; s++) { const t = c(s); if (t < 0 || seen[s]) continue; const P = [s]; seen[s] = 1; const wall = new Map(); let x0 = w, x1 = 0, y0 = h, y1 = 0, edge = 0; for (let k = 0; k < P.length; k++) { const i = P[k], x = i % w, y = (i / w) | 0; x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const j = Y * w + X, q = c(j); if (q === t) { if (!seen[j]) { seen[j] = 1; P.push(j); } } else if (q < 0) edge++; else wall.set(q, (wall.get(q) || 0) + 1); } } if (P.length >= n || !wall.size) continue; let b = -1, bn = 0; for (const [q, m] of wall) if (m > bn) { bn = m; b = q; } if (bn < 2) continue; for (const i of P) { px[i * 4] = b >> 16; px[i * 4 + 1] = (b >> 8) & 255; px[i * 4 + 2] = b & 255; } ch++; } if (!ch) break; } return px; }
function decor(get, name, dir, opts, o) { o = o || {}; const A = get(), op = Object.assign({ weather: .25, outline: false }, opts), day = despeck(A.W, A.H, patches(A.W, A.H, binary(rgbaOf(A.render(name, dir, op))), 4)), s = A.__resolve(name, op), faces = []; A.PROPS[name].build(faces, s); const V = faces.flatMap(f => f.v), sp = (i) => Math.max(...V.map(p => p[i])) - Math.min(...V.map(p => p[i]));
  let L = { glow: null, lamps: [] }; if (o.lamp) { const night = binary(rgbaOf(A.render(name, dir, Object.assign({}, op, { night: true })))), set = o.lamp; const g = new Uint8ClampedArray(day.length); let n = 0, sx = 0, sy = 0; for (let j = 0; j < A.W * A.H; j++) { const i = j * 4, hx = '#' + [night[i], night[i + 1], night[i + 2]].map(v => v.toString(16).padStart(2, '0')).join(''); if (night[i + 3] && set.includes(hx.toLowerCase())) { const k = Math.max(0, set.indexOf(hx.toLowerCase())); g.set([...WARM[Math.min(2, k)], 255], i); n++; sx += j % A.W; sy += (j / A.W) | 0; } } if (n) L = { glow: g, lamps: [{ x: sx / n, y: sy / n, kind: 'lamp' }] }; }
  return { w: A.W, h: A.H, px: A.pivot.x, py: A.pivot.y, day, dusk: duskMap(day), glow: L.glow, lamps: L.lamps, shadow: meshShadow(faces, dir), metres: [sp(0), sp(1), Math.max(...V.map(p => p[2]))].map(v => +v.toFixed(2)), rig: get === UTF ? 'iso-rig-pack/utility-iso/utilityIsoRig.js' : 'iso-rig-pack/wharf-decor-iso/wharfDecorRig.js', version: '12-05 geometry, dither off' }; }

/* ---- BIRDS : seagullIsoRig.js / cormorantIsoRig.js (flat stepped tones, ruling 12-05) ------------------------------------------- */
const GULL = rigIn('seagullIsoRig.js', 'SeagullIso'), CORM = rigIn('cormorantIsoRig.js', 'CormorantIso');
function bird(get, anim, frame, dir, o) { const A = get(), wet = o && o.wet; const day = binary(rgbaOf(A.render(dir, { anim, frame, waterZ: wet ? 0 : null }))); return { w: A.W, h: A.H, px: A.pivot.x, py: A.pivot.y, day, dusk: duskMap(day), glow: null, lamps: [], shadow: null, metres: [A.BODY.wingspan_m, A.BODY.length_m], rig: get === GULL ? 'seagullIsoRig.js' : 'cormorantIsoRig.js', version: 'flat tones 12-05', alt: (A.MOTION[anim] || {}).alt }; }

/* ---- TREES : TreeRig6 (pass 6), lit by its own light(). Its night greens carry no tint of the sky, on purpose: in the game the
   day and night grade is laid over the whole frame afterwards. This picture has no such last step, so at dusk the tree takes the same
   day-to-dusk map as every other piece drawn in one light. */
const TREE = lazy(() => loadInto(vm.createContext({ console }), ['treeIsoRig4.js', 'treeMaps4.js', 'treeIsoRig6.js']).TreeRig6);
function tree(key, stage, variant, state) { const T = TREE(), fr = T.frame(key, { stage, variant }), pv = fr.pivot, a = (s) => binary(new Uint8ClampedArray(T.light(fr, s, { state: state || 'summer' }))); const s = T.castShadow(fr, DAY()), m = new Uint8Array(s.w * s.h); for (let i = 0; i < m.length; i++) m[i] = s.a[i] ? 1 : 0; const day = a(DAY()); let top = 0; for (let i = 0; i < day.length; i += 4) if (day[i + 3]) { top = Math.floor(i / 4 / fr.w); break; }
  return { w: fr.w, h: fr.h, px: pv[0] != null ? pv[0] : pv.x, py: pv[1] != null ? pv[1] : pv.y, day, dusk: duskMap(day), glow: null, lamps: [], shadow: { w: s.w, h: s.h, px: -s.x0, py: -s.y0, mask: m }, metres: [+(fr.w / 32).toFixed(1), +(fr.w / 32).toFixed(1), +(T.model(key, { stage, variant }).H / 32).toFixed(1)], rig: 'treeIsoRig6.js (tree-rig-kit-v6)', version: 'pass 6' }; }

/* tree rig pass 7: a tree grows by where it stands. `yard` by a street or a garden, `mature` in the wood, `coast` on the shore.
   The cells named y_... are these; the first scenes keep pass 6. */
const TREE7 = lazy(() => loadInto(vm.createContext({ console }), ['weatherSky.js', 'treeIsoRig7.js']).TreeRig7);
/* New Scotland: a winter picture of the same tree or plant, laid on the summer picture's own cell by its foot (what falls outside is cut) */
const onto = (w, h, px, py, W2, H2, qx, qy, src) => { const o = new Uint8ClampedArray(w * h * 4); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X = x - px + qx, Y = y - py + qy; if (X < 0 || Y < 0 || X >= W2 || Y >= H2) continue; const a = (Y * W2 + X) * 4, b = (y * w + x) * 4; o[b] = src[a]; o[b + 1] = src[a + 1]; o[b + 2] = src[a + 2]; o[b + 3] = src[a + 3]; } return o; };
function tree7w(key, habit, variant, size, w, h, px, py) { const T = TREE7(); let st = 'bare', fr; try { fr = T.frame(key, { habit, variant, state: st, size, snow: .7 }); } catch (e) { st = 'summer'; fr = T.frame(key, { habit, variant, state: st, size, snow: .7 }); } const pv = fr.pivot, r = binary(new Uint8ClampedArray(T.light(fr, WS().at({ time: 13, cloud: .25, wind: .3 }), { state: st, snow: .7 }))); return onto(w, h, px, py, fr.w, fr.h, pv[0] != null ? pv[0] : pv.x, pv[1] != null ? pv[1] : pv.y, r); }
function tree7(key, habit, variant, size) { const T = TREE7(), fr = T.frame(key, { habit, variant, state: 'summer', size }), pv = fr.pivot, day = binary(new Uint8ClampedArray(T.light(fr, DAY(), { state: 'summer' }))), s = T.castShadow(fr, DAY()), m = new Uint8Array(s.w * s.h); for (let i = 0; i < m.length; i++) m[i] = s.a[i] ? 1 : 0;
  return { w: fr.w, h: fr.h, px: pv[0] != null ? pv[0] : pv.x, py: pv[1] != null ? pv[1] : pv.y, day, winter: tree7w(key, habit, variant, size, fr.w, fr.h, pv[0] != null ? pv[0] : pv.x, pv[1] != null ? pv[1] : pv.y), dusk: duskMap(day), glow: null, lamps: [], shadow: { w: s.w, h: s.h, px: -s.x0, py: -s.y0, mask: m }, metres: [+(fr.w / 32).toFixed(1), +(fr.w / 32).toFixed(1), +(fr.h / 24.5).toFixed(1)], rig: 'treeIsoRig7.js (tree-rig-kit-v7)', version: 'pass 7' }; }

/* ---- PLANTING : garden plants pass 5 (docs/art/rigs/plants, 12-20); hedges and flower clumps from the tavern street kit ------------- */
const PLANT = lazy(() => loadInto(vm.createContext({ console }), ['plants/plantIsoRig5.js']).PlantRig5), PLANT6 = lazy(() => loadInto(vm.createContext({ console }), ['weatherSky.js', 'plants-land-6/landPlantRig6.js']).LandPlantRig6);
function plantW(P, key, variant, stage, w, h, pv) { const fr = P.frame(key, { variant, stage: stage || 'mature', season: 'winter', snow: .6 }), v = fr.v, q = fr.mdl.pivot; return onto(w, h, pv.x != null ? pv.x : pv[0], pv.y != null ? pv.y : pv[1], v.w, v.h, q.x != null ? q.x : q[0], q.y != null ? q.y : q[1], binary(new Uint8ClampedArray(P.relight(fr, WS().at({ time: 13, cloud: .25, wind: .3 }), { snow: .6 })))); }
function plant(key, variant, stage, season, rig6) { const P = rig6 ? PLANT6() : PLANT(), fr = P.frame(key, { variant, stage: stage || 'mature', season: season || 'summer' }), v = fr.v, a = (s) => binary(new Uint8ClampedArray(P.relight(fr, s, {}))); const day = a(DAY()); let sh = null; try { const s = P.castShadow(fr, DAY()); const w = s.w || s.W, h = s.h || s.H, A = s.a || s.lv || s.mask, m = new Uint8Array(w * h); for (let i = 0; i < m.length; i++) m[i] = A[i] > 1 ? 1 : 0; sh = { w, h, px: fr.mdl.pivot.x - s.x0, py: fr.mdl.pivot.y - s.y0, mask: m }; } catch (e) { } const pv = fr.mdl.pivot; return { w: v.w, h: v.h, px: pv.x != null ? pv.x : pv[0] != null ? pv[0] : v.px, py: pv.y != null ? pv.y : pv[1] != null ? pv[1] : v.py, day, winter: rig6 ? plantW(P, key, variant, stage, v.w, v.h, pv) : null, dusk: a(DUSK()), glow: null, lamps: [], shadow: sh, metres: [+(v.w / 32).toFixed(2), +(v.w / 32).toFixed(2), +(fr.mdl.hmax / 32).toFixed(2)], rig: rig6 || 'plants/plantIsoRig5.js', version: rig6 ? 'rig 6' : 'pass 5 (12-20)' }; }
const TAV = lazy(() => require(R + 'tavern-street-kit/tavernStreet.js'));
/* the kit's pictures carry no light at all, so the day is the picture itself (the game's light pass leaves an open noon plant close to it) */
function tav(key) { const r = TAV().render(key), day = binary(new Uint8ClampedArray(r.rgba)); return { w: r.w, h: r.h, px: r.px, py: r.py, day, dusk: duskMap(day), glow: null, lamps: [], shadow: null, metres: [+(r.w / 32).toFixed(2), /Bed/.test(key) ? .5 : +(r.w / 32).toFixed(2), +(Math.max(.3, (r.py - 3) / C40)).toFixed(2)], rig: 'tavern-street-kit/tavernStreet.js', version: TAV().VERSION }; }
function hedgeRow(h, n, ns) { const parts = []; for (let i = 0; i < n; i++) { const j = 'ABCD'[(i * 3 + 1) % 4], first = i === 0, last = i === n - 1; const k = ns ? (first ? 'EndN' : last ? 'EndS' : 'RunNS_' + j) : (first ? 'EndW' : last ? 'EndE' : 'RunEW_' + j); const key = TAV().KEYS.find(q => q.replace(/_/g, '').toLowerCase() === ('hedge' + h + k).replace(/_/g, '').toLowerCase()); if (!key) throw new Error('hedge ' + h + k + ' in ' + TAV().KEYS.filter(q => /edge/.test(q)).slice(0, 6)); parts.push([tav(key), ns ? [0, ((n - 1) / 2 - i) / Math.sin(40 * Math.PI / 180), 0] : [i - (n - 1) / 2, 0, 0]]); }
  const c = compose(parts); return Object.assign(c, { metres: ns ? [.72, +(n / Math.sin(40 * Math.PI / 180)).toFixed(1), h / 100] : [n, .72, h / 100], rig: 'tavern-street-kit/tavernStreet.js', version: TAV().VERSION }); }


/* goods in a barrow and a crate held low: in the figure's frame */
H.sacks = () => () => { const out = []; for (const [x, y] of [[-.13, 1.0], [.14, .95], [0, .82]]) parts().box(out, x - .15, x + .15, y - .2, y + .2, .5, .72 + (y < .9 ? .1 : 0), 'canvas', .4 + x); return { faces: turned(out, 0, null, 'w_'), mats: wdMats()({}) }; };
H.crateLow = () => (P) => { const out = [], c = P.load ? P.load.c : [0, (P.handL[1] + P.handR[1]) / 2 + .1, Math.max(.18, (P.handL[2] + P.handR[2]) / 2)]; const z = Math.max(.18, c[2]); slatCrate(out, [c[0], c[1], z], [.25, .2, .175]); parts().box(out, c[0] - .21, c[0] + .21, c[1] - .16, c[1] + .16, z + .1, z + .19, 'gold', .3); return { faces: turned(out, 0, null, 'w_'), mats: wdMats()({}) }; };
/* standing pieces painted by rig 12's painter: the St Peters cart (its faces), wire traps (the trap rig's faces) */
function painted(faces, mats, dir, rig, version) { const a = paintFaces(faces, mats, dir, DAY()), b = paintFaces(faces, mats, dir, DUSK()), V = faces.flatMap(f => f.v), sp = (i) => Math.max(...V.map(p => p[i])) - Math.min(...V.map(p => p[i])); return { w: a.cam.W, h: a.cam.H, px: a.cam.cx, py: a.cam.cy, day: new Uint8ClampedArray(a.r.rgba), dusk: new Uint8ClampedArray(b.r.rgba), glow: null, lamps: [], shadow: meshShadow(faces, (8 - dir) % 8), metres: [sp(0), sp(1), sp(2)].map(v => +v.toFixed(2)), rig, version }; }
function cartCell(loaded) { const q = spCart({ loaded, weather: .2 }); return painted(turned(q.faces, 0, null, 's_'), q.mats, 0, 'st-peters-dock-props-kit/stPetersDockProps.js (faces), rig 12 painter', '1.0.0'); }
/* a flaked coil: nested turns laid flat, two layers; each rope held to two tones so the turns read as bands */
function coils(L) { const out = []; for (const [x, y, n, m] of L) for (let k = 0; k < n; k++) for (const r of [.31, .225, .14]) { const pts = [], q = r - (k % 2) * .03; for (let i = 0; i <= 20; i++) { const t = i / 20 * 2 * Math.PI; pts.push([x + Math.cos(t) * q, y + Math.sin(t) * q, .04 + k * .07]); } parts().ropeRun(out, pts, .042, m, r === .225 ? -.6 : .2, 6); } const q = turned(out, 0, null, 'w_'), M = wdMats()({ weather: .1 }); for (const k of ['w_rope', 'w_poly']) Object.assign(M[k], { lo: 2, hi: 4, gain: 1.6 }); return painted(q, M, 0, 'iso-rig-pack/wharf-decor-iso rope runs, rig 12 painter', '12-05 geometry'); }
function trapPile(build, nx, nz) { const T = TRAP(), Dm = T.DIMS[build], M = matsFor('t_', T.__mats(build, Array.isArray(T.COLOURS) ? T.COLOURS[0] : Object.keys(T.COLOURS)[0], false), { gain: 3, bias: 2.7 }), F = []; for (let i = 0; i < nx; i++) for (let k = 0; k < nz; k++) F.push(...turned(T.__faces(build, false), 0, [(i - (nx - 1) / 2) * (Dm.l + .03), 0, k * (Dm.h + .01)], 't_')); return painted(F, M, 0, 'deck-loop-kit/Art/trapIsoRig.js (faces), rig 12 painter', 'deck-loop-kit'); }

/* ================================================================ THE CELLS ================================================================ */
const DEFS = new Map(); const add = (group, name, note, fn) => { if (DEFS.has(name)) throw new Error('twice ' + name); DEFS.set(name, { group, note, fn }); };
const N = 0, NE = 1, E = 2, SE = 3, S = 4, SW = 5, W = 6, NW = 7;            // people: on-screen heading (rig 12, clockwise)
const vN = 0, vNW = 1, vW = 2, vSW = 3, vS = 4, vSE = 5, vE = 6, vNE = 7;    // vehicles, cargo: the fleet's rigs turn counter-clockwise
const P = (name, who, clip, u, dir, note, o) => add('people', name, who + ': ' + note, () => person(Object.assign({ who, clip, u, dir }, o)));
/* ---- people at work */
P('p_junior_crate', 'junior_poirier', 'carryCrateWalk', .12, E, 'walks east with a wooden crate', { props: [H.crate('red')] });
P('p_dougie_tote', 'dougie_macneil', 'carryCrateWalk', .6, W, 'walks west with a fish tote of ice', { props: [H.tote('teal', 'ice')] });
P('p_odile_parcel', 'odile_marchand', 'carryParcelWalk', .1, SE, 'walks south-east, a parcel under her arm', { props: [H.parcel()] });
P('p_bernadette_pail', 'bernadette_pitre', 'carryBucketWalk', .6, SW, 'walks south-west with a red pail', { props: [H.pail('handR', 'red')] });
P('p_armand_trap', 'armand_chiasson', 'carryCrateWalk', .6, SE, 'carries a wooden lobster trap south-east', { props: [H.trap('wood')] });
P('p_yvette_trap', 'yvette_doiron', 'carryCrateWalk', .1, W, 'carries a wire lobster trap west', { props: [H.trap('wire')] });
P('p_angus_cart', 'angus_gillis', 'carryCrateWalk', .12, E, 'pushes a loaded dock cart east', { props: [H.cart(true)] });
P('p_lionel_barrow', 'lionel_cormier', 'walk+buckets', .1, SW, 'wheels a barrow south-west', { props: [H.barrow({ paint: 'teal' }), H.sacks()] });
P('p_ross_handtruck', 'ross_macdonald', 'twoHandWalk', .1, W, 'wheels a loaded hand truck west', { props: [H.truck()] });
P('p_theresa_sweep', 'theresa_gillis', 'dig', 0, SE, 'sweeps the walk', { props: [H.shaft(.1, .12, .02, 'wood', H.broomHead)] });
P('p_marie_mop', 'marie_gallant', 'dig', .25, SW, 'mops, a pail beside her', { props: [H.shaft(.06, .15, .02, 'wood', H.mopHead), H.floorPail(-.5, .2, 'gold')] });
P('p_paul_boathook', 'paul_landry', 'dig', .1, S, 'works a boat hook over the quay edge (stands on the edge, the hook goes 0.5 m below)', { props: [H.shaft(-.5, .5, .022, 'pole', H.hookHead)] });
P('p_rene_haul', 'rene_chiasson', 'haul', .05, S, 'hauls a line up over the quay edge (the line goes 0.9 m below)', { props: [H.rope(1.1, -.9, true)] });
P('p_wendell_tally', 'wendell_arsenault', 'tallyBook', .5, SE, 'tallies the landing on a clip board', { props: [H.clip()] });
P('p_monique_setdown', 'monique_landry', 'crateSetDown', .6, E, 'sets a crate down', { props: [H.crateLow()] });
/* ---- people about town */
P('p_dan_rod', 'dan_peters', 'hold', 0, SE, 'fishes with a deep-water rod, south-east (the line drops 2.5 m below the quay)', { props: [H.rod('deep', 64, -2.5, .25)], size: [176, 240, 88, 146] });
P('p_sam_rod', 'sam_landry', 'hold', 0, SW, 'the boy, fishes with a cane pole, south-west', { props: [H.rod('cane', 64, -2.7, .2)], size: [176, 240, 88, 146] });
P('p_hector_paper', 'hector_bernard', 'tallyBook', .1, S, 'reads the paper', { props: [H.paper()] });
P('p_marguerite_basket', 'marguerite_leblanc', 'carryBucketWalk', .1, S, 'walks to the camera with a market basket', { props: [H.basket('red')] });
P('p_alban_fish', 'alban_doucet', 'showCatch', .85, SE, 'holds up a fish', { props: [H.fish('handL')] });
P('p_basil_talk', 'basil', 'talkStanding', .2, E, 'talks, one hand out (pairs with p_rose_listen, 0.9 m east)');
P('p_rose_listen', 'rose_macisaac', 'listenNod', .3, W, 'listens (pairs with p_basil_talk)');
P('p_claudette_talk', 'claudette_boudreau', 'talkStanding', .7, SE, 'talks (pairs with p_fernand_laugh)');
P('p_fernand_laugh', 'fernand_comeau', 'laughStanding', .5, SW, 'laughs');
P('p_eileen_walk', 'eileen_doiron', 'walk', .1, W, 'an elder, walks west');
P('p_tobin_wave', 'tobin_rell', 'showCatch', .95, S, 'waves to someone', { empty: true });
P('p_lucie_play', 'lucie_landry', 'idleBounce', .3, S, 'the girl, bounces on her heels');
P('p_celeste_look', 'celeste_bernard', 'idleLook', .4, N, 'looks at a stall, back to the camera');
P('p_gisele_look', 'gisele_poirier', 'reach', .1, NE, 'reaches for something on a stall, back to the camera');
P('p_monger_wait', 'raymond_poirier', 'idleHips', .5, S, 'stands behind a stall, hands on hips');
P('p_mara_fiddle', 'mara_fenwick', 'playFiddle', .3, S, 'plays the fiddle');
P('p_ione_clap', 'ione_merrow', 'clapAlong', .3, NW, 'an elder, claps along, turned away north-west');
P('p_vey_walk', 'vey_corren', 'walk', .35, N, 'walks north, back to the camera');
P('p_nella_walk', 'nella_tarn', 'walk', .6, E, 'walks east');
P('p_pell_walk', 'pell_wickett', 'walk', .1, S, 'walks to the camera');
P('p_elsi_walk', 'elsi_brindle', 'walk', .85, SW, 'walks south-west');
P('p_leo_lean', 'leo_arsenault', 'leanOnBar', .3, E, 'leans on a rail or a stack at 1.0 m height to his east');
P('p_orrin_mug', 'orrin_vale', 'drinkStanding', .5, SW, 'drinks from a mug');
P('p_hubert_idle', 'hubert', 'idlePockets', .4, SE, 'stands, hands in his pockets');
const benchWith = (sit, metres) => () => { const b = setP('bench', 4, {}), c = compose([[b], ...sit.map(([d, dx]) => [person(Object.assign({ dir: S }, d)), [dx, SEAT_N, SEAT_Z]])]); return Object.assign(c, { metres: [1.84, .6, 1.4], rig: 'rig 12.4 seated on nmc-set-pieces-kit bench', version: CH().C.revision, shadow: b.shadow }); };
const SEAT_N = 0, SEAT_Z = .03;
add('people', 'p_bench_alma_hubert', 'alma_boudreau and hubert sit and talk on a bench, facing the camera', benchWith([[{ who: 'alma_boudreau', clip: 'sitDrink', u: .3 }, -.42], [{ who: 'hubert', clip: 'sitTalk', u: .3 }, .42]]));
add('people', 'p_bench_eileen', 'eileen_doiron sits alone on a bench', benchWith([[{ who: 'eileen_doiron', clip: 'sitIdle', u: .2 }, .3]]));
/* ---- passers-by: the crowd of a town bigger than its cast. A villager's body in another face and other clothes, all out of the
   character creator's own options (rig 12 C.OPTIONS); none of them is anybody */
const BY = (name, who, clip, u, dir, note, wear, o) => P('p_by_' + name, who, clip, u, dir, 'a passer-by, ' + note, Object.assign({ wear }, o));
BY('suit', 'wendell_arsenault', 'walk', .3, W, 'walks west in a suit', { garment: 'suit', outfit: 'char', shirt: 'white', hat: 'bowler', hatCol: 'black', skin: 'tan', hair: 'black', beard: 'moustache' });
BY('dress', 'claudette_boudreau', 'walk', .6, E, 'walks east', { garment: 'dress', outfit: 'wine', hat: 'none', hairStyle: 'bun', hair: 'chestnut', skin: 'umber' });
BY('peacoat', 'ross_macdonald', 'walk', .85, W, 'walks west', { garment: 'peacoat', outfit: 'navy', hat: 'flatcap', hatCol: 'char', skin: 'fair', hair: 'ginger', beard: 'full' });
BY('sundress', 'celeste_bernard', 'walk', .1, SE, 'walks south-east', { garment: 'sundress', outfit: 'rose', hat: 'sunhat', hatCol: 'straw', skin: 'olive', hair: 'jet', hairStyle: 'long' });
BY('hoodie', 'tobin_rell', 'walk', .4, E, 'walks east', { garment: 'hoodie', outfit: 'teal', hat: 'none', skin: 'deep', hair: 'jet', hairStyle: 'fade', beard: 'none' });
BY('cardigan', 'odile_marchand', 'walk', .7, W, 'walks west', { garment: 'cardigan', outfit: 'moss', shirt: 'cream', hat: 'beret', hatCol: 'rust', skin: 'fair', hair: 'grey', hairStyle: 'bob' });
BY('captain', 'angus_gillis', 'idlePockets', .3, S, 'stands, hands in pockets', { garment: 'peacoat', outfit: 'black', hat: 'captain', hatCol: 'navy', beard: 'full', hair: 'white', skin: 'rose' });
BY('coveralls', 'rene_chiasson', 'walk', .2, N, 'walks north', { garment: 'coveralls', outfit: 'orange', hat: 'ballcap', hatCol: 'navy', skin: 'bronze', hair: 'black' });
BY('visitor', 'paul_landry', 'idleLook', .6, N, 'looks up at the buildings, back to the camera', { garment: 'tee', outfit: 'khaki', shirt: 'sky', hat: 'bucket', hatCol: 'oat', bottom: 'shorts', skin: 'rose', hair: 'blond' });
BY('visitor_two', 'rose_macisaac', 'idleLook', .1, NE, 'looks where the first one looks', { garment: 'tee', outfit: 'denim', shirt: 'white', hat: 'none', hairStyle: 'ponytail', hair: 'auburn', skin: 'fair' });
BY('girl', 'lucie_landry', 'walk', .25, E, 'a girl, walks east', { garment: 'sundress', outfit: 'sky', hat: 'none', hairStyle: 'ponytail', hair: 'black', skin: 'bronze' });
BY('boy', 'sam_landry', 'walk', .75, W, 'a boy, walks west', { garment: 'tee', outfit: 'navy', shirt: 'ochre', hat: 'none', hairStyle: 'mop', hair: 'sand', skin: 'fair', bottom: 'shorts' });
BY('mate', 'dougie_macneil', 'idleHips', .4, S, 'a deckhand, hands on hips', { garment: 'sweater', outfit: 'cream', hat: 'watchcap', hatCol: 'navy', beard: 'stubble', skin: 'tan' });
BY('deckhand', 'armand_chiasson', 'idleLook', .2, NE, 'a deckhand in oilskins, watches the quay', { garment: 'oilskins', outfit: 'oil', hat: 'souwester', hatCol: 'oil', skin: 'rose' });
BY('porter', 'junior_poirier', 'carryParcelWalk', .4, N, 'carries a parcel north', { garment: 'vest', outfit: 'plum', shirt: 'white', hat: 'flatcap', hatCol: 'black', skin: 'ebony', hair: 'jet' }, { props: [H.crate('green')] });
BY('elder', 'ione_merrow', 'walk', .5, SW, 'an old woman, walks south-west', { garment: 'greatcoat', outfit: 'plum', hat: 'kerchief', hatCol: 'oat', skin: 'olive', hair: 'white' });
BY('baker', 'monique_landry', 'idleHips', .7, SW, 'stands at a shop door in an apron', { garment: 'apron', outfit: 'slate', apronCol: 'white', shirt: 'rose', hat: 'none', hairStyle: 'bun', hair: 'brown', skin: 'fair' });
BY('docker', 'lionel_cormier', 'carryCrateWalk', .6, W, 'carries a crate west', { garment: 'overalls', outfit: 'denim', shirt: 'red', hat: 'watchcap', hatCol: 'rust', skin: 'umber', beard: 'goatee' }, { props: [H.crate('wood')] });
BY('pair_a', 'fernand_comeau', 'talkStanding', .2, E, 'one of two talking', { garment: 'workshirt', outfit: 'khaki', shirt: 'moss', hat: 'none', hairStyle: 'receding', hair: 'salt', skin: 'tan', beard: 'walrus' });
BY('pair_b', 'marie_gallant', 'listenNod', .5, W, 'the other', { garment: 'skirt', outfit: 'orange', shirt: 'navy', hat: 'none', hairStyle: 'shoulder', hair: 'ginger', skin: 'porcelain' });
/* ---- vehicles */
const V = (name, note, d) => add('vehicles', name, note, () => vehicle(d));
V('v_sedan_blue_e', 'sedan, harbour blue, nose east', { rig: 'sedan', preset: 'harbourBlue', dir: vE });
V('v_sedan_maroon_s', 'sedan, maroon, nose south (to the camera)', { rig: 'sedan', preset: 'maroon', dir: vS });
V('v_sedan_cream_w', 'sedan, beige, nose west', { rig: 'sedan', preset: 'beige', dir: vW });
V('v_sedan_silver_n', 'sedan, silver grey, nose north (away)', { rig: 'sedan', preset: 'silverGrey', dir: vN });
V('v_suv_green_w', 'SUV, forest green, nose west', { rig: 'suv', preset: 'forestGreen', dir: vW });
V('v_suv_silver_s', 'SUV, silver, nose south', { rig: 'suv', preset: 'silver', dir: vS });
V('v_suv_blue_e', 'SUV, midnight blue, nose east', { rig: 'suv', preset: 'midnightBlue', dir: vE });
V('v_van_teal_e', 'family van, harbour teal, nose east', { rig: 'van', preset: 'harbourTeal', dir: vE });
V('v_van_champagne_n', 'family van, champagne, nose north', { rig: 'van', preset: 'champagne', dir: vN });
V('v_pickup_red_w', 'pickup (modern 2500), crimson, nose west', { rig: 'modern', preset: 'signature', dir: vW });
V('v_pickup_work_s', 'old work pickup, white, nose south', { rig: 'pickup', variant: 'regular_long', paint: 'white', dir: vS });
V('v_pickup_traps_e', 'old work pickup, grey, lobster crates in the bed, nose east', { rig: 'pickup', variant: 'regular_long', paint: 'greyShingle', dir: vE, load: { box: 1, keys: ['container.lobster_crate'], stack: 2 } });
V('v_panel_van_w', 'delivery panel van, chandlery livery, nose west', { rig: 'panel', variant: 'blind', dir: vW });
V('v_parcel_truck_n', 'parcel box truck, blue, nose north', { rig: 'cube', variant: 'parcel', paint: 'blue', dir: vN });
V('v_moving_truck_e', 'moving cube truck, movers’ livery, nose east', { rig: 'cube', variant: 'moving', dir: vE });
V('v_fish_reefer_w', 'landings fish truck with its reefer unit, nose west', { rig: 'fish', variant: 'coastal', dir: vW });
V('v_fish_reefer_e', 'landings fish truck, white paint, nose east', { rig: 'fish', variant: 'overnight', paint: 'white', dir: vE });
V('v_oil_truck_e', 'oil delivery truck, nose east', { rig: 'oil', variant: 'oil', dir: vE });
V('v_stake_truck_w', 'stake truck loaded with lobster crates and fish trays, nose west', { rig: 'stake', variant: 'stake', dir: vW, load: { box: 1, keys: ['container.lobster_crate', 'container.fish_tray'], stack: 2 } });
V('v_flatbed_e', 'flatbed, red, loaded with pallets of goods, nose east', { rig: 'stake', variant: 'flat', paint: 'red', dir: vE, load: { keys: ['palletload.groceries', 'palletload.wrapped_cartons', 'palletload.fish_totes'] } });
V('v_service_s', 'service van with a rack, nose south', { rig: 'service', variant: 'rack', dir: vS });
const forkLoad = (key) => (r, o) => { const b = r.__build(r.resolve(o)), G = r.G || {}, tz = (o.lift || 0) * ((G.forks && G.forks.travel) || 3) + .08; const yMax = Math.max(...b.flatMap(f => f.v.map(p => p[1]))); return cargoFaces(key, { x: 0, y: yMax - .55, z: tz }, 0); };
V('v_forklift_pallet_e', 'forklift, yellow, a pallet of fish totes on the forks, east', { rig: 'forklift', preset: 'yellow', dir: vE, opts: { lift: .06 }, extra: forkLoad('palletload.fish_totes') });
V('v_forklift_pallet_w', 'forklift, orange, a pallet of cartons, west', { rig: 'forklift', preset: 'orange', dir: vW, opts: { lift: .1 }, extra: forkLoad('palletload.wrapped_cartons') });
V('v_forklift_s', 'forklift, faded green, empty, south', { rig: 'forklift', preset: 'fadedGreen', dir: vS });
add('vehicles', 'v_reefer_trailer_w', 'dropped 36 ft reefer trailer on its landing gear, nose west', () => trailer('reefer', 'reefer_36', W, 'white'));
add('vehicles', 'v_reefer_trailer_n', 'dropped 36 ft reefer trailer, nose north, its doors to the camera', () => trailer('reefer', 'reefer_36', N, 'blue'));
add('vehicles', 'v_box_trailer_e', 'dropped 28 ft dry van trailer, nose east', () => trailer('dry_van', 'dry_van_28', E, 'red'));
/* ---- cargo */
const G = (name, note, list, dir) => add('cargo', name, note, () => cargoCell(list, dir));
G('c_pallet_totes', 'a pallet of stacked fish totes', [['palletload.fish_totes']]);
G('c_pallet_cartons', 'a wrapped pallet of cartons', [['palletload.wrapped_cartons']]);
G('c_pallets_pair', 'two pallets of goods side by side', [['palletload.groceries', -.58], ['palletload.fish_totes', .58, .1]]);
G('c_pallets_empty', 'a stack of five empty pallets', [0, 1, 2, 3, 4].map(i => ['pallet.gma', 0, 0, i * .14]));
G('c_propane_cage', 'a caged pallet of propane bottles', [['palletload.propane']]);
G('c_crates_stack', 'lobster crates, seven, stacked', [['container.lobster_crate', -.47, 0, 0], ['container.lobster_crate', .47, 0, 0], ['container.lobster_crate', -.47, 0, .35], ['container.lobster_crate', .47, 0, .35], ['container.lobster_crate', 0, 0, .7], ['container.lobster_crate', -.47, -.64, 0], ['container.lobster_crate', .47, -.64, 0]]);
G('c_crates_few', 'three lobster crates', [['container.lobster_crate', 0, 0, 0], ['container.lobster_crate', 0, 0, .35], ['container.lobster_crate', .95, -.05, 0]]);
G('c_trays_stack', 'fish trays stacked five and three high', [0, 1, 2, 3, 4].map(i => ['container.fish_tray', -.42, 0, i * .2]).concat([0, 1, 2].map(i => ['container.fish_tray', .42, 0, i * .2])));
G('c_fish_tubs', 'two insulated fish tubs', [['container.research_fish_tub_660', -.65], ['container.research_fish_tub_460', .65, -.05]]);
G('c_traps_stack', 'wooden lobster traps, four high by two', [0, 1, 2, 3].flatMap(i => [['trap.lobster', -.58, 0, i * .43], ['trap.lobster', .58, 0, i * .43]]));
G('c_traps_low', 'wooden lobster traps, two high by three', [0, 1].flatMap(i => [-1.16, 0, 1.16].map(x => ['trap.lobster', x, 0, i * .43])));
G('c_lumber', 'bundles of lumber', [['load.fleet_lumber', -.27, 0, 0, 0], ['load.fleet_lumber', .27, 0, 0, 0], ['load.fleet_lumber', 0, 0, .27, 0]], vE);
G('c_sacks', 'sacks, stacked', [['load.fleet_sacks', -.4, 0, 0], ['load.fleet_sacks', .4, 0, 0], ['load.fleet_sacks', 0, 0, .2], ['load.fleet_sacks', -.2, -.5, 0]]);
G('c_totes_loose', 'loose totes and trays', [['container.research_portable_tote_65', -.5, .1], ['container.research_portable_tote_70', .4, .15], ['container.clam_tote', -.1, -.42], ['container.research_low_pan', .7, -.4], ['container.clam_tote', .4, .15, .34]]);
const D = (group, name, note, key, dir, o, x) => add(group, name, note, () => decor(WDF, key, dir, o, x));
const TT = (name, note, fn) => add('cargo', name, note, fn);
TT('c_plant_totes', 'the fish plant’s big insulated totes, three', () => plantP('toteStack', 4, {}));
D('cargo', 'c_barrels', 'two bait barrels', 'baitBarrel', 4, { variant: 1 });
add('cargo', 'c_rope_coils', 'three coils of rope', () => coils([[-.38, 0, 3, 'rope'], [.38, .04, 4, 'poly'], [.02, -.52, 2, 'rope']]));
add('cargo', 'c_rope_coil', 'one flaked coil of blue rope', () => coils([[0, 0, 3, 'poly']]));
D('cargo', 'c_net_pile', 'a heaped net with its floats', 'netPile', 4, {});
D('cargo', 'c_buoy_rack', 'buoys on a rack', 'buoyRack', 4, {});
D('cargo', 'c_baskets', 'bushel baskets', 'bushelBaskets', 4, {});
D('cargo', 'c_hand_truck', 'a hand truck with two cases', 'handTruck', 4, { loaded: true });
D('cargo', 'c_net_frame', 'a net hung on its frame', 'netFrame', 4, {});
add('cargo', 'c_dock_cart', 'the loaded dock cart, standing', () => cartCell(true));
add('cargo', 'c_wire_traps', 'wire traps, three high by two', () => trapPile('wire', 2, 3));
/* ---- market */
const ST = (group, name, note, kind, o, dir) => add(group, name, note, () => stores(kind, dir == null ? 4 : dir, o || {}, { rig: /^lf_/.test(kind) ? 'plaza-stores/nmcStores.js parts, arranged in life.cjs' : undefined }));
const MP = (name, note, o, dir) => ST('street', name, note, 'msProp', o, dir);
ST('market', 'm_stall_produce', 'produce stall, green and cream awning', 'lf_stall', { k: 'produce', ms: ['awnG', 'cream'] });
ST('market', 'm_stall_fish', 'fresh fish stall, navy and white awning', 'lf_stall', { k: 'fish', ms: ['navy', 'white'], word: 'FRESH FISH' });
ST('market', 'm_stall_bread', 'bread stall, yellow and cream awning', 'lf_stall', { k: 'bread', ms: ['yel', 'cream'], w: 2.2 });
ST('market', 'm_stall_flowers', 'flower stall, pink and cream awning', 'lf_stall', { k: 'flowers', ms: ['pink', 'cream'], w: 2.4 });
ST('market', 'm_stall_wares', 'pottery and cloth stall, red and cream awning', 'lf_stall', { k: 'wares', ms: ['red', 'cream'] });
ST('market', 'm_stall_produce2', 'a second produce stall, orange and cream', 'lf_stall', { k: 'produce', ms: ['prodO', 'cream'], goods: ['prodG', 'prodY', 'prodP', 'prodR'], goods2: ['prodO', 'prodR', 'prodY'], skirt: 'teal', w: 3 });
ST('market', 'm_produce_bins', 'produce bins, three', 'tp_produceBins', { mats: ['prodO', 'prodR', 'prodG'] });
ST('market', 'm_flower_rack', 'a stepped rack of cut flowers', 'tp_flowerRack', { seed: 1 });
ST('market', 'm_ice_chest', 'an ice chest', 'tp_iceChest');
D('market', 'm_gutting_table', 'a fish cleaning table', 'guttingTable', 4, {});
/* ---- street furniture */
MP('s_cafe_red', 'café table for two, red and cream umbrella', { k: 'cafe', um: 'red', um2: 'cream' });
MP('s_cafe_navy', 'café table for two, navy and white umbrella', { k: 'cafe', um: 'navy', um2: 'trimW' });
MP('s_cafe_green', 'café table for two, green and white umbrella', { k: 'cafe', um: 'awnG', um2: 'trimW' });
MP('s_cafe_plain', 'café table and two chairs', { k: 'cafe' });
ST('street', 's_patio', 'a railed patio, three tables, string lights, planters (6.0 × 3.4 m)', 'msPatio', { w: 6, d: 3.4, tables: [[-2, 0, 'red'], [0, 0, 'awnG'], [2, 0, 'red']], lights: 1 });
add('street', 's_bench', 'a slatted bench, facing south', () => setP('bench', 4, {}));
add('street', 's_picnic_table', 'a picnic table', () => setP('picnicTable', 4, {}));
ST('street', 's_planter_bench', 'a bench with its planter', 'tp_planterBench');
add('street', 's_lamp_basket', 'street lamp with a hanging flower basket', () => setP('boardwalkLamp', 4, {}));
ST('street', 's_lamp_post', 'a small lantern on a post', 'tp_lampPost');
const U = (name, note, key, dir, o, x) => add('street', name, note, () => decor(UTF, key, dir, Object.assign({ gravel: false }, o), x)), GLOW4 = ['#7a5a18', '#c09a2c', '#efd06a', '#fdf0b6'];
U('s_lamp_pendant', 'cast iron street lamp, pendant lantern', 'streetLamp', 4, { variant: 0 }, { lamp: GLOW4 });
U('s_lamp_acorn', 'cast iron street lamp, acorn globe', 'streetLamp', 4, { variant: 1 }, { lamp: GLOW4 });
U('s_hydrant', 'fire hydrant', 'hydrant', 4, {});
U('s_power_pole', 'utility pole with its crossarm', 'powerPole', 0, { variant: 0 });
U('s_power_pole_tx', 'utility pole with a transformer', 'powerPole', 0, { variant: 1 });
/* the arm's lens faces straight down, so this camera never sees it: no glow, only the point where its light starts */
add('street', 's_power_pole_lamp', 'utility pole with a street light arm (the lens faces down: anchor only, no glow)', () => { const c = decor(UTF, 'powerPole', 0, { gravel: false, variant: 2 }); c.lamps = [{ x: c.px + 1.72 * 32, y: c.py - 6.1 * C40, kind: 'lamp, facing down' }]; return c; });
MP('s_planter_round', 'a terracotta tub of flowers', { k: 'planter' });
MP('s_planter_square', 'a square iron planter with a clipped shrub', { k: 'planter', sq: 1 });
MP('s_bins', 'a pair of bins', { k: 'bin' }); MP('s_post_box', 'a red post box', { k: 'mailbox' }); MP('s_bollards', 'three iron bollards, 1.4 m apart', { k: 'bollards' });
MP('s_bikes', 'three bicycles at a rail', { k: 'bikes', basket: 1 }); MP('s_sandwich', 'a sandwich board', { k: 'sandwich' }); MP('s_drinking_fountain', 'a drinking fountain', { k: 'drink' });
D('street', 's_chalk_board', 'a chalk A-board with its writing', 'chalkSign', 4, {});
ST('street', 's_news_boxes', 'three newspaper boxes', 'tp_newsBoxes'); ST('street', 's_flagpole', 'a flagpole, 7.2 m', 'flagpole', { h: 7.2 });
ST('street', 's_fountain', 'a stone fountain', 'msFountain'); ST('street', 's_bandstand', 'a bandstand', 'msBandstand'); ST('street', 's_kiosk', 'map and notice kiosk (its header lettering is off: the roof hides half of it from this camera)', 'msKiosk', { w: 2.4, word: ' ' }); ST('street', 's_bus_shelter', 'a bus shelter', 'msShelter');
D('street', 's_notice_board', 'a headed notice board', 'noticeBoard', 4, { variant: 1 }); add('street', 's_life_ring', 'a life ring on its post', () => setP('lifeRingPost', 4, {}));
ST('street', 's_bunting', 'bunting on two poles, 5 m', 'lf_bunting', { w: 5 }); ST('street', 's_string_lights', 'string lights on two poles, 6 m', 'lf_string', { w: 6 });
D('street', 's_oilskin_line', 'oilskins and boots on a line', 'oilskinLine', 4, {}); D('street', 's_anchor', 'an old anchor set up as an ornament', 'anchorProp', 4, {});
/* ---- birds */
const B = (name, note, get, anim, f, dir, o) => add('birds', name, note, () => bird(get, anim, f, dir, o));
B('b_gull_stand_e', 'gull standing, faces east', GULL, 'stand', 0, E); B('b_gull_stand_sw', 'gull standing, faces south-west', GULL, 'stand', 1, SW); B('b_gull_walk_w', 'gull walking west', GULL, 'walk', 2, W); B('b_gull_peck_se', 'gull pecking, south-east', GULL, 'peck', 1, SE); B('b_gull_preen', 'gull preening, faces south', GULL, 'preen', 1, S);
B('b_gull_perch_nw', 'gull perched, faces north-west', GULL, 'perch', 0, NW); B('b_gull_float_e', 'gull on the water, east', GULL, 'float', 0, E, { wet: 1 }); B('b_gull_float_sw', 'gull on the water, south-west', GULL, 'float', 1, SW, { wet: 1 });
B('b_gull_fly_e', 'gull flying east, wings level', GULL, 'fly', 0, E); B('b_gull_fly_se', 'gull flying south-east', GULL, 'fly', 2, SE); B('b_gull_fly_w', 'gull flying west, wings up', GULL, 'fly', 4, W); B('b_gull_glide_ne', 'gull gliding north-east', GULL, 'glide', 0, NE); B('b_gull_glide_sw', 'gull gliding south-west', GULL, 'glide', 1, SW); B('b_gull_land', 'gull landing, wings up', GULL, 'land', 1, SE);
B('b_cormorant_dry', 'cormorant drying its wings on a pile', CORM, 'dry', 0, SE); B('b_cormorant_stand', 'cormorant standing', CORM, 'stand', 0, SE); B('b_cormorant_float', 'cormorant on the water, east', CORM, 'float', 0, E, { wet: 1 }); B('b_cormorant_fly', 'cormorant flying south-east', CORM, 'fly', 0, SE);
/* ---- trees, planting */
const T = (name, note, k, st, v) => add('trees', name, note, () => tree(k, st, v));
T('t_maple_a', 'red maple, street size', 'RedMaple', 'pole', 1); T('t_maple_b', 'red maple, street size, another', 'RedMaple', 'pole', 3); T('t_maple_young', 'young red maple', 'RedMaple', 'young', 0); T('t_oak_a', 'red oak', 'RedOak', 'pole', 2); T('t_oak_young', 'young red oak', 'RedOak', 'young', 1); T('t_oak_big', 'a full-grown red oak for a square', 'RedOak', 'mature', 0);
T('t_birch_a', 'white birch', 'WhiteBirch', 'pole', 0); T('t_birch_young', 'young white birch', 'WhiteBirch', 'young', 2); T('t_aspen', 'trembling aspen', 'TremblingAspen', 'pole', 1); T('t_cedar_a', 'white cedar', 'WhiteCedar', 'pole', 3); T('t_cedar_small', 'small white cedar', 'WhiteCedar', 'young', 0); T('t_spruce', 'red spruce', 'RedSpruce', 'pole', 2); T('t_apple', 'apple tree', 'AppleTree', 'mature', 1); T('t_apple_small', 'young apple tree', 'AppleTree', 'pole', 0);
for (const [n, k, h, vs] of [['redmaple', 'RedMaple', 'yard', 2], ['sugarmaple', 'SugarMaple', 'yard', 2], ['oak', 'RedOak', 'yard', 2], ['birch', 'WhiteBirch', 'yard', 2], ['cedar', 'WhiteCedar', 'yard', 2], ['spruce', 'RedSpruce', 'yard', 2], ['apple', 'AppleTree', 'yard', 2], ['ash', 'MountainAsh', 'yard', 2],
  ['wspruce_coast', 'WhiteSpruce', 'coast', 2], ['fir_coast', 'BalsamFir', 'coast', 2], ['bspruce_coast', 'BlackSpruce', 'coast', 2], ['birch_coast', 'WhiteBirch', 'coast', 2], ['spruce_wood', 'RedSpruce', 'mature', 4], ['pine_wood', 'WhitePine', 'mature', 4], ['maple_wood', 'RedMaple', 'mature', 4], ['birch_wood', 'WhiteBirch', 'mature', 4], ['oak_wood', 'RedOak', 'mature', 4]])
  for (let v = 0; v < vs; v++) add('trees', 'y_' + n + '_' + 'abcd'[v], k + ', ' + h + ' habit, drawing ' + (v + 1), () => tree7(k, h, v));
/* a tree in a pavement is a younger one: the same yard drawing at seven tenths */
for (const [n, k] of [['redmaple', 'RedMaple'], ['sugarmaple', 'SugarMaple'], ['oak', 'RedOak'], ['birch', 'WhiteBirch'], ['cedar', 'WhiteCedar']]) for (let v = 0; v < 2; v++) add('trees', 'y_' + n + '_st_' + 'ab'[v], k + ', yard habit, seven tenths grown, drawing ' + (v + 1), () => tree7(k, 'yard', v, .7));
/* what grows wild on the headland: land plant rig 6 (the first scenes' gardens keep rig 5) */
for (const [n, k, vs] of [['fern', 'OstrichFern.bed', 3], ['bracken', 'Bracken.bed', 3], ['rose', 'WildRose.thicket', 3], ['bayberry', 'Bayberry.thicket', 3], ['alder', 'SpeckledAlder.thicket', 2], ['juniper', 'CommonJuniper.mat', 2], ['lupin', 'Lupin.drift', 3], ['daisy', 'OxeyeDaisy.drift', 2], ['meadow', 'MeadowGrass.middleflowers', 3], ['grass', 'MeadowGrass.shortflowers', 3]])
  for (let v = 0; v < vs; v++) add('planting', 'l_' + n + '_' + 'abcd'[v], k + ', drawing ' + (v + 1), () => plant(k, v, 'mature', 'summer', 'plants-land-6/landPlantRig6.js'));
/* rocks off the headland: coast-11's own, standing awash */
const COAST = lazy(() => require(R + 'coast-11/coastRig11.js'));
for (const [f, vs] of [['block', 3], ['erratic', 2], ['knuckle', 3], ['slab', 2], ['skerry', 3], ['cobbles', 2]]) for (let v = 0; v < vs; v++) add('rocks', 'r_' + f + '_' + 'abcd'[v], f + ', sandstone, awash, drawing ' + (v + 1), () => { const b = COAST().rock(f, { variant: v, stone: 'sandstone', tide: 'awash' }), day = binary(new Uint8ClampedArray(b.albedo)); return { w: b.w, h: b.h, px: Math.round(b.pivot[0]), py: Math.round(b.pivot[1]), day, dusk: duskMap(day), glow: null, lamps: [], shadow: null, metres: [+(b.w / 32).toFixed(1), +(b.w / 32).toFixed(1), +(b.h / 32).toFixed(1)], rig: 'coast-11/rocks11.js', version: 11 }; });
/* the channel's marks: the nav buoy kit, cut at its own still waterline as the kit asks. Its rust takes a whole plate at a time, which on a green mark
   reads as a painted orange stripe: there each step of rust is the same step of the green */
const NORUST = { '205,122,88': [107, 173, 120], '167,94,65': [81, 139, 92], '138,74,48': [62, 113, 72] };
const NAV = lazy(() => loadInto(vm.createContext({ console }), ['deck-loop-kit/Art/isoSolid.js', 'nav-buoy-kit/navBuoyRig.js']).NavBuoy);
for (const [n, k, size] of [['port', 'PortCan', 's18'], ['stbd', 'StbdNun', 's18'], ['portlit', 'PortLit', 's24'], ['stbdlit', 'StbdLit', 's24'], ['mooring', 'Mooring', 's12'], ['special', 'Special', 's12']]) add('marks', 'n_' + n, k + ' ' + size, () => { const N7 = NAV(), c = N7.cell(k, size), im = (lit) => { const r = N7.render(k, 1, { size, wear: 'working', lit }), p = binary(new Uint8ClampedArray(rgbaOf(r))); if (/^port/.test(n)) for (let i = 0; i < p.length; i += 4) { const g = p[i + 3] && NORUST[p[i] + ',' + p[i + 1] + ',' + p[i + 2]]; if (g) p.set(g, i); } return p; }, day = im(false), lit = im(true), glow = new Uint8ClampedArray(day.length); let n0 = 0, sx = 0, sy = 0;
  for (let i = 0; i < day.length; i += 4) if (day[i + 3] && (day[i] !== lit[i] || day[i + 1] !== lit[i + 1] || day[i + 2] !== lit[i + 2])) { glow.set([198, 180, 142, 255], i); n0++; sx += (i / 4) % c.W; sy += Math.floor(i / 4 / c.W); }
  return { w: c.W, h: c.H, px: c.cx, py: c.cy, day, dusk: duskMap(day), glow: n0 ? glow : null, lamps: n0 ? [{ x: Math.round(sx / n0), y: Math.round(sy / n0), kind: 'nav' }] : [], shadow: null, waterRow: c.cy, metres: [+(c.W / 32).toFixed(1), +(c.W / 32).toFixed(1), +(c.cy / 24.5).toFixed(1)], rig: 'nav-buoy-kit/navBuoyRig.js', version: 'kit' }; });
const Q = (name, note, fn) => add('planting', name, note, fn);
Q('g_hedge_tall_ew', 'hedge 1.0 m tall, 4 m east to west', () => hedgeRow(100, 4)); Q('g_hedge_low_ew', 'hedge 0.5 m tall, 4 m east to west', () => hedgeRow(50, 4)); Q('g_hedge_tall_ns', 'hedge 1.0 m tall, north to south', () => hedgeRow(100, 3, true));
Q('g_clump_daisy', 'daisies', () => tav('FlowerClump_Daisy')); Q('g_clump_lupin', 'lupins', () => tav('FlowerClump_Lupin')); Q('g_clump_rose', 'roses', () => tav('FlowerClump_Rose')); Q('g_bed_wall', 'a 2 m flower bed for the foot of a wall (pivot: middle of its front edge)', () => tav('FlowerBed_Wall'));
ST('planting', 'g_bed_rose', 'garden bed, roses, 2.2 m', 'tp_gardenBed', { w: 2.2, d: 1, mix: 'rose' }); ST('planting', 'g_bed_hydrangea', 'garden bed, hydrangeas, 2.6 m', 'tp_gardenBed', { w: 2.6, d: .9, mix: 'hydrangea' }); ST('planting', 'g_bed_perennial', 'garden bed, perennials, 2.2 m', 'tp_gardenBed', { w: 2.2, d: 1, mix: 'perennial' });
Q('g_shrub_rose', 'wild rose bush', () => plant('WildRose', 1)); Q('g_shrub_bayberry', 'bayberry bush', () => plant('Bayberry', 0)); Q('g_shrub_meadowsweet', 'meadowsweet', () => plant('Meadowsweet', 0)); Q('g_fern', 'ostrich fern', () => plant('OstrichFern', 0)); Q('g_iris', 'blue flag iris', () => plant('BlueFlag', 0));

/* ---- list, make, command line */
function list(group) { return [...DEFS].filter(([, d]) => !group || d.group === group).map(([k]) => k); }
for (const [k, d] of [...DEFS]) if (k.startsWith('p_')) DEFS.set('q_' + k.slice(2), Object.assign({}, d, { fn: () => { CAST = 13; try { return d.fn(); } finally { CAST = 12; } } }));
function make(name) { const d = DEFS.get(name); if (!d) throw new Error('life: no cell "' + name + '"'); const raw = d.fn(), c = trim(Object.assign({ name }, raw)); if (raw.waterRow) { const row = raw.waterRow + c.py - raw.py; c.below = new Uint8Array(c.w * c.h); for (let i = row * c.w; i < c.below.length; i++) if (c.day[i * 4 + 3]) c.below[i] = 1; } return Object.assign({ name }, c, { name, group: d.group, note: d.note }); }
module.exports = { meshShadow, list, make, DEFS, WS, DAY, DUSK, CH, WD, SP, TRAP, villager, person, compose, trim, paintFaces, turned, matsFor, fkp, H, stores, setP, plantP, HOST, BAKE, vehicle, cargoCell, CARGO, cargoFaces, duskMap, meshShadow, decor, WDF, UTF, bird, GULL, CORM, tree, TREE, plant, PLANT, tav, TAV, hedgeRow };
if (require.main === module) { const out = process.argv[2]; if (!out) { console.log('node life.cjs <outDir> [names...]\n' + list().join(' ')); process.exit(1); } fs.mkdirSync(out, { recursive: true }); const { png } = pngLib(); const names = process.argv.slice(3); let bad = 0;
  for (const n of names.length ? names : list()) { try { const c = make(n); fs.writeFileSync(path.join(out, n + '.png'), png(c.w, c.h, c.day)); fs.writeFileSync(path.join(out, n + '-dusk.png'), png(c.w, c.h, c.dusk)); if (c.glow) fs.writeFileSync(path.join(out, n + '-glow.png'), png(c.w, c.h, c.glow)); const s = c.shadow; if (s) { const m = new Uint8ClampedArray(s.w * s.h * 4); for (let i = 0; i < s.mask.length; i++) if (s.mask[i]) m[i * 4 + 3] = 255; fs.writeFileSync(path.join(out, n + '-shadow.png'), png(s.w, s.h, m)); }
      fs.writeFileSync(path.join(out, n + '.json'), JSON.stringify({ name: n, group: c.group, note: c.note, w: c.w, h: c.h, px: c.px, py: c.py, metres: c.metres, lamps: c.lamps, glow: !!c.glow, shadow: s ? { w: s.w, h: s.h, px: s.px, py: s.py } : null, alt: c.alt, rig: c.rig, version: c.version })); console.log(n, c.w + 'x' + c.h, 'pivot ' + c.px + ',' + c.py); } catch (e) { bad++; console.log('FAIL', n, e.stack.split('\n').slice(0, 4).join(' | ')); } }
  process.exit(bad ? 1 : 0); }
