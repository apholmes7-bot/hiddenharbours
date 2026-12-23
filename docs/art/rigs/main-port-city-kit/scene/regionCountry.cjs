'use strict';
/* The country pieces of the region: the farms, the golf course and the light, as sprite cells (what a cell is: cells.cjs).
     const M = require('./regionCountry.cjs'); M.list(); M.make(name);        node regionCountry.cjs <outDir> [names...]
   Every piece is called from the newest rig of its kind. Put together here from those rigs' own shapes and ramps: the field rows, the hay
   patches and the second flag's red cloth.
     the light        lighthouse-rig-kit-v2: the coast tower in clapboard, two red bands; its oil house set on ground of its own
     the course       cmb-course-kit: flag, tee markers, bench, board, cart, footbridge; its bunker lips, turfed in ground pass 10's lawn
     farm timber      cmb-houses-kit's farm gate, shut and swung open, nmc-shore-kit's pickets and mailbox, south-shore's field stone wall,
                      north-creek-bake's two-rail fence
     farm things      cmb-yard-kit's hay wagon and bales, island-yard-kit's henhouse; the drills are the rows of the same kit's
                      kitchen garden, 8 m long and out of their board edge, the potatoes as bushes of leaf
     page wire, the farm stand and the small shed    village-return's yard and outbuilding rigs, as st-peters-village-1 loads them
     the tractor      tractor-kit, its loader forks off       the hay    plants-land-6: timothy and oxeye daisy, set close
   North-south runs are longer in the model than on the ground (the camera draws a metre north at 0.643 of a metre east), so that every
   fence length, either way, covers RUN metres of ground at 32 px to the metre and the end posts of two lengths fall on one another. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const C = require('./cells.cjs'), { RIGS, DAY, DUSK, steady, trim } = C, SE = Math.sin(40 * Math.PI / 180), RUN = 4;
const lazy = (f) => { let v, d = 0; return () => { if (!d) { v = f(); d = 1; } return v; }; };
const read = (f) => fs.readFileSync(path.join(RIGS, f), 'utf8'), rig = (f) => require(path.join(RIGS, f));
const DARK = { emit: () => 0, lights: [], outline: false };                                  // the picture at dusk before any lamp is lit
const at = (ctx, hour) => { const s = ctx.WeatherSky.at(hour); return hour === DUSK ? Object.assign({}, s, { sunV: [s.sunV[0], s.sunV[1], 0] }) : s; };   // the low sun's bright rim is left off, as on the quays: on a wire or a lip of turf it reads as a lit line
const LIFE = lazy(() => require('./life.cjs')), DOTS = lazy(() => rig('cmb-marina-kit/lib/despeckle.cjs').despeckle);
const tidy = (fr, px, re) => { steady(fr, px, re); DOTS()(px, fr.W, fr.H); return px; };                // one tone a face, and no loose dot

/* ---- the stores' builder: the course, the yards and the farm timber ------------------------------------------------------------------ */
const HOST = lazy(() => { const VK = rig('cmb-village-kit/bake.cjs'), VB = rig('cmb-yard-kit/bake.cjs'), c = VK.load(), run = (f) => vm.runInContext(read(f), c, { filename: f });
  for (const f of VB.SCRIPTS) if (!VK.SCRIPTS.includes(f)) run(f);
  // the north creek's props bring the two-rail fence and older drawings of pieces the host already has: only the fence is taken
  const NS = c.NmcStores, b = Object.assign({}, NS.B), k = Object.assign({}, NS.KINDS); run('north-creek-bake/nmcCreekProps.js');
  const rail = NS.B.splitRail, kind = NS.KINDS.splitRail; Object.assign(NS.B, b); Object.assign(NS.KINDS, k); NS.B.splitRail = rail; NS.KINDS.splitRail = kind;
  vm.runInContext('(' + OWN + ')(globalThis)', c, { filename: 'regionCountry.cjs' }); return c; });
