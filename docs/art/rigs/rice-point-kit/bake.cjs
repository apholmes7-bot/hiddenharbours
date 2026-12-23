'use strict';
/* bake.cjs: the gameplay sprites of Rice Point's art groups, from the key scene records: group A (the wharf and the harbour
   works) unless --group names another (B the fish landing, C the shore by the wreck, D the road in and its houses, E the point;
   lib/groups.cjs gives each group's library, folders and manifest; what follows says group A's names).
     node docs/art/rigs/rice-point-kit/bake.cjs [--group A..E] [outDir]
   Node 18+, built-ins only. No Unity, no browser. Reads the seven Rice Point KeySceneDef records, takes every row whose kit is
   this kit's library (RptHarbour), draws it at the record's own options through the Nine Mile Creek rasteriser (NmcStores on
   CoastalPass.light, the fixed 40 degree camera, 32 px = 1 m) under the bake sky every Nine Mile Creek sheet uses
   (WeatherSky.at({ time: 14, cloud: 0.1, wind: 0.3 })), and writes, as nmc-shore-kit/bake.cjs does:
     <outDir>/<Sprite>.png            the piece at dir 4, square to the region grid (one front and the roof, as the Nine Mile
                                      Creek buildings), cropped, its pivot the row's ground point (a mount: its anchor)
     <outDir>/<Sprite>_night.png      for a piece with windows: the window glass as it glows after dark, in two or three warm
                                      steps, and nothing else (no lamp, no sign light, no light pool: the game lights each lamp
                                      from the sidecar's list); the same size and pivot (drawn over the day sprite)
     <outDir>/rptHarbour.today.json   the manifest: kit script hashes, each record's hash, every row -> its sprite, its place,
                                      its sort line, every PNG's and sidecar's sha256, and the rows of the same scenes that
                                      other kits draw
     gameplay/<Sprite>.gameplay.json  the sidecar (beside this script): bounds, colliders, foot, sort, walk, mount, anchors,
                                      the sign, lights (each casts shadows)
   Rows that draw the same picture (same piece, same options) share one sprite. A piece whose KINDS entry has stages also gets a
   later stage's picture under its own name (<Sprite>_<stage>.png, its night and sidecar), the same size and pivot, placed by no
   row. Every building and prop stands square to the grid.
   The wharf deck, crib faces and fender run are tiling pieces: each of their rows is a run (rpt.run) whose tiles the record lists
   (rpt.tiles: place, deck height and, for a face, the bed); the row turns its piece onto the wharf's 28 degree face with
   rpt.rotDeg (counterclockwise degrees), and tiles that draw the same picture share one sprite. A tile gets no edge step (its
   ends join the next tile's) and its sidecar lists every place it is laid.
   A .meta beside each PNG is written once (fresh GUID) and on a re-bake only its rect and pivot change. Default outDir is
   Assets/_Project/Art/Sprites/RicePoint/Harbour; with another outDir no meta, sidecar or pin is written. */
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const H = require('./lib/host.cjs'), KS = require('../nmc-shore-kit/lib/keyScene.cjs');
const GR = require('./lib/groups.cjs'), DATA = 'Assets/_Project/Data/KeyScenes';
/* the group being baked (lib/groups.cjs): group A unless use() names another; `node bake.cjs --group B` bakes group B */
let G = GR.GROUPS.A, ART = G.art, LIB = G.lib, PREFIX = G.prefix;
function use(id) { G = GR.GROUPS[id]; if (!G) throw new Error('no group ' + id); ART = G.art; LIB = G.lib; PREFIX = G.prefix; return G; }
const SCENES = ['keyscene.rpt_wharf', 'keyscene.rpt_harbour_works', 'keyscene.rpt_fish_landing', 'keyscene.rpt_beached_trawler', 'keyscene.rpt_cove_marsh', 'keyscene.rpt_road_in', 'keyscene.rpt_point_ledges'];
const recordPath = (id) => DATA + '/KeyScene_' + id.replace('keyscene.', '') + '.asset';
const BAKE_SKY = { time: 14, cloud: 0.1, wind: 0.3 }, PPU = 32, SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180), DIR = 4;
const OLD_KEYLINES = [[0x1a, 0x1c, 0x22], [0x10, 0x1d, 0x21]];           // the retired outline colours (ADR 0031); none may come back
const EDGE_STEP = 0.86;                                                  // a silhouette pixel is its own fill, one tone darker
const NIGHT_LIT = /^win:/;                                               // the night picture: window glass, nothing else
const r3 = (v) => +(+v).toFixed(3), family = (kit) => /^[A-Za-z0-9]+/.exec(kit)[0];
/* how a walker meets each piece: solid (blocked by its colliders: K.colliders, else K.foot), over (overhead: no collider), none (stepped
   over: no collider); a kit may say it in KINDS (walk, layer) where these tables do not */
const WALK = { iceChute: 'over', deck: 'surface', cribFace: 'none', fender: 'none' }, LAYER = { iceChute: 'overhead', deck: 'deck', cribFace: 'face', fender: 'face' };

