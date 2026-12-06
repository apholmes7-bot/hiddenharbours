'use strict';
/* bake.cjs: the island yard pieces as source sprites.
     node docs/art/rigs/island-yard-kit/bake.cjs [outDir]
   Node 18+, built-ins only. No Unity, no browser. Loads the shore kit's scripts (nmc-shore-kit/lib/host.cjs, read only) and
   islandYardPieces.js into one context, draws every piece at dir 4 (the camera looking north, the show face south) under the
   bake sky every Nine Mile Creek and St Peters yard sheet uses (WeatherSky.at({ time: 14, cloud: 0.1, wind: 0.3 })), and writes
   to outDir (default docs/art/island-yards):
     IslandYard_<piece>.png             one sprite per piece; the garden's ten stages share one size and pivot
     Hen_<plumage>.png                  one sheet per hen: 8 rows (heading 0 north, clockwise) by 10 columns
                                        (stand 0-1, peck 0-3, walk 0-3), 32 by 32 cells, the pivot at the feet
     gameplay/<Sprite>.gameplay.json    each piece's sidecar: size, pivot, bounds, colliders, sort line, stations
     gameplay/Hen.contract.json         the hen sheets' cell, pivot, order, clips and sprite names
     islandYards.json                   the manifest: script hashes, every PNG's size, pivot and sha256
     contact_1x.png, contact_*x_*.png, compare_*.png, preview_yard_2x.png   review sheets (never imported)
   The look: flat stepped tones from the kit's ramps, no dither, no keyline, nothing lit. The frame is lit flat (fr.flatLight, the
   light pass's 12-05 mode the St Peters set pieces use: shadows are solid shapes, specks are cleaned). Then three passes:
   the edge step (a silhouette pixel one tone darker, EDGE_STEP, only where the form is EDGE_MIN pixels thick or more), the fold
   (a patch of four pixels or fewer of one colour inside more of its own material takes that material's commonest colour round
   it; a 2 by 2 checker loses its loneliest pixel to the other tone; then a pixel with no 8-neighbour of its own colour takes its commonest same-material neighbour's colour, else its commonest
   neighbour's; repeated until none is left) and the alpha clean (a lone opaque pixel is dropped, a one-pixel hole is filled). */
const fs = require('fs'), path = require('path'), vm = require('vm');
const H = require('../nmc-shore-kit/lib/host.cjs');
const KIT = __dirname, PIECES = path.join(KIT, 'islandYardPieces.js'), OUT = path.join(H.ROOT, 'docs/art/island-yards');
const BAKE_SKY = { time: 14, cloud: 0.1, wind: 0.3 }, PPU = 32, DIR = 4, EDGE_STEP = 0.86, EDGE_MIN = 5, CLUSTER_MAX = 4;
const SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180), r3 = (v) => +(+v).toFixed(3);
const CELL = { w: 32, h: 32, px: 16, py: 24 };
const HEN_ORDER = [['stand', 0], ['stand', 1], ['peck', 0], ['peck', 1], ['peck', 2], ['peck', 3], ['walk', 0], ['walk', 1], ['walk', 2], ['walk', 3]];
const HEN_CLIPS = { stand: { frames: 2, ms: 480, loop: true, speedMps: 0 }, peck: { frames: 4, ms: 110, loop: false, speedMps: 0 }, walk: { frames: 4, ms: 140, loop: true, speedMps: 0.42 } };

function load() { const ctx = H.load(); vm.runInContext(fs.readFileSync(PIECES, 'utf8'), ctx, { filename: 'island-yard-kit/islandYardPieces.js' }); return ctx; }

// ---- one frame, finished --------------------------------------------------------------------------------------------------------------
function render(ctx, kind, o) { const NS = ctx.NmcStores, fr = NS.frame(kind, DIR, o); fr.flatLight = true;           // 12-05: lit in flat steps (CoastalPass FLAT_LIGHT), as the St Peters set pieces
  const rgba = NS.relight(fr, ctx.WeatherSky.at(BAKE_SKY), { lit: 0 });
  const N = fr.W * fr.H, a = new Uint8Array(N), mi = new Int32Array(N), px = new Uint8Array(N * 4);
  for (let i = 0; i < N; i++) { if (!fr.gb.a[i]) continue; a[i] = 1; mi[i] = fr.gb.mi[i]; for (let c = 0; c < 3; c++) px[i * 4 + c] = rgba[i * 4 + c]; px[i * 4 + 3] = 255; }
  const m = fr.mdl; return { w: fr.W, h: fr.H, ox: fr.C.ox, oy: fr.C.oy, a, mi, px, st: (m.st || []).map(s => Object.assign({}, s)), dims: m.dims || null, model: m, EM: m.EM }; }

