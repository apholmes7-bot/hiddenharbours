'use strict';
/* bake.cjs: the gameplay sprites of two Nine Mile Creek key scenes, keyscene.nmc_south_shore and keyscene.nmc_shore_lane.
     node docs/art/rigs/nmc-shore-kit/bake.cjs [outDir]
   Node 18+, built-ins only. No Unity, no browser. Reads the two KeySceneDef records, draws every piece they name at the
   record's own options through the kits' rasteriser (CoastalPass.light, the fixed 40 degree camera, 32 px = 1 m) under the
   bake sky every Nine Mile Creek sheet uses (WeatherSky.at({ time: 14, cloud: 0.1, wind: 0.3 })), and writes:
     <outDir>/<Sprite>.png            the piece at dir 4 (the record's facing), cropped, its pivot the record's ground point
     <outDir>/<Sprite>_night.png      only for a piece with windows: the window glass in three flat warm steps (no lamp, lantern or fire: the game lights those)
                                      after dark, nothing else, the same size and pivot (drawn over the day sprite)
     <outDir>/nmcShore.today.json     the manifest: kit script hashes, each record's hash, every row -> its sprite, its
                                      place, its sort line, and every PNG's and sidecar's sha256
     gameplay/<Sprite>.gameplay.json  the sidecar (beside this script): bounds, colliders, foot, sort, walk, stations,
                                      lights (each casts shadows), the residence block of a house
   Rows that draw the same picture (same piece, same options) share one sprite. A row whose kit is a boat or a vehicle rig
   is listed under notBakedHere: those are drawn by their own rigs.
   A .meta beside each PNG is written once (fresh GUID) and on a re-bake only its rect and pivot change. Default outDir is
   Assets/_Project/Art/Sprites/NineMileCreek/Shore; with another outDir no meta and no sidecar is written. */
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const H = require('./lib/host.cjs'), KS = require('./lib/keyScene.cjs');
const ART = 'Assets/_Project/Art/Sprites/NineMileCreek/Shore', DATA = 'Assets/_Project/Data/KeyScenes';
const SCENES = ['keyscene.nmc_south_shore', 'keyscene.nmc_shore_lane'], recordPath = (id) => DATA + '/KeyScene_' + id.replace('keyscene.', '') + '.asset';
const BAKE_SKY = { time: 14, cloud: 0.1, wind: 0.3 }, PPU = 32, SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180), DIR = 4;
const OLD_KEYLINES = [[0x1a, 0x1c, 0x22], [0x10, 0x1d, 0x21]];           // the retired outline colours (ADR 0031); none may come back
const EDGE_STEP = 0.86;                                                  // a silhouette pixel is its own fill, one tone darker
const EDGE_MIN_PX = 5;                                                   // ...and only on a form at least this many pixels thick (ruled 12-05: on thinner forms the step reads as an outline)
const SHAPE_MIN_PX = 6;                                                  // flat tones: a patch of one tone smaller than this inside a form is speckle, and takes the tone beside it
const LINE_MIN_PX = 12;                                                  // ...and so is a one-pixel-thin run shorter than this (the crumbs a shadow edge leaves); a muntin or a rail is longer
const SHARED_SPRITE = { fireRing: 'Assets/_Project/Art/Sprites/NineMileCreek/Campground/NmcCamp_fireRing_d0_a36bc7bf.png' }; // ruled 12-05: these rows use the shared picture; this bake's copy stays only until the placing step is run again
const NIGHT_DIM_EVERY = 3, NIGHT_SPLIT_MIN_PX = 4, NIGHT_UPPER_SHARE = 0.4;      // see the night glass in finish()
const LAMP_TYPE = { lamp: 'incandescent', fire: 'fire' };                    // ruled 12-05: each light names its kind and a hex colour. Every lamp in these two scenes is a warm incandescent lantern (posts, porches, gate piers); a fire's light is a fire's
const GLOW_KEPT = ['lampPost', 'gatePiers', 'fireRing', 'gardenCape', 'gardenShed', 'saltbox'];                       // the placed scene hangs a glow child on these pieces' lantern glass and flames. Their glow pictures stay (flat steps, glass and flame only, no halo or pool) until the placing step is run without them; then empty this list
const SUN_MAP_RES = 96;                                                  // sun shadow map texels a metre (the pass's own default leaves a ragged band where an upper eave shades a low roof)
const WARM_GLASS = [[214, 146, 66], [244, 184, 92], [255, 214, 128]];    // the night picture: window glass in three flat warm steps, dim to bright, and nothing else
const r3 = (v) => +(+v).toFixed(3), family = (kit) => /^[A-Za-z0-9]+/.exec(kit)[0];
const EXTERNAL = { DoryIso: 'docs/art/rigs/doryIsoRig.js', VehicleIso: 'the road fleet (vehicleIsoRig)', VanIso: 'the road fleet (vanIsoRig)' };
const HOUSES = ['estateHouse', 'saltbox', 'summerCottage', 'gardenCape', 'gardenShed'], RESIDENCES = ['estateHouse', 'saltbox', 'summerCottage', 'gardenCape'];
/* how a walker meets each piece: solid (blocked by its colliders), on (walked over: no collider), stairs (walked up between its rails) */
const WALK = { beachSet: 'on', estatePool: 'solid', bluffDeck: 'on', beachStairs: 'stairs', driftLogs: 'solid', gardenBed: 'solid' };
const LAYER = { beachSet: 'raised', estatePool: 'floor' };
const SIZED = ['hedge', 'gardenBed'];                                    // pieces drawn at the row's own w (len) and d: their collider is the drawn box, from the frame's dims