/* what is put together here from those kits' own shapes and ramps */
const OWN = String(function (root) { const NS = root.NmcStores, { F, box, cyl, stick, hsh } = NS.lib, B = NS.B, K = NS.KINDS, G = root.CmbYardPieces.GROUPS;
  G.countryWagon = { items: [{ k: 'hayWagon', at: [-0.45, 0] }] }; G.countryBales = { items: [{ k: 'bales', at: [0, 0] }] };
  /* one row of a field: the kitchen garden's ridge at its own spacing, both ends flush at half a plant's space so rows join. Its cabbages are
     the garden's own; a potato plant is a bush of leaf clumps with the ridge showing between, in white flower when full, thin and yellow when dying back */
  B.fieldRow = function (C) { const o = C.s.o, L = o.len || 8, a = -L / 2, b = L / 2, full = (o.stage || 'grown') === 'grown', sd = o.seed || 0, step = o.crop === 'cabbage' ? 0.57 : 0.4, n = Math.round(L / step), rw = 0.22, rh = 0.12;
    F(C, [[a, -rw, 0], [b, -rw, 0], [b, 0, rh], [a, 0, rh]], 'soil', { tag: 'garden.ridge' }); F(C, [[a, 0, rh], [b, 0, rh], [b, rw, 0], [a, rw, 0]], 'soil', { tag: 'garden.ridge', b: 1 });
    for (let i = 0; i < n; i++) { const e = a + (i + 0.5) * L / n, h = hsh(i, sd, 901), j = (hsh(i, sd, 77) - 0.5) * 0.08;
      if (o.crop === 'cabbage') { const z = 0.08, big = h > 0.3; cyl(C, e, j, big ? 0.28 : 0.24, z, z + 0.12, 8, 'cabbageL', { tag: 'garden.cabbage' });
        if (big) { cyl(C, e, j, 0.17, z + 0.12, z + 0.27, 8, 'cabHead', { tag: 'garden.cabbageHead' }); cyl(C, e, j, 0.12, z + 0.27, z + 0.32, 8, 'cabHead', { tag: 'garden.cabbageHead', topB: 1 }); } else cyl(C, e, j, 0.14, z + 0.11, z + 0.2, 6, 'cabbageL', { tag: 'garden.cabbage', topB: 1 }); continue; }
      const k = full ? 7 : 5, top = full ? 0.4 : 0.22;
      for (let q = 0; q < k; q++) { const u = hsh(i * 9 + q, sd, 311), v = hsh(i * 9 + q, sd, 733), w = q ? q / (k - 1) * 6.28 + h * 6 : 0, r = q ? 0.1 + 0.07 * u : 0, z = (q ? top * (0.45 + 0.4 * v) : top) + 0.08 * h, s = (full ? 0.085 : 0.075) + 0.03 * v, m = full || u > 0.62 ? 'leaf' : 'haulm';
        cyl(C, e + Math.cos(w) * r * 1.15, j + Math.sin(w) * r, s, Math.max(0.05, z - 0.17), z, 6, m, { tag: 'garden.potato', b: v < 0.4 ? -1 : 0, topB: v < 0.4 ? 0 : 1 }); }
      if (full && h > 0.45) for (let q = 0; q < 2; q++) { const u = hsh(i, q, 517) - 0.5; box(C, e + u * 0.24 - 0.035, e + u * 0.24 + 0.035, j - 0.17 + q * 0.12, j - 0.1 + q * 0.12, 0.42 + 0.07 * h, 0.46 + 0.07 * h, 'white', { tag: 'garden.flower', b: 1, topB: 1 }); } }
    C.dims = { w: L, d: 0.5, h: 0.6, floor: 0 }; }; K.fieldRow = { label: 'A row of a field', foot: [-4, 4, -0.22, 0.22] };
  /* the farm gate left open: the kit's gate, its leaf swung past square so that it is seen as a gate and the way is clear between the posts */
  B.countryGate = function (C) { const hw = 1.75, gl = 3.2, t = 142 * Math.PI / 180, P = (s, z) => [-hw + 0.12 * Math.cos(t) + s * Math.cos(t), 0.12 + s * Math.sin(t), z], bar = (s0, z0, s1, z1, k) => stick(C, P(s0, z0), P(s1, z1), k, 'barn', { tag: 'gate.bar' });
    for (const e of [-hw, hw]) box(C, e - 0.1, e + 0.1, -0.1, 0.1, 0, 1.5, 'deck', { tag: 'gate.post' });
    for (let k = 0; k < 5; k++) bar(0, 0.22 + k * 0.25, gl, 0.22 + k * 0.25, 0.05); bar(0.05, 0.15, 0.05, 1.3, 0.06); bar(gl, 0.15, gl, 1.3, 0.06); bar(0.1, 0.22, gl - 0.05, 1.22, 0.045); bar(gl * 0.5, 0.2, gl * 0.5, 1.26, 0.04);
    C.dims = { w: 3.5, d: gl, h: 1.5, floor: 0 }; }; K.countryGate = Object.assign({}, K.cmbFarmGate);
  /* the hole's flag in another cloth: the kit's yellow is the only one it has; the red and the white are its own ramps */
  B.countryFlag = function (C) { const at = C.out.length; B.cmbGreenFlag(C); for (const f of C.out.slice(at)) if (f.tag === 'flag.cloth') f.mat = 'red'; else if (f.mat === 'dark' && f.tag !== 'flag.hole') f.mat = 'trimW'; };
  K.countryFlag = Object.assign({}, K.cmbGreenFlag); });
/* the shadow of a piece's own faces on the ground it stands on, with clean edges: a rail or a wire's post throws a line, not a band */
function cast(fr, faces) { const { ct, st } = fr.C; const q = LIFE().meshShadow((faces || fr.mdl.faces).map(f => ({ v: f.v.map(p => [p[0] * ct - p[1] * st, p[0] * st + p[1] * ct, p[2]]) })), 0); return q; }
/* one tone to all faces of a stuff that look the same way, so that plants of a row are lit alike */
function even(fr, px) { const { gb } = fr, by = new Map(), key = (i) => [gb.mi[i], gb.sb[i], Math.round(gb.nx[i] * 3), Math.round(gb.ny[i] * 3), Math.round(gb.nz[i] * 3)].join(); for (let i = 0; i < gb.a.length; i++) if (gb.a[i]) { const k = key(i), c = px[i * 4] << 16 | px[i * 4 + 1] << 8 | px[i * 4 + 2]; let q = by.get(k); if (!q) by.set(k, q = new Map()); q.set(c, (q.get(c) || 0) + 1); }
  for (const [k, q] of by) by.set(k, [...q].sort((a, b) => b[1] - a[1])[0][0]); for (let i = 0; i < gb.a.length; i++) if (gb.a[i]) { const c = by.get(key(i)); px[i * 4] = c >> 16; px[i * 4 + 1] = c >> 8 & 255; px[i * 4 + 2] = c & 255; } }