function finish(r) { const { w, h, a, mi, px } = r, A = (x, y) => x >= 0 && y >= 0 && x < w && y < h && a[y * w + x] === 1, key = (i) => (px[i * 4] << 16) | (px[i * 4 + 1] << 8) | px[i * 4 + 2];
  let stepped = 0, folded = 0, dropped = 0, filled = 0;
  // the edge step, on the rasteriser's colours, only where the form is EDGE_MIN pixels thick from the open side
  const k = new Float32Array(w * h).fill(1);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { if (!A(x, y)) continue;
    const open = (dx, dy) => { if (A(x + dx, y + dy)) return false; for (let s = 1; s < EDGE_MIN; s++) if (!A(x - s * dx, y - s * dy)) return false; return true; };
    if (open(1, 0) || open(-1, 0) || open(0, 1) || open(0, -1)) { k[y * w + x] = EDGE_STEP; stepped++; } }
  for (let i = 0; i < w * h; i++) if (k[i] !== 1) for (let c = 0; c < 3; c++) px[i * 4 + c] = Math.round(px[i * 4 + c] * k[i]);
  // the alpha clean: a lone opaque pixel goes, a one-pixel hole (opaque on all four sides) takes its commonest neighbour
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = y * w + x;
    if (a[i]) { let nb = 0; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) if ((dx || dy) && A(x + dx, y + dy)) nb++; if (!nb) { a[i] = 0; px.fill(0, i * 4, i * 4 + 4); dropped++; } }
    else if (A(x - 1, y) && A(x + 1, y) && A(x, y - 1) && A(x, y + 1)) { const j = y * w + x + 1; a[i] = 1; mi[i] = mi[j]; for (let c = 0; c < 4; c++) px[i * 4 + c] = px[j * 4 + c]; filled++; } }
  // the cluster fold: a patch of one colour, CLUSTER_MAX pixels or fewer, inside more of the same material takes the commonest colour of
  // that material round it (the light's blotches and broken seams); a small part of its own material (a comb, a beak) is kept
  let clustered = 0; const N4 = [[1, 0], [-1, 0], [0, 1], [0, -1]];
  for (let pass = 0; pass < 4; pass++) { const seen = new Uint8Array(w * h); let n = 0;
    for (let s0 = 0; s0 < w * h; s0++) { if (!a[s0] || seen[s0]) continue; const me = key(s0), mm = mi[s0], comp = [s0]; seen[s0] = 1;
      for (let q = 0; q < comp.length; q++) { const i = comp[q], x = i % w, y = (i / w) | 0; for (const [dx, dy] of N4) { if (!A(x + dx, y + dy)) continue; const j = (y + dy) * w + x + dx; if (seen[j] || mi[j] !== mm || key(j) !== me) continue; seen[j] = 1; comp.push(j); } }
      if (comp.length > CLUSTER_MAX) continue; const cnt = new Map(), inC = new Set(comp);
      for (const i of comp) { const x = i % w, y = (i / w) | 0; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { if (!(dx || dy) || !A(x + dx, y + dy)) continue; const j = (y + dy) * w + x + dx; if (inC.has(j) || mi[j] !== mm) continue; const kk = key(j); if (kk !== me) cnt.set(kk, (cnt.get(kk) || 0) + 1); } }
      if (!cnt.size) continue; let b = -1, bn = 0; for (const [kk, c] of cnt) if (c > bn || (c === bn && kk < b)) { b = kk; bn = c; }
      for (const i of comp) { px[i * 4] = b >> 16; px[i * 4 + 1] = (b >> 8) & 255; px[i * 4 + 2] = b & 255; } n += comp.length; }
    clustered += n; if (!n) break; }
  // the checker break: two tones meeting corner to corner in a 2 by 2 (a b / b a) is the start of a dither; the pixel of the four with
  // the fewest neighbours of its own colour takes the other tone
  let checkers = 0;
  for (let pass = 0; pass < 6; pass++) { let n = 0;
    for (let y = 0; y + 1 < h; y++) for (let x = 0; x + 1 < w; x++) { const q = [y * w + x, y * w + x + 1, (y + 1) * w + x, (y + 1) * w + x + 1]; if (!q.every(i => a[i])) continue;
      const c0 = key(q[0]), c1 = key(q[1]); if (c0 === c1 || key(q[3]) !== c0 || key(q[2]) !== c1) continue;
      let best = -1, bn = 99; for (const i of q) { const xi = i % w, yi = (i / w) | 0, me = key(i); let c = 0; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) if ((dx || dy) && A(xi + dx, yi + dy) && key((yi + dy) * w + xi + dx) === me) c++; if (c < bn) { bn = c; best = i; } }
      const to = key(best) === c0 ? c1 : c0; px[best * 4] = to >> 16; px[best * 4 + 1] = (to >> 8) & 255; px[best * 4 + 2] = to & 255; n++; }
    checkers += n; if (!n) break; }
  // the fold, in place, in scan order, until no lone colour is left
  for (let pass = 0; pass < 8; pass++) { let n = 0;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = y * w + x; if (!a[i]) continue; const me = key(i); let same = false; const cnt = new Map(), cntM = new Map();
      for (let dy = -1; dy <= 1 && !same; dy++) for (let dx = -1; dx <= 1; dx++) { if (!(dx || dy) || !A(x + dx, y + dy)) continue; const j = (y + dy) * w + x + dx, kk = key(j); if (kk === me) { same = true; break; }
        cnt.set(kk, (cnt.get(kk) || 0) + 1); if (mi[j] === mi[i]) cntM.set(kk, (cntM.get(kk) || 0) + 1); }
      if (same) continue; const pick = (M) => { let b = -1, bn = 0; for (const [kk, c] of M) if (c > bn || (c === bn && kk < b)) { b = kk; bn = c; } return b; };
      const to = cntM.size ? pick(cntM) : pick(cnt); if (to < 0) continue; px[i * 4] = to >> 16; px[i * 4 + 1] = (to >> 8) & 255; px[i * 4 + 2] = to & 255; n++; }
    folded += n; if (!n) break; }
  r.stats = { stepped, clustered, checkers, folded, dropped, filled }; return r; }

