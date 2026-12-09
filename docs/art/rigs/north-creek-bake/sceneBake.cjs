'use strict';
/* sceneBake.cjs: bakes one Nine Mile Creek key scene's pieces to sprites. Node 18+, built-ins only. No Unity, no browser.
   The north creek (bake.cjs here) and the campground (campground/bake.cjs) both run it.
     plan(cfg)    reads the scene's record and returns one job per distinct picture: (piece kind, facing, rig options)
     bake(cfg)    renders every job under the bake sky every Nine Mile Creek sheet uses, and writes into cfg.out:
                    <Sprite>.png          the piece by day, lights off (the game's own day and night tint it)
                    <Sprite>_glow.png     only where the piece has window glass: that glass lit warm in three flat steps and
                                          nothing else; same size and pivot, to be shown over the sprite from dusk. Lamps, sign
                                          light and fire are not painted: their places are in the manifest (sprites[].lamps)
                    <Scene>.sprites.json  the manifest: kit files and the record by sha256, each sprite's size, pivot and pixel
                                          hash, and each piece id's sprite, ground point and sort line
                  and one <kind>.gameplay.json a kind into cfg.gameplay (collider, foot, sort, walk, lights, anchors)
   A sprite's pivot is the projection of the piece's origin on its ground. A .meta is written once (fresh GUID and sprite ids);
   a re-bake moves only its rect and pivot, so references survive. Pieces the scene takes from kits baked elsewhere (the dory,
   the trucks) are listed in the manifest under notBakedHere with the reason.                                                    */
const fs = require('fs'), path = require('path');
const L = require('./bakeLib.cjs');
const SE = Math.sin(40 * Math.PI / 180), PPU = 32, r3 = (v) => +(+v).toFixed(3);

