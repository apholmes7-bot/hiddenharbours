'use strict';
/* sceneBake.cjs: bakes one Nine Mile Creek key scene's pieces to sprites. Node 18+, built-ins only. No Unity, no browser.
   The north creek (bake.cjs here) and the campground (campground/bake.cjs) both run it.
     plan(cfg)    reads the scene's record and returns one job per distinct picture: (piece kind, facing, rig options)
     bake(cfg)    renders every job under the bake sky every Nine Mile Creek sheet uses, and writes into cfg.out:
                    <Sprite>.png          the piece by day, lights off (the game's own day and night tint it)
                    <Sprite>_glow.png     only where the piece has lights: the pixels its lit windows, lanterns and fire change,
                                          as they look at night; same size and pivot, to be shown over the sprite from dusk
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
    gameplay: (ctx, p, o) => { const g = ctx.NmcSetPieces.gameplay(p.piece, o), b = g.bounds; return { source: 'nmc-set-pieces-kit/gameplay/' + p.piece + '.gameplay.json (the kit’s own sidecar)', foot: [b.x[0], b.x[1], b.y[0], b.y[1]], walk: g.walk, layer: g.layer, colliders: g.colliders }; } },
  NmcStores: { files: [],
    render: (ctx, p, o, mode) => ctx.NmcStores.render(p.piece, p.dir, Object.assign({}, o, mode === 'day' ? { sky: DAY(ctx), need: 0 } : { sky: NIGHT(ctx), need: mode === 'on' ? 1 : 0 })),
    gameplay: (ctx, p, o, cfg) => cfg.gameplayOf(ctx, p, o) },
  CamperIso: { files: ['camper-iso-kit/camperIsoRig.js'], extra: ['camper-iso-kit/camperIsoRig.js'],
    render: (ctx, p, o, mode) => { const C = ctx.CamperIso, r = C.render(p.dir, Object.assign({}, o, { night: mode !== 'day', outline: false })); return mode === 'off' ? null : { w: C.W, h: C.H, px: C.pivot.x, py: C.pivot.y, rgba: r.data || r }; },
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

/* one job's pictures: the day sprite, and the glow (what the lights change at night) or null */
function draw(ctx, cfg, job) { const D = DRIVERS[job.driver], p = job.sample, day = D.render(ctx, p, job.opts, 'day'), c = crop(day);
  const on = D.render(ctx, p, job.opts, 'on'), off = D.render(ctx, p, job.opts, 'off'); let glow = null, lit = 0;
  if (on && off && on.w === day.w && on.h === day.h) { const a = cropTo(on, c), b = cropTo(off, c); glow = new Uint8Array(c.w * c.h * 4);
    for (let i = 0; i < c.w * c.h; i++) { const k = i * 4; if (!a[k + 3]) continue; if (a[k] !== b[k] || a[k + 1] !== b[k + 1] || a[k + 2] !== b[k + 2]) { glow[k] = a[k]; glow[k + 1] = a[k + 1]; glow[k + 2] = a[k + 2]; glow[k + 3] = 255; lit++; } } }
  return { c, glow: lit >= (cfg.minGlowPx || 4) ? glow : null, lit, night: on ? cropTo(on, c) : null }; }