const bbox = (r) => { let x0 = r.w, x1 = -1, y0 = r.h, y1 = -1; for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) if (r.a[y * r.w + x]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } return { x0, x1, y0, y1 }; };
/* crop a set of frames to one box about their shared origin, a one-pixel margin round the drawn pixels */
function crop(rs) { let L = 0, R = 0, T = 0, Bt = 0;
  for (const r of rs) { const b = bbox(r); L = Math.max(L, r.ox - b.x0 + 1); R = Math.max(R, b.x1 - r.ox + 2); T = Math.max(T, r.oy - b.y0 + 1); Bt = Math.max(Bt, b.y1 - r.oy + 2); }
  const w = L + R, h = T + Bt; return rs.map(r => { const out = new Uint8Array(w * h * 4); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X = x - L + r.ox, Y = y - T + r.oy; if (X < 0 || Y < 0 || X >= r.w || Y >= r.h) continue; const i = Y * r.w + X; if (!r.a[i]) continue; out.set(r.px.subarray(i * 4, i * 4 + 4), (y * w + x) * 4); }
    return { w, h, px: L, py: T, rgba: out }; }); }

// ---- what is baked --------------------------------------------------------------------------------------------------------------------
function plan(ctx) { const Y = ctx.IslandYardPieces, sprites = [];
  sprites.push({ name: 'IslandYard_henHouse', piece: 'henHouse', o: {} }, { name: 'IslandYard_henRunBack', piece: 'henRun', o: { part: 'back' } }, { name: 'IslandYard_henRunFront', piece: 'henRun', o: { part: 'front' } },
    { name: 'IslandYard_fuelShed', piece: 'fuelShed', o: {} });
  const garden = [{ name: 'IslandYard_garden_bare', piece: 'kitchenGarden', o: { stage: 'bare' }, group: 'garden' }];
  for (const crop of Y.crops) for (const stage of Y.stages.slice(1)) garden.push({ name: 'IslandYard_garden_' + crop + '_' + stage, piece: 'kitchenGarden', o: { crop, stage }, group: 'garden' });
  return { sprites: sprites.concat(garden), hens: Y.plumage }; }