// ---- the rows, and the pictures they need ------------------------------------------------------------------------------------------------
function plan() {
  const scenes = SCENES.map(id => { const file = recordPath(id), rec = KS.read(path.join(H.ROOT, file)); if (rec.id !== id) throw new Error(file + ' is ' + rec.id); return { id, file, rec, sha256Lf: H.sha(H.lf(path.join(H.ROOT, file))) }; });
  const sprites = [], byKey = new Map(), count = {}, rows = [], notBaked = [];
  for (const s of scenes) for (const r of s.rec.rows) { const fam = family(r.kit);
    if (EXTERNAL[fam]) { notBaked.push({ id: r.id, scene: s.id, kit: r.kit, drawnBy: EXTERNAL[fam] }); continue; }
    const options = {}; for (const k of Object.keys(r.options)) if (!k.startsWith('nmc.')) options[k] = r.options[k];
    const key = fam + '|' + r.piece + '|' + r.dir + '|' + JSON.stringify(options); let sp = byKey.get(key);
    if (!sp) { count[r.piece] = (count[r.piece] || 0) + 1; sp = { piece: r.piece, family: fam, kit: r.kit, dir: fam === 'NmcSetPieces' ? r.dir : DIR, options, n: count[r.piece], ids: [], scenes: [], first: r }; byKey.set(key, sp); sprites.push(sp); }
    sp.ids.push(r.id); if (!sp.scenes.includes(s.id)) sp.scenes.push(s.id); rows.push({ row: r, scene: s.id, sp }); }
  for (const sp of sprites) sp.name = 'NmcShore_' + sp.piece + (count[sp.piece] > 1 ? '_' + sp.n : '');
  return { scenes, sprites, rows, notBaked };
}

// ---- one picture ---------------------------------------------------------------------------------------------------------------------
function draw(ctx, sp) {
  const NS = ctx.NmcStores, CPL = ctx.CoastalPass.light, sky = ctx.WeatherSky.at(BAKE_SKY), o = JSON.parse(JSON.stringify(sp.options));
  if (sp.family === 'NmcSetPieces') { // the set pieces kit's own piece: by day as the record has it, by night lit (its flames), both on one canvas about the pivot
    const SP = ctx.NmcSetPieces, R = SP.render(sp.piece, sp.dir, Object.assign({}, o, { sky, lit: 0 })), L = SP.render(sp.piece, sp.dir, Object.assign({}, o, { sky: CPL.NIGHT_SKY, lit: 1 }));
    const px = Math.max(R.px, L.px), py = Math.max(R.py, L.py), w = px + Math.max(R.w - R.px, L.w - L.px), h = py + Math.max(R.h - R.py, L.h - L.py), a = new Uint8Array(w * h), day = new Uint8Array(w * h * 4), night = new Uint8Array(w * h * 4), lit = new Uint8Array(w * h);
    const g0 = R.frame.gb, g1 = L.frame.gb; for (let y = 0; y < R.h; y++) for (let x = 0; x < R.w; x++) { if (!g0.a[y * R.w + x]) continue; const i = (y + py - R.py) * w + x + px - R.px; a[i] = 1; for (let c = 0; c < 4; c++) day[i * 4 + c] = R.rgba[(y * R.w + x) * 4 + c]; }
    for (let y = 0; y < L.h; y++) for (let x = 0; x < L.w; x++) { const j = y * L.w + x; if (!GLOW_KEPT.includes(sp.piece) || !g1.a[j] || !g1.em[j]) continue; const i = (y + py - L.py) * w + x + px - L.px; lit[i] = 1; for (let c = 0; c < 4; c++) night[i * 4 + c] = L.rgba[j * 4 + c]; }
    return { w, h, px, py, a, day, night, lit, EM: L.frame.mdl.EM, lamps: [], model: null, st: [], dims: null, door: null, setPiece: SP.gameplay(sp.piece, o) }; }
  if (!NS.B[sp.piece]) throw new Error('no builder for ' + sp.piece + ' (' + sp.kit + ')');
  if (o.g && !o.g.z && !HOUSES.includes(sp.piece)) o.g.z = new Array(o.g.w * o.g.h).fill(0);     // a prop stands on level ground; a house keeps the creek recipe's fall
  const fr = NS.frame(sp.piece, DIR, o); if (fr.mdl.sunRes !== SUN_MAP_RES) { fr.mdl.sunRes = SUN_MAP_RES; fr.mdl.sun.clear(); }
  const day = NS.relight(fr, sky, { lit: 0 }), night = NS.relight(fr, CPL.NIGHT_SKY, { need: 1 }), m = fr.mdl;
  const N = fr.W * fr.H, lit = new Uint8Array(N); for (let i = 0; i < N; i++) if (fr.gb.a[i] && (GLOW_KEPT.includes(sp.piece) ? /^(win|glow)/ : /^win/).test(m.EM[fr.gb.em[i]] || '')) lit[i] = 1;
  return { w: fr.W, h: fr.H, px: fr.C.ox, py: fr.C.oy, a: fr.gb.a, day, night, lit, EM: m.EM, lamps: m.lamps || [], model: m, st: m.st || [], dims: m.dims || null, door: m.door || null };
}
/* crop to the drawn pixels, step the silhouette, cut the night overlay */
/* flat tones: every patch of one value smaller than min pixels that touches another value takes the value it touches most; repeated until none is left.
   v: one value per pixel, below zero outside the form. A small patch with nothing beside it (a wire, a finial against the open) is a form, and stays. */
