#!/usr/bin/env node
// Tree kit checks, pass 6 — Node 18+, no packages. Run from anywhere:
//   node checks/run.js            every check → checks/out/<name>.txt, one line each; exit 1 on any failure
//   node checks/run.js sidecars   (re)write docs/art/rigs/gameplay/trees/treeIsoRig6.<Species>.gameplay.json
//   node checks/run.js sums       (re)write SHA256SUMS.txt        ·  node checks/run.js bake <dir>   a full bake
'use strict';
const fs = require('fs'), path = require('path'), crypto = require('crypto'), L = require('./lib.js');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..', 'rigs');
for (const f of ['weatherSky.js', 'treeIsoRig4.js', 'treeIsoRig6.js', '_treeBake6.js']) (0, eval)(fs.readFileSync(path.join(RIGS, f), 'utf8'));
const R = globalThis.TreeRig6, R4 = globalThis.TreeRig4, WS = globalThis.WeatherSky;
const sha = (p) => crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const KEYS = R.SPECIES.map(s => s.key), DEF = { full: 'summer', thin: 'leafout', fall: 'fall', bare: 'bare' };
const eachFrame = (fn, sway, extra) => { for (const k of KEYS) for (const st of R.STAGE_KEYS) for (const sh of R.byKey[k].shapes) for (let v = 0; v < R.VARIANTS; v++) for (const f of (sway ? [0, 1, 2, 3] : [0])) fn(R.frame(k, { stage: st, shape: sh, variant: v, sway: f, wind: 0.8, ...(extra || {}) }), k, st, sh, v, f); };
// connected regions of one label; returns those that cannot hold a 3 x 3 square
function thin(w, h, lab) {
  const seen = new Uint8Array(w * h), bad = []; const st = [];
  for (let i0 = 0; i0 < w * h; i0++) { if (lab[i0] < 0 || seen[i0]) continue; const px = []; seen[i0] = 1; st.push(i0);
    while (st.length) { const i = st.pop(); px.push(i); const x = i % w; for (const j of [x > 0 ? i - 1 : -1, x < w - 1 ? i + 1 : -1, i - w, i + w]) if (j >= 0 && j < w * h && !seen[j] && lab[j] === lab[i0]) { seen[j] = 1; st.push(j); } }
    let ok = false; const S = new Set(px);
    for (const i of px) { if ((i % w) + 2 >= w) continue; let all = true; for (let dy = 0; dy < 3 && all; dy++) for (let dx = 0; dx < 3; dx++) if (!S.has(i + dy * w + dx)) { all = false; break; } if (all) { ok = true; break; } }
    if (!ok) bad.push(px.length); }
  return bad;
}
const CHECKS = {
  contract() {   // what the game depends on is what pass 4 has
    const o = []; const eq = (n, a, b) => o.push([JSON.stringify(a) === JSON.stringify(b), n + ': ' + JSON.stringify(a) + (JSON.stringify(a) === JSON.stringify(b) ? '' : ' != pass 4 ' + JSON.stringify(b))]);
    eq('PPU', R.PPU, R4.PPU); eq('SCALE', R.SCALE, R4.SCALE); eq('ELEV', R.ELEV, R4.ELEV); eq('STAGES', R.STAGES, R4.STAGES); eq('VARIANTS', R.VARIANTS, R4.VARIANTS); eq('KEYLINE_DEFAULT', R.KEYLINE_DEFAULT, R4.KEYLINE_DEFAULT);
    for (const k of KEYS) { const a = R.byKey[k], b = R4.byKey[k]; o.push([!!b, k + ' is a pass 4 species key']); if (b) { eq(k + ' true height m', a.real, b.real); eq(k + ' true crown m', a.crown, b.crown); eq(k + ' true dbh m', a.dbh, b.dbh); eq(k + ' latin', a.latin, b.latin); } }
    for (const k of KEYS) for (const st of R.STAGE_KEYS) { const s = R.sheetSpec(k, R.STAGES[st]); o.push([s.fits, k + '/' + st + ' cell ' + s.cell.join('x') + ' pivot ' + s.pivot.join(',') + ' sway sheet ' + s.w + 'x' + s.h + ' fits 2048']); eq(k + '/' + st + ' metres', s.metres, +(R4.byKey[k].real * R4.SCALE * R.STAGES[st]).toFixed(2)); }
    let threw = false; try { R.sheetSpec('RedMaple', 'mature'); } catch (e) { threw = true; } o.push([threw, 'sheetSpec refuses a stage NAME (pass 4 returned a degenerate cell)']);
    threw = false; try { R.frame('RedOak'); } catch (e) { threw = true; } o.push([threw, 'an unknown species key throws (pass 4 drew the default tree)']);
    return o;
  },
  palette() {    // every ramp tone and every albedo pixel is a palette tone
    const o = [], pal = new Set(Object.values(R.PALETTE).map(h => h.toLowerCase())), used = new Set();
    for (const k of KEYS) for (const st of R.byKey[k].states) { const r = R.rampOf(k, st); for (const m of R.MAT_KEYS) if (r[m]) for (const t of r[m]) { o.push([t in R.PALETTE, k + ' ' + st + ' ' + m + ' tone ' + t]); used.add(t); } }
    let off = 0, n = 0;
    eachFrame((fr, k) => { for (const st of R.byKey[k].states) { if (R.STATES[st].shape !== fr.shape) continue; const a = R.channel(fr, 'albedo', { state: st }); for (let i = 0; i < a.length; i += 4) { if (!a[i + 3]) continue; n++; if (a[i + 3] !== 255) off++; const h = '#' + [a[i], a[i + 1], a[i + 2]].map(v => v.toString(16).padStart(2, '0')).join(''); if (!pal.has(h)) off++; } } });
    o.push([off === 0, n + ' albedo pixels over every species, stage, shape, state and variant: ' + off + ' off the palette or not binary alpha']);
    const ext = [...used].filter(t => R.PALETTE_EXTENSION.includes(t));
    o.push([true, 'tones used: ' + used.size + ' (' + (used.size - ext.length) + ' from the 22-colour master ramp, ' + ext.length + ' tree extension: ' + ext.join(' ') + ')']);
    return o;
  },
  shapes() {     // the clump FORM under the leaves holds 3 x 3 (leaf: false); the leaf layer on top is measured, not judged
    const o = []; let frames = 0, bad = 0, badSnow = 0, removed = 0;
    eachFrame((fr) => { frames++; removed += fr.removed; const N = fr.w * fr.h, lab = new Int32Array(N).fill(-1);
      for (let i = 0; i < N; i++) if (fr.part[i] >= 0 && fr.parts[fr.part[i]].kind === 'clump') lab[i] = fr.part[i] * 64 + fr.face[i] * 4 + fr.occ[i];
      bad += thin(fr.w, fr.h, lab).length;
      for (const cover of [64, 128, 200]) { const l2 = new Int32Array(N).fill(-1); for (let i = 0; i < N; i++) if (fr.part[i] >= 0 && fr.parts[fr.part[i]].kind === 'clump' && fr.snow[i] <= cover) l2[i] = 1; badSnow += thin(fr.w, fr.h, l2).length; } }, false, { leaf: false });
    o.push([bad === 0, frames + ' frames: ' + bad + ' clump-form regions under the leaves that cannot hold a 3 x 3 square']);
    o.push([true, frames + ' frames x 3 snow steps: ' + badSnow + ' snow shapes on the clump form that cannot hold a 3 x 3 square (measured)']);
    let lone = 0, fol = 0, lv = 0, lf = 0, loneSnow = 0, alone = 0;
    eachFrame((fr) => { lf++; lv += fr.leaves; const W = fr.w, N = W * fr.h, isF = (i) => fr.part[i] >= 0 && fr.parts[fr.part[i]].kind === 'clump', k = (i) => isF(i) ? fr.part[i] * 256 + fr.face[i] * 16 + fr.occ[i] * 4 + fr.brk[i] : -1;
      for (let i = W + 1; i < N - W - 1; i++) { if (!isF(i)) continue; fol++; const c = k(i), l = k(i - 1) === c, r = k(i + 1) === c, u = k(i - W) === c, d = k(i + W) === c;
        if (!((l && u && k(i - W - 1) === c) || (r && u && k(i - W + 1) === c) || (l && d && k(i + W - 1) === c) || (r && d && k(i + W + 1) === c))) { lone++; if (!l && !r && !u && !d) alone++; } }
      for (const cover of [64, 128, 200]) { const s0 = (i) => isF(i) && fr.snow[i] <= cover, s = (i) => fr.part[i] >= 0 && fr.snow[i] <= cover; for (let i = W + 1; i < N - W - 1; i++) { if (!s0(i)) continue; const l = s(i - 1), r = s(i + 1), u = s(i - W), d = s(i + W); if (!((l && u && s(i - W - 1)) || (r && u && s(i - W + 1)) || (l && d && s(i + W - 1)) || (r && d && s(i + W + 1)))) loneSnow++; } } });
    o.push([alone === 0, 'leaf layer: ' + Math.round(lv / lf) + ' leaves a frame; ' + alone + ' of ' + fol + ' foliage px are a single pixel of their own value (clump, face, self-shadow, tone break)']);
    o.push([lone / fol < 0.0005, lone + ' foliage px (' + (100 * lone / fol).toFixed(3) + '%) are a one-pixel tab on a cluster, outside any 2 x 2 block of their value (where four clusters meet at a point)']);
    o.push([loneSnow === 0, 'snow on the leaf layer, 3 cover steps: ' + loneSnow + ' snowed foliage px outside a 2 x 2 block of snow']);
    o.push([true, removed + ' px of foliage dropped by the tidy for having no foliage neighbour to fold into']);
    return o;
  },
  steps() {      // light is stepped: one normal per face, four bands at most, under every proof sky
    const o = []; let maxN = 0, maxTones = 0;
    const skies = [WS.at({ time: 5.9 }), WS.at({ time: 11.5 }), WS.at({ time: 19.2 }), WS.at({ time: 14, cloud: 1, rain: 0.8 }), WS.at({ time: 22.75 })];
    for (const k of KEYS) for (const sh of R.byKey[k].shapes) { const fr = R.frame(k, { stage: 'mature', shape: sh, variant: 0 });
      const nrm = R.channel(fr, 'normal'), per = new Map();
      for (let i = 0; i < fr.w * fr.h; i++) { if (fr.part[i] < 0 || fr.parts[fr.part[i]].kind !== 'clump') continue; const s = per.get(fr.part[i]) || new Set(); s.add(nrm[i * 4] << 16 | nrm[i * 4 + 1] << 8 | nrm[i * 4 + 2]); per.set(fr.part[i], s); }
      for (const s of per.values()) maxN = Math.max(maxN, s.size);
      for (const sky of skies) { const lit = R.light(fr, sky, { state: DEF[sh] }), byMat = new Map(); for (let i = 0; i < fr.w * fr.h; i++) { if (fr.part[i] < 0) continue; const s = byMat.get(fr.mat[i]) || new Set(); s.add(lit[i * 4] << 16 | lit[i * 4 + 1] << 8 | lit[i * 4 + 2]); byMat.set(fr.mat[i], s); } for (const s of byMat.values()) maxTones = Math.max(maxTones, s.size); } }
    o.push([maxN <= 5, 'most distinct normals on one clump: ' + maxN + ' (5 faces)']);
    o.push([maxTones <= R.BANDS, 'most distinct lit tones of one material on one tree, over five skies: ' + maxTones + ' (bands: ' + R.BANDS + ')']);
    return o;
  },
  pivot() {      // one cell and one pivot per species and stage; the foot is wood and does not move with the sway
    const o = []; let frames = 0, noFoot = 0, moved = 0, sizes = 0, lowBough = 0; const rest = new Map();
    eachFrame((fr, k, st, sh, v, f) => { frames++; const c = R.cellOf(k, st); if (fr.w !== c.w || fr.h !== c.h || fr.pivot[0] !== c.pivot[0] || fr.pivot[1] !== c.pivot[1]) sizes++;
      const i = (fr.pivot[1] - 1) * fr.w + fr.pivot[0]; if (fr.part[i] < 0) noFoot++; else if (fr.parts[fr.part[i]].kind !== 'limb') lowBough++;
      const id = k + st + sh + v, rows = []; for (let y = fr.pivot[1] - 3; y < fr.h; y++) for (let x = 0; x < fr.w; x++) { const p = fr.part[y * fr.w + x]; rows.push(p < 0 ? 0 : fr.parts[p].kind === 'limb' && fr.parts[p].level === 0 ? 1 : 2); }
      if (f === 0) rest.set(id, rows); else { const r0 = rest.get(id); if (rows.some((v, i) => (v === 1 && r0[i] === 0) || (v === 0 && r0[i] === 1))) moved++; } }, true);
    o.push([sizes === 0, frames + ' frames (every shape, variant and sway row): ' + sizes + ' off their species and stage cell or pivot']);
    o.push([noFoot === 0, noFoot + ' frames where the pixel above the pivot is not the tree (' + lowBough + ' where a low bough hangs in front of the foot, as in pass 4)']);
    o.push([moved === 0, moved + ' sway frames whose trunk, in the foot rows (3 px above the pivot and below), is bare ground in the rest pose or the reverse (a bough crossing the bole does not count)']);
    let edge = 0; eachFrame((fr) => { for (let x = 0; x < fr.w; x++) if (fr.part[x] >= 0) edge++; for (let y = 0; y < fr.h; y++) if (fr.part[y * fr.w] >= 0 || fr.part[y * fr.w + fr.w - 1] >= 0) edge++; }, true);
    o.push([edge === 0, edge + ' pixels touching a cell edge at sway wind 0.8']);
    return o;
  },
  seasons() {    // the season function is pure, total, and staggers
    const o = [];
    for (const k of KEYS) { const sp = R.byKey[k]; let bad = 0, same = 0; const seen = new Set();
      for (let d = 0; d < R.YEAR_DAYS; d += 0.25) for (const u of [0, 0.25, 0.5, 0.75, 0.999]) { const a = R.seasonAt(k, d, u), b = R.seasonAt(k, d, u); if (JSON.stringify(a) !== JSON.stringify(b)) same++; if (!sp.ramps[a.state] || !sp.ramps[a.from] || !sp.ramps[a.to] || sp.shapes.indexOf(a.shape) < 0 || a.turn < 0 || a.turn > 1 || R.STATES[a.from].shape !== R.STATES[a.to].shape) bad++; seen.add(a.state); }
      o.push([bad === 0 && same === 0, k + ': ' + bad + ' bad answers, ' + same + ' unrepeatable, over the year x 5 trees; states met: ' + [...seen].join(' ')]);
      o.push([seen.size === sp.states.length, k + ' meets every state it has ramps for (' + sp.states.join(' ') + ')']);
      if (!sp.evergreen) { const day = sp.year.find(y => y[0] === 'peak')[1] - sp.turnDays / 2, turns = []; for (let u = 0; u < 1; u += 0.1) turns.push(R.seasonAt(k, day, u).turn); o.push([Math.max(...turns) - Math.min(...turns) > 0.3, k + ' mid-turn, ten trees: turn runs ' + Math.min(...turns) + ' to ' + Math.max(...turns)]); } }
    return o;
  },
  lamp() {       // a lamp 2 m east lights the near side only, and the lower boughs
    const o = [], night = WS.at({ time: 22.75 }), M8 = R.M2PX * R.HEIGHT_STEP_M;
    for (const k of KEYS) { const fr = R.frame(k, { stage: 'mature', variant: 0, state: 'summer' }), a = R.light(fr, night), b = R.light(fr, night, { lamps: [{ east: 2, south: 0.4, up: 2.5, range: 7, intensity: 1.15 }] }), form = R.channel(fr, 'form');
      let lit = 0, west = 0, high = 0; for (let i = 0; i < fr.w * fr.h; i++) { if (fr.part[i] < 0) continue; if (a[i * 4] === b[i * 4] && a[i * 4 + 1] === b[i * 4 + 1] && a[i * 4 + 2] === b[i * 4 + 2]) continue; lit++; if ((form[i * 4] - 128) * M8 / R.PPU < -0.75) west++; if (form[i * 4 + 1] * M8 / R.PPU > 2.5 + 7) high++; }
      o.push([lit > 0 && west === 0 && high === 0, k + ': ' + lit + ' px lit by the lamp; ' + west + ' on clumps centred more than 0.75 m west of the trunk; ' + high + ' beyond its range in height']); }
    return o;
  },
  shadow() {     // the shadow is the silhouette sheared from the foot: it covers the foot at every sun
    const o = [];
    for (const k of KEYS) for (const sh of R.byKey[k].shapes) for (const t of [11.5, 16.5, 18.6]) { const fr = R.frame(k, { stage: 'mature', variant: 0, shape: sh }), c = R.castShadow(fr, WS.at({ time: t })); const ok = c.a[(-c.y0) * c.w + (-c.x0)] === 1; let n = 0; for (const v of c.a) n += v; o.push([ok, k + ' ' + sh + ' at ' + t + ' h: foot covered, ' + n + ' px of shadow']); }
    return o;
  },
  budget() {     // texture memory, pass 4 as shipped against pass 6, mature, four variants at rest
    const o = [], MB = (b) => (b / 1048576).toFixed(2); let t4 = 0, t6 = 0, t6l = 0;
    o.push([true, 'RGBA32 = 4 B/px, snow as R8 = 1 B/px. Pass 4 per season with its own maps: albedo mask normal wind phase + snow = 21 B/px; a borrowed-map autumn = 4 B/px.']);
    o.push([true, 'Pass 6 per shape: albedo mask normal form + snow = 17 B/px (lean: 13 B/px once the engine colours from the ramp table and drops the albedo sheet).']);
    for (const k of KEYS) { const sp = R.byKey[k], c4 = R4.cellOf(R4.byKey[k], 1), px4 = c4.w * c4.h * 4, b4 = px4 * (21 + 21 + (R4.byKey[k].fall ? 4 : 0)), n4 = 12 + (R4.byKey[k].fall ? 1 : 0);
      const c6 = R.cellOf(k, 'mature'), px6 = c6.w * c6.h * 4, b6 = px6 * 17 * sp.shapes.length, b6l = px6 * 13 * sp.shapes.length; t4 += b4; t6 += b6; t6l += b6l;
      o.push([true, k + ': pass 4 cell ' + c4.w + 'x' + c4.h + ', ' + n4 + ' sheets, ' + px4 + ' px a sheet, ' + MB(b4) + ' MB for 3 seasons  ->  pass 6 cell ' + c6.w + 'x' + c6.h + ', ' + (5 * sp.shapes.length) + ' sheets + a ' + (R.MAT_KEYS.length * 4) + 'x' + sp.states.length + ' ramp table, ' + px6 + ' px a sheet, ' + MB(b6) + ' MB (lean ' + MB(b6l) + ' MB) for ' + sp.states.length + ' states']); }
    o.push([true, 'three species, mature: pass 4 ' + MB(t4) + ' MB  ->  pass 6 ' + MB(t6) + ' MB (lean ' + MB(t6l) + ' MB)']);
    return o;
  },
  sums() {
    const f = path.join(KIT, 'SHA256SUMS.txt'); if (!fs.existsSync(f)) return [[false, 'SHA256SUMS.txt is missing: node checks/run.js sums']];
    return fs.readFileSync(f, 'utf8').trim().split('\n').map(l => { const [h, rel] = l.split('  '); const p = path.resolve(KIT, rel); return [fs.existsSync(p) && sha(p) === h, rel]; });
  },
};
function sumFiles() {
  const walk = (d) => fs.readdirSync(d, { withFileTypes: true }).flatMap(e => e.isDirectory() ? walk(path.join(d, e.name)) : [path.join(d, e.name)]);
  const kit = walk(KIT).filter(p => !p.endsWith('SHA256SUMS.txt') && !p.endsWith(path.join('out', 'sums.txt')));
  const rigs = ['treeIsoRig6.js', '_treeBake6.js', 'weatherSky.js'].map(f => path.join(RIGS, f)).concat(KEYS.map(k => path.join(RIGS, 'gameplay', 'trees', 'treeIsoRig6.' + k + '.gameplay.json')));
  return rigs.concat(kit.sort()).map(p => sha(p) + '  ' + path.relative(KIT, p).split(path.sep).join('/')).join('\n') + '\n';
}
function sidecars() {
  const r1 = (v) => +v.toFixed(3);
  for (const k of KEYS) { const sp = R.byKey[k], ramps = {}; for (const st of sp.states) { const r = R.rampOf(k, st); ramps[st] = {}; for (const m of R.MAT_KEYS) if (r[m]) ramps[st][m] = r[m].map(t => R.PALETTE[t]); }
    const STAGES = {};
    for (const st of R.STAGE_KEYS) { const size = R.STAGES[st], spec = R.sheetSpec(k, size), CAN = {};
      for (const sh of sp.shapes) { let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9, lo = 1e9, hi = 0, n = 0;
        for (let v = 0; v < R.VARIANTS; v++) { const fr = R.frame(k, { stage: st, shape: sh, variant: v }); for (const p of fr.parts) { if (sh !== 'bare' && p.kind !== 'clump') continue; if (sh === 'bare' && (p.kind !== 'limb' || p.level === 0)) continue; n++; const c = p.c, r = p.clump ? p.clump.r : [0, 0, 0]; x0 = Math.min(x0, c[0] - r[0]); x1 = Math.max(x1, c[0] + r[0]); y0 = Math.min(y0, c[1] - r[1]); y1 = Math.max(y1, c[1] + r[1]); lo = Math.min(lo, c[2] - r[2]); hi = Math.max(hi, c[2] + r[2]); } }
        CAN[sh] = { foliage: sh !== 'bare', plan_rect_m: [x0, x1, y0, y1].map(v => r1(v / R.PPU)), base_m: r1(Math.max(0, lo) / R.PPU), top_m: r1(hi / R.PPU), walk_under: lo / R.PPU > 1.8, parts: n }; }
      const T = R.model(k, { stage: st, variant: 0 });
      STAGES[st] = { size, scene_height_m: spec.metres, true_height_m: spec.trueMetres,
        SPRITE: { cell_px: spec.cell, pivot_px: spec.pivot, pad_below_px: spec.pad, rest_sheet_px: spec.restSheet, sway_sheet_px: [spec.w, spec.h], fits_2048: spec.fits, wind_pad_px: spec.windPad, trunk_anchor: +((spec.cell[1] - spec.pivot[1]) / spec.cell[1]).toFixed(4) },
        TRUNK: { shape: 'circle', centre_m: [0, 0], r_m: r1(T.limbs[0].r1 / R.PPU), foot_r_m: r1(T.limbs[0].r0 / R.PPU), treatment: 'solid' }, CANOPY: CAN, LIGHT: { height_m: r1(T.H / R.PPU), form_height_step_scene_m: r1(R.M2PX * R.HEIGHT_STEP_M / R.PPU), form_east_step_scene_m: r1(R.M2PX * R.EAST_STEP_M / R.PPU) } }; }
    const doc = { _: 'Hidden Harbours — tree gameplay sidecar, one species. Generated by docs/art/tree-rig-kit-v6/checks/run.js sidecars from Art/treeIsoRig6.js; do not hand-edit — re-generate.',
      schema: 'hidden-harbours/tree-gameplay@1', additions: ['STATES', 'SHAPES', 'YEAR', 'RAMPS', 'LIGHT', 'STAGES.*.CANOPY keyed by shape', 'STAGES.*.SPRITE.trunk_anchor', 'STAGES.*.LIGHT', 'WIND.state_share', 'WIND.snow_share'],
      rig: 'Art/treeIsoRig6.js', exportSymbol: 'TreeRig6', derivedFromRigSha256: sha(path.join(RIGS, 'treeIsoRig6.js')), species: k,
      frame: { units: 'metres (scene)', scale_px_per_m: R.PPU, origin: 'the trunk foot: ground level, centre of the bole. It IS the sprite pivot.', axes: '+x east (screen right) · +y south (toward the camera) · +z up',
        bake_scale: { scale: R.SCALE, px_per_true_m: R.M2PX }, plan_to_screen: 'screen_dx = east_px · screen_dy = south_px · sin40° − up_px · cos40°' },
      SPECIES: { name: sp.name, latin: sp.latin, form: sp.form, evergreen: sp.evergreen, true_height_m: sp.real, true_crown_m: sp.crown, true_dbh_m: sp.dbh, variants: R.VARIANTS },
      SHAPES: sp.shapes, STATES: Object.fromEntries(sp.states.map(s => [s, { shape: R.STATES[s].shape, wind_share: R.STATES[s].wind }])),
      YEAR: { year_days: R.YEAR_DAYS, day_0: 'the first day of EarlySpring', table: sp.year.map(([state, day]) => ({ state, first_day: day })), turn_days: sp.turnDays, stagger_days: sp.stagger,
        law: 'day_for_tree = day − (u − 0.5) · stagger_days, u the per-tree number 0–1. The state is the last table row at or before that day. Over the turn_days before a row whose shape is the same, turn = 1 − days_left / turn_days and a clump whose form.A byte ≤ turn · 255 wears the next state\'s ramp. A row with a different shape is a sheet swap on its day. TreeRig6.seasonAt is the reference.' },
      RAMPS: { materials: R.MAT_KEYS, bands: ['shade', 'half', 'lit', 'key'], by_state: ramps },
      LIGHT: { baked: false, bands: R.BANDS, law: 'TreeRig6.light: exposure = sky · (0.56 + 0.30 · up-facing) · skyShade[s] + sun · max(0, N·L) · sunShade[s] · 0.8, cut at 0.27 / 0.46 / 0.90 into four bands; tone = ramp[state][material][band] × the sky colour for the band.', sky_shade: [1, 0.84, 0.66], sun_shade: [1, 0.62, 0.3] },
      STAGES,
      WIND: { sway_rows: R.SWAY, foot_fixed: true, species: { bend: sp.wind[0], limb_sway_px_per_300px: sp.wind[1] }, state_share: 'STATES.*.wind_share', snow_share: R.SNOW_WIND, law: 'trunk ∝ (height / H)^1.8, zero at the ground; each limb group sways on its own phase; clumps move whole.' },
      SHADOW: { method: 'the game\'s SpriteShadow: the sprite alpha sheared from the pivot. No shadow sheet is baked; the current shape\'s albedo alpha is the caster.', contact: 'ellipse on the foot, any weather', reference: 'TreeRig6.castShadow(frame, sky)' },
      SORT: { key: 'the pivot row, i.e. the trunk foot' } };
    fs.writeFileSync(path.join(RIGS, 'gameplay', 'trees', 'treeIsoRig6.' + k + '.gameplay.json'), JSON.stringify(doc, null, 2) + '\n');
    console.log('sidecar', k);
  }
}
(async () => {
  const args = process.argv.slice(2);
  if (args[0] === 'sidecars') return sidecars();
  if (args[0] === 'sums') { fs.writeFileSync(path.join(KIT, 'SHA256SUMS.txt'), sumFiles()); return console.log('SHA256SUMS.txt'); }
  if (args[0] === 'bake') { const dir = path.resolve(args[1] || 'bake-out'); const r = await globalThis.TREE_BAKE6({ dir: dir + '/', layout: args[2] || 'rest',
      writePng: async (p, w, h, b) => { fs.mkdirSync(path.dirname(p), { recursive: true }); fs.writeFileSync(p, L.png(w, h, b)); }, writeText: async (p, t) => fs.writeFileSync(p, t), log: () => {} }); return console.log(r.files + ' PNGs + Trees6.json → ' + dir, r.over.length ? 'OVER 2048: ' + r.over : ''); }
  const names = args.length ? args : Object.keys(CHECKS); let failed = 0;
  fs.mkdirSync(path.join(KIT, 'checks', 'out'), { recursive: true });
  for (const n of names) { const rows = CHECKS[n](), bad = rows.filter(r => !r[0]).length; failed += bad;
    if (n !== 'sums') fs.writeFileSync(path.join(KIT, 'checks', 'out', n + '.txt'), rows.map(r => (r[0] ? 'ok    ' : 'FAIL  ') + r[1]).join('\n') + '\n');
    console.log(n.padEnd(9), bad ? bad + ' FAILED of ' + rows.length : 'passed (' + rows.length + ')'); }
  process.exitCode = failed ? 1 : 0;
})().catch(e => { console.error(e); process.exitCode = 2; });