// ---- the rows, and the pictures they need ------------------------------------------------------------------------------------------------
function plan(ctx) {
  const VR = (ctx || (ctx = H.load(G)))[LIB].KINDS;   // a tiling piece's variants (KINDS[piece].variants): which one each tile of a run draws
  const variant = (r, k) => { const t = VR[r.piece] && VR[r.piece].variants && VR[r.piece].variants[r.id]; if (!t) return {}; if (t === 'each') return { v: k + 3 }; const q = t[k]; return typeof q === 'number' ? { v: q } : q; };
  const scenes = SCENES.map(id => { const file = recordPath(id), rec = KS.read(path.join(H.ROOT, file)); if (rec.id !== id) throw new Error(file + ' is ' + rec.id); return { id, file, rec, sha256Lf: H.sha(H.lf(path.join(H.ROOT, file))) }; });
  const sprites = [], byKey = new Map(), count = {}, rows = [], notBaked = [];
  const spriteFor = (r, scene, rot, options, run) => { const key = r.piece + '|' + rot + '|' + JSON.stringify(options); let sp = byKey.get(key);
    if (!sp) { sp = { piece: r.piece, kit: r.kit, dir: DIR, rot, options, ids: [], scenes: [], first: r, rows: [], tile: !!run, run: run ? r.id : null, places: 0 };
      if (!run) { count[r.piece] = (count[r.piece] || 0) + 1; sp.n = count[r.piece]; } byKey.set(key, sp); sprites.push(sp); }
    if (!sp.ids.includes(r.id)) { sp.ids.push(r.id); sp.rows.push(r); } if (!sp.scenes.includes(scene)) sp.scenes.push(scene); sp.places++; return sp; };
  for (const s of scenes) for (const r of s.rec.rows) { if (family(r.kit) !== LIB) continue;
    const options = {}; for (const k of Object.keys(r.options)) if (!k.startsWith('rpt.')) options[k] = r.options[k];
    const rot = r.options['rpt.rotDeg'] != null ? +r.options['rpt.rotDeg'] : 0;
    if (r.options['rpt.run'] == null) { rows.push({ row: r, scene: s.id, sp: spriteFor(r, s.id, rot, options, null), tiles: null }); continue; }
    const js = (v) => typeof v === 'string' ? JSON.parse(v) : v, run = js(r.options['rpt.run']), list = js(r.options['rpt.tiles']);
    const tiles = list.map((t, k) => ({ k, at: [t[0], t[1]], z: t[2], bed: t.slice(3), lip: lip(run, rot, t), sp: spriteFor(r, s.id, rot, Object.assign({}, options, tileOptions(run, t), variant(r, k)), run) }));
    rows.push({ row: r, scene: s.id, sp: null, run, tiles }); }
  const baked = new Set(rows.map(q => q.scene));
  for (const s of scenes) if (baked.has(s.id)) for (const r of s.rec.rows) if (family(r.kit) !== LIB) notBaked.push({ id: r.id, scene: s.id, kit: r.kit, piece: r.piece, group: r.options['rpt.group'] || '', drawnBy: r.options['rpt.reference'] || r.options['rpt.note'] || r.kit });
  // a building or prop is named for its piece (numbered where rows draw it differently); a tile for its piece and its run's row
  for (const sp of sprites) if (!sp.tile) sp.name = PREFIX + sp.piece + (count[sp.piece] > 1 ? '_' + sp.n : '');
  const perRun = new Map(); for (const sp of sprites) if (sp.tile) perRun.set(sp.run, (perRun.get(sp.run) || []).concat([sp]));
  for (const [id, l] of perRun) { const t = VR[l[0].piece].variants && VR[l[0].piece].variants[id]; l.forEach((sp, i) => { sp.name = PREFIX + sp.piece + '_' + runTag(id) + (l.length < 2 ? '' : Array.isArray(t) ? (i ? '_' + 'abcdefgh'[i] : '') : '_' + (i + 1)); }); }
  // a later stage's picture (the kit's KINDS[piece].stages): the row's piece as it will stand at that stage of the package, drawn
  // under its own name (today's name and the stage's key) right after today's picture, the same size and pivot for the game to swap
  // in; no row places it today, and each sidecar names the other
  const KINDS = (ctx || H.load(G))[LIB].KINDS;
  for (const sp of sprites.slice()) { const K = KINDS[sp.piece]; if (sp.tile || !K || !K.stages) continue; sp.stages = [];
    for (const [key, st] of Object.entries(K.stages)) { const s2 = { piece: sp.piece, kit: sp.kit, dir: sp.dir, rot: sp.rot, options: Object.assign({}, sp.options, st.options), ids: sp.ids.slice(), scenes: sp.scenes.slice(), first: sp.first, rows: sp.rows.slice(), tile: false, run: null, places: 0,
      stageOf: sp, stageKey: key, name: sp.name + '_' + key };
      sp.stages.push(s2); sprites.splice(sprites.indexOf(sp) + sp.stages.length, 0, s2); } }
  return { scenes, sprites, rows, notBaked };
}
/* a tile's drawing options from its run and its record entry [x, y, z, (bed...)]: a deck's length, sides and slope; a face's length,
   slope, absolute deck height, bed at both ends and tide bands; a joint piece's (a fender's) deck height, bed and bands */
const tileOptions = (run, t) => !run.face ? { L: run.L, w: run.w, slope: run.slope } : run.at === 'joints' ? { zTop: t[2], bed: t[3], bands: run.bands } : { L: run.L, slope: run.slope, zTop: t[2], bed: [t[3], t[4]], bands: run.bands };
/* a face tile's lip (the deck edge it hangs from: its two ends, region metres and height) for the game's tidal face; a joint piece's one point */
function lip(run, rot, t) { if (!run.face) return null; if (run.at === 'joints') return [[t[0], t[1], t[2]]];
  const a = rot * Math.PI / 180, h = run.L / 2, dx = Math.cos(a) * h, dy = Math.sin(a) * h, dz = run.slope * h;
  return [[r3(t[0] - dx), r3(t[1] - dy), r3(t[2] - dz)], [r3(t[0] + dx), r3(t[1] + dy), r3(t[2] + dz)]]; }