// ---- sidecars -------------------------------------------------------------------------------------------------------------------------
const rect = (e0, e1, n0, n1, extra) => Object.assign({ type: 'polygon', blocks: 'walk', pts: [[r3(e0), r3(n0)], [r3(e1), r3(n0)], [r3(e1), r3(n1)], [r3(e0), r3(n1)]] }, extra || {});
function gameplay(ctx, sp) { const Y = ctx.IslandYardPieces, C = Y.COOP, R = Y.RUN, S = Y.SHED, Bd = Y.BED, W = R.w / 2, D = R.d / 2, cp = Y.coopAt(), t = 0.06;
  switch (sp.name) {
    case 'IslandYard_henHouse': return { layer: 'raised', walk: 'solid', colliders: [rect(C.e0 - C.nestW, C.e1, C.n0, C.n1)], sortN: C.n0,
      note: 'Stands in the run’s north-west corner: its origin at (' + r3(cp.e) + ', ' + r3(cp.n) + ') in the run’s frame. The ramp is walked on (hens only); the nest box lid opens from outside the run, to the west.' };
    case 'IslandYard_henRunBack': return { layer: 'raised', walk: 'solid', colliders: [rect(cp.e + C.e1, W, D - t, D), rect(-W, -W + t, -D, cp.n + C.n0), rect(W - t, W, -D, D)], sortN: D - 0.05,
      note: 'The north side and both ends. Sorts on its north line so a hen anywhere inside draws over it; IslandYard_henRunFront is placed at the same point.' };
    case 'IslandYard_henRunFront': { const [g0, g1] = R.gate; return { layer: 'raised', walk: 'solid', colliders: [rect(-W, g0, -D - t / 2, -D + t / 2), rect(g1, W, -D - t / 2, -D + t / 2), rect(g0, g1, -D - t / 2, -D + t / 2, { gate: true, note: 'the gate: blocks while shut' })], sortN: -D,
      note: 'The south side and the gate, shut. Placed at the same point as IslandYard_henRunBack; a hen inside sorts behind it.' }; }
    case 'IslandYard_fuelShed': return { layer: 'raised', walk: 'solid', colliders: [rect(S.e0, S.e1, S.n0, S.n1)], sortN: S.n0, note: 'The pump and the cans are worked from the open south front.' };
    default: return { layer: 'raised', walk: 'solid', colliders: [rect(-Bd.w / 2, Bd.w / 2, -Bd.d / 2, Bd.d / 2)], sortN: -Bd.d / 2,
      note: 'One of ten pictures of the same bed, all one size and pivot: swap the sprite as the plot’s stage changes. Worked from its long sides.' }; } }
function bounds(model) { let b = [1e9, -1e9, 1e9, -1e9, 1e9, -1e9]; for (const f of model.faces) for (const p of f.v) { const e = -p[0], n = -p[1]; b[0] = Math.min(b[0], e); b[1] = Math.max(b[1], e); b[2] = Math.min(b[2], n); b[3] = Math.max(b[3], n); b[4] = Math.min(b[4], p[2]); b[5] = Math.max(b[5], p[2]); }
  return { e: [r3(b[0]), r3(b[1])], n: [r3(b[2]), r3(b[3])], z: [r3(b[4]), r3(b[5])] }; }
const toPx = (f, e, n, z) => [r3(f.px + e * PPU), r3(f.py - (n * SE + (z || 0) * CE) * PPU)];
function sidecar(ctx, sp, r, f) { const g = gameplay(ctx, sp);
  return { schema: 'hidden-harbours/island-yard-piece@1', generatedBy: 'island-yard-kit/bake.cjs, IslandYardPieces ' + ctx.IslandYardPieces.revision, key: sp.name, piece: sp.piece, kit: 'IslandYard',
    name: (ctx.NmcStores.KINDS[sp.piece] || {}).label || sp.piece, defType: 'SetPieceDef',
    units: 'metres, the piece’s own frame: +e east (right), +n north (away from the camera), +z up from its ground point (the pivot); the show face is south',
    sprite: { file: sp.name + '.png', w: f.w, h: f.h, pivotPx: [f.px, f.py], pivotUnity: [+(f.px / f.w).toFixed(6), +((f.h - f.py) / f.h).toFixed(6)], ppu: PPU, dir: DIR, night: null },
    bounds: bounds(r.model), layer: g.layer, walk: g.walk, mount: 'ground', colliders: g.colliders,
    sort: { southEdgeM: r3(g.sortN), pivotYOffsetUnits: r3(g.sortN * SE), note: 'YSortSprite.SortPivotYOffset: the line this sprite sorts on, in units up from the pivot.' },
    stations: r.st.map(s => ({ id: s.id, verb: s.verb, at: (s.at || []).map(r3), stand: (s.stand || []).map(r3), px: s.at ? toPx(f, s.at[0], s.at[1], s.at[2]) : null })),
    options: sp.o, light: { emitters: [], when: 'none', lights: [] }, note: g.note }; }