function flatten(v, W, Hh, min, lineMin) { const N = W * Hh, seen = new Int32Array(N), st = []; let changed = 0;
  for (let pass = 1; pass <= 64; pass++) { let did = 0;
    for (let s = 0; s < N; s++) { if (v[s] < 0 || seen[s] === pass) continue; const val = v[s], comp = []; let bx0 = W, bx1 = -1, by0 = Hh, by1 = -1; st.push(s); seen[s] = pass; const near = new Map();
      while (st.length) { const i = st.pop(); comp.push(i); const x = i % W, y = (i - x) / W; if (x < bx0) bx0 = x; if (x > bx1) bx1 = x; if (y < by0) by0 = y; if (y > by1) by1 = y;
        for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= Hh) continue; const j = Y * W + X; if (v[j] < 0) continue;
          if (v[j] === val) { if (seen[j] !== pass) { seen[j] = pass; st.push(j); } } else near.set(v[j], (near.get(v[j]) || 0) + 1); } }
      const thin = bx1 === bx0 || by1 === by0; if (!near.size || (comp.length >= min && !(thin && comp.length < (lineMin || 0)))) continue; let best = -1, bn = -1; for (const [k, n] of near) if (n > bn || (n === bn && k < best)) { best = k; bn = n; }
      for (const i of comp) { v[i] = best; seen[i] = 0; } did += comp.length; }
    changed += did; if (!did) break; }
  return changed; }