const runTag = (id) => id.replace(/^[a-z]+\.rpt_/, '').replace(/_([a-z0-9])/g, (m, c) => c.toUpperCase());
/* every picture laid in the scenes: a row, or each tile of a run row */
const placements = (P) => P.rows.flatMap(q => q.tiles ? q.tiles.map(t => ({ row: q.row, scene: q.scene, sp: t.sp, at: t.at, z: t.z, tile: t })) : [{ row: q.row, scene: q.scene, sp: q.sp, at: q.row.at, z: q.row.z, tile: null }]);

// ---- one picture ---------------------------------------------------------------------------------------------------------------------
function draw(ctx, sp) {
  const NS = ctx.NmcStores, CPL = ctx.CoastalPass.light, sky = ctx.WeatherSky.at(BAKE_SKY), o = Object.assign(JSON.parse(JSON.stringify(sp.options)), { rot: sp.rot });
  if (!NS.B[sp.piece] || !ctx[LIB].KINDS[sp.piece]) throw new Error('no builder for ' + sp.piece + ' (' + sp.kit + ')');
  const fr = ctx.RptFinish.skin(NS.frame(sp.piece, DIR, o)), day = NS.relight(fr, sky, { lit: 0 }), undo = ctx.RptFinish.nightOn(fr), night = NS.relight(fr, CPL.NIGHT_SKY, { need: 1 }), m = fr.mdl, g = fr.gb; undo();
  // the flat-light cleanup rounds off one-pixel strokes, so a board's letters are taken from the plain lighting instead
  if (m.TAGS.some(t => /^sign\.letter/.test(t))) { fr.flatLight = false; const plain = NS.relight(fr, sky, { lit: 0 }); for (let i = 0; i < g.a.length; i++) if (g.a[i] && /^sign\.(letter|board)$/.test(m.TAGS[g.tg[i]])) for (let c = 0; c < 4; c++) day[i * 4 + c] = plain[i * 4 + c]; }
  const N = fr.W * fr.H, lit = new Uint8Array(N);
  for (let i = 0; i < N; i++) if (g.a[i] && NIGHT_LIT.test(m.EM[g.em[i]] || '')) lit[i] = 1;
  return { w: fr.W, h: fr.H, px: fr.C.ox, py: fr.C.oy, a: g.a, day, night, lit, EM: m.EM, emAt: g.em, mi: g.mi, tg: g.tg, TAGS: m.TAGS, lamps: m.lamps || [], model: m, st: m.st || [], door: m.door || null, tile: !!sp.tile };
}
/* no dots (look rule 1): texture is carried by flat shapes, never by scattered pixels. The lighting pass reads its sun shadow and
   its sky visibility pixel by pixel and the edge step flips along a sloped edge, so they leave single pixels and short dashes on
   shadow edges, grazing faces and thin members. Every patch of one colour (eight-connected) smaller than MIN_SHAPE pixels takes the
   colour most of the drawn pixels around it carry, those of its own part first; a patch with nothing drawn around it is cleared.
   A patch smaller than MIN_TONE (12: a shingle, a sheet's flute and a curtain fold are bigger; it was 24 while the roofs were plain) that is only a tone of the part it lies on (most of the pixels around it are that same part) is
   lighting noise too, and takes that part's tone; a small part of its own (a knob, a lamp, a bolt) keeps its colours. Repeated
   until no small patch is left. A sign keeps its shapes (rule 6): a letter patch only ever takes a letter tone and a board patch
   a board tone, or stays as it is. rgba: W x H; on(i): drawn; mat(i): the part (its tag); hard(i): a sign pixel. */
const MIN_SHAPE = 4, MIN_TONE = 12;
const N8 = [[0, -1], [-1, 0], [1, 0], [0, 1], [-1, -1], [1, -1], [-1, 1], [1, 1]];
function despeckle(rgba, W, Hh, on, mat, hard) { let changed = 0; const col = (i) => rgba[i * 4] << 16 | rgba[i * 4 + 1] << 8 | rgba[i * 4 + 2];
  for (let pass = 0; pass < 12; pass++) { const lab = new Int32Array(W * Hh).fill(-1); let n = 0, next = 0;
    for (let s0 = 0; s0 < W * Hh; s0++) { if (!on(s0) || lab[s0] >= 0) continue; const c = col(s0), part = [s0]; lab[s0] = next;
      for (let k = 0; k < part.length; k++) { const i = part[k], x = i % W, y = i / W | 0; for (const [dx, dy] of N8) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= Hh) continue; const j = Y * W + X; if (lab[j] < 0 && on(j) && col(j) === c) { lab[j] = next; part.push(j); } } }
      next++; if (part.length >= MIN_TONE) continue;
      // touch: a drawn neighbour of the same colour outside the patch (a patch beside it recoloured to this colour earlier in the
      // pass): the patch is not alone, so it is never cleared, only left to join that colour
      const ring = new Set(); let touch = false; for (const i of part) { const x = i % W, y = i / W | 0; for (const [dx, dy] of N8) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= Hh) continue; const j = Y * W + X; if (!on(j)) continue; if (col(j) !== c) ring.add(j); else if (lab[j] !== next - 1) touch = true; } }
      const h = hard(s0), m = mat(s0), nb = [...ring], same = nb.filter(j => mat(j) === m), pool = same.length || h ? same : nb;
      if (part.length >= MIN_SHAPE && (!same.length || same.length * 2 < nb.length)) continue;
      if (!nb.length) { if (!h && !touch) { for (const i of part) rgba[i * 4] = rgba[i * 4 + 1] = rgba[i * 4 + 2] = rgba[i * 4 + 3] = 0; n++; } continue; }
      if (!pool.length) continue; const cnt = new Map(); let best = col(pool[0]), bc = 0;
      for (const j of pool) { const k = col(j), v = (cnt.get(k) || 0) + 1; cnt.set(k, v); if (v > bc) { bc = v; best = k; } }
      for (const i of part) { rgba[i * 4] = best >> 16 & 255; rgba[i * 4 + 1] = best >> 8 & 255; rgba[i * 4 + 2] = best & 255; } n++; }
    changed += n; if (!n) break; }
  return changed; }