// ---- review sheets --------------------------------------------------------------------------------------------------------------------
const GRASS = [104, 128, 74, 255], PAPER = [214, 210, 196, 255];
function canvas(w, h, bg) { const c = { w, h, px: new Uint8Array(w * h * 4) }; for (let i = 0; i < w * h; i++) c.px.set(bg, i * 4); return c; }
function blit(c, img, x0, y0) { for (let y = 0; y < img.h; y++) for (let x = 0; x < img.w; x++) { const s = (y * img.w + x) * 4; if (!img.rgba[s + 3]) continue; const X = x0 + x, Y = y0 + y; if (X < 0 || Y < 0 || X >= c.w || Y >= c.h) continue; c.px.set(img.rgba.subarray(s, s + 4), (Y * c.w + X) * 4); } }
function scale(c, k) { const o = { w: c.w * k, h: c.h * k, px: new Uint8Array(c.w * k * c.h * k * 4) }; for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) o.px.set(c.px.subarray(((y / k | 0) * c.w + (x / k | 0)) * 4, ((y / k | 0) * c.w + (x / k | 0)) * 4 + 4), (y * o.w + x) * 4); return o; }
const save = (file, c) => { const b = H.png(c.w, c.h, c.px); fs.writeFileSync(file, b); return b; };
const cellOf = (sheet, col, row) => { const img = { w: CELL.w, h: CELL.h, rgba: new Uint8Array(CELL.w * CELL.h * 4) }; for (let y = 0; y < CELL.h; y++) for (let x = 0; x < CELL.w; x++) img.rgba.set(sheet.rgba.subarray(((row * CELL.h + y) * sheet.w + col * CELL.w + x) * 4, ((row * CELL.h + y) * sheet.w + col * CELL.w + x) * 4 + 4), (y * CELL.w + x) * 4); return img; };

/* reads an 8-bit RGB or RGBA PNG (any row filter); null for a Git LFS pointer or a missing file */
function readPng(file) { if (!fs.existsSync(file)) return null; const buf = fs.readFileSync(file); if (buf.readUInt32BE(0) !== 0x89504e47) return null;
  const w = buf.readUInt32BE(16), h = buf.readUInt32BE(20), ct = buf[25], bpp = ct === 6 ? 4 : ct === 2 ? 3 : 0; if (buf[24] !== 8 || !bpp || buf[28]) return null; const idat = []; let p = 8;
  while (p < buf.length) { const len = buf.readUInt32BE(p), type = buf.toString('ascii', p + 4, p + 8); if (type === 'IDAT') idat.push(buf.subarray(p + 8, p + 8 + len)); p += 12 + len; }
  const raw = require('zlib').inflateSync(Buffer.concat(idat)), st = w * bpp, cur = new Uint8Array(st), prev = new Uint8Array(st), rgba = new Uint8Array(w * h * 4);
  for (let y = 0; y < h; y++) { const f = raw[y * (st + 1)]; for (let i = 0; i < st; i++) { const x = raw[y * (st + 1) + 1 + i], l = i >= bpp ? cur[i - bpp] : 0, u = prev[i], ul = i >= bpp ? prev[i - bpp] : 0;
      cur[i] = (f === 0 ? x : f === 1 ? x + l : f === 2 ? x + u : f === 3 ? x + ((l + u) >> 1) : x + (() => { const pp = l + u - ul, pa = Math.abs(pp - l), pb = Math.abs(pp - u), pc = Math.abs(pp - ul); return pa <= pb && pa <= pc ? l : pb <= pc ? u : ul; })()) & 255; }
    for (let x = 0; x < w; x++) { for (let c = 0; c < 3; c++) rgba[(y * w + x) * 4 + c] = cur[x * bpp + c]; rgba[(y * w + x) * 4 + 3] = bpp === 4 ? cur[x * bpp + 3] : 255; } prev.set(cur); }
  return { w, h, rgba }; }