function finish(d) {
  const { w, h } = d, al = d.a; let x0 = w, x1 = -1, y0 = h, y1 = -1; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (al[y * w + x] || d.lit[y * w + x]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  if (x1 < 0) throw new Error('nothing drawn'); x0 = Math.max(0, x0 - 1); y0 = Math.max(0, y0 - 1); x1 = Math.min(w - 1, x1 + 1); y1 = Math.min(h - 1, y1 + 1);
  const W = x1 - x0 + 1, Hh = y1 - y0 + 1, N = W * Hh, col = new Int32Array(N).fill(-1), litM = new Uint8Array(N), lum = new Float32Array(N); let lit = 0, opaque = 0, stepped = 0, lo = 1e9, hi = -1;
  for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const i = y * w + x, a = i * 4, b = (y - y0) * W + (x - x0); if (al[i]) { opaque++; col[b] = (d.day[a] << 16) | (d.day[a + 1] << 8) | d.day[a + 2]; }
    if (d.lit[i]) { litM[b] = 1; lit++; const L = 0.299 * d.night[a] + 0.587 * d.night[a + 1] + 0.114 * d.night[a + 2]; lum[b] = L; if (L < lo) lo = L; if (L > hi) hi = L; } }
    const flattened = flatten(col, W, Hh, SHAPE_MIN_PX, LINE_MIN_PX);
  // the edge step: only where the form is thick enough to carry it (EDGE_MIN_PX in from the open side), so a rail, a picket or a post keeps its tone
  const A = (x, y) => x >= 0 && y >= 0 && x < W && y < Hh && col[y * W + x] >= 0, day = new Uint8Array(N * 4), night = new Uint8Array(N * 4);
  const open = (x, y, dx, dy) => { if (A(x + dx, y + dy)) return false; for (let k = 1; k < EDGE_MIN_PX; k++) if (!A(x - k * dx, y - k * dy)) return false; return true; };
  for (let y = 0; y < Hh; y++) for (let x = 0; x < W; x++) { const b = y * W + x, c = col[b]; if (c < 0) continue; const k = open(x, y, 1, 0) || open(x, y, -1, 0) || open(x, y, 0, 1) || open(x, y, 0, -1) ? EDGE_STEP : 1; if (k !== 1) stepped++;
    day[b * 4] = Math.round((c >> 16) * k); day[b * 4 + 1] = Math.round(((c >> 8) & 255) * k); day[b * 4 + 2] = Math.round((c & 255) * k); day[b * 4 + 3] = 255; }
  // the night glass: each pane (one connected patch of glass) is lit in flat steps: the upper part a step brighter than the lower, and every third pane a step dimmer (a lamp further back in the room)
  if (lit) { const step = new Int32Array(N).fill(-1), seen = new Uint8Array(N), st = []; let pane = 0;
    for (let s0 = 0; s0 < N; s0++) { if (!litM[s0] || seen[s0]) continue; const comp = []; let ty = Hh, by = -1; st.push(s0); seen[s0] = 1;
      while (st.length) { const i = st.pop(); comp.push(i); const x = i % W, y = (i - x) / W; if (y < ty) ty = y; if (y > by) by = y; for (const j of [x + 1 < W ? i + 1 : -1, x > 0 ? i - 1 : -1, y + 1 < Hh ? i + W : -1, y > 0 ? i - W : -1]) if (j >= 0 && litM[j] && !seen[j]) { seen[j] = 1; st.push(j); } }
      const dim = pane++ % NIGHT_DIM_EVERY === NIGHT_DIM_EVERY - 1 ? 1 : 0, hgt = by - ty + 1, split = hgt >= NIGHT_SPLIT_MIN_PX ? ty + Math.ceil(hgt * NIGHT_UPPER_SHARE) : by + 1;
      for (const i of comp) step[i] = ((i - i % W) / W < split ? 2 : 1) - dim; }
    for (let b = 0; b < N; b++) if (litM[b]) { const g = WARM_GLASS[step[b]]; night[b * 4] = g[0]; night[b * 4 + 1] = g[1]; night[b * 4 + 2] = g[2]; night[b * 4 + 3] = 255; } }
  return { w: W, h: Hh, px: d.px - x0, py: d.py - y0, day, night: lit ? night : null, lit, opaque, stepped, flattened, tones: col };
}
const rectPoly = (e0, e1, n0, n1) => [[r3(e0), r3(n0)], [r3(e1), r3(n0)], [r3(e1), r3(n1)], [r3(e0), r3(n1)]];
function colliders(ctx, sp, d) { const o = sp.options, P = [], add = (pts, blocks) => P.push({ type: 'polygon', blocks: blocks || 'walk', pts });
  const foot = sp.first.options['nmc.footprint'] || (ctx.NmcStores.KINDS[sp.piece] || {}).foot, walk = WALK[sp.piece] || 'solid';
  if (sp.piece === 'estateHouse') { for (const p of o.parts || []) add(rectPoly(p.e0, p.e1, p.n0, p.n1)); for (const t of o.towers || []) add(rectPoly(t.e - t.R, t.e + t.R, t.n - t.R, t.n + t.R)); for (const c of o.chimneys || []) if (c.ground) add(rectPoly(c.e0, c.e1, c.n0, c.n1)); }
  else if (sp.piece === 'saltbox') { add(rectPoly(-5, 5, -3.6, 3.6)); add(rectPoly(-8.6, -5, -2.6, 2.6)); }
  else if (sp.piece === 'summerCottage') add(rectPoly(-4, 4, -4.5, 4.5));
  else if (sp.piece === 'gardenCape') { add(rectPoly(-4.8, 4.8, -3.8, 3.8)); add(rectPoly(4.8, 8, -3.85, 0.35)); }
  else if (sp.piece === 'gardenShed') add(rectPoly(-1.2, 1.2, -0.9, 0.9));
  else if (sp.piece === 'picketFence') { const len = o.len || 8, e0 = -len / 2; for (const [s0, s1] of o.gate ? [[0, o.gate[0]], [o.gate[1], len]] : [[0, len]]) add(rectPoly(e0 + s0, e0 + s1, -0.05, 0.15)); }
  else if (sp.piece === 'stoneWall') { const pts = o.pts || [], t = (o.t || 0.55) / 2; for (let i = 0; i + 1 < pts.length; i++) { const a = pts[i], b = pts[i + 1], L = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1, nx = -(b[1] - a[1]) / L * t, ny = (b[0] - a[0]) / L * t; add([[r3(a[0] - nx), r3(a[1] - ny)], [r3(b[0] - nx), r3(b[1] - ny)], [r3(b[0] + nx), r3(b[1] + ny)], [r3(a[0] + nx), r3(a[1] + ny)]]); } }
  else if (sp.piece === 'gatePiers') { const g = (o.gap || 4.2) / 2, w = o.w || 0.55; add(rectPoly(-g - w, -g, -w / 2, w / 2)); add(rectPoly(g, g + w, -w / 2, w / 2)); }
  else if (sp.piece === 'estatePool') { const w = o.w || 10, dd = o.d || 4.6; add(rectPoly(-w / 2, w / 2, -dd / 2, dd / 2), 'walk'); }
  else if (sp.piece === 'beachStairs') { const run = o.run || 3.5, hw = (o.w || 1.1) / 2; add(rectPoly(-hw - 0.1, -hw, 0, run)); add(rectPoly(hw, hw + 0.1, 0, run)); }
  else if (sp.piece === 'driftLogs') { add(rectPoly(-1.6, 1.4, 1.8, 2.5)); add(rectPoly(-2.6, -1.85, -1.4, 1.3)); add(rectPoly(1.9, 2.7, -1.1, 1.4)); }
  else if (sp.piece === 'beachSet') add(rectPoly(-0.1, 0.1, 0.1, 0.3));
  else if (sp.piece === 'bluffDeck') { /* walked on: the rail is the edge; no collider on the boards */ }
  else if (sp.piece === 'arbor') { const w = (o.w || 1.6) / 2; add(rectPoly(-w - 0.08, -w + 0.08, -0.35, 0.35)); add(rectPoly(w - 0.08, w + 0.08, -0.35, 0.35)); }
  // a hedge and a planted bed are drawn at the row's own length and depth (B.hedge, B.gardenBed write them to the frame's dims): the solid is what was drawn, never the kind's fixed foot
  else if (SIZED.includes(sp.piece)) { if (!d.dims) throw new Error(sp.name + ': a ' + sp.piece + ' frame carries no dims'); add(rectPoly(-d.dims.w / 2, d.dims.w / 2, -d.dims.d / 2, d.dims.d / 2)); }
  else if (d.setPiece) for (const c of d.setPiece.colliders || []) P.push(c);
  else if (foot) add(rectPoly(foot[0], foot[1], foot[2], foot[3]));
  return { walk, colliders: P }; }