/* pinholes and slits (look rule 1): where two faces fail to meet they leave a pixel, or a line one pixel wide, of nothing inside
   the drawing, and the ground shows through it as a dot or a thin line. A transparent patch that the frame's edge does not reach
   (four-connected), smaller than MIN_SHAPE or one pixel wide all along, takes the colour and part of the drawn pixels round it
   (the commonest of its eight neighbours), before the edge step so no step outlines it. A real opening (a truss bay, a ring's
   middle) is wider, and stays open. Returns the pixels filled. */
const N4 = [[1, 0], [-1, 0], [0, 1], [0, -1]];
function fillGaps(d) { const { w, h } = d, al = d.a, seen = new Uint8Array(w * h), q = [], A = (x, y) => x >= 0 && y >= 0 && x < w && y < h && al[y * w + x] === 1; let filled = 0;
  const flood = (start, mark, list) => { for (const s of start) { seen[s] = mark; list.push(s); } for (let k = 0; k < list.length; k++) { const i = list[k], x = i % w, y = i / w | 0;
    for (const [dx, dy] of N4) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const j = Y * w + X; if (!al[j] && !seen[j]) { seen[j] = mark; list.push(j); } } } return list; };
  const edge = []; for (let x = 0; x < w; x++) for (const y of [0, h - 1]) if (!al[y * w + x]) edge.push(y * w + x); for (let y = 0; y < h; y++) for (const x of [0, w - 1]) if (!al[y * w + x]) edge.push(y * w + x);
  flood([...new Set(edge)], 1, q);
  for (let s = 0; s < w * h; s++) { if (al[s] || seen[s]) continue; const comp = flood([s], 2, []);
    const thin = comp.every(i => { const x = i % w, y = i / w | 0; return (A(x - 1, y) && A(x + 1, y)) || (A(x, y - 1) && A(x, y + 1)); }); if (comp.length >= MIN_SHAPE && !thin) continue;
    const from = comp.map(i => { const x = i % w, y = i / w | 0, cnt = new Map(); let best = -1, bn = 0;
      for (const [dx, dy] of N8) if (A(x + dx, y + dy)) { const j = (y + dy) * w + x + dx, c = d.day[j * 4] << 16 | d.day[j * 4 + 1] << 8 | d.day[j * 4 + 2], v = (cnt.get(c) || 0) + 1; cnt.set(c, v); if (v > bn) { bn = v; best = j; } }
      return best; });
    comp.forEach((i, k) => { const j = from[k]; if (j < 0) return; for (let c = 0; c < 4; c++) d.day[i * 4 + c] = d.day[j * 4 + c]; d.tg[i] = d.tg[j]; al[i] = 1; filled++; }); }
  return filled; }

/* crop to the drawn pixels, fill the pinholes and slits, step the silhouette, cut the night overlay (nmc-shore-kit's finish), then
   clear the dots */
function finish(d) {
  fillGaps(d);
  const { w, h } = d, al = d.a, on = (i) => al[i] || d.lit[i]; let x0 = w, x1 = -1, y0 = h, y1 = -1; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (on(y * w + x)) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  if (x1 < 0) throw new Error('nothing drawn'); x0 = Math.max(0, x0 - 1); y0 = Math.max(0, y0 - 1); x1 = Math.min(w - 1, x1 + 1); y1 = Math.min(h - 1, y1 + 1);
  const W = x1 - x0 + 1, Hh = y1 - y0 + 1, day = new Uint8Array(W * Hh * 4), night = new Uint8Array(W * Hh * 4), A = (x, y) => x >= 0 && y >= 0 && x < w && y < h && al[y * w + x] === 1; let lit = 0, opaque = 0, stepped = 0;
  for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const i = y * w + x, a = i * 4, b = ((y - y0) * W + (x - x0)) * 4;
    if (d.lit[i]) { night[b] = d.night[a]; night[b + 1] = d.night[a + 1]; night[b + 2] = d.night[a + 2]; night[b + 3] = 255; lit++; } if (!al[i]) continue; opaque++;
    // the edge step: only where the form is thick enough to carry it (three pixels in from the open side), so a rail or a post keeps its tone
    // a tile has none: its ends meet the next tile's, and a stepped seam would show at every join
    const open = (dx, dy) => !A(x + dx, y + dy) && A(x - dx, y - dy) && A(x - 2 * dx, y - 2 * dy), k = !d.tile && (open(1, 0) || open(-1, 0) || open(0, 1) || open(0, -1)) ? EDGE_STEP : 1; if (k !== 1) stepped++;
    day[b] = Math.round(d.day[a] * k); day[b + 1] = Math.round(d.day[a + 1] * k); day[b + 2] = Math.round(d.day[a + 2] * k); day[b + 3] = 255; }
  const src = (i) => ((i / W | 0) + y0) * w + (i % W) + x0, signOf = (i) => (/^sign\.(letter|board)$/.exec(d.TAGS[d.tg[src(i)]] || '') || [])[1], sign = (i) => !!signOf(i), mat = (i) => d.tg[src(i)];
  const cleared = despeckle(day, W, Hh, (i) => day[i * 4 + 3] === 255, mat, sign) + (lit ? despeckle(night, W, Hh, (i) => night[i * 4 + 3] === 255, mat, () => false) : 0);
  return { w: W, h: Hh, px: d.px - x0, py: d.py - y0, day, night: lit ? night : null, lit, opaque, stepped, cleared };
}