/* what it covers as it stands: W east-west, D north-south, H up; dir 2 and 6 are the turned views */
const METRES = (V, dir) => { const [a, b, H] = [0, 1, 2].map(i => +(Math.max(...V.map(p => p[i])) - Math.min(...V.map(p => p[i]))).toFixed(2)); return dir % 4 === 2 ? { W: b, D: a, H } : { W: a, D: b, H }; };
/* a building's front: the row its south wall stands on, read a fifth of the way in from its west side, clear of the step at its door */
const walled = (c) => { const x = Math.round(c.w / 5); let y = c.h - 1; while (y && !c.day[(y * c.w + x) * 4 + 3]) y--; c.front = y + 1; return c; };
/* o.foot: metres south of its middle where it meets the ground (what is set deeper is not drawn);
   o.panel: [low, high]: close pales throw one band of shade, not a comb;   o.even: one tone to all faces that look the same way;
   o.join: this piece is laid end to end, so its cut ends take the colour beside them (an outline there would show as a seam);
   o.flat: it lies on the ground: no shadow and no edge at all */
function stores(name, kind, dir, opts, o) { o = o || {}; const c = HOST(), NS = c.NmcStores, L = c.CoastalPass.light, MB = rig('cmb-marina-kit/bake.cjs'), RB = rig('cmb-resort-kit/bake.cjs'), CB = rig('cmb-course-kit/bake.cjs'), sp = { kind, dir, options: opts || {}, name };
  c.frames = []; const d = MB.draw(c, sp), fr = NS.frame(kind, dir, sp.options), plain = L.relight(fr, at(c, DUSK), DARK); fr.flatLight = true; const eve = L.relight(fr, at(c, DUSK), DARK); MB.keepSigns(fr, fr.mdl, eve, plain); d.lit = new Uint8Array(fr.W * fr.H);
  if (o.foot != null) { d.a = Uint8Array.from(d.a); for (let i = (Math.round(fr.C.oy + o.foot * 32 * SE)) * fr.W; i < d.a.length; i++) d.a[i] = 0; }
  const pics = [d, Object.assign({}, d, { day: eve })].map(q => { if (o.even) even(fr, q.day); RB.cleanDashes(q, fr, CB.FACES); const f = RB.padToPivot(MB.finish(q)), ox = fr.C.ox - f.px, oy = fr.C.oy - f.py;
    if (o.flat) for (let y = 0; y < f.h; y++) for (let x = 0; x < f.w; x++) { const a = (y * f.w + x) * 4, b = ((y + oy) * fr.W + x + ox) * 4; if (f.day[a + 3]) for (let k = 0; k < 3; k++) f.day[a + k] = q.day[b + k]; }
    if (o.join) for (let y = 0; y < f.h; y++) for (const [e, st] of [[0, 1], [f.w - 1, -1]]) { let x = e; const on = (u) => f.day[(y * f.w + u) * 4 + 3]; for (let n = 0; n < 5 && !on(x); n++) x += st; if (on(x) && on(x + st)) for (let k = 0; k < 3; k++) f.day[(y * f.w + x) * 4 + k] = f.day[(y * f.w + x + st) * 4 + k]; }
    return f; });
  const [f, g] = pics; if (g.w !== f.w || g.h !== f.h) throw new Error(name + ': day and dusk differ');
  return trim({ name, w: f.w, h: f.h, px: f.px, py: f.py, front: null, day: new Uint8ClampedArray(f.day), dusk: new Uint8ClampedArray(g.day), glow: null, lamps: [], shadow: o.flat ? null : cast(fr, o.panel ? fr.mdl.faces.concat([{ v: [[-opts.len / 2, 0, o.panel[0]], [opts.len / 2, 0, o.panel[0]], [opts.len / 2, 0, o.panel[1]], [-opts.len / 2, 0, o.panel[1]]] }]) : null), rig: o.rig, version: o.v || '1.0', metres: o.metres || METRES(fr.mdl.faces.flatMap(q => q.v), dir) }); }

/* ---- the village's own yard and outbuilding rigs: page wire, the stand, the shed ------------------------------------------------------ */
const VILLAGE = lazy(() => rig('st-peters-village-1/lib/host.cjs').house());
/* the kits' weeds are left off (loose blades at a post's foot read as flecks on another ground). Page wire running north is drawn half a
   pixel east, or the camera looks between the strands; it throws the shadow of its posts, for its strands are a finger thick, and no strand is brighter than its own plain grey: a lit thread shows at dusk like a lamp */
