'use strict';
/* sceneCheck.cjs: checks one baked key scene against its rigs, its record and the look rules. Node 18+, built-ins only.
   One PASS or FAIL line a check, then one RESULT line; the process exits 1 on any FAIL.
   It re-renders every picture and compares it, pixel for pixel, with the committed PNG, so a rig edit without a re-bake fails. */
const fs = require('fs'), path = require('path');
const L = require('./bakeLib.cjs'), SB = require('./sceneBake.cjs');
const OLD_OUTLINE = '#1a1c22';              // the retired keyline's colour (ADR 0031)
const LONE_SHARE = 0.001;      // one pixel in a thousand may stand alone (a lone pixel on a one-pixel line end has no neighbour to join)
const RING_SHARE = 0.5, RING_LUMA = 48;     // a ring: one colour this dark on more than half of a silhouette's edge
const MAX_SIDE = 2048;                      // the sprite .meta's maxTextureSize: a larger picture would be scaled on import (a mixel)
const luma = (r, g, b) => 0.2126 * r + 0.7152 * g + 0.0722 * b;

/* the silhouette's edge: opaque pixels with a clear 4-neighbour, or on the picture's border. Returns colour -> count. */
function edgeColours(w, h, a) { const m = new Map(); let n = 0; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4; if (!a[i + 3]) continue;
  const clear = x === 0 || y === 0 || x === w - 1 || y === h - 1 || !a[i - 4 + 3] || !a[i + 4 + 3] || !a[i - w * 4 + 3] || !a[i + w * 4 + 3]; if (!clear) continue;
  const k = (a[i] << 16) | (a[i + 1] << 8) | a[i + 2]; m.set(k, (m.get(k) || 0) + 1); n++; } return { m, n }; }
const hexOf = (k) => '#' + k.toString(16).padStart(6, '0');