// ---- where a walker meets it, and how it sorts -----------------------------------------------------------------------------------------
/* the wharf frame's turn, counterclockwise degrees: (e, n) in the piece's own frame -> the region grid, as RptHarbour's turn() */
const turnPt = (deg, e, n) => { const a = deg * Math.PI / 180, c = Math.cos(a), s = Math.sin(a); return [r3(e * c - n * s), r3(e * s + n * c)]; };
const rectPoly = (deg, e0, e1, n0, n1) => [[e0, n0], [e1, n0], [e1, n1], [e0, n1]].map(([e, n]) => turnPt(deg, e, n));
function colliders(ctx, sp) { const K = ctx[LIB].KINDS[sp.piece], walk = WALK[sp.piece] || K.walk || 'solid', P = [];
  if (walk === 'solid') for (const c of K.colliders || (K.foot ? [K.foot] : [])) P.push({ type: 'polygon', blocks: 'walk', pts: Array.isArray(c[0]) ? c.map(([e, n]) => turnPt(sp.rot, e, n)) : rectPoly(sp.rot, ...c) });
  return { walk, colliders: P }; }
/* the south side of a convex outline, west to east: the chain from its westmost to its eastmost corner through its southmost */
function southChain(pts) { if (!pts.length) return [];
  let iw = 0, ie = 0; pts.forEach((p, i) => { if (p[0] < pts[iw][0] || (p[0] === pts[iw][0] && p[1] < pts[iw][1])) iw = i; if (p[0] > pts[ie][0] || (p[0] === pts[ie][0] && p[1] < pts[ie][1])) ie = i; });
  const walkFrom = (step) => { const out = [pts[iw]]; for (let i = iw; i !== ie;) { i = (i + step + pts.length) % pts.length; out.push(pts[i]); } return out; };
  const a = walkFrom(1), b = walkFrom(-1), low = (c) => Math.min(...c.map(p => p[1])) + c.reduce((s, p) => s + p[1], 0) / c.length * 1e-6;
  return low(a) <= low(b) ? a : b; }
function bounds(model) { let b = [1e9, -1e9, 1e9, -1e9, 1e9, -1e9]; for (const f of model.faces) for (const p of f.v) { const e = -p[0], n = -p[1]; if (e < b[0]) b[0] = e; if (e > b[1]) b[1] = e; if (n < b[2]) b[2] = n; if (n > b[3]) b[3] = n; if (p[2] < b[4]) b[4] = p[2]; if (p[2] > b[5]) b[5] = p[2]; }
  return { e: [r3(b[0]), r3(b[1])], n: [r3(b[2]), r3(b[3])], z: [r3(b[4]), r3(b[5])] }; }
/* plan metres -> the sprite's pixels, from its top-left (dir 4: east draws right, north and up draw up the screen) */
const toPx = (f, e, n, z) => [r3(f.px + e * PPU), r3(f.py - (n * SE + (z || 0) * CE) * PPU)];

/* a stage's picture: its KINDS entry with the stage's own label and household laid over today's */
function kindOf(ctx, sp) { const K = ctx[LIB].KINDS[sp.piece]; if (!sp.stageOf) return K; const st = K.stages[sp.stageKey];
  return Object.assign({}, K, { label: st.label || K.label, residence: K.residence ? Object.assign({}, K.residence, st.residence || {}) : null }); }
/* a stage block of a sidecar or the manifest: which picture, at which stage of the package, and where its night and sidecar are */
function stageBlock(ctx, s) { const st = ctx[LIB].KINDS[s.piece].stages[s.stageKey];
  return { key: s.stageKey, stage: st.stage, when: st.when, sprite: s.name + '.png', night: s.f && s.f.night ? s.name + '_night.png' : null, sidecar: 'gameplay/' + s.name + '.gameplay.json' }; }
/* a lamp's kind (the ruling of 12-05, rounds 5 and 6), each with its colour: what a library says (rptHarbour.js, lampOf), else an
   incandescent lamp when its colour is that warm one (the houses' door lamps); any other lamp must say its kind */
const LAMP_KINDS = ['high-pressure sodium', 'metal halide', 'LED', 'fluorescent', 'incandescent', 'neon', 'navigation'], WARM = '#ffd9a0';
function lampKind(l) { if (l.kind) { if (!LAMP_KINDS.includes(l.kind)) throw new Error('no lamp kind ' + l.kind); return l.kind; }
  if (String(l.c).toLowerCase() === WARM) return 'incandescent'; throw new Error('a lamp of colour ' + l.c + ' gives no kind'); }

/* a building's era (round 7): rustic, mid or contemporary, from its own age and look (KINDS[piece].era), beside its sign and lamp
   data. Every building, every piece with words and every piece with a lamp gives one; a rustic one keeps a painted board and warm
   lamps (incandescent, or sodium only on a pole) */
const ERAS = ['rustic', 'mid', 'contemporary'];
function eraOf(K, sp, d) { if (!(K.building || K.sign || d.lamps.length)) return undefined; if (!ERAS.includes(K.era)) throw new Error(sp.piece + ' gives no era');
  if (K.era === 'rustic' && d.lamps.some(l => lampKind(l) !== 'incandescent' && !(lampKind(l) === 'high-pressure sodium' && l.onPole))) throw new Error(sp.piece + ' is rustic: warm lamps only'); return K.era; }