const STRAND = [150, 155, 157];
function village(name, glob, kind, dir, opts, metres) { const H = VILLAGE(), A = H[glob], L = H.CoastalPass.light, wire = kind === 'wireFence', only = (f, m) => f.mi !== m.MI.weed; let fr = A.frame(kind, dir, opts || {}, { only }); const faces = fr.mdl.faces.filter(f => only(f, fr.mdl) && (!wire || f.mi === fr.mdl.MI.pole));
  if (wire && dir % 4 === 2) fr = L.frame(Object.assign({}, fr.mdl, { faces: fr.mdl.faces.map(f => Object.assign({}, f, { tex: null })) }), Object.assign({}, fr.C, { ox: fr.C.ox + .5 }), fr.W, fr.H, { only }); fr.flatLight = true;
  const pic = (s) => tidy(fr, new Uint8ClampedArray(L.relight(fr, at(H, s), DARK))), day = pic(DAY), dusk = pic(DUSK);
  if (wire) { const eve = LIFE().duskMap(day.map((v, i) => i % 4 === 3 ? v : Math.min(v, STRAND[i % 4]))); for (let i = 0; i < fr.gb.a.length; i++) if (fr.gb.a[i] && fr.gb.mi[i] !== fr.mdl.MI.pole) for (let k = 0; k < 3; k++) { day[i * 4 + k] = Math.min(day[i * 4 + k], STRAND[k]); dusk[i * 4 + k] = eve[i * 4 + k]; } }
  return trim({ name, w: fr.W, h: fr.H, px: A.pivot.x, py: A.pivot.y, front: null, day, dusk, glow: null, lamps: [], shadow: cast(fr, faces), rig: 'village-return/yard-landscaping-kit/' + (glob === 'YardIso' ? 'yardIsoRig.js' : 'outbuildingIsoRig.js'), version: '1.0', metres: metres || METRES(faces.flatMap(q => q.v), dir) }); }

/* ---- the tractor ---------------------------------------------------------------------------------------------------------------------- */
const TRACTOR = lazy(() => { const f = 'tractor-kit/tractorIsoRig.js', c = vm.createContext({ console }), s = read(f), t = s.replace('root.TractorIso = {', 'root.TractorIso = { __faces: (o) => build(resolve(o)),'); if (s === t) throw new Error(f); vm.runInContext(t, c, { filename: f }); return c.TractorIso; });
function tractor(name, dir) { const T = TRACTOR(), o = { forks: 0 }, day = new Uint8ClampedArray(T.render(dir, o)), q = T.__faces(o), m = METRES(q.flatMap(f => f.v), 0);
  return trim({ name, w: T.W, h: T.H, px: T.pivot.x, py: T.pivot.y, front: null, day, dusk: LIFE().duskMap(day), glow: null, lamps: [], shadow: LIFE().meshShadow(q, dir), rig: 'tractor-kit/tractorIsoRig.js', version: '1.0', metres: { L: m.D, W: m.W, H: m.H } }); }

/* ---- the light and its oil house ------------------------------------------------------------------------------------------------------ */
const STATION = lazy(() => { const c = vm.createContext({ console }), f = 'lighthouse-rig-kit-v2/lighthouseRig2.js', s = read(f), t = s.replace('root.LightStation2 = {', 'root.LightStation2 = { __build: build, __mats: makeMats, __cam: camOf, __b: (o) => resolve(expand(o)),'); if (s === t) throw new Error(f);
  for (const g of ['weatherSky.js', 'lighthouse-rig-kit-v2/stationLight2.js']) vm.runInContext(read(g), c, { filename: g }); vm.runInContext(t, c, { filename: f }); return c; });
const LENS = [[246, 234, 196], [228, 196, 128]], BRASS = [196, 154, 88];                       // two steps of lit glass under the town clock's cream, and the brass that holds it
const TOWER = { preset: 'coastTower', plinth: 'concrete', clad: 'clapboard', dwelling: false, shed: false, oilHouse: false };
/* The keeper's oil shelf stands through the wall on this tower's width and is left out. Each course keeps one tone, but the base it stands on
   keeps the tower's shadow. The rig's maps of open sky are coarse and their grain shows at dusk as dark squares on the boards, so the wall, the
   dome and the gallery each take one measure of sky. The brackets stand in the shade under the gallery; the finish inside shows at no window,
   the wall not between the door and its frame, and no joint runs along the base's top edge */
const SKY = { 'wall.out': 246, lantern: 236, gallery: 205 };
function towerFaces(fr) { const { gb, W, H, mdl: { TAGS, MI } } = fr, N = W * H, tag = (i) => TAGS[gb.tg[i]], size = new Map(), take = (i, j) => { for (const k of ['mi', 'tg', 'em', 'nx', 'ny', 'nz', 'fid']) gb[k][i] = gb[k][j]; gb.sb[i] = -1; };
  for (let i = 0; i < N; i++) if (gb.a[i]) size.set(gb.fid[i], (size.get(gb.fid[i]) || 0) + 1);
  for (let i = 0; i < N; i++) { if (!gb.a[i]) continue; const t = tag(i); if (SKY[t]) fr.sv[i] = SKY[t]; if (t === 'gallery' && gb.mi[i] === MI.trim && gb.Z[i] < fr.b.zDeck - .31) { gb.nx[i] = gb.ny[i] = 0; gb.nz[i] = -1; gb.sb[i] = -1; }
    if (t === 'wall.in' && gb.Z[i] < fr.b.zDeck - 1) { gb.mi[i] = MI.trim; gb.sb[i] = -2; }
    if (t === 'wall.out') for (let n = 1; n < 3; n++) if (gb.a[i - n] && tag(i - n) === 'door.leaf' && (tag(i + 1) === 'door.leaf' || tag(i + 2) === 'door.leaf')) { take(i, i - n); break; }
    if (t === 'plinth' && gb.nz[i] < .5) { if (size.get(gb.fid[i]) < 320) { gb.sb[i] = gb.nx[i] = 0; gb.ny[i] = -1; } for (let n = 1; n < 3; n++) if (tag(i - n * W) === 'plinth' && gb.nz[i - n * W] > .9) gb.sb[i] = 0; } } return fr; }