/* which rig draws a record row, by the family its Kit names (the token before the first space, dot, comma or bracket) */
const family = (kit) => kit.split(/[ .,(]/)[0];
const NIGHT = (ctx) => ctx.WeatherSky.at(L.NIGHT_SKY), DAY = (ctx) => ctx.WeatherSky.at(L.BAKE_SKY);
const DRIVERS = {
  NmcSetPieces: { files: ['nmc-set-pieces-kit/nmcSetPieces.js'],
    opts: (p) => { const o = Object.assign({}, p.opts); delete o.words; return o; },          // words are bound in the game, blank in pictures
    render: (ctx, p, o, mode) => ctx.NmcSetPieces.render(p.piece, p.dir, Object.assign({ outline: false }, o, mode === 'day' ? { sky: DAY(ctx), lit: o.lit ? 1 : 0 } : { sky: NIGHT(ctx), lit: mode === 'on' ? 1 : 0 })),
    glass: (ctx, p, o, r) => emMask(r.frame, WINDOW, GLAZING),
    lamps: (ctx, p, o, r, cfg) => { if ((cfg.stringKinds || {})[p.piece]) return []; const k = (cfg.lampKinds || {})[p.piece] || PORCH_LAMP; return emLamps(r.frame).map(l => Object.assign(l, { kind: k.kind, colour: k.colour, reach: k.reach })); },
    /* a string of bulbs: its two ends are the outermost bulbs on the picture; the game draws the bulbs between them */
    strings: (ctx, p, o, r, cfg) => { const k = (cfg.stringKinds || {})[p.piece]; if (!k) return []; const b = emLamps(r.frame).sort((u, v) => u.x - v.x || u.y - v.y); if (b.length < 2) return [];
      const A = b[0], Z = b[b.length - 1]; return [{ id: 'string', from: A.p, to: Z.p, a: [A.x, A.y], b: [Z.x, Z.y], bulbs: k.bulbs, colours: k.colours, kind: k.kind }]; },
    gameplay: (ctx, p, o) => { const g = ctx.NmcSetPieces.gameplay(p.piece, o), b = g.bounds; return { source: 'nmc-set-pieces-kit/gameplay/' + p.piece + '.gameplay.json (the kit’s own sidecar)', foot: [b.x[0], b.x[1], b.y[0], b.y[1]], walk: g.walk, layer: g.layer, colliders: g.colliders }; } },
  NmcStores: { files: [],
    render: (ctx, p, o, mode) => ctx.NmcStores.render(p.piece, p.dir, Object.assign({}, o, mode === 'day' ? { sky: DAY(ctx), need: 0 } : { sky: NIGHT(ctx), need: mode === 'on' ? 1 : 0 })),
    glass: (ctx, p, o, r) => emMask(r.fr, WINDOW, GLAZING), lamps: (ctx, p, o, r, cfg) => ((g) => (g.lights || []).concat(g.lanterns || []))(cfg.gameplayOf(ctx, p, o)).map(l => { const q = proj(r.fr.C, l.at); return { p: l.at.map(r3), x: q[0], y: q[1], kind: l.kind, colour: l.colour, reach: l.reachM }; }),
    strings: (ctx, p, o, r, cfg) => (cfg.gameplayOf(ctx, p, o).strings || []).map(t => { const a = proj(r.fr.C, t.from), b = proj(r.fr.C, t.to); return { id: t.id, from: t.from, to: t.to, a, b, bulbs: t.bulbs, colours: t.colours, kind: t.kind }; }),
    gameplay: (ctx, p, o, cfg) => cfg.gameplayOf(ctx, p, o) },
  CamperIso: { files: ['camper-iso-kit/camperIsoRig.js'], extra: ['camper-iso-kit/camperIsoRig.js'],
    render: (ctx, p, o, mode) => { const C = ctx.CamperIso, r = C.render(p.dir, Object.assign({}, o, { night: false, outline: false, flat: true })); return { w: C.W, h: C.H, px: C.pivot.x, py: C.pivot.y, rgba: new Uint8Array(r.data || r) }; },
    glass: (ctx, p, o) => ctx.CamperIso.glassMask(p.dir, o), lamps: (ctx, p, o) => ctx.CamperIso.lamps(p.dir, o).map(l => ({ p: l.p.map(r3), x: l.x, y: l.y, kind: PORCH_LAMP.kind, colour: PORCH_LAMP.colour, reach: PORCH_LAMP.reach })),
    gameplay: (ctx, p, o) => { const d = ctx.CamperIso.dims(o); return { source: 'docs/art/rigs/gameplay/dwellings/camperIsoRig.' + o.variant + '.gameplay.json (the kit’s own sidecar)', dims: d }; } },
};
const driverOf = (cfg, p) => { const f = family(p.kit); if (DRIVERS[f]) return f; if ((cfg.storesFamilies || []).includes(f)) return 'NmcStores'; return null; };

function plan(cfg) { const pieces = L.scenePieces(cfg.record), jobs = new Map(), rows = [], skipped = [];
  for (const p of pieces) { const dk = driverOf(cfg, p); if (!dk) { skipped.push({ id: p.id, kit: p.kit, piece: p.piece, why: (cfg.notBakedHere || {})[family(p.kit)] || 'no rig for this kit in the bake' }); continue; }
    const D = DRIVERS[dk], o = D.opts ? D.opts(p) : Object.assign({}, p.opts), key = p.piece + '|' + p.dir + '|' + JSON.stringify(Object.keys(o).sort().map(k => [k, o[k]]));
    if (!jobs.has(key)) jobs.set(key, { key, driver: dk, piece: p.piece, dir: p.dir, opts: o, kit: p.kit, sprite: cfg.prefix + '_' + p.piece + '_d' + p.dir + '_' + L.optKey(o), ids: [], sample: p });
    jobs.get(key).ids.push(p.id); rows.push({ p, key }); }
  return { pieces, jobs: [...jobs.values()], rows, skipped }; }

/* crop to the ink (keeping the pivot's column and row inside is not needed: the pivot may sit off the picture) */
function crop(r) { let x0 = r.w, y0 = r.h, x1 = -1, y1 = -1; for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) if (r.rgba[(y * r.w + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  if (x1 < 0) throw new Error('an empty picture'); const w = x1 - x0 + 1, h = y1 - y0 + 1, out = new Uint8Array(w * h * 4);
  for (let y = 0; y < h; y++) out.set(r.rgba.subarray(((y + y0) * r.w + x0) * 4, ((y + y0) * r.w + x0 + w) * 4), y * w * 4);
  return { w, h, rgba: out, px: r.px - x0, py: r.py - y0, x0, y0 }; }
function cropTo(r, c) { const out = new Uint8Array(c.w * c.h * 4); for (let y = 0; y < c.h; y++) out.set(r.rgba.subarray(((y + c.y0) * r.w + c.x0) * 4, ((y + c.y0) * r.w + c.x0 + c.w) * 4), y * c.w * 4); return out; }

/* ---- the look rules, applied to every picture this bake writes ---------------------------------------------------------------------------
   FLAT TONES: no pixel stands alone. A pixel with no 4-neighbour of its own colour takes the commonest colour round it, so texture is
   flat shapes two pixels or larger and a shadow band's edge is a clean step. Passes repeat until nothing moves (FLAT_PASSES at most). */
const FLAT_PASSES = 6;
function flatten(rgba, w, h, only) { const key = (i) => rgba[i * 4 + 3] ? (rgba[i * 4] << 16 | rgba[i * 4 + 1] << 8 | rgba[i * 4 + 2]) : -1, N4 = [[1, 0], [-1, 0], [0, 1], [0, -1]], N8 = N4.concat([[1, 1], [-1, 1], [1, -1], [-1, -1]]);
  for (let pass = 0; pass < FLAT_PASSES; pass++) { const src = new Int32Array(w * h); for (let i = 0; i < w * h; i++) src[i] = key(i); let moved = 0;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = y * w + x, c = src[i]; if (c < 0 || (only && !only[i])) continue; let same = 0;
      for (const [dx, dy] of N4) { const X = x + dx, Y = y + dy; if (X >= 0 && Y >= 0 && X < w && Y < h && src[Y * w + X] === c) same++; } if (same) continue;
      const seen = new Map(); let best = -1, bn = 0; for (const [dx, dy] of N8) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const j = Y * w + X, d = src[j]; if (d < 0 || (only && !only[j])) continue;
        const n = (seen.get(d) || 0) + (dx && dy ? 1 : 2); seen.set(d, n); if (n > bn || (n === bn && d < best)) { bn = n; best = d; } }
      if (best < 0) continue; rgba[i * 4] = best >> 16; rgba[i * 4 + 1] = (best >> 8) & 255; rgba[i * 4 + 2] = best & 255; moved++; }
    if (!moved) break; }
  return rgba; }
/* NIGHT: the glow picture is warm window glass in three flat steps and nothing else. Lamps, sign light, fire and pools of light on the
   ground are not painted: each lamp's place is recorded on its sprite (lamps) and the game hangs a light there. */
const WINDOW = (name) => /^win:/.test(name) && name !== 'win:lamp', LAMP = (name) => name === 'lamp' || name === 'win:lamp';
const GLOW_STEPS = ['#c98a3c', '#eab65c', '#ffe3a0'].map(L.hexRgb), NIGHT_TINT = [0.36, 0.42, 0.62], PORCH_LAMP = { kind: 'incandescent', colour: '#ffcf86', reach: 3.2 }, LAMP_REACH = 4, LAMP_MERGE_M = 0.6;
const proj = (C, p) => [(p[0] * C.ct - p[1] * C.st) * C.S + C.ox, -((p[0] * C.st + p[1] * C.ct) * C.se + p[2] * C.ce) * C.S + C.oy];
const GLAZING = /^(win|door|show)\./;      // the tags of window and door glass; a lantern's glass and a lit tent are not windows
function emMask(fr, test, tagged) { const gb = fr.gb, EM = fr.mdl.EM, TG = fr.mdl.TAGS, N = fr.W * fr.H, m = new Uint8Array(N); for (let i = 0; i < N; i++) { const e = gb.em[i]; if (e && gb.a[i] && test(EM[e]) && (!tagged || tagged.test(TG[gb.tg[i]] || ''))) m[i] = 1; } return m; }
/* a set piece's lamps: each patch of lamp glass on the picture, its middle on the picture and in the piece's own metres */
function emLamps(fr) { const m = emMask(fr, LAMP), W = fr.W, H = fr.H, gb = fr.gb, out = [], seen = new Uint8Array(W * H);
  for (let i0 = 0; i0 < W * H; i0++) { if (!m[i0] || seen[i0]) continue; const st = [i0]; seen[i0] = 1; let n = 0, sx = 0, sy = 0, X = 0, Y = 0, Z = 0;
    while (st.length) { const i = st.pop(), x = i % W, y = (i - x) / W; n++; sx += x + 0.5; sy += y + 0.5; X += gb.X[i]; Y += gb.Y[i]; Z += gb.Z[i];
      for (let dy = -2; dy <= 2; dy++) for (let dx = -2; dx <= 2; dx++) { const a = x + dx, b = y + dy; if (a < 0 || b < 0 || a >= W || b >= H) continue; const j = b * W + a; if (m[j] && !seen[j]) { seen[j] = 1; st.push(j); } } }
    const q = { n, P: [X / n, Y / n, Z / n], x: sx / n, y: sy / n }, near = out.find(o => Math.hypot(o.P[0] - q.P[0], o.P[1] - q.P[1], o.P[2] - q.P[2]) < LAMP_MERGE_M);
    if (near) { const t = near.n + n; near.P = near.P.map((v, k) => (v * near.n + q.P[k] * n) / t); near.x = (near.x * near.n + q.x * n) / t; near.y = (near.y * near.n + q.y * n) / t; near.n = t; } else out.push(q); }
  return out.map(q => ({ p: q.P.map(r3), x: q.x, y: q.y, colour: PORCH_LAMP.colour, reach: LAMP_REACH })); }
function glowOf(day, mask) { const w = day.w, h = day.h, g = new Uint8Array(w * h * 4), lum = (i) => 0.299 * day.rgba[i * 4] + 0.587 * day.rgba[i * 4 + 1] + 0.114 * day.rgba[i * 4 + 2]; let lo = 1e9, hi = -1e9, n = 0;
  for (let i = 0; i < w * h; i++) if (mask[i] && day.rgba[i * 4 + 3]) { const v = lum(i); if (v < lo) lo = v; if (v > hi) hi = v; n++; } if (!n) return { g, n };
  for (let i = 0; i < w * h; i++) if (mask[i] && day.rgba[i * 4 + 3]) { const k = hi - lo < 1 ? 1 : Math.min(2, Math.floor((lum(i) - lo) / (hi - lo) * 3)), c = GLOW_STEPS[k]; g[i * 4] = c[0]; g[i * 4 + 1] = c[1]; g[i * 4 + 2] = c[2]; g[i * 4 + 3] = 255; }
  flatten(g, w, h); return { g, n }; }
/* one job's pictures: the day sprite, the glow (lit window glass) or null, the lamps, and a night preview for the review sheet */
/* a sprite another kit draws (cfg.drawnElsewhere[sprite]: { by, day, glow, glowTones }): the rig still renders the piece, for its frame,
   lamps and sidecar, but the pictures are read from the other kit's committed files, which must have the rig's crop size and pivot */
function elsewhere(cfg, job, c) { const de = (cfg.drawnElsewhere || {})[job.sprite]; if (!de) return null; const im = L.readPng(fs.readFileSync(de.day));
  if (im.w !== c.w || im.h !== c.h || de.pivotPx[0] !== c.px || de.pivotPx[1] !== c.py) throw new Error(job.sprite + ': ' + de.by + ' draws it ' + im.w + 'x' + im.h + ' pivot ' + de.pivotPx + ', the rig crops ' + c.w + 'x' + c.h + ' pivot ' + [c.px, c.py]);
  let glow = null, n = 0; if (de.glow) { const g = L.readPng(fs.readFileSync(de.glow)); if (g.w !== c.w || g.h !== c.h) throw new Error(job.sprite + ': its glow is not its size'); glow = g.rgba; for (let i = 3; i < glow.length; i += 4) if (glow[i]) n++; }
  return { de, rgba: im.rgba, glow, n }; }
function draw(ctx, cfg, job) { const D = DRIVERS[job.driver], p = job.sample, day = D.render(ctx, p, job.opts, 'day'); flatten(day.rgba, day.w, day.h); const c = crop(day);
  const mask = D.glass ? D.glass(ctx, p, job.opts, day) : null, X = elsewhere(cfg, job, c); let G = mask && !X ? glowOf(day, mask) : { n: 0 }, glow = G.n >= (cfg.minGlowPx || 4) ? cropTo({ w: day.w, h: day.h, rgba: G.g }, c) : null;
  if (X) { c.rgba = X.rgba; glow = X.glow; G = { n: X.n }; }
  const lamps = (D.lamps ? D.lamps(ctx, p, job.opts, day, cfg) : []).map(l => ({ at: l.p, px: [r3(l.x - c.x0), r3(l.y - c.y0)], kind: l.kind, colour: l.colour, reach: l.reach }));
  const strings = (D.strings ? D.strings(ctx, p, job.opts, day, cfg) : []).map(t => ({ id: t.id, from: t.from, to: t.to, fromPx: [r3(t.a[0] - c.x0), r3(t.a[1] - c.y0)], toPx: [r3(t.b[0] - c.x0), r3(t.b[1] - c.y0)], bulbs: t.bulbs, colours: t.colours, kind: t.kind }));
  const night = new Uint8Array(c.rgba.length); for (let i = 0; i < c.w * c.h; i++) { const k = i * 4; if (!c.rgba[k + 3]) continue; const lit = glow && glow[k + 3];
    for (let q = 0; q < 3; q++) night[k + q] = lit ? glow[k + q] : Math.round(c.rgba[k + q] * NIGHT_TINT[q]); night[k + 3] = 255; }
  return { c, glow, lit: glow ? G.n : 0, lamps, strings, night, drawnBy: X ? X.de.by : null }; }

function bake(cfg, o) { o = o || {}; const ctx = L.load(cfg.files), P = plan(cfg), t0 = Date.now(), write = o.write !== false, metas = write && !o.noMetas;
  if (write) fs.mkdirSync(cfg.out, { recursive: true });
  const sprites = [], byKey = new Map(), byPixels = new Map(), gp = {};
  for (const job of P.jobs) { const d = draw(ctx, cfg, job), sha = L.sha(Buffer.concat([Buffer.from(d.c.w + 'x' + d.c.h + ':' + d.c.px + ',' + d.c.py + ':'), Buffer.from(d.c.rgba.buffer, d.c.rgba.byteOffset, d.c.rgba.byteLength)]));
    const same = byPixels.get(job.piece + '|' + sha); if (same) { same.ids.push(...job.ids); byKey.set(job.key, same); continue; }            // two option sets, one picture
    const s = { sprite: job.sprite, file: job.sprite + '.png', kit: job.kit, piece: job.piece, dir: job.dir, options: job.opts, w: d.c.w, h: d.c.h, pivotPx: [d.c.px, d.c.py], pivot: [+(d.c.px / d.c.w).toFixed(6), +((d.c.h - d.c.py) / d.c.h).toFixed(6)],
      rgbaSha256: L.sha(Buffer.from(d.c.rgba.buffer, d.c.rgba.byteOffset, d.c.rgba.byteLength)), glow: d.glow ? job.sprite + '_glow.png' : null, glowPixels: d.glow ? d.lit : 0,
      glowRgbaSha256: d.glow ? L.sha(Buffer.from(d.glow.buffer)) : null, era: cfg.eraOf ? cfg.eraOf(job.sample, job.opts) : null, lamps: d.lamps, strings: d.strings, ids: job.ids.slice() };
    if (d.drawnBy) s.drawnBy = d.drawnBy;                                       // its pictures and .metas are the other kit's to write
    Object.defineProperty(s, 'px', { value: d, enumerable: false }); sprites.push(s); byPixels.set(job.piece + '|' + sha, s); byKey.set(job.key, s);
    if (write && (!d.drawnBy || o.noMetas)) { const f = path.join(cfg.out, s.file); fs.writeFileSync(f, L.png(s.w, s.h, d.c.rgba)); if (metas) fs.writeFileSync(f + '.meta', L.spriteMeta(L.readOr(f + '.meta'), s.sprite, s.w, s.h, s.pivot[0], s.pivot[1]));
      if (d.glow) { const g = path.join(cfg.out, s.glow); fs.writeFileSync(g, L.png(s.w, s.h, d.glow)); if (metas) fs.writeFileSync(g + '.meta', L.spriteMeta(L.readOr(g + '.meta'), s.sprite + '_glow', s.w, s.h, s.pivot[0], s.pivot[1])); } }
    const D = DRIVERS[job.driver], g = D.gameplay(ctx, job.sample, job.opts, cfg); (gp[job.piece] = gp[job.piece] || []).push(Object.assign({ sprite: s.sprite, dir: job.dir, options: job.opts }, s.era ? { era: s.era } : {}, g)); }
  /* the placements: each piece id, its sprite, where its origin stands and the line it sorts on */
  const placements = P.rows.map(({ p, key }) => { const s = byKey.get(key); return { id: p.id, kind: p.kind, piece: p.piece, sprite: s.sprite, at: p.at, z: p.z, dir: p.dir, standsOn: p.standsOn, sortY: p.hasSortY ? p.sortY : null, owner: p.owner }; });
  const manifest = { schema: 'hidden-harbours/nmc-key-scene-sprites@1', scene: cfg.scene, note: cfg.note,
    record: { file: path.relative(L.ROOT, cfg.record).replace(/\\/g, '/'), sha256Lf: L.shaLf(cfg.record), pieces: P.pieces.length },
    kit: { scripts: ctx.__files.map(f => ({ path: 'docs/art/rigs/' + f, sha256Lf: L.shaLf(path.join(L.RIGS, f)) })) },
    bake: { sky: L.BAKE_SKY, nightSky: L.NIGHT_SKY, ppu: PPU, camera: 'orthographic, 40 degrees, looking north; 1 m north draws sin 40 = ' + r3(SE) + ' units up the screen', outline: false, tones: 'flat: no pixel stands alone', glow: 'warm window glass in three flat steps and nothing else; lamps are positions (sprites[].lamps: at in the piece’s metres, px on the sprite from its top left, a kind and a colour), not paint; a string of bulbs is two ends, a bulb count and a repeating colour list (sprites[].strings), drawn by the game',
      frame: 'a sprite’s pivot is its piece’s origin on the ground; it stands at the record’s At, raised by Z through the game’s height source' },
    folder: path.relative(L.ROOT, cfg.out).replace(/\\/g, '/'), sprites, placements, notBakedHere: P.skipped };
  if (write) { const mf = path.join(cfg.out, cfg.manifest); fs.writeFileSync(mf, JSON.stringify(manifest, null, 1) + '\n'); if (metas) { fs.writeFileSync(mf + '.meta', L.textMeta(L.readOr(mf + '.meta'))); const fm = cfg.out.replace(/[\\/]$/, '') + '.meta'; fs.writeFileSync(fm, L.folderMeta(L.readOr(fm))); }
    if (cfg.gameplay && !o.noMetas) { fs.mkdirSync(cfg.gameplay, { recursive: true });
      for (const k of Object.keys(gp)) { const first = P.jobs.find(j => j.piece === k); if (first.driver !== 'NmcStores') continue;
        fs.writeFileSync(path.join(cfg.gameplay, k + '.gameplay.json'), JSON.stringify({ schema: 'hidden-harbours/nmc-key-scene-piece@1', generatedBy: cfg.generatedBy, kind: k, scene: cfg.scene, units: 'plan metres about the piece’s origin, e east, n north, z up, in its own unturned frame (dir 4, the show face south)', variants: gp[k] }, null, 1) + '\n'); } } }
  if (!o.quiet) console.log((write ? 'WROTE ' : 'PLANNED ') + sprites.length + ' sprites (' + sprites.filter(s => s.glow).length + ' with a glow) for ' + placements.length + ' pieces, ' + P.skipped.length + ' rows from kits baked elsewhere, in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s');
  return { ctx, manifest, sprites, gameplay: gp, plan: P }; }

/* what light a building of each era may carry: old buildings keep warm old light, only contemporary ones take LED, halide and neon */
const ERA_LIGHT = { rustic: ['incandescent', 'sodium', 'fire'], mid: ['incandescent', 'sodium', 'fluorescent', 'fire'], contemporary: ['incandescent', 'sodium', 'fluorescent', 'led', 'metal halide', 'neon', 'marker', 'fire'] };
const LAMP_KINDS = ['sodium', 'metal halide', 'led', 'fluorescent', 'incandescent', 'neon', 'marker', 'fire'];      // 'fire' is a flame, not a fitting
module.exports = { plan, bake, draw, crop, flatten, GLOW_STEPS, LAMP_KINDS, ERA_LIGHT, DRIVERS, family, SE, PPU };