function bounds(model) { let b = [1e9, -1e9, 1e9, -1e9, 1e9, -1e9]; for (const f of model.faces) for (const p of f.v) { const e = -p[0], n = -p[1]; if (e < b[0]) b[0] = e; if (e > b[1]) b[1] = e; if (n < b[2]) b[2] = n; if (n > b[3]) b[3] = n; if (p[2] < b[4]) b[4] = p[2]; if (p[2] > b[5]) b[5] = p[2]; }
  return { e: [r3(b[0]), r3(b[1])], n: [r3(b[2]), r3(b[3])], z: [r3(b[4]), r3(b[5])] }; }
/* plan metres -> the sprite's pixels, from its top-left (dir 4: east draws right, north and up draw up the screen) */
const toPx = (f, e, n, z) => [r3(f.px + e * PPU), r3(f.py - (n * SE + (z || 0) * CE) * PPU)];

function sidecar(ctx, sp, d, f) {
  const first = sp.first, def = first.options['nmc.def'] || {}, col = colliders(ctx, sp, d), bb = d.setPiece ? null : bounds(d.model), south = col.colliders.length ? Math.min(...col.colliders.flatMap(c => c.pts.map(p => p[1]))) : (bb ? bb.n[0] : 0);
  const lights = d.lamps.map(l => ({ at: [r3(-l.p[0]), r3(-l.p[1]), r3(l.p[2])], px: toPx(f, -l.p[0], -l.p[1], l.p[2]), colour: l.c, intensity: r3(l.I), reachM: r3(l.r), when: 'night', castsShadows: true, lampType: LAMP_TYPE.lamp }));
  for (const L of first.options['nmc.lights'] || []) lights.push({ at: L.at.map(r3), px: toPx(f, L.at[0], L.at[1], L.at[2]), colour: L.colour, intensity: r3(L.intensity), reachM: r3(L.reachM), when: L.when || 'night', castsShadows: true, pool: !!L.pool, lampType: L.pool ? LAMP_TYPE.fire : LAMP_TYPE.lamp });
  const stations = (first.options['nmc.stations'] || d.st || []).map(s => ({ id: s.id, verb: s.verb, at: (s.at || []).map(r3), stand: (s.stand || []).map(r3), px: s.at ? toPx(f, s.at[0], s.at[1], s.at[2]) : null }));
  const side = { schema: 'hidden-harbours/nmc-shore-piece@1', generatedBy: 'nmc-shore-kit/bake.cjs, NmcShorePieces ' + ctx.NmcShorePieces.revision, key: sp.name, piece: sp.piece, kit: sp.kit, name: def.name || (ctx.NmcStores.KINDS[sp.piece] || {}).label || sp.piece,
    defType: def.defType || first.options['nmc.type'] || 'SetPieceDef', scenes: sp.scenes, ids: sp.ids,
    units: 'metres, the piece’s own frame: +e east (right), +n north (away from the camera), +z up from its ground point (the pivot); the show face is south',
    sprite: { file: sp.name + '.png', w: f.w, h: f.h, pivotPx: [f.px, f.py], pivotUnity: [+(f.px / f.w).toFixed(6), +((f.h - f.py) / f.h).toFixed(6)], ppu: PPU, dir: sp.dir, night: f.night ? sp.name + '_night.png' : null },
    bounds: bb || d.setPiece.bounds, foot: [0, 0], layer: LAYER[sp.piece] || (d.setPiece ? d.setPiece.layer : 'raised'), walk: col.walk, mount: first.standsOn || 'ground', colliders: col.colliders,
    sort: { southEdgeM: r3(south), pivotYOffsetUnits: r3(south * SE), note: 'YSortSprite.SortPivotYOffset: the foot of its southmost solid edge. A row that carries its own SortY in the record overrides this (see the manifest).' },
    stations, options: sp.options,
    light: { emitters: [...new Set(d.EM.filter(Boolean).map(n => n.split(':')[0]))], when: lights.length || f.night ? 'dusk to dawn (the game’s lamp rule)' : 'none', lights } };
  if (RESIDENCES.includes(sp.piece)) { const wins = new Set(d.EM.filter(n => /^win/.test(n || ''))).size, it = def.interior || null;
    side.residence = { door: d.door ? { at: [r3(d.door.e), r3(d.door.n), r3(d.door.z)], facing: d.door.facing, px: toPx(f, d.door.e, d.door.n, d.door.z) } : null, glowingWindows: wins, household: first.options['nmc.household'] || null,
      interior: it ? { source: 'the record’s nmc.def.interior', rooms: it, kitchen: /kitchen/i.test(it), bathroom: /\bbath/i.test(it) } : null,
      interiorNote: it ? null : 'The record lists no rooms for this house. When its interior is drawn it needs a kitchen and a bathroom.' }; }
  if (def.faces) side.faces = def.faces; return side; }