function sidecar(ctx, sp, d, f, P) {
  const K = kindOf(ctx, sp), col = colliders(ctx, sp), bb = bounds(d.model), pts = col.colliders.flatMap(c => c.pts), chain = southChain(col.colliders.length ? col.colliders[0].pts : []);
  const south = pts.length ? Math.min(...pts.map(p => p[1])) : bb.n[0];
  const lights = d.lamps.map(l => ({ at: [r3(-l.p[0]), r3(-l.p[1]), r3(l.p[2])], px: toPx(f, -l.p[0], -l.p[1], l.p[2]), kind: lampKind(l), colour: l.c, intensity: r3(l.I), reachM: r3(l.r), when: 'night', castsShadows: true, ...(l.onPole ? { onPole: true } : {}) }));
  const anchors = {}; for (const [k, a] of Object.entries(K.anchors || {})) { const [e, n] = turnPt(sp.rot, a[0], a[1]); anchors[k] = { at: [e, n, r3(a[2])], px: toPx(f, e, n, a[2]) }; }
  const square = !sp.rot, tile = sp.tile ? tileBlock(sp, f, P) : null;
  let mount = sp.first.standsOn || 'ground';
  if (K.mount) { const host = P.rows.find(q => q.sp && q.sp.piece === K.mount.host && q.scene === sp.scenes[0]); mount = { on: 'mount', host: K.mount.host, hostRow: host ? host.row.id : null, anchor: K.mount.anchor, anchorZ: host ? r3(sp.first.z - host.row.z) : null,
    note: 'drawn about its anchor: the pivot is the hinge on the host’s wall; place it at the host row’s ground point plus the host’s anchor' }; }
  const side = { schema: 'hidden-harbours/rpt-piece@1', generatedBy: 'rice-point-kit/bake.cjs, ' + LIB + ' ' + ctx[LIB].revision, key: sp.name, piece: sp.piece, kit: sp.kit, name: K.label,
    defType: K.sign || K.building ? 'BuildingDef' : 'SetPieceDef', scenes: sp.scenes, ids: sp.ids,
    units: 'metres, the region’s axes about the piece’s ground point (the pivot): +e east (right), +n north (away from the camera), +z up. ' + (K.hung ? 'The piece faces the water, dir ' + (sp.first.dir) + ' as its row says: it is drawn turned that way, so place it unturned.' : square ? 'The piece stands square to the grid: the camera sees its roof and its south front.' : sp.tile ? 'A tile of a run along the wharf’s face: drawn in the run’s own frame and turned ' + sp.rot + ' degrees counterclockwise onto the face, its pivot the deck edge at the tile’s middle (a deck tile: the deck’s centre line).' : 'The piece is turned ' + sp.rot + ' degrees counterclockwise off the grid.'),
    sprite: { file: sp.name + '.png', w: f.w, h: f.h, pivotPx: [f.px, f.py], pivotUnity: [+(f.px / f.w).toFixed(6), +((f.h - f.py) / f.h).toFixed(6)], ppu: PPU, dir: sp.dir, turnDeg: sp.rot, night: f.night ? sp.name + '_night.png' : null },
    sizeM: K.size ? { e: K.size[0], n: K.size[1], h: K.size[2] } : { e: r3(bb.e[1] - bb.e[0]), n: r3(bb.n[1] - bb.n[0]), h: r3(bb.z[1] - bb.z[0]) },
    bounds: bb, foot: [0, 0], footM: K.foot, layer: LAYER[sp.piece] || K.layer || 'raised', walk: col.walk, mount, colliders: col.colliders,
    sort: { southEdgeM: r3(south), pivotYOffsetUnits: r3(south * SE), southBoundary: chain,
      note: 'YSortSprite.SortPivotYOffset: the foot of its south front, as the Nine Mile Creek pieces. ' + (square ? 'The piece is square to the grid, so one sort line holds along its whole front. ' : 'The piece is turned off the grid, so one sort line is only right at its southmost corner: along its sides the true line is southBoundary (west to east, metres). ') + (K.mount ? 'A mount sorts with its host, just in front of it.' : 'A row that carries its own SortY in the record overrides this (see the manifest).') },
    anchors, stations: (d.st || []).map(s => ({ id: s.id, verb: s.verb, at: (s.at || []).map(r3), stand: (s.stand || []).map(r3) })),
    door: d.door ? { at: [r3(d.door.e), r3(d.door.n), r3(d.door.z)], facing: d.door.facing + (square ? ' (the front the camera sees)' : ' of the piece'), px: toPx(f, d.door.e, d.door.n, d.door.z) } : null,
    era: eraOf(K, sp, d),
    sign: K.sign ? { words: sp.options.sign || K.sign, on: 'its south front, the one the camera sees: a painted board, its letters one art pixel per pixel and no border, under gooseneck lamps that the game lights (light.lights)', record: 'the record’s Words stay empty: there is no Rice Point words table yet, so the words are painted into the picture' } : null,
    options: sp.options,
    light: { emitters: [...new Set(d.EM.filter(Boolean).map(n => n.split(':')[0]))], when: lights.length || f.night ? 'dusk to dawn (the game’s lamp rule)' : 'none', lights },
    residence: K.residence ? residence(K, sp.piece, d, f) : null };
  if (tile) side.tile = tile;
  if (sp.stages) side.stages = { today: 'this picture: the piece as it stands today, the one the rows place', later: sp.stages.map(s => stageBlock(ctx, s)),
    note: 'each later picture is the same size and pivot as this one, so the game swaps its sprite (and its night overlay and its sidecar\u2019s lamps) in at that stage; nothing places it today' };
  if (sp.stageOf) side.stage = Object.assign(stageBlock(ctx, sp), { today: { sprite: sp.stageOf.name + '.png', sidecar: 'gameplay/' + sp.stageOf.name + '.gameplay.json' },
    note: 'a later stage\u2019s picture of the row(s) in ids, the same size and pivot as today\u2019s: no row places it today; the game swaps it in for today\u2019s at that stage' });
  return side; }