function check(cfg, o) { o = o || {}; let n = 0, bad = 0; const lines = [], row = (ok, id, msg) => { n++; if (!ok) bad++; const s = (ok ? 'PASS' : 'FAIL') + '  ' + id + (msg ? '  ' + msg : ''); lines.push(s); if (!o.quiet) console.log(s); };
  const mf = path.join(cfg.out, cfg.manifest), committed = JSON.parse(fs.readFileSync(mf, 'utf8')), R = SB.bake(cfg, { write: false, quiet: true }), ctx = R.ctx, fresh = R.manifest;
  const keyline = parseInt(ctx.CoastalPass.light.KEYLINE.slice(1), 16), old = parseInt(OLD_OUTLINE.slice(1), 16);

  // ---- the record, the kit files and the manifest agree
  row(committed.record.sha256Lf === fresh.record.sha256Lf, 'record.hash', 'the manifest was baked from the committed record');
  row(JSON.stringify(committed.kit.scripts) === JSON.stringify(fresh.kit.scripts), 'kit.hashes', fresh.kit.scripts.length + ' rig files at the hashes the manifest pins');
  const ids = R.plan.pieces.map(p => p.id), placed = committed.placements.map(p => p.id), away = committed.notBakedHere.map(p => p.id);
  row(new Set(ids).size === ids.length, 'record.ids_unique', ids.length + ' piece ids');
  row(JSON.stringify(placed.concat(away).sort()) === JSON.stringify(ids.slice().sort()), 'manifest.every_piece', placed.length + ' pieces have a sprite, ' + away.length + ' come from kits baked elsewhere');
  row(committed.notBakedHere.every(q => q.why && q.why.length > 10), 'manifest.elsewhere_reasons', [...new Set(committed.notBakedHere.map(q => q.piece))].join(', ') || 'none');
  const names = new Set(committed.sprites.map(s => s.sprite));
  row(names.size === committed.sprites.length && committed.placements.every(p => names.has(p.sprite)), 'manifest.sprites_named', committed.sprites.length + ' sprites, each placement names one');
  row(JSON.stringify(committed.sprites.map(s => [s.sprite, s.w, s.h, s.pivotPx, s.rgbaSha256, s.glow, s.glowRgbaSha256, s.era, s.lamps, s.strings, s.ids])) === JSON.stringify(fresh.sprites.map(s => [s.sprite, s.w, s.h, s.pivotPx, s.rgbaSha256, s.glow, s.glowRgbaSha256, s.era, s.lamps, s.strings, s.ids])),
    'bake.consistent', 'a fresh render gives every committed sprite: name, size, pivot, pixels, glow, ids');
  const again = SB.bake(cfg, { write: false, quiet: true });
  row(JSON.stringify(again.sprites.map(s => s.rgbaSha256)) === JSON.stringify(R.sprites.map(s => s.rgbaSha256)), 'bake.repeats', 'two renders, the same pixels');

  // ---- every committed file: the PNG's pixels, its .meta's rect and pivot, the look rules
  let pngOk = true, metaOk = true, sizeOk = true, oldOk = true, ringOk = true, pivOk = true; const why = [], worst = { share: 0, s: '' };
  for (const s of committed.sprites) for (const [file, shaWant, isGlow] of [[s.file, s.rgbaSha256, false]].concat(s.glow ? [[s.glow, s.glowRgbaSha256, true]] : [])) { const f = path.join(cfg.out, file);
    if (!fs.existsSync(f)) { pngOk = false; why.push(file + ' missing'); continue; }
    const buf = fs.readFileSync(f); if (buf.toString('latin1', 0, 7) === 'version') { pngOk = false; why.push(file + ' is an LFS pointer: fetch it'); continue; }
    const im = L.readPng(buf); if (im.w !== s.w || im.h !== s.h || L.sha(Buffer.from(im.rgba.buffer)) !== shaWant) { pngOk = false; why.push(file + ' pixels'); }
    if (im.w > MAX_SIDE || im.h > MAX_SIDE) { sizeOk = false; why.push(file + ' ' + im.w + 'x' + im.h); }
    const meta = L.readOr(f + '.meta'); if (!meta) { metaOk = false; why.push(file + '.meta missing'); } else { const mw = +/^        width: (\d+)/m.exec(meta)[1], mh = +/^        height: (\d+)/m.exec(meta)[1], pv = /^      pivot: \{x: ([\d.e-]+), y: ([\d.e-]+)\}/m.exec(meta);
      if (mw !== im.w || mh !== im.h || !/^  spritePixelsToUnits: 32$/m.test(meta) || !/^    filterMode: 0$/m.test(meta) || !/^guid: [0-9a-f]{32}$/m.test(meta)) { metaOk = false; why.push(file + '.meta rect, PPU or filter'); }
      if (Math.abs(+pv[1] - s.pivot[0]) > 1e-5 || Math.abs(+pv[2] - s.pivot[1]) > 1e-5) { pivOk = false; why.push(file + '.meta pivot'); } }
    if (isGlow) continue;
    const E = edgeColours(im.w, im.h, im.rgba); if (E.m.has(old) || E.m.has(keyline)) { oldOk = false; why.push(file + ' has the old outline colour on its edge'); }
    for (const [k, c] of E.m) { const sh = c / E.n, l = luma(k >> 16, (k >> 8) & 255, k & 255); if (l < RING_LUMA && sh > worst.share) { worst.share = sh; worst.s = file + ' ' + hexOf(k); } if (l < RING_LUMA && sh > RING_SHARE) { ringOk = false; why.push(file + ' ringed by ' + hexOf(k) + ' on ' + (sh * 100).toFixed(0) + '% of its edge'); } } }
  row(pngOk, 'files.png', 'every sprite and glow decodes to the manifest’s size and pixels');
  row(metaOk, 'files.meta', 'every .meta: its rect is the PNG, 32 px a unit, point filter, a GUID');
  row(pivOk, 'files.pivot', 'every .meta pivot is the piece’s origin');
  row(sizeOk, 'look.one_texel_size', 'no picture over ' + MAX_SIDE + ' px a side, so none is scaled on import; all drawn at 32 px a metre');
  row(oldOk, 'look.no_old_outline', 'no silhouette edge pixel is ' + OLD_OUTLINE + ' or the light pass’s keyline ' + ctx.CoastalPass.light.KEYLINE);
  row(ringOk, 'look.no_ring', 'no dark colour rings a silhouette (the most: ' + (worst.share * 100).toFixed(0) + '% ' + worst.s + '; the limit ' + RING_SHARE * 100 + '%)');
  /* flat tones: a pixel with no 4-neighbour of its own colour is a dot; the bake leaves none but a lone pixel no neighbour can absorb */
  let lone = 0, opaque = 0, worstLone = { n: 0, s: '' }, glowOk = true; const STEPS = new Set(SB.GLOW_STEPS.map(c => c.join(',')));
  for (const s of R.sprites) { const c = s.px.c, w = c.w, h = c.h, a = c.rgba; let n = 0;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4; if (!a[i + 3]) continue; opaque++; let same = 0;
      for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const j = (Y * w + X) * 4; if (a[j + 3] && a[j] === a[i] && a[j + 1] === a[i + 1] && a[j + 2] === a[i + 2]) same++; }
      if (!same) n++; }
    lone += n; if (n / (w * h) > worstLone.n) worstLone = { n: n / (w * h), s: s.sprite };
    // a picture another kit draws keeps that kit's warm-glass tones (cfg.drawnElsewhere[sprite].glowTones)
    const tones = s.drawnBy ? new Set(cfg.drawnElsewhere[s.sprite].glowTones.map(h => L.hexRgb(h).join(','))) : STEPS;
    if (s.px.glow) { const g = s.px.glow; for (let i = 0; i < g.length; i += 4) if (g[i + 3] && !tones.has(g[i] + ',' + g[i + 1] + ',' + g[i + 2])) { glowOk = false; why.push(s.sprite + ' glow ' + g[i] + ',' + g[i + 1] + ',' + g[i + 2]); break; } } }
  row(lone / opaque <= LONE_SHARE, 'look.flat_tones', 'lone pixels: ' + lone + ' of ' + opaque + ' (' + (lone / opaque * 100).toFixed(3) + '%; the limit ' + LONE_SHARE * 100 + '%); no dither, no speckle');
  row(glowOk, 'look.glow_glass_only', 'every glow pixel is window glass in one of ' + STEPS.size + ' warm flat steps; no lamp, sign light or pool of light is painted');
  const HEX = /^#[0-9a-f]{6}$/i, lampOk = (l) => l.at.length === 3 && l.px.length === 2 && SB.LAMP_KINDS.includes(l.kind) && HEX.test(l.colour), strOk = (t) => t.from.length === 3 && t.to.length === 3 && t.fromPx.length === 2 && t.toPx.length === 2 && t.bulbs >= 2 && t.colours.length > 0 && t.colours.every(c => HEX.test(c)) && SB.LAMP_KINDS.includes(t.kind);
  row(R.sprites.every(s => s.lamps.every(lampOk)), 'lights.lamps_recorded', R.sprites.reduce((n, s) => n + s.lamps.length, 0) + ' lamps, each a position on its sprite with a kind and a colour');
  const withEra = R.sprites.filter(s => s.era);
  row(withEra.length > 0 && withEra.every(s => SB.ERA_LIGHT[s.era] && s.lamps.every(l => SB.ERA_LIGHT[s.era].includes(l.kind))), 'lights.era', withEra.length + ' building and trailer pictures carry an era (' + [...new Set(withEra.map(s => s.era))].sort().join(', ') + '), and no lamp is newer than its building');
  row(R.sprites.every(s => s.strings.every(strOk)), 'lights.strings_recorded', R.sprites.reduce((n, s) => n + s.strings.length, 0) + ' strings of bulbs, each two ends, a bulb count and a repeating colour list');
  const folder = fs.readdirSync(cfg.out).filter(f => !f.endsWith('.meta')), want = new Set(committed.sprites.flatMap(s => s.glow ? [s.file, s.glow] : [s.file]).concat([cfg.manifest]));
  row(folder.every(f => want.has(f)) && folder.length === want.size, 'files.no_strays', folder.length + ' files in the art folder, each one the manifest’s');

  // ---- ramps: six steps, dark to light
  let rok = true, rn = 0; for (const [k, r] of Object.entries(ctx.NmcStores.RAMP)) { rn++; if (r.length !== 6) { rok = false; why.push('ramp ' + k); continue; } const Ls = r.map(h => luma(...L.hexRgb(h))); for (let i = 1; i < 6; i++) if (Ls[i] < Ls[i - 1]) { rok = false; why.push('ramp ' + k); break; } }
  row(rok, 'kit.ramps', rn + ' ramps, six steps each, dark to light');
  // ---- words
  const text = fresh.kit.scripts.filter(q => (cfg.ownFiles || []).some(f => q.path.endsWith(f))).map(q => fs.readFileSync(path.join(L.ROOT, q.path), 'utf8')).join('\n');
  row(!/\bpails?\b/i.test(text), 'words.bucket', 'the word is bucket');

  // ---- the gameplay sidecars: one a kind this bake draws on the stores’ builder; each variant’s foot stands inside its picture
  let gok = true, gn = 0; const SEc = SB.SE, S = SB.PPU;
  for (const kind of Object.keys(R.gameplay)) { if (R.plan.jobs.find(j => j.piece === kind).driver !== 'NmcStores') continue; const f = path.join(cfg.gameplay, kind + '.gameplay.json');
    if (!fs.existsSync(f)) { gok = false; why.push(kind + '.gameplay.json missing'); continue; } const side = JSON.parse(fs.readFileSync(f, 'utf8'));
    if (JSON.stringify(side.variants) !== JSON.stringify(JSON.parse(JSON.stringify(R.gameplay[kind])))) { gok = false; why.push(kind + '.gameplay.json is stale'); continue; }
    for (const v of side.variants) { gn++; const s = committed.sprites.find(q => q.sprite === v.sprite), g = v;
      if (!s || !Array.isArray(g.foot) || g.foot.length !== 4 || !(g.foot[0] < g.foot[1]) || !(g.foot[2] < g.foot[3]) || !['solid', 'over', 'none'].includes(g.walk) || typeof g.sortN !== 'number') { gok = false; why.push(kind + ' sidecar fields'); continue; }
      if (g.sortN < g.foot[2] - 1e-6 || g.sortN > g.foot[3] + 1e-6) { gok = false; why.push(kind + ' sorts outside its foot'); }
      if (g.walk === 'solid' && !g.collider) { gok = false; why.push(kind + ' is solid without a collider'); }
      const th = v.dir * Math.PI / 4, ct = Math.cos(th), st = Math.sin(th);
      for (const e of [g.foot[0], g.foot[1]]) for (const nn of [g.foot[2], g.foot[3]]) { const X = -e, Y = -nn, xr = X * ct - Y * st, yr = X * st + Y * ct, sx = s.pivotPx[0] + xr * S, sy = s.pivotPx[1] - yr * SEc * S, tol = (cfg.footTolerancePx || 40);
        if (sx < -tol || sx > s.w + tol || sy < -tol || sy > s.h + tol) { gok = false; why.push(kind + ' foot corner off its picture (' + v.sprite + ')'); } } } }
  row(gok, 'gameplay.sidecars', gn + ' variants: foot, walk, collider, sort line, each foot on its picture');
  if (cfg.extraChecks) cfg.extraChecks({ row, R, committed, ctx, why });
  for (const w of why) console.log('  why: ' + w);
  console.log('RESULT ' + cfg.scene + ': ' + (n - bad) + '/' + n + ' passed' + (bad ? ', ' + bad + ' FAILED' : ''));
  return { n, bad, lines }; }

module.exports = { check, edgeColours, OLD_OUTLINE, RING_SHARE, RING_LUMA, MAX_SIDE };