// ---- metas (a single sprite, PPU 32, point, no compression: the Nine Mile Creek buildings' import) ---------------------------------------
const hex = (n) => crypto.randomBytes(n).toString('hex'), int64 = () => crypto.randomBytes(8).readBigInt64LE().toString();
const readOr = (f) => fs.existsSync(f) ? fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n') : null;
function spriteMeta(old, sprite, w, h, pvx, pvy) {
  const guid = old ? old.match(/^guid: ([0-9a-f]{32})/m)[1] : hex(16), spriteID = old ? old.match(/^      spriteID: ([0-9a-f]{32})/m)[1] : hex(16), internalID = old ? old.match(/^      internalID: (-?\d+)/m)[1] : int64();
  const tableID = old ? old.match(/^      213: (-?\d+)/m)[1] : int64(), sheetID = old ? old.match(/^    spriteID: ([0-9a-f]{32})/m)[1] : hex(16), num = (v) => (+v).toFixed(8).replace(/0+$/, '').replace(/\.$/, '');
  const plat = (target) => ['  - serializedVersion: 4', '    buildTarget: ' + target, '    maxTextureSize: 4096', '    resizeAlgorithm: 0', '    textureFormat: -1', '    textureCompression: 0', '    compressionQuality: 50', '    crunchedCompression: 0',
    '    allowsAlphaSplitting: 0', '    overridden: 0', '    ignorePlatformSupport: 0', '    androidETC2FallbackOverride: 0', '    forceMaximumCompressionQuality_BC6H_BC7: 0'];
  return ['fileFormatVersion: 2', 'guid: ' + guid, 'TextureImporter:', '  internalIDToNameTable:', '  - first:', '      213: ' + tableID, '    second: ' + sprite, '  externalObjects: {}', '  serializedVersion: 13', '  mipmaps:', '    mipMapMode: 0',
    '    enableMipMap: 0', '    sRGBTexture: 1', '    linearTexture: 0', '    fadeOut: 0', '    borderMipMap: 0', '    mipMapsPreserveCoverage: 0', '    alphaTestReferenceValue: 0.5', '    mipMapFadeDistanceStart: 1', '    mipMapFadeDistanceEnd: 3', '  bumpmap:',
    '    convertToNormalMap: 0', '    externalNormalMap: 0', '    heightScale: 0.25', '    normalMapFilter: 0', '    flipGreenChannel: 0', '  isReadable: 0', '  streamingMipmaps: 0', '  streamingMipmapsPriority: 0', '  vTOnly: 0', '  ignoreMipmapLimit: 0',
    '  grayScaleToAlpha: 0', '  generateCubemap: 6', '  cubemapConvolution: 0', '  seamlessCubemap: 0', '  textureFormat: 1', '  maxTextureSize: 2048', '  textureSettings:', '    serializedVersion: 2', '    filterMode: 0', '    aniso: 1', '    mipBias: 0',
    '    wrapU: 1', '    wrapV: 1', '    wrapW: 1', '  nPOTScale: 0', '  lightmap: 0', '  compressionQuality: 50', '  spriteMode: 2', '  spriteExtrude: 1', '  spriteMeshType: 0', '  alignment: 9', '  spritePivot: {x: 0.5, y: 0.5}', '  spritePixelsToUnits: ' + PPU,
    '  spriteBorder: {x: 0, y: 0, z: 0, w: 0}', '  spriteGenerateFallbackPhysicsShape: 1', '  alphaUsage: 1', '  alphaIsTransparency: 1', '  spriteTessellationDetail: -1', '  textureType: 8', '  textureShape: 1', '  singleChannelComponent: 0', '  flipbookRows: 1',
    '  flipbookColumns: 1', '  maxTextureSizeSet: 0', '  compressionQualitySet: 0', '  textureFormatSet: 0', '  ignorePngGamma: 0', '  applyGammaDecoding: 0', '  swizzle: 50462976', '  cookieLightType: 0', '  platformSettings:',
    ...plat('DefaultTexturePlatform'), ...plat('Standalone'), ...plat('iOS'), '  spriteSheet:', '    serializedVersion: 2', '    sprites:', '    - serializedVersion: 2', '      name: ' + sprite, '      rect:', '        serializedVersion: 2', '        x: 0', '        y: 0',
    '        width: ' + w, '        height: ' + h, '      alignment: 9', '      pivot: {x: ' + num(pvx) + ', y: ' + num(pvy) + '}', '      border: {x: 0, y: 0, z: 0, w: 0}', '      customData: ', '      outline: []', '      physicsShape: []', '      tessellationDetail: 0',
    '      bones: []', '      spriteID: ' + spriteID, '      internalID: ' + internalID, '      vertices: []', '      indices: ', '      edges: []', '      weights: []', '    outline: []', '    customData: ', '    physicsShape: []', '    bones: []', '    spriteID: ' + sheetID,
    '    internalID: 0', '    vertices: []', '    indices: ', '    edges: []', '    weights: []', '    secondaryTextures: []', '    spriteCustomMetadata:', '      entries: []', '    nameFileIdTable:', '      ' + sprite + ': ' + internalID, '  mipmapLimitGroupName: ',
    '  pSDRemoveMatte: 0', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
}
const textMeta = (old) => old || ['fileFormatVersion: 2', 'guid: ' + hex(16), 'TextScriptImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const folderMeta = (old) => old || ['fileFormatVersion: 2', 'guid: ' + hex(16), 'folderAsset: yes', 'DefaultImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');

/* draws every picture: [{ sp, d (the frame), f (the finished pixels) }] */
function drawAll(ctx, P, log) { return P.sprites.map(sp => { const d = draw(ctx, sp), f = finish(d); if (log) log(sp, f); return { sp, d, f }; }); }

function bake(outDir, opts) { opts = opts || {}; const real = !!opts.real, ctx = H.load(), P = plan(), t0 = Date.now(), files = {}, sidecars = {}, gdir = path.join(H.KIT, 'gameplay');
  fs.mkdirSync(outDir, { recursive: true }); if (real) { fs.mkdirSync(gdir, { recursive: true }); fs.mkdirSync(path.join(H.KIT, 'pins'), { recursive: true }); for (const f of fs.readdirSync(gdir)) if (f.endsWith('.gameplay.json')) fs.unlinkSync(path.join(gdir, f)); }
  const put = (name, w, h, rgba, pvx, pvy) => { const file = path.join(outDir, name + '.png'), bytes = H.png(w, h, rgba); fs.writeFileSync(file, bytes); files[name + '.png'] = { w, h, sha256: H.sha(bytes) }; if (real) fs.writeFileSync(file + '.meta', spriteMeta(readOr(file + '.meta'), name, w, h, pvx, pvy)); };
  const done = drawAll(ctx, P, (sp, f) => console.log('BAKED ' + sp.name + ' ' + f.w + 'x' + f.h + ' pivot ' + f.px + ',' + f.py + (f.night ? ' +night (' + f.lit + ' px)' : '') + '  x' + sp.ids.length));
  for (const { sp, d, f } of done) { const pvx = f.px / f.w, pvy = (f.h - f.py) / f.h; put(sp.name, f.w, f.h, f.day, pvx, pvy); if (f.night) put(sp.name + '_night', f.w, f.h, f.night, pvx, pvy);
    const sc = sidecar(ctx, sp, d, f), text = JSON.stringify(sc, null, 1) + '\n'; sp.lightCount = sc.light.lights.length; sidecars[sp.name + '.gameplay.json'] = H.sha(Buffer.from(text, 'utf8')); if (real) fs.writeFileSync(path.join(gdir, sp.name + '.gameplay.json'), text); sp.f = f; }
  const today = { schema: 'hidden-harbours/nmc-shore-today@1',
    note: 'Every piece of keyscene.nmc_south_shore and keyscene.nmc_shore_lane as baked: one sprite per distinct picture, each row pointing at its sprite. Written by bake.cjs; do not edit by hand.',
    kit: { folder: 'docs/art/rigs/nmc-shore-kit', scripts: H.scriptHashes(), shoreLaneLibrary: ctx.NmcShoreLane.standIn ? 'stand-in (lib/shoreLaneLib.js): the delivered Shore Lane kit is not in the repo' : 'delivered',
      revisions: { NmcStores: ctx.NmcStores.revision, NmcShoreLane: ctx.NmcShoreLane.revision, NmcCreekHouses: ctx.NmcCreekHouses.revision, NmcShoreEstates: ctx.NmcShoreEstates.revision, NmcShorePieces: ctx.NmcShorePieces.revision, NmcSetPieces: ctx.NmcSetPieces.VERSION } },
    bake: { sky: BAKE_SKY, lit: 0, outline: false, edgeStep: EDGE_STEP, edgeMinPx: EDGE_MIN_PX, shapeMinPx: SHAPE_MIN_PX, sunMapRes: SUN_MAP_RES, lineMinPx: LINE_MIN_PX, nightGlass: WARM_GLASS, ppu: PPU, dir: DIR, facings: 1, importSizeCap: 4096 },
    scenes: P.scenes.map(s => ({ id: s.id, file: s.file, sha256Lf: s.sha256Lf, placed: s.rec.placed, rows: s.rec.rows.length })),
    sprites: P.sprites.map(sp => ({ name: sp.name, piece: sp.piece, kit: sp.kit, file: sp.name + '.png', w: sp.f.w, h: sp.f.h, pivotPx: [sp.f.px, sp.f.py], night: sp.f.night ? sp.name + '_night.png' : null, sidecar: 'gameplay/' + sp.name + '.gameplay.json', rows: sp.ids.length, opaque: sp.f.opaque, useShared: SHARED_SPRITE[sp.piece] || null })),
    rows: P.rows.map(({ row, scene, sp }) => ({ id: row.id, scene, sprite: sp.name, at: row.at, z: row.z, dir: row.dir, standsOn: row.standsOn || 'ground', sortY: row.hasSortY ? row.sortY : null,
      sortPivotYOffsetUnits: row.hasSortY ? r3((row.sortY - row.at[1]) * SE) : null, nightLit: !!(row.options['nmc.nightOpts'] && row.options['nmc.nightOpts'].lit) && !!sp.f.night })),
    notBakedHere: P.notBaked, files, sidecars };
  const tf = path.join(outDir, 'nmcShore.today.json'); fs.writeFileSync(tf, JSON.stringify(today, null, 1) + '\n');
  // the pins, as two plain tables beside this script: what a test reads without a JSON parser
  if (real) { const sh = (n) => (files[n] || {}).sha256 || '-';
    fs.writeFileSync(path.join(H.KIT, 'pins', 'sprites.tsv'), ['sprite\tpiece\tw\th\tpivotX\tpivotY\tpngSha256\tnightSha256\tsidecarSha256\tresidence\tlights\trows'].concat(P.sprites.map(sp => [sp.name, sp.piece, sp.f.w, sp.f.h, sp.f.px, sp.f.py, sh(sp.name + '.png'), sh(sp.name + '_night.png'), sidecars[sp.name + '.gameplay.json'], RESIDENCES.includes(sp.piece) ? 1 : 0, sp.lightCount, sp.ids.length].join('\t'))).join('\n') + '\n');
    fs.writeFileSync(path.join(H.KIT, 'pins', 'rows.tsv'), ['id\tscene\tsprite'].concat(P.rows.map(({ row, scene, sp }) => [row.id, scene, sp.name].join('\t')), P.notBaked.map(r => [r.id, r.scene, '-'].join('\t'))).join('\n') + '\n');
    fs.writeFileSync(path.join(H.KIT, 'pins', 'scripts.tsv'), ['path\tsha256Lf'].concat(H.scriptHashes().map(s => s.path + '\t' + s.sha256Lf), P.scenes.map(s => s.file + '\t' + s.sha256Lf)).join('\n') + '\n'); }
  if (real) { fs.writeFileSync(tf + '.meta', textMeta(readOr(tf + '.meta'))); fs.writeFileSync(outDir + '.meta', folderMeta(readOr(outDir + '.meta')));
    for (const f of fs.readdirSync(outDir)) if (f.endsWith('.png') && !files[f]) { fs.unlinkSync(path.join(outDir, f)); if (fs.existsSync(path.join(outDir, f + '.meta'))) fs.unlinkSync(path.join(outDir, f + '.meta')); console.log('REMOVED ' + f + ' (no row draws it)'); } }
  console.log('DONE ' + P.sprites.length + ' sprites for ' + P.rows.length + ' rows (' + P.notBaked.length + ' rows drawn by other rigs) in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s' + (real ? '' : ' (a scratch out dir: no metas, no sidecars)'));
  return today;
}

if (require.main === module) { const arg = process.argv[2]; bake(path.resolve(arg || path.join(H.ROOT, ART)), { real: !arg }); }
module.exports = { ART, DATA, SCENES, BAKE_SKY, PPU, EDGE_STEP, EDGE_MIN_PX, SHAPE_MIN_PX, LINE_MIN_PX, WARM_GLASS, SHARED_SPRITE, LAMP_TYPE, GLOW_KEPT, flatten, OLD_KEYLINES, HOUSES, RESIDENCES, plan, draw, finish, drawAll, sidecar, bake, recordPath, toPx };