function bake(cfg, o) { o = o || {}; const ctx = L.load(cfg.files), P = plan(cfg), t0 = Date.now(), write = o.write !== false, metas = write && !o.noMetas;
  if (write) fs.mkdirSync(cfg.out, { recursive: true });
  const sprites = [], byKey = new Map(), byPixels = new Map(), gp = {};
  for (const job of P.jobs) { const d = draw(ctx, cfg, job), sha = L.sha(Buffer.concat([Buffer.from(d.c.w + 'x' + d.c.h + ':' + d.c.px + ',' + d.c.py + ':'), Buffer.from(d.c.rgba.buffer, d.c.rgba.byteOffset, d.c.rgba.byteLength)]));
    const same = byPixels.get(job.piece + '|' + sha); if (same) { same.ids.push(...job.ids); byKey.set(job.key, same); continue; }            // two option sets, one picture
    const s = { sprite: job.sprite, file: job.sprite + '.png', kit: job.kit, piece: job.piece, dir: job.dir, options: job.opts, w: d.c.w, h: d.c.h, pivotPx: [d.c.px, d.c.py], pivot: [+(d.c.px / d.c.w).toFixed(6), +((d.c.h - d.c.py) / d.c.h).toFixed(6)],
      rgbaSha256: L.sha(Buffer.from(d.c.rgba.buffer, d.c.rgba.byteOffset, d.c.rgba.byteLength)), glow: d.glow ? job.sprite + '_glow.png' : null, glowPixels: d.glow ? d.lit : 0,
      glowRgbaSha256: d.glow ? L.sha(Buffer.from(d.glow.buffer)) : null, ids: job.ids.slice() };
    Object.defineProperty(s, 'px', { value: d, enumerable: false }); sprites.push(s); byPixels.set(job.piece + '|' + sha, s); byKey.set(job.key, s);
    if (write) { const f = path.join(cfg.out, s.file); fs.writeFileSync(f, L.png(s.w, s.h, d.c.rgba)); if (metas) fs.writeFileSync(f + '.meta', L.spriteMeta(L.readOr(f + '.meta'), s.sprite, s.w, s.h, s.pivot[0], s.pivot[1]));
      if (d.glow) { const g = path.join(cfg.out, s.glow); fs.writeFileSync(g, L.png(s.w, s.h, d.glow)); if (metas) fs.writeFileSync(g + '.meta', L.spriteMeta(L.readOr(g + '.meta'), s.sprite + '_glow', s.w, s.h, s.pivot[0], s.pivot[1])); } }
    const D = DRIVERS[job.driver], g = D.gameplay(ctx, job.sample, job.opts, cfg); (gp[job.piece] = gp[job.piece] || []).push(Object.assign({ sprite: s.sprite, dir: job.dir, options: job.opts }, g)); }
  /* the placements: each piece id, its sprite, where its origin stands and the line it sorts on */
  const placements = P.rows.map(({ p, key }) => { const s = byKey.get(key); return { id: p.id, kind: p.kind, piece: p.piece, sprite: s.sprite, at: p.at, z: p.z, dir: p.dir, standsOn: p.standsOn, sortY: p.hasSortY ? p.sortY : null, owner: p.owner }; });
  const manifest = { schema: 'hidden-harbours/nmc-key-scene-sprites@1', scene: cfg.scene, note: cfg.note,
    record: { file: path.relative(L.ROOT, cfg.record).replace(/\\/g, '/'), sha256Lf: L.shaLf(cfg.record), pieces: P.pieces.length },
    kit: { scripts: ctx.__files.map(f => ({ path: 'docs/art/rigs/' + f, sha256Lf: L.shaLf(path.join(L.RIGS, f)) })) },
    bake: { sky: L.BAKE_SKY, nightSky: L.NIGHT_SKY, ppu: PPU, camera: 'orthographic, 40 degrees, looking north; 1 m north draws sin 40 = ' + r3(SE) + ' units up the screen', outline: false,
      frame: 'a sprite’s pivot is its piece’s origin on the ground; it stands at the record’s At, raised by Z through the game’s height source' },
    folder: path.relative(L.ROOT, cfg.out).replace(/\\/g, '/'), sprites, placements, notBakedHere: P.skipped };
  if (write) { const mf = path.join(cfg.out, cfg.manifest); fs.writeFileSync(mf, JSON.stringify(manifest, null, 1) + '\n'); if (metas) { fs.writeFileSync(mf + '.meta', L.textMeta(L.readOr(mf + '.meta'))); const fm = cfg.out.replace(/[\\/]$/, '') + '.meta'; fs.writeFileSync(fm, L.folderMeta(L.readOr(fm))); }
    if (cfg.gameplay && !o.noMetas) { fs.mkdirSync(cfg.gameplay, { recursive: true });
      for (const k of Object.keys(gp)) { const first = P.jobs.find(j => j.piece === k); if (first.driver !== 'NmcStores') continue;
        fs.writeFileSync(path.join(cfg.gameplay, k + '.gameplay.json'), JSON.stringify({ schema: 'hidden-harbours/nmc-key-scene-piece@1', generatedBy: cfg.generatedBy, kind: k, scene: cfg.scene, units: 'plan metres about the piece’s origin, e east, n north, z up, in its own unturned frame (dir 4, the show face south)', variants: gp[k] }, null, 1) + '\n'); } } }
  if (!o.quiet) console.log((write ? 'WROTE ' : 'PLANNED ') + sprites.length + ' sprites (' + sprites.filter(s => s.glow).length + ' with a glow) for ' + placements.length + ' pieces, ' + P.skipped.length + ' rows from kits baked elsewhere, in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s');
  return { ctx, manifest, sprites, gameplay: gp, plan: P }; }

module.exports = { plan, bake, draw, crop, DRIVERS, family, SE, PPU };