/* on the flats (the base's top and the gallery's deck) a shadow keeps its shape and loses its crumbs: each pixel takes the tone most of its neighbours have */
function flats(fr, px) { const { gb, W, H } = fr, on = new Uint8Array(W * H); for (let i = 0; i < W * H; i++) on[i] = gb.a[i] && gb.nz[i] > .9 && /^(plinth|entry|gallery\.deck)/.test(fr.mdl.TAGS[gb.tg[i]]) ? 1 : 0; const was = px.slice(); tidy(fr, px); for (let i = 0; i < W * H; i++) if (on[i]) px.set(was.subarray(i * 4, i * 4 + 3), i * 4);
  for (let k = 0; k < 3; k++) { const src = px.slice(); for (let y = 3; y < H - 3; y++) for (let x = 3; x < W - 3; x++) { const i = y * W + x; if (!on[i]) continue; const q = new Map(); let best = 0, n = 0; for (let v = -3; v < 4; v++) for (let u = -3; u < 4; u++) { const j = i + v * W + u; if (!on[j] || gb.Z[j] - gb.Z[i] > .02 || gb.Z[i] - gb.Z[j] > .02) continue; const c = src[j * 4] << 16 | src[j * 4 + 1] << 8 | src[j * 4 + 2], m = (q.get(c) || 0) + 1; q.set(c, m); if (m > n) { n = m; best = c; } } px[i * 4] = best >> 16; px[i * 4 + 1] = best >> 8 & 255; px[i * 4 + 2] = best & 255; } }
  for (let i = W; i < W * H - W; i++) if (on[i] && [i - 1, i + 1, i + W].some(j => on[j] && gb.Z[j] - gb.Z[i] > .1)) for (let k = 0; k < 3; k++) px[i * 4 + k] *= .84; return px; }     // a line where one ledge lies on the next
/* at dusk the dome turns from the last light along its ribs: every ring of it is read at one slope */
function ribs(fr) { const { gb } = fr; for (let i = 0; i < gb.a.length; i++) if (gb.a[i] && gb.mi[i] === fr.mdl.MI.mark && gb.Z[i] > fr.b.zDeck && gb.nz[i] > .1) { const q = Math.hypot(gb.nx[i], gb.ny[i]); if (q < .05) continue; gb.nx[i] *= .8 / q; gb.ny[i] *= .8 / q; gb.nz[i] = .6; } return fr; }
function light(name) { const c = STATION(), R = c.LightStation2, fr = towerFaces(R.frame(0, TOWER, { only: (f) => f.src.tag !== 'goods.oil' && !(f.src.glaze && f.src.glaze[1] < -.12) })), day = flats(fr, new Uint8ClampedArray(R.relight(fr, at(c, DAY)))), dusk = flats(fr, new Uint8ClampedArray(R.relight(ribs(fr), at(c, DUSK), { emit: () => 0, lights: [] })));
  const glow = new Uint8ClampedArray(day.length), EM = fr.mdl.EM, N = fr.W * fr.H; let n = 0, x = 0, y = 0;
  for (let i = 0; i < N; i++) if (fr.gb.a[i] && /^lens/.test(EM[fr.gb.em[i]] || '')) { const v = LENS[day[i * 4 + 1] > 170 ? 0 : 1]; glow.set([v[0], v[1], v[2], 255], i * 4); n++; x += i % fr.W; y += i / fr.W | 0; }
    else if (fr.gb.a[i] && fr.mdl.TAGS[fr.gb.tg[i]] === 'lens.frame') glow.set([BRASS[0], BRASS[1], BRASS[2], 255], i * 4);
  return trim({ name, w: fr.W, h: fr.H, px: Math.round(fr.px), py: Math.round(fr.py), front: Math.round(fr.py + fr.b.rB * 32 * SE), day, dusk, glow, lamps: [{ x: Math.round(x / n), y: Math.round(y / n), kind: 'lens' }], shadow: cast(fr), rig: 'lighthouse-rig-kit-v2/lighthouseRig2.js', version: R.revision, metres: Object.assign(METRES(fr.mdl.faces.filter(f => f.src.tag === 'plinth').flatMap(f => f.v), 0), { H: +fr.b.zApex.toFixed(2), tower: +(2 * fr.b.rB).toFixed(2), lens: +fr.b.focal.toFixed(2) }) }); }
/* its brick is laid in the scene's own courses (the rig lays the tower's stone blocks), and its footing stands flush with the end walls, or its
   top shows beside them as a dark frame */