/* a residence (look rule: every one has a kitchen and a bathroom), as the Nine Mile Creek houses' sidecars give it */
function residence(K, piece, d, f) { const R = K.residence;
  return { door: d.door ? { at: [r3(d.door.e), r3(d.door.n), r3(d.door.z)], facing: d.door.facing, px: toPx(f, d.door.e, d.door.n, d.door.z) } : null, glowingWindows: R.windows, household: null,
    interior: { source: 'the piece’s kit, ' + G.script + ' (KINDS.' + piece + '.residence); no interior is drawn: the exterior sprite only', rooms: R.rooms, kitchen: !!R.kitchen, bathroom: !!R.bathroom }, interiorNote: R.note || null }; }
/* a tile sprite's own block: its run, how it joins, every place it is laid, and for a face how the game's tidal face meets it */
function tileBlock(sp, f, P) { const K = sp.options, places = []; let errPx = 0;
  for (const q of P.rows) if (q.tiles) for (const t of q.tiles) if (t.sp === sp) { places.push({ row: q.row.id, tile: t.k, at: t.at, z: t.z, lip: t.lip });
    if (t.lip && t.lip.length === 2) errPx = Math.max(errPx, Math.abs(((t.lip[1][1] - t.lip[0][1]) * SE + (t.lip[1][2] - t.lip[0][2]) * CE) * PPU / 2)); }
  const face = LAYER[sp.piece] === 'face';
  return { run: sp.run, role: face ? (K.L ? 'a face tile: hangs from the deck edge down to the bed' : 'a joint piece on the face') : 'a deck tile: the walking surface', lengthM: K.L || null, overlapM: K.L ? 0.04 : null,
    joins: K.L ? 'each tile reaches 0.04 m past its two ends into its neighbours and repeats its texture exactly once, so a run reads as one piece; no edge step' : null,
    bands: K.bands ? { neapHigh: K.bands[0], springHigh: K.bands[1], note: 'absolute heights: rockweed under the neap high, barnacle to the spring high, grey crib above' } : null,
    tide: face ? { cut: 'the game hides what the sea covers with its tidal face (TidalFaceWaterline), the lip being this tile’s deck edge: places[].lip, region metres and height', flatCutErrorPx: r3(errPx),
      note: 'the tidal face cuts on a flat line; this face runs off the grid, so a flat cut is right at the tile’s middle and off by up to flatCutErrorPx at its ends, unless the cut takes the lip’s slope' } : null,
    places }; }

// ---- metas (a single sprite, PPU 32, point, no compression: the Nine Mile Creek buildings' import, as nmc-shore-kit/bake.cjs) -------------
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
function drawAll(ctx, P, log) { return P.sprites.map(sp => { const d = draw(ctx, sp), f = finish(d); sp.f = f; if (log) log(sp, f); return { sp, d, f }; }); }