const SHORE = 'Assets/_Project/Art/Sprites/NineMileCreek/Shore', GULL = 'Assets/_Project/Art/Sprites/Creatures/Seagull';

// ---- the bake -------------------------------------------------------------------------------------------------------------------------
function bake(outDir) { const ctx = load(), P = plan(ctx), t0 = Date.now(), files = {}, gdir = path.join(outDir, 'gameplay'), done = {};
  fs.mkdirSync(gdir, { recursive: true });
  const put = (name, img) => { const b = H.png(img.w, img.h, img.rgba); fs.writeFileSync(path.join(outDir, name + '.png'), b); files[name + '.png'] = { w: img.w, h: img.h, pivotPx: img.px != null ? [img.px, img.py] : null, sha256: H.sha(b) }; };
  // pieces: each its own crop; a group (the garden) one crop for all
  const groups = new Map(); for (const sp of P.sprites) { const g = sp.group || sp.name; if (!groups.has(g)) groups.set(g, []); groups.get(g).push(sp); }
  for (const list of groups.values()) { const rs = list.map(sp => finish(render(ctx, sp.piece, sp.o))), fs2 = crop(rs);
    list.forEach((sp, k) => { const f = fs2[k], r = rs[k]; put(sp.name, { w: f.w, h: f.h, px: f.px, py: f.py, rgba: f.rgba }); done[sp.name] = { sp, r, f };
      fs.writeFileSync(path.join(gdir, sp.name + '.gameplay.json'), JSON.stringify(sidecar(ctx, sp, r, f), null, 1) + '\n');
      console.log('BAKED ' + sp.name + ' ' + f.w + 'x' + f.h + ' pivot ' + f.px + ',' + f.py + '  step ' + r.stats.stepped + ' cluster ' + r.stats.clustered + ' checker ' + r.stats.checkers + ' fold ' + r.stats.folded + ' drop ' + r.stats.dropped + ' fill ' + r.stats.filled); }); }
  // hens: 8 headings by 10 poses, each pasted at the cell's pivot
  const hens = {}; for (const pl of P.hens) { const sheet = { w: CELL.w * HEN_ORDER.length, h: CELL.h * 8 }; sheet.rgba = new Uint8Array(sheet.w * sheet.h * 4); let clip = 0, fold = 0;
    for (let d = 0; d < 8; d++) HEN_ORDER.forEach(([anim, frame], col) => { const r = finish(render(ctx, 'hen', { plumage: pl, heading: d, anim, frame })); fold += r.stats.folded;
      for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) { const i = y * r.w + x; if (!r.a[i]) continue; const X = x - r.ox + CELL.px, Y = y - r.oy + CELL.py;
        if (X < 0 || Y < 0 || X >= CELL.w || Y >= CELL.h) { clip++; continue; } sheet.rgba.set(r.px.subarray(i * 4, i * 4 + 4), ((d * CELL.h + Y) * sheet.w + col * CELL.w + X) * 4); } });
    if (clip) throw new Error('Hen_' + pl + ': ' + clip + ' pixels fall outside their cells'); put('Hen_' + pl, { w: sheet.w, h: sheet.h, rgba: sheet.rgba }); hens[pl] = sheet; console.log('BAKED Hen_' + pl + ' ' + sheet.w + 'x' + sheet.h + '  fold ' + fold); }
  fs.writeFileSync(path.join(gdir, 'Hen.contract.json'), JSON.stringify({ schema: 'hidden-harbours/island-yard-creature@1', generatedBy: 'island-yard-kit/bake.cjs, IslandYardPieces ' + ctx.IslandYardPieces.revision,
    sheets: P.hens.map(pl => ({ plumage: pl, file: 'Hen_' + pl + '.png' })), cell: { w: CELL.w, h: CELL.h }, pivotTopLeft: { x: CELL.px, y: CELL.py }, pivotNormalisedBottomLeft: { x: CELL.px / CELL.w, y: (CELL.h - CELL.py) / CELL.h },
    rows: 8, columns: HEN_ORDER.length, pixelsPerUnit: PPU, facingsAreCounterClockwise: false, spriteName: 'hen_<anim>_<frame>_d<row>',
    rowNote: 'Row r is heading r: 0 north (away from the camera), +45 degrees per row, clockwise, as the gull sheet. The pivot is the ground under her feet.',
    order: HEN_ORDER.map(([anim, frame], col) => ({ col, anim, frame })), clips: HEN_CLIPS,
    size: { lengthM: 0.45, heightM: 0.46, note: 'drawn at her real size, 32 px = 1 m: about 15 px long side on' } }, null, 1) + '\n');
  // the manifest
  fs.writeFileSync(path.join(outDir, 'islandYards.json'), JSON.stringify({ schema: 'hidden-harbours/island-yards-today@1', note: 'Written by docs/art/rigs/island-yard-kit/bake.cjs; do not edit by hand.',
    kit: { scripts: H.scriptHashes().concat([{ path: 'island-yard-kit/islandYardPieces.js', sha256Lf: H.sha(H.lf(PIECES)) }, { path: 'island-yard-kit/bake.cjs', sha256Lf: H.sha(H.lf(__filename)) }]),
      revisions: { NmcStores: ctx.NmcStores.revision, NmcShorePieces: ctx.NmcShorePieces.revision, IslandYardPieces: ctx.IslandYardPieces.revision } },
    bake: { sky: BAKE_SKY, lit: 0, flatLight: true, outline: false, edgeStep: EDGE_STEP, edgeMinPx: EDGE_MIN, clusterMaxPx: CLUSTER_MAX, ppu: PPU, dir: DIR, facings: 1 }, files }, null, 1) + '\n');
  review(outDir, done, hens);
  console.log('DONE ' + Object.keys(files).length + ' sheets in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s');
  return files; }