const BRICK = (u, v) => { const row = Math.floor(v / .2), k = u / .42 + (row & 1) * .5 + ((row * 37) % 7) / 9, h = Math.abs(Math.sin(row * 12.99 + Math.floor(k) * 78.23) * 43758.5) % 1; return v - row * .2 < .045 ? -1 : h > .88 ? 1 : h < .14 ? -1 : 0; };
function oilHouse(name) { const c = STATION(), R = c.LightStation2, L = c.StationLight2, b = R.__b(Object.assign({}, TOWER, { oilHouse: true })), dir = 6, cam = R.__cam(dir), F = R.__build(b, null, cam).filter(f => f.grp === 'station'), walls = F.filter(f => f.mat === 'brick').flatMap(f => f.v.map(p => p[1])), Y = [Math.min(...walls), Math.max(...walls)];
  for (const f of F) if (f.mat === 'brick') f.tex = BRICK; else if (f.mat === 'glass') f.b = 1; else if (f.mat === 'stone') f.v = f.v.map(p => [p[0], Math.min(Y[1], Math.max(Y[0], p[1])), p[2]]);
  const V = F.flatMap(f => f.v), mid = (i) => (Math.max(...V.map(p => p[i])) + Math.min(...V.map(p => p[i]))) / 2, mx = mid(0), my = mid(1);
  for (const f of F) f.v = f.v.map(p => [p[0] - mx, p[1] - my, p[2]]); const M = L.model(F, R.__mats(b), { aoRes: 11 }), C4 = { ct: cam.ct, st: cam.st, se: SE, ce: Math.cos(40 * Math.PI / 180), S: 32, ox: 100, oy: 150 }, fr = L.frame(M, C4, 200, 200, {}), pic = (s) => tidy(fr, new Uint8ClampedArray(L.relight(fr, at(c, s), DARK)));
  return walled(trim({ name, w: 200, h: 200, px: 100, py: 150, front: null, day: pic(DAY), dusk: pic(DUSK), glow: null, lamps: [], shadow: cast(fr), rig: 'lighthouse-rig-kit-v2/lighthouseRig2.js', version: R.revision, metres: METRES(F.flatMap(f => f.v), dir) })); }