function bake(outDir, opts) { opts = opts || {}; const real = !!opts.real, ctx = H.load(G), P = plan(ctx), PINS = path.join(H.KIT, G.pins), t0 = Date.now(), files = {}, sidecars = {}, gdir = path.join(H.KIT, 'gameplay');
  fs.mkdirSync(outDir, { recursive: true }); if (real) { fs.mkdirSync(gdir, { recursive: true }); fs.mkdirSync(PINS, { recursive: true }); for (const f of fs.readdirSync(gdir)) if (f.startsWith(PREFIX) && f.endsWith('.gameplay.json')) fs.unlinkSync(path.join(gdir, f)); }
  const put = (name, w, h, rgba, pvx, pvy) => { const file = path.join(outDir, name + '.png'), bytes = H.png(w, h, rgba); fs.writeFileSync(file, bytes); files[name + '.png'] = { w, h, sha256: H.sha(bytes) }; if (real) fs.writeFileSync(file + '.meta', spriteMeta(readOr(file + '.meta'), name, w, h, pvx, pvy)); };
  const done = drawAll(ctx, P, (sp, f) => console.log('BAKED ' + sp.name + ' ' + f.w + 'x' + f.h + ' pivot ' + f.px + ',' + f.py + (f.night ? ' +night (' + f.lit + ' px)' : '') + '  x' + sp.places));
  for (const { sp, d, f } of done) { const pvx = f.px / f.w, pvy = (f.h - f.py) / f.h; put(sp.name, f.w, f.h, f.day, pvx, pvy); if (f.night) put(sp.name + '_night', f.w, f.h, f.night, pvx, pvy);
    const sc = sidecar(ctx, sp, d, f, P), text = JSON.stringify(sc, null, 1) + '\n'; sp.lightCount = sc.light.lights.length; sp.sort = sc.sort; sidecars[sp.name + '.gameplay.json'] = H.sha(Buffer.from(text, 'utf8')); if (real) fs.writeFileSync(path.join(gdir, sp.name + '.gameplay.json'), text); sp.f = f; }
  const today = { schema: G.schema,
    note: 'Every Rice Point key-scene row drawn by the ' + LIB + ' library (group ' + G.id + ': ' + G.what + ') as baked: one sprite per distinct picture, each row pointing at its sprite. Written by bake.cjs; do not edit by hand.',
    kit: { folder: 'docs/art/rigs/rice-point-kit', scripts: H.scriptHashes(G), recordReader: { path: 'nmc-shore-kit/lib/keyScene.cjs', sha256Lf: H.sha(H.lf(path.join(H.RIGS, 'nmc-shore-kit/lib/keyScene.cjs'))) },
      revisions: Object.assign({ NmcStores: ctx.NmcStores.revision, RptHarbour: ctx.RptHarbour.revision }, { [LIB]: ctx[LIB].revision }) },
    bake: { sky: BAKE_SKY, lit: 0, outline: false, edgeStep: EDGE_STEP, ppu: PPU, dir: DIR, facings: 1, turnDeg: [...new Set(P.sprites.map(sp => sp.rot))], importSizeCap: 4096,
      night: 'window glass only, in two or three warm steps; lamps, sign lighting and light pools are left to the game, which lights each lamp in a sidecar’s light.lights' },
    scenes: P.scenes.filter(s => P.rows.some(q => q.scene === s.id)).map(s => ({ id: s.id, file: s.file, sha256Lf: s.sha256Lf, placed: s.rec.placed, rows: s.rec.rows.length })),
    recordsRead: P.scenes.map(s => ({ id: s.id, file: s.file, sha256Lf: s.sha256Lf })),
    sprites: P.sprites.map(sp => ({ name: sp.name, piece: sp.piece, kit: sp.kit, file: sp.name + '.png', w: sp.f.w, h: sp.f.h, pivotPx: [sp.f.px, sp.f.py], night: sp.f.night ? sp.name + '_night.png' : null, sidecar: 'gameplay/' + sp.name + '.gameplay.json', rows: sp.ids.length, places: sp.places, opaque: sp.f.opaque,
      stage: sp.stageOf ? Object.assign({ of: sp.stageOf.name }, stageBlock(ctx, sp)) : undefined, stages: sp.stages ? sp.stages.map(s => s.name) : undefined })),
    rows: P.rows.map(({ row, scene, sp, run, tiles }) => tiles ? { id: row.id, scene, sprite: null, at: row.at, z: row.z, dir: row.dir, turnDeg: tiles[0].sp.rot, standsOn: row.standsOn || 'ground', layer: LAYER[row.piece],
      run, tiles: tiles.map(t => ({ k: t.k, sprite: t.sp.name, at: t.at, z: t.z, lip: t.lip })), nightLit: false } : { id: row.id, scene, sprite: sp.name, at: row.at, z: row.z, dir: row.dir, turnDeg: sp.rot, standsOn: row.standsOn || 'ground', sortY: row.hasSortY ? row.sortY : null,
      sortPivotYOffsetUnits: row.hasSortY ? r3((row.sortY - row.at[1]) * SE) : sp.sort.pivotYOffsetUnits, nightLit: !!sp.f.night }),
    notBakedHere: P.notBaked, files, sidecars };
  const tf = path.join(outDir, G.manifest); fs.writeFileSync(tf, JSON.stringify(today, null, 1) + '\n');
  // the pins, as plain tables beside this script: what a test reads without a JSON parser
  if (real) { const sh = (n) => (files[n] || {}).sha256 || '-';
    fs.writeFileSync(path.join(PINS, 'sprites.tsv'), ['sprite\tpiece\tw\th\tpivotX\tpivotY\tpngSha256\tnightSha256\tsidecarSha256\tlights\trows'].concat(P.sprites.map(sp => [sp.name, sp.piece, sp.f.w, sp.f.h, sp.f.px, sp.f.py, sh(sp.name + '.png'), sh(sp.name + '_night.png'), sidecars[sp.name + '.gameplay.json'], sp.lightCount, sp.ids.length].join('\t'))).join('\n') + '\n');
    fs.writeFileSync(path.join(PINS, 'rows.tsv'), ['id\tscene\tsprite'].concat(P.rows.map(({ row, scene, sp, tiles }) => [row.id, scene, tiles ? 'tiles:' + tiles.length : sp.name].join('\t')), P.notBaked.map(r => [r.id, r.scene, '-'].join('\t'))).join('\n') + '\n');
    if (P.rows.some(q => q.tiles)) fs.writeFileSync(path.join(PINS, 'tiles.tsv'), ['id\ttile\tsprite\tx\ty\tz'].concat(P.rows.filter(q => q.tiles).flatMap(q => q.tiles.map(t => [q.row.id, t.k, t.sp.name, t.at[0], t.at[1], t.z].join('\t')))).join('\n') + '\n');
    fs.writeFileSync(path.join(PINS, 'scripts.tsv'), ['path\tsha256Lf'].concat(H.scriptHashes(G).map(s => s.path + '\t' + s.sha256Lf), ['nmc-shore-kit/lib/keyScene.cjs\t' + today.kit.recordReader.sha256Lf], P.scenes.map(s => s.file + '\t' + s.sha256Lf)).join('\n') + '\n'); }
  if (real) { fs.writeFileSync(tf + '.meta', textMeta(readOr(tf + '.meta'))); const parent = path.dirname(outDir); fs.writeFileSync(parent + '.meta', folderMeta(readOr(parent + '.meta'))); fs.writeFileSync(outDir + '.meta', folderMeta(readOr(outDir + '.meta')));
    for (const f of fs.readdirSync(outDir)) if (f.endsWith('.png') && !files[f]) { fs.unlinkSync(path.join(outDir, f)); if (fs.existsSync(path.join(outDir, f + '.meta'))) fs.unlinkSync(path.join(outDir, f + '.meta')); console.log('REMOVED ' + f + ' (no row draws it)'); } }
  console.log('DONE ' + P.sprites.length + ' sprites for ' + P.rows.length + ' rows, ' + placements(P).length + ' places (' + P.notBaked.length + ' rows of the same scenes drawn elsewhere) in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s' + (real ? '' : ' (a scratch out dir: no metas, no sidecars)'));
  return today;
}

if (require.main === module) { const a = GR.fromArgs(process.argv), arg = a.rest[0]; use(a.G.id); bake(path.resolve(arg || path.join(H.ROOT, ART)), { real: !arg }); }
module.exports = { get ART() { return ART; }, get PREFIX() { return PREFIX; }, get G() { return G; }, use, DATA, SCENES, BAKE_SKY, PPU, EDGE_STEP, MIN_SHAPE, OLD_KEYLINES, LAYER, plan, placements, draw, finish, drawAll, sidecar, colliders, southChain, turnPt, bake, recordPath, toPx, kindOf, LAMP_KINDS };