function review(outDir, done, hens) { const img = (n) => ({ w: done[n].f.w, h: done[n].f.h, px: done[n].f.px, py: done[n].f.py, rgba: done[n].f.rgba });
  const at = (c, n, gx, gy) => { const i = img(n); blit(c, i, Math.round(gx - i.px), Math.round(gy - i.py)); };
  const hen = (pl, anim, frame, d) => { const c = cellOf(hens[pl], HEN_ORDER.findIndex(([a, f]) => a === anim && f === frame), d); c.px = CELL.px; c.py = CELL.py; return c; };
  const henAt = (c, h, gx, gy) => blit(c, h, Math.round(gx - CELL.px), Math.round(gy - CELL.py));
  // the yard as placed: run back, coop, hens (by their own sort line), run front; the shed; the garden's ready potatoes
  const Y = { e0: 4, n0: 3 }, toS = (ex, e, n) => [ex + e * PPU, 0 - n * SE * PPU];
  const yard = canvas(420, 190, GRASS), rx = 70, ry = 120, cpE = -1.6 + 0.65, cpN = 1.2 - 0.45;
  at(yard, 'IslandYard_henRunBack', rx, ry); at(yard, 'IslandYard_henHouse', rx + cpE * PPU, ry - cpN * SE * PPU);
  const flock = [['red', 'peck', 2, 6, 0.4, -0.2], ['white', 'stand', 0, 4, 1.0, 0.3], ['black', 'walk', 1, 2, -0.2, -0.6], ['buff', 'stand', 1, 7, 1.15, -0.75]].sort((p, q) => q[5] - p[5]);
  for (const [pl, an, fr, d, e, n] of flock) henAt(yard, hen(pl, an, fr, d), rx + e * PPU, ry - n * SE * PPU);
  at(yard, 'IslandYard_henRunFront', rx, ry); at(yard, 'IslandYard_fuelShed', 230, 120); at(yard, 'IslandYard_garden_potato_ready', 345, 110);
  save(path.join(outDir, 'preview_yard_2x.png'), scale(yard, 2));
  // 1x: every sprite on grass
  const names = Object.keys(done); let x = 6, y = 6, rowH = 0; const c1 = canvas(640, 420, GRASS);
  for (const n of names) { const i = img(n); if (x + i.w > c1.w - 6) { x = 6; y += rowH + 8; rowH = 0; } blit(c1, i, x, y); x += i.w + 8; rowH = Math.max(rowH, i.h); }
  y += rowH + 8; x = 6; for (const pl of Object.keys(hens)) { blit(c1, { w: hens[pl].w, h: hens[pl].h / 2, rgba: hens[pl].rgba.subarray(0, hens[pl].w * hens[pl].h * 2) }, x, y); y += hens[pl].h / 2 + 4; if (y > c1.h - 40) break; }
  save(path.join(outDir, 'contact_1x.png'), c1);
  // 4x crops: the coop and run, the shed, the garden's stages, each hen's sheet
  const yard4 = canvas(130, 100, GRASS); { const ex = 60, ey = 70; at(yard4, 'IslandYard_henRunBack', ex, ey); at(yard4, 'IslandYard_henHouse', ex + cpE * PPU, ey - cpN * SE * PPU); henAt(yard4, hen('red', 'stand', 0, 2), ex + 0.4 * PPU, ey + 0.2 * PPU); henAt(yard4, hen('buff', 'peck', 2, 6), ex + 1.1 * PPU, ey - 0.0); at(yard4, 'IslandYard_henRunFront', ex, ey); }
  save(path.join(outDir, 'contact_4x_coop.png'), scale(yard4, 4));
  const sh = img('IslandYard_fuelShed'), s4 = canvas(sh.w + 8, sh.h + 8, GRASS); blit(s4, sh, 4, 4); save(path.join(outDir, 'contact_4x_fuelShed.png'), scale(s4, 4));
  const gw = img('IslandYard_garden_bare'), g4 = canvas(4 * (gw.w + 4) + 4, 3 * (gw.h + 4) + 4, GRASS);
  ['potato', 'carrot', 'cabbage'].forEach((crop, j) => ['bare', 'seedlings', 'grown', 'ready'].forEach((st, k) => blit(g4, img(st === 'bare' ? 'IslandYard_garden_bare' : 'IslandYard_garden_' + crop + '_' + st), 4 + k * (gw.w + 4), 4 + j * (gw.h + 4))));
  save(path.join(outDir, 'contact_2x_garden.png'), scale(g4, 2));
  // beside the default branch: its shore pieces at 1x, and a hen beside the gull at 4x (skipped, and said so, where a file is only an LFS pointer)
  const shore = ['NmcShore_gardenShed', 'NmcShore_raisedBeds_1', 'NmcShore_woodpile', 'NmcShore_gardenBed_1'].map(n => ({ n, im: readPng(path.join(H.ROOT, SHORE, n + '.png')) }));
  const mine = ['IslandYard_henHouse', 'IslandYard_fuelShed', 'IslandYard_garden_potato_ready'].map(n => ({ n, im: img(n) }));
  const cmpW = 8 + shore.concat(mine).reduce((s2, q) => s2 + (q.im ? q.im.w + 8 : 0), 0), cmpH = 8 + Math.max(...shore.concat(mine).map(q => q.im ? q.im.h : 0)), cmp = canvas(cmpW, cmpH, GRASS); let cx = 8;
  for (const q of shore.concat(mine)) { if (!q.im) { console.log('COMPARE: ' + q.n + ' is not a PNG here (an LFS pointer?): left out'); continue; } blit(cmp, q.im, cx, cmpH - q.im.h - 4); cx += q.im.w + 8; }
  save(path.join(outDir, 'compare_1x.png'), cmp);
  const gull = readPng(path.join(H.ROOT, GULL + '.png')), gc = canvas(150, 40, GRASS); henAt(gc, hen('red', 'stand', 0, 2), 24, 32); henAt(gc, hen('white', 'peck', 2, 6), 60, 32);
  if (gull) { const col = 34, row = 2, cw = 64, sub = { w: cw, h: cw, rgba: new Uint8Array(cw * cw * 4) }; for (let y = 0; y < cw; y++) for (let x = 0; x < cw; x++) sub.rgba.set(gull.rgba.subarray(((row * cw + y) * gull.w + col * cw + x) * 4, ((row * cw + y) * gull.w + col * cw + x) * 4 + 4), (y * cw + x) * 4); blit(gc, sub, 110 - 32, 32 - 46); }
  else console.log('COMPARE: Seagull.png is not a PNG here (an LFS pointer?): left out');
  save(path.join(outDir, 'compare_4x_hen_gull.png'), scale(gc, 4));
  for (const pl of Object.keys(hens)) { const hs = hens[pl], c = canvas(hs.w, hs.h, GRASS); blit(c, { w: hs.w, h: hs.h, rgba: hs.rgba }, 0, 0); save(path.join(outDir, 'contact_4x_hen_' + pl + '.png'), scale(c, 4)); } }

if (require.main === module) bake(path.resolve(process.argv[2] || OUT));
module.exports = { BAKE_SKY, PPU, DIR, EDGE_STEP, EDGE_MIN, CLUSTER_MAX, CELL, HEN_ORDER, HEN_CLIPS, load, render, finish, crop, plan, sidecar, bake };