/* ---- standing hay: patches of about 3 by 2 m of ground, set close, no two alike --------------------------------------------------------- */
const P6 = 'plants-land-6/landPlantRig6.js', rnd = (s) => () => { s = s + 0x6D2B79F5 | 0; let t = Math.imul(s ^ s >>> 15, 1 | s); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
const hayPlant = (k, v) => LIFE().plant(k, v, 'mature', 'summer', P6), CUT = {}, sod = (k, v) => CUT[k + v] || (CUT[k + v] = hayPlant(k, v));
function hay(name, seed, daisies) { const r = rnd(seed), P = [];
  for (let j = 0; j < 5; j++) for (let i = 0; i < 3; i++) P.push([-1 + i + (j % 2 ? .22 : -.12) + (r() - .5) * .34, .8 - j * .4 + (r() - .5) * .22, 'Timothy.tall', Math.floor(r() * 4)]);
  for (let k = 0; k < daisies; k++) P.push([(r() - .5) * 2.4, (r() - .5) * 1.6, 'OxeyeDaisy.drift', (k + seed) % 4]);
  P.sort((a, b) => b[1] - a[1]); const parts = P.map(([e, n, k, v]) => [sod(k, v), [e, n / SE, 0]]), q = LIFE().compose(parts), sh = parts.map(([c, m]) => ({ s: c.shadow, x: Math.round(m[0] * 32) - c.shadow.px, y: Math.round(-m[1] * SE * 32) - c.shadow.py }));
  const x0 = Math.min(...sh.map(s => s.x)), y0 = Math.min(...sh.map(s => s.y)), w = Math.max(...sh.map(s => s.x + s.s.w)) - x0, h = Math.max(...sh.map(s => s.y + s.s.h)) - y0, mask = new Uint8Array(w * h);
  for (const { s, x, y } of sh) for (let v = 0; v < s.h; v++) for (let u = 0; u < s.w; u++) if (s.mask[v * s.w + u]) mask[(v + y - y0) * w + u + x - x0] = 255;
  return trim(Object.assign(q, { name, front: null, shadow: { w, h, px: -x0, py: -y0, mask }, rig: P6, version: '6', metres: { W: 3, D: 2, H: sod('Timothy.tall', 0).metres[2] } })); }

/* ---- the bunkers: the course kit's lip (its sand face 0.3 m high, its crown, its fall of 0.9 m) in the scene's own lawn ------------------
   The kit's turf is one flat green, which on this ground reads as a painted ring. Here the lip is drawn row by row from the same section, wears
   ground pass 10's lawn (step 1) lit by the same light pass as the ground, and frays out into whatever grows round it. The sand's edge wanders inward of
   radius r by up to 7 parts in 100, never outward, and the turf is whole to 1.08 r and half a metre, so the ground may paint its sand to 1.08 r. */
const LAWN = lazy(() => { const c = vm.createContext({ console, Math, Date }); c.globalThis = c; c.window = c; for (const f of ['pixelLanguage', 'pxKit', 'pxKit2', 'weatherSky', 'terrainLight4', 'pxKit8', 'terrainLight5'].map(n => 'road-path-kit-v4/lib/' + n + '.js').concat('terrain/pass9/terrainLight6.js', 'ground-10/groundRig10.js')) vm.runInContext(read(f), c, { filename: f });
  const G = c.GroundRig10, S = 256, REL = 2.4, b = G.build('lawn', 1, { variant: 0 }), t = new c.PxLang.Tile(S, S); t.pals = b.roles.map(r => G.ramp(r, 'summer').map(c.PxLang.h2r)); t.live = t.pals.map(() => 0); t.mark = Uint32Array.from(b.tile.mark); for (let i = 0; i < S * S; i++) { t.pal[i] = b.tile.pal[i]; t.band[i] = b.tile.band[i]; t.h[i] = b.tile.h[i] * b.relief / REL; }
  const g = c.TerrainLight6.gbuf(t, { relief: REL, cls: b.roles.map(r => G.ROLES[r][0]), wrap: true }), lit = (h) => c.TerrainLight6.relight(g, c.WeatherSky.at(h), { frame: 0, lv: null }); return { day: lit(DAY), dusk: lit(DUSK), vn: c.TerrainLight6.vn, S }; });
const SAND = { day: [[190, 160, 125], [163, 139, 108]], dusk: [[124, 113, 107], [91, 84, 87]] }, TURN = { day: [[1.06, 1.05, 1.03], [1, 1, 1], [.89, .91, .94], [.7, .75, .8]], dusk: [[1.04, 1.03, 1.02], [1, 1, 1], [.94, .95, .97], [.8, .83, .9]] };
function bunker(name, r) { const { S, vn, ...lit } = LAWN(), H = .3, R = r + 2, U = 32 * SE, Z = 32 * Math.cos(40 * Math.PI / 180), w = 2 * Math.ceil(R * 32) + 1, h = 2 * Math.ceil(R * U) + 1, ox = w >> 1, oy = h >> 1, day = new Uint8ClampedArray(w * h * 4), dusk = new Uint8ClampedArray(w * h * 4), sun = at(HOST(), DAY).sunW;
  const edge = (a) => r * (1 - .07 * (.5 + .3 * Math.sin(2 * a + r) + .2 * Math.sin(3 * a + 2.1 * r))), whole = 1.08 * r + .5, put = (x, y, c, f) => { const i = (y * w + x) * 4; for (const [o, k] of [[day, 'day'], [dusk, 'dusk']]) { const m = f == null ? [1, 1, 1] : TURN[k][f], q = c ? SAND[k][c - 1] : lit[k].subarray((((y - oy) % S + S) % S * S + ((x - ox) % S + S) % S) * 4); for (let n = 0; n < 3; n++) o[i + n] = q[n] * m[n]; o[i + 3] = 255; } };
  const inside = (e, n) => Math.hypot(e, n) < edge(Math.atan2(n, e)), blade = (x, k) => Math.max(0, Math.round((vn(x / 2.1, k * 7.7, 61) - .32) * 5));
  for (let x = 0; x < w; x++) { const e = (x - ox) / 32; let top = h, was = 0;                                             // near to far up the column; `top` is the highest row drawn so far
    for (let q = -R; q <= R; q += 1 / 64) { const d = Math.hypot(e, q), a = Math.atan2(q, e), g = edge(a), k = d - g, z = k < 0 ? 0 : k < .2 ? H : Math.max(0, H * (1 - (k - .2) / .9)), y = Math.round(oy - q * U - z * Z), In = k < 0;
      if (was === 1 && !In) { const foot = Math.round(oy - q * U), hang = 1 + blade(x, 2); for (let v = Math.min(top - 1, foot); v >= y; v--) if (v >= 0) v - y < hang ? put(x, v, 0, v - y === hang - 1 ? 3 : 2) : put(x, v, -(Math.cos(a) * sun[0] + Math.sin(a) * sun[1]) > .5 ? 1 : 2); }     // the sand face of the far side, grass hanging over it
      if (was === 2 && In) { const n = blade(x, 1); for (let v = top - n; v < top; v++) if (v >= 0) put(x, v, 0, v === top - n ? 0 : 1); top -= n; }                    // the near side's grass stands up against the sand
      if (!In) { const far = d - whole, fray = far > 0 ? vn((x - ox) / 11, (y - oy) / 7, 71) * .7 + vn((x - ox) / 3.1, (y - oy) / 2.7, 72) * .3 : 1, lean = k < .2 || k > .55 + 1.1 * vn((x - ox) / 9, (y - oy) / 6, 75) ? 0 : Math.cos(a) * sun[0] + Math.sin(a) * sun[1], f = k < .2 ? 0 : lean + (vn((x - ox) / 6, (y - oy) / 4, 73) - .5) * .3 > .3 ? 0 : lean + (vn((x - ox) / 6, (y - oy) / 4, 74) - .5) * .3 < -.3 ? 2 : 1;
        for (let v = Math.min(top - 1, y + 1); v >= y; v--) if (v >= 0 && v < h && v < top && (far <= 0 || fray > .3 + .4 * far / (r + 1.9 - whole))) put(x, v, 0, f); }
      top = Math.min(top, y); was = In ? 1 : 2; } }
  const mask = new Uint8Array(w * h), kx = -sun[0] / sun[2] * H, ky = -sun[1] / sun[2] * H; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const e = (x - ox) / 32, n = (oy - y) / U; if (inside(e, n) && [.3, .6, 1].some(q => !inside(e - kx * q, n - ky * q))) mask[y * w + x] = 1; }     // the lip's shade on the sand
  return trim({ name, w, h, px: ox, py: oy, front: null, day, dusk, glow: null, lamps: [], shadow: { w, h, px: ox, py: oy, mask }, rig: 'cmb-course-kit/cmbCoursePieces.js', version: '1.0', metres: { W: 2 * r + 2.2, D: 2 * r + 2.2, H, sand: r } }); }

/* ---- the list ------------------------------------------------------------------------------------------------------------------------- */
const COURSE = { rig: 'cmb-course-kit/cmbCoursePieces.js' }, SHORE = { rig: 'nmc-shore-kit/nmcShorePieces.js' }, YARD = { rig: 'cmb-yard-kit/cmbYardPieces.js' }, ISLE = { rig: 'island-yard-kit/islandYardPieces.js' }, long = RUN / SE;
const fence = (r, h) => (ns) => Object.assign({ even: true }, r, { metres: ns ? { L: RUN, W: .15, H: h, runs: 'north-south' } : { L: RUN, W: .15, H: h, runs: 'east-west' } });
const PICK = fence(Object.assign({ panel: [.08, .9] }, SHORE), 1.1), RAIL = fence({ rig: 'north-creek-bake/nmcCreekProps.js' }, 1.09), row = (o) => (n) => stores(n, 'fieldRow', 4, o, Object.assign({ join: true, even: true, metres: { L: 8, W: .5, H: .6 } }, ISLE)), S = (kind, dir, opts, o) => (n) => stores(n, kind, dir, opts, o);
const wire = (len) => ({ len: (len - 2.2) / 2, kept: 1 }), GATE = { even: true, rig: 'cmb-houses-kit/cmbHousesPieces.js' };
const LIST = { lighthouse: light, oilHouse,
  fence_wire_0: (n) => village(n, 'YardIso', 'wireFence', 4, wire(RUN), { L: RUN, W: .1, H: 1.2, runs: 'east-west' }), fence_wire_2: (n) => village(n, 'YardIso', 'wireFence', 2, wire(long), { L: RUN, W: .1, H: 1.2, runs: 'north-south' }),
  fence_rail_0: S('splitRail', 4, { len: RUN }, RAIL(0)), fence_rail_2: S('splitRail', 2, { len: long }, RAIL(1)), picket_0: S('picketFence', 4, { len: RUN }, PICK(0)), picket_2: S('picketFence', 2, { len: long }, PICK(1)),
  stoneWall_0: S('stoneWall', 4, { len: 6, g: { e0: -9, n0: -9, s: 18, w: 2, h: 2, z: [0, 0, 0, 0] } }, { join: true, foot: .275, rig: 'south-shore/nmcShoreEstates.js', metres: { L: 6, W: .55, H: .95, runs: 'east-west' } }), farmGate: S('cmbFarmGate', 4, { open: false }, GATE), farmGate_open: S('countryGate', 4, {}, GATE),
  drill_potato_a: row({ stage: 'grown', seed: 0 }), drill_potato_b: row({ stage: 'ready', seed: 1 }), drill_potato_c: row({ stage: 'grown', seed: 2 }), drill_potato_d: row({ stage: 'ready', seed: 3 }), drill_cabbage: row({ crop: 'cabbage', seed: 2 }),
  hay_a: (n) => hay(n, 11, 0), hay_b: (n) => hay(n, 22, 1), hay_c: (n) => hay(n, 37, 0), hay_d: (n) => hay(n, 48, 2),
  haywagon: S('cmbYard', 4, { g: 'countryWagon' }, YARD), hayBales: S('cmbYard', 4, { g: 'countryBales' }, YARD), tractor_e: (n) => tractor(n, 6), tractor_w: (n) => tractor(n, 2),
  farmStand: (n) => village(n, 'YardIso', 'farmStand', 4, { paint: 'white' }), henhouse: S('henHouse', 4, {}, ISLE), shedSmall: (n) => walled(village(n, 'Outbuilding', 'shed', 4, { lamp: 'off' })), farmMailbox: S('mailbox', 4, {}, SHORE),
  golf_tee: S('cmbTeeMarkers', 4, {}, COURSE), golf_bench: S('cmbBench', 4, {}, COURSE),
  golf_cart_e: S('cmbGolfCart', 6, {}, COURSE), golf_cart_w: S('cmbGolfCart', 2, {}, COURSE), golf_footbridge: S('cmbFootbridge', 2, { w: 1.6, L: 7 }, COURSE) };
/* nine holes: a board at each tee, red and yellow flags in turn */
[4, 4, 4, 3, 4, 5, 5, 5, 4].forEach((par, k) => { const n = k + 1; LIST['golf_sign_' + n] = S('cmbHoleSign', 4, { n, par }, COURSE); LIST['golf_flag_' + n] = S(k % 2 ? 'countryFlag' : 'cmbGreenFlag', 4, { n }, COURSE); });
for (const [k, r] of [['a', 5], ['b', 6], ['c', 7]]) LIST['golf_bunker_' + k] = (n) => bunker(n, r);
const make = (name) => { if (!LIST[name]) throw new Error('no country piece ' + name); const c = LIST[name](name); if (c.shadow) c.shadow.mask = c.shadow.mask.map(v => v ? 255 : 0); return c; };       // full shade, as the compositor reads it
module.exports = { list: () => Object.keys(LIST), make };
if (require.main === module) { const [out, ...names] = process.argv.slice(2); fs.mkdirSync(out, { recursive: true }); for (const n of names.length ? names : module.exports.list()) { const t = Date.now(), c = make(n); C.write(out, c); console.log(n, c.w + 'x' + c.h, 'pivot', c.px, c.py, JSON.stringify(c.metres), c.shadow ? 'shadow' : 'flat', Date.now() - t + ' ms'); } }
