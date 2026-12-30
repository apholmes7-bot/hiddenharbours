#!/usr/bin/env node
// Tree kit checks, pass 7 — Node 18+, no packages. Run from anywhere:
//   node checks/run.js                 every check, every species → checks/out/<name>.txt; exit 1 on any failure
//   node checks/run.js outlines feet   just those          ·  node checks/run.js --only RedMaple,WhiteSpruce [checks]
//   node checks/run.js sidecars        (re)write docs/art/rigs/gameplay/trees/treeIsoRig7.<Key>.gameplay.json
//   node checks/run.js table           the table for the game side, as markdown
//   node checks/run.js sums            (re)write SHA256SUMS.txt
//   node checks/run.js bake <dir>      a full bake to disk
// Species run side by side in child processes (JOBS=4), each check reading the same drawn frames.
// Two kinds: PER checks take one species; ALL checks take the whole set. `broken` breaks each rule on purpose, in memory,
// and passes only if its check then fails.
'use strict';
const fs = require('fs'), path = require('path'), os = require('os'), crypto = require('crypto'), cp = require('child_process'), L = require('./lib.js'), M = require('./measure.js');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..', 'rigs');
for (const f of ['weatherSky.js', 'treeIsoRig7.js']) (0, eval)(fs.readFileSync(path.join(RIGS, f), 'utf8'));
const R = globalThis.TreeRig7, WS = globalThis.WeatherSky, KEYS = R.SPECIES.map(s => s.key);
const DEF = { full: 'summer', thin: 'leafout', fall: 'fall', bare: 'bare' };
const LIMIT_MB = 70.55, BYTES = 10;                       // the game's cost: coverage 1, normal 4, form 4, shadow caster 1
const SKIES = { dawn: WS.at({ time: 5.9 }), noon: WS.at({ time: 11.5 }), afternoon: WS.at({ time: 14 }), sunset: WS.at({ time: 19.2 }), storm: WS.at({ time: 14, cloud: 1, rain: 0.8 }), overcast: WS.at({ time: 13, cloud: 1 }), night: WS.at({ time: 22.75 }) };
const sha = (p) => crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const sha1 = (b) => crypto.createHash('sha1').update(Buffer.from(b.buffer)).digest('hex');
const restOf = (sp) => sp.dead ? 'bare' : 'summer', bareOf = (sp) => sp.shapes.includes('bare') ? 'bare' : sp.states[0];
const bakedShapes = (sp) => sp.shapes.filter(s => s === 'full' || s === 'bare');
let MEMO = new Map();
const frame = (k, habit, variant, shape, sway) => { const id = [k, habit, variant, shape, sway | 0].join('|'); let f = MEMO.get(id); if (!f) { f = R.frame(k, { habit, variant, shape, sway: sway | 0, wind: 0.8 }); MEMO.set(id, f); } return f; };
const each = (k, fn, sways) => { const sp = R.byKey[k]; for (const h of sp.habits) for (let v = 0; v < R.variantsOf(k, h); v++) for (const sh of sp.shapes) for (const f of sways || [0]) fn(frame(k, h, v, sh, f), h, v, sh, f); };
const n4 = (i, W, N) => { const x = i % W, o = []; if (x > 0) o.push(i - 1); if (x < W - 1) o.push(i + 1); if (i >= W) o.push(i - W); if (i + W < N) o.push(i + W); return o; };
const d4 = (i, W, N) => { const x = i % W, o = []; if (i >= W) { if (x > 0) o.push(i - W - 1); if (x < W - 1) o.push(i - W + 1); } if (i + W < N) { if (x > 0) o.push(i + W - 1); if (x < W - 1) o.push(i + W + 1); } return o; };
const isF = (fr) => (i) => fr.part[i] >= 0 && fr.parts[fr.part[i]].kind === 'clump';
const pct = (v) => (100 * v).toFixed(0) + ' %';

// wood that wears the snow line and twig snow: all of a leaf-dropper's, and the dead limbs of a conifer or a standing dead tree
const wears = (fr, i) => { const sp = fr.sp, p = fr.parts[fr.part[i]]; return p.kind !== 'clump' && ((!sp.evergreen && !sp.dead) || (!sp.lying && p.level >= 1 && !!p.limb.dead)); };
const PER = {
  palette(k) {   // every ramp tone and every albedo pixel is a palette tone
    const o = [], pal = new Set(Object.values(R.PALETTE).map(h => h.toLowerCase())); let bad = 0, n = 0, off = 0;
    for (const [, st, v] of R.rampRows(k)) { const r = R.rampOf(k, st, { variant: v }); for (const m of R.matKeysOf(k)) if (r[m]) for (const t of r[m]) { n++; if (!(t in R.PALETTE)) bad++; } }
    let px = 0; each(k, (fr) => { for (const st of R.byKey[k].states) { if (R.STATES[st].shape !== fr.shape) continue; const a = R.channel(fr, 'albedo', { state: st }); for (let i = 0; i < a.length; i += 4) { if (!a[i + 3]) continue; px++; if (a[i + 3] !== 255 || !pal.has('#' + [a[i], a[i + 1], a[i + 2]].map(q => q.toString(16).padStart(2, '0')).join(''))) off++; } } });
    o.push([bad === 0 && off === 0, n + ' ramp tones, ' + bad + ' off the palette; ' + px + ' albedo px, ' + off + ' off the palette or not binary alpha']); return o;
  },
  shapes(k) {    // leaves are clusters of 2 x 2 or more; nothing the engine can tell apart is a single pixel; no snow dot
    let frames = 0, pieces = 0, sliver = 0, dots = 0, px = 0, lone = 0, twig = 0, topbit = 0;
    each(k, (fr) => { frames++; const W = fr.w, N = W * fr.h, F = isF(fr), lab = new Int32Array(N).fill(-1); let id = 0;
      for (let i0 = 0; i0 < N; i0++) { if (!F(i0) || fr.leaf[i0] < 0 || lab[i0] >= 0) continue; const Lf = fr.leaf[i0], P = [], st = [i0]; lab[i0] = id;
        while (st.length) { const i = st.pop(); P.push(i); for (const j of n4(i, W, N)) if (lab[j] < 0 && F(j) && fr.leaf[j] === Lf) { lab[j] = id; st.push(j); } }
        pieces++; if (!P.some(i => (i % W) < W - 1 && lab[i + 1] === id && lab[i + W] === id && lab[i + W + 1] === id)) sliver++; id++; }
      const nrm = R.channel(fr, 'normal'), form = R.channel(fr, 'form'), key = (i) => fr.part[i] < 0 ? -1 : ((nrm[i * 4] * 256 + nrm[i * 4 + 1]) * 256 + nrm[i * 4 + 2]) * 65536 + form[i * 4 + 2] * 256 + form[i * 4 + 3];
      const K = new Float64Array(N); for (let i = 0; i < N; i++) { K[i] = key(i); if (fr.part[i] >= 0 && form[i * 4 + 2] & 128) topbit++; }
      for (let i = 0; i < N; i++) { if (K[i] === -1) continue; px++; if (!(n4(i, W, N).some(j => K[j] === K[i]) || (!F(i) && d4(i, W, N).some(j => K[j] === K[i])))) dots++; }
      for (const c of [64, 128, 200]) for (let i = 0; i < N; i++) { if (fr.part[i] < 0 || fr.snow[i] > c) continue; if (fr.mat[i] === R.MAT.TWIG && !wears(fr, i)) twig++;
        if (F(i) && !n4(i, W, N).some(j => fr.part[j] >= 0 && fr.snow[j] <= c && F(j) && fr.leaf[j] === fr.leaf[i] && (fr.leaf[i] >= 0 || fr.parts[fr.part[j]].m === fr.parts[fr.part[i]].m))) lone++; } });
    return [[sliver === 0, frames + ' frames: ' + sliver + ' of ' + pieces + ' leaf pieces cannot hold a 2 x 2 block'], [dots === 0, dots + ' of ' + px + ' tree px are a single pixel of their own value (lines allowed, dots never)'],
      [lone === 0 && twig === 0, 'snow at three covers: ' + lone + ' lone snowed leaf px, ' + twig + ' snowed twig px on a conifer\'s live limb or on fallen wood'], [topbit === 0, topbit + ' px with the top bit of _form blue set (today\'s reader needs it clear)']];
  },
  steps(k) {     // one normal a leaf; four tones a material at most, five on leaves; no lit dot under five skies
    let maxN = 0, wood = 0, fol = 0, dots = 0, n = 0, wdots = 0; const sp = R.byKey[k];
    for (const h of sp.habits) for (const sh of sp.shapes) { const fr = frame(k, h, 0, sh), W = fr.w, N = W * fr.h, F = isF(fr), nrm = R.channel(fr, 'normal'), per = new Map();
      for (let i = 0; i < N; i++) if (F(i)) { const id = fr.leaf[i] >= 0 ? fr.leaf[i] : -1 - fr.parts[fr.part[i]].m, s = per.get(id) || new Set(); s.add(nrm[i * 4] << 16 | nrm[i * 4 + 1] << 8 | nrm[i * 4 + 2]); per.set(id, s); }
      for (const s of per.values()) maxN = Math.max(maxN, s.size);
      for (const q of ['dawn', 'noon', 'sunset', 'storm', 'night']) { const l = R.light(fr, SKIES[q], { state: sp.dead ? 'bare' : DEF[sh] }), c = (j) => l[j * 4] << 16 | l[j * 4 + 1] << 8 | l[j * 4 + 2], by = new Map();
        for (let i = 0; i < N; i++) { if (fr.part[i] < 0) continue; const s = by.get(fr.mat[i]) || new Set(); s.add(c(i)); by.set(fr.mat[i], s); const same = (j) => fr.part[j] >= 0 && c(j) === c(i); if (F(i)) { n++; if (!n4(i, W, N).some(same)) dots++; } else if (!n4(i, W, N).some(same) && !d4(i, W, N).some(same)) wdots++; }
        for (const [m, s] of by) if (m === 1 || m === 2) fol = Math.max(fol, s.size); else wood = Math.max(wood, s.size); } }
    return [[maxN <= 1, 'most normals on one leaf or one mass\'s dark: ' + maxN], [wood <= R.BANDS && fol <= R.BANDS + 1, 'most lit tones of one material, five skies: wood ' + wood + ', leaves ' + fol], [dots === 0, dots + ' of ' + n + ' lit leaf px are a dot of their own colour; ' + wdots + ' wood px (measured)']];
  },
  lit(k) {       // every state, peak colour and snow cover: no leaf or snow dot
    const sp = R.byKey[k], sky = SKIES.afternoon; let f = 0, s = 0, w = 0, n = 0; const runs = sp.states.map(st => [st, {}]);
    for (let v = 1; v <= (sp.peaks || []).length; v++) runs.push(['peak', { u: { variant: v } }]); for (const c of [0.26, 0.55, 0.9]) runs.push([sp.evergreen ? sp.states[0] : 'bare', { snow: c }]);
    for (const h of sp.habits) for (const [st, lo] of runs) { const fr = frame(k, h, 1 % R.variantsOf(k, h), R.STATES[st].shape === 'full' || !sp.dead ? (sp.evergreen && !sp.dead ? 'full' : R.STATES[st].shape) : 'bare'), l = R.light(fr, sky, Object.assign({ state: st }, lo)), W = fr.w, N = W * fr.h, F = isF(fr), sb = Math.round((lo.snow || 0) * 254), c = (j) => l[j * 4] << 16 | l[j * 4 + 1] << 8 | l[j * 4 + 2];
      for (let i = 0; i < N; i++) { if (fr.part[i] < 0) continue; n++; const same = (j) => fr.part[j] >= 0 && c(j) === c(i); if (n4(i, W, N).some(same)) continue; if (!F(i) && d4(i, W, N).some(same)) continue; if (sb && fr.snow[i] <= sb) s++; else if (F(i)) f++; else w++; } }
    return [[f === 0 && s === 0, runs.length + ' states and covers a habit: ' + f + ' leaf, ' + s + ' snow and ' + w + ' wood px of ' + n + ' are a single pixel of their own colour (leaf and snow must be 0)']];
  },
  hue(k) {       // no tree pixel reads navy or teal, day or night
    const sp = R.byKey[k]; let blue = 0, n = 0; const per = [];
    for (const q in SKIES) { let b = 0; for (const h of sp.habits) for (const st of sp.states) for (const snow of [0, 0.8]) { const fr = frame(k, h, 0, sp.evergreen ? sp.shapes[0] : R.STATES[st].shape), l = R.light(fr, SKIES[q], { state: st, snow }), sb = Math.round(snow * 254);
      for (let i = 0; i < fr.part.length; i++) { if (fr.part[i] < 0 || (snow && fr.snow[i] <= sb)) continue; n++; if (l[i * 4 + 2] >= l[i * 4 + 1] && l[i * 4 + 2] > l[i * 4]) b++; } } blue += b; per.push(q + ' ' + b); }
    return [[blue === 0, blue + ' of ' + n + ' px read blue or teal, every state, bare and snowed, seven skies (' + per.join(', ') + ')']];
  },
  bark(k) {      // bark grain is one step, never two; the lightest never beside the darkest on one limb
    const sp = R.byKey[k]; let far = 0, all = 0; for (const h of sp.habits) for (let v = 0; v < R.variantsOf(k, h); v++) { const fr = frame(k, h, v, sp.shapes[sp.shapes.length - 1]), W = fr.w, N = W * fr.h, B0 = (i) => fr.part[i] >= 0 && fr.parts[fr.part[i]].kind !== 'clump' && fr.mat[i] === R.MAT.BARK;
      for (const q of ['noon', 'sunset', 'overcast']) { const B = R.light(fr, SKIES[q], { state: bareOf(sp) }).band; for (let i = 0; i < N; i++) { if (!B0(i)) continue; for (const j of [i % W < W - 1 ? i + 1 : -1, i + W]) { if (j < 0 || j >= N || !B0(j) || fr.chain[j] !== fr.chain[i]) continue; all++; if (Math.abs(B[i] - B[j]) >= 2) far++; } } } }
    return [[far === 0, far + ' of ' + all + ' neighbouring bark px of one limb two or more tones apart']];
  },
  joined(k) {    // nothing floats, in any shape or sway pose, and every limb starts on wood
    let loose = 0, px = 0, frames = 0, hung = 0, gaps = 0, worst = 0;
    each(k, (fr) => { frames++; hung += fr.hung; const r = loosePieces(fr, null); loose += r.pieces; px += r.px; }, [0, 1, 2, 3]);
    for (const h of R.byKey[k].habits) for (let v = 0; v < R.variantsOf(k, h); v++) { const Ls = R.model(k, { habit: h, variant: v }).limbs.filter(l => !l.spray);
      for (const l of Ls) { if (l.level === 0 && l.a[2] <= 0.5 || l.root || (l.clip && Math.hypot(l.a[0] - l.clip.c[0], l.a[1] - l.clip.c[1]) < 0.1)) continue; let best = 1e9; for (const m of Ls) { if (m === l) continue; for (let s = 0; s <= 24; s++) { const t = s / 24, u = 1 - t, P = [0, 1, 2].map(j => u * u * m.a[j] + 2 * u * t * m.c[j] + t * t * m.b[j]); best = Math.min(best, Math.hypot(P[0] - l.a[0], P[1] - l.a[1], P[2] - l.a[2]) - (m.r0 + (m.r1 - m.r0) * t)); } } if (best > 1.6) gaps++; worst = Math.max(worst, best); } }
    return [[loose === 0, frames + ' frames, four sway poses: ' + loose + ' pieces (' + px + ' px) apart from the trunk\'s; ' + hung + ' leaf px fell for touching nothing (measured)'], [gaps === 0, gaps + ' limbs start off the wood before them; the widest ' + Math.max(0, worst).toFixed(1) + ' px']];
  },
  pivot(k) {     // one cell and one pivot a habit, every shape; the foot stands on the pivot; nothing is cut by the cell
    let cut = 0, noFoot = 0, moved = 0, two = 0; const sp = R.byKey[k], o = [];
    for (const h of sp.habits) { const c = R.cellOf(k, h), s = R.sheetSpec(k, h); for (let v = 0; v < R.variantsOf(k, h); v++) for (const sh of sp.shapes) { const fr = frame(k, h, v, sh), b = M.box(fr); if (!b.n) continue; if (fr.w !== fr.T.cell.w || fr.pivot[0] !== fr.T.cell.pivot[0] || fr.pivot[1] !== fr.T.cell.pivot[1]) two++;
        const l = b.x0 - fr.pivot[0] + c.pivot[0], r = b.x1 - fr.pivot[0] + c.pivot[0], t = b.y0 - fr.pivot[1] + c.pivot[1], d = b.y1 - fr.pivot[1] + c.pivot[1]; if (l < c.windPad || r > c.w - 1 - c.windPad || t < 1 || d > c.h - 2) cut++;
        let foot = false; for (let y = fr.pivot[1] - 4; y < Math.min(fr.h, fr.pivot[1] + 6); y++) for (let x = fr.pivot[0] - 3; x <= fr.pivot[0] + 3; x++) if (fr.part[y * fr.w + x] >= 0) foot = true; if (!foot) noFoot++;
        const row = (f) => { const a = []; for (let x = 0; x < f.w; x++) { const i = (f.pivot[1] - 2) * f.w + x; a.push(M.isW(f, i) && f.parts[f.part[i]].level === 0 ? 1 : 0); } return a.join(''); }; if (!sp.dead && row(frame(k, h, v, sh, 1)) !== row(fr) && !M.foot(fr).hidden) moved++; }
      o.push([s.fits, h + ': cell ' + c.w + ' x ' + c.h + ', pivot ' + c.pivot.join(',') + ', sheet ' + s.w + ' x ' + s.h + (s.fits ? ' fits 2048' : ' IS OVER 2048')]); }
    o.push([cut === 0 && two === 0, cut + ' drawings nearer than ' + R.WIND_PAD + ' px to a side of their cell (the game\'s wind moves a texel that far); ' + two + ' off their tree\'s one pivot']); o.push([noFoot === 0 && moved === 0, noFoot + ' drawings without a foot on the pivot; ' + moved + ' whose foot moves with the sway']); return o;
  },
  seasons(k) {   // the season function is pure, total and staggers
    const sp = R.byKey[k]; let bad = 0, same = 0; const seen = new Set();
    for (let d = 0; d < R.YEAR_DAYS; d += 0.25) for (const u of [0, 0.25, 0.5, 0.75, 0.999]) { const a = R.seasonAt(k, d, u); if (JSON.stringify(a) !== JSON.stringify(R.seasonAt(k, d, u))) same++; if (!sp.ramps[a.state] || !sp.ramps[a.from] || !sp.ramps[a.to] || (sp.shapes.indexOf(a.shape) < 0 && !sp.evergreen) || a.turn < 0 || a.turn > 1) bad++; seen.add(a.state); }
    return [[bad === 0 && same === 0 && seen.size === sp.states.length, bad + ' bad answers, ' + same + ' unrepeatable; states met: ' + [...seen].join(' ')]];
  },
  lamp(k) {      // a lamp lights by mass and distance in the tree's own ramp; a high crown on lower faces, one step
    const sp = R.byKey[k], LP = { east: 2, south: 0.4, up: 2.5, range: 7, intensity: 1.15 }, cap1 = (LP.up + 1) * R.PPU, mr = R.M2PX, M8 = R.M2PX * R.HEIGHT_STEP_M, o = [];
    if (sp.dead) return [[true, 'dead wood: lit as wood']];
    for (const h of sp.habits) { const fr = frame(k, h, 0, 'full'), l = R.light(fr, SKIES.night, { state: 'summer', lamps: [LP] }); let lo = 1e9; for (const P of fr.parts) if (P.kind === 'clump') lo = Math.min(lo, Math.round(P.c[2] / M8) * M8 - mr); const hc = lo > cap1, cap = hc ? (LP.up + 2) * R.PPU : cap1; let f1 = 0, f2 = 0, w = 0, tan = 0, high = 0;
      for (let i = 0; i < l.lamp.length; i++) { const s = l.lamp[i]; if (!s || fr.part[i] < 0) continue; const P = fr.parts[fr.part[i]]; if (P.kind !== 'clump') { w++; continue; } if (s === 2) f2++; else f1++; if (l[i * 4] > l[i * 4 + 1]) tan++; if (P.c[2] - mr > cap) high++; }
      o.push([tan === 0 && high === 0 && !(hc && f2) && (w + f1 + f2 > 0), h + (hc ? ' (high crown: lower faces, one step)' : '') + ': leaves ' + f2 + ' px two steps, ' + f1 + ' one step, wood ' + w + '; ' + tan + ' lit leaf px turned tan, ' + high + ' px too high']); }
    return o;
  },
  shadow(k) {    // the silhouette sheared from the foot: it meets the foot at every sun; no disc
    const sp = R.byKey[k], o = []; let miss = 0, disc = 0, n = 0, wide = 0;
    each(k, (fr) => { const W = fr.w, px = fr.pivot[0], py = fr.pivot[1], tree = (X, Y) => { const x = X + px, y = Y + py; return x >= 0 && y >= 0 && x < W && y < fr.h && fr.part[y * W + x] >= 0; };
      for (const t of [11.5, 16.5, 18.6]) { n++; const c = R.castShadow(fr, WS.at({ time: t })), at = (X, Y) => { const x = X - c.x0, y = Y - c.y0; return x >= 0 && y >= 0 && x < c.w && y < c.h && c.a[y * c.w + x] === 1; }; let meet = 0; for (const [X, Y] of c.foot.px) for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [1, 1], [-1, 1]]) if (!tree(X + a, Y + b) && at(X + a, Y + b)) meet++; if (!meet && c.foot.px.length) miss++; }
      const c = R.castShadow(fr, { sunW: [0, 0, -1] }); const px2 = new Set(); let l = 0, r = 0, xa = 1e9, xb = -1e9, v = 0; for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) if (c.a[y * c.w + x] && !tree(x + c.x0, y + c.y0)) { v++; const X = x + c.x0; px2.add(X + '|' + y); xa = Math.min(xa, X); xb = Math.max(xb, X); if (X < 0) l++; else if (X > 0) r++; }
      if (v && !fr.sp.lying) { const w = (xb - xa + 1) / c.foot.tw; wide = Math.max(wide, w); let mir = 0; for (const q of px2) { const [X, y] = q.split('|'); if (px2.has((xa + xb - +X) + '|' + y)) mir++; } if (w > 1.5 + 2 / c.foot.tw + 0.01 || (l === r && mir / v > 0.9)) disc++; } });
    return [[miss === 0, n + ' shadows over three suns: ' + miss + ' that do not meet the foot'], [disc === 0, 'no sun: the root-flare shade alone, at most ' + wide.toFixed(2) + ' trunk widths, lopsided; ' + disc + ' read as a disc']];
  },
  snowedge(k) {  // wood in snow: a cap always has dark wood of the tree under it, so no limb is all white
    const sp = R.byKey[k], live = sp.evergreen && !sp.dead;   // a conifer: its dead limbs and twigs, the rest of its snow lies on the leaf masses
    let lost = 0, caps = 0, wood = 0, white = 0; for (const h of sp.habits) for (let v = 0; v < R.variantsOf(k, h); v++) { const fr = frame(k, h, v, live ? 'full' : 'bare'), W = fr.w, N = W * fr.h; for (let i = 0; i < N; i++) { if (fr.part[i] >= 0 && fr.snow[i] <= 200) white++; if (!M.isW(fr, i) || (live && !wears(fr, i))) continue; wood++; if (fr.snow[i] > 200) continue; caps++; let j = i; while (j < N && M.isW(fr, j) && fr.snow[j] <= 200) j += W; if (j >= N || !(M.isW(fr, j) || (live && fr.part[j] >= 0))) lost++; } }
    return [[lost === 0, caps + ' px of snow on ' + wood + ' px of ' + (live ? 'dead limbs and twigs' : 'bare wood') + '; ' + lost + ' in a column with no dark ' + (live ? 'tree' : 'wood') + ' under it'], [caps + (sp.dead ? white : 0) > 0, 'snow lies on ' + (live ? 'them' : 'the bare tree')]];
  },
  twigsnow(k) {  // bare twigs hold snow, a conifer's and a dead tree's dead ones too, and at no cover does snow cut wood loose from the tree
    const sp = R.byKey[k], o = []; if (sp.lying || !sp.habits.some(h => sp.shapes.some(s => { const fr = frame(k, h, 0, s); return fr.part.some((p, i) => p >= 0 && fr.mat[i] === R.MAT.TWIG); }))) return [[true, sp.lying ? 'fallen: its limbs hold no line' : 'it has no twigs']];
    for (const h of sp.habits) { const share = [], add = [], thin = []; for (let v = 0; v < R.variantsOf(k, h); v++) for (const s of sp.shapes) { const fr = frame(k, h, v, s), leaf = (i) => fr.parts[fr.part[i]].kind === 'clump', whole = M.pieces(fr, () => true).length;
        for (const c of [64, 128, 200]) add.push(M.pieces(fr, i => leaf(i) || fr.snow[i] > c).length - whole);
        if (s !== (sp.evergreen && !sp.dead ? 'full' : 'bare')) continue; let n = 0, w = 0, lone = 0; for (let i = 0; i < fr.part.length; i++) { if (fr.part[i] < 0 || fr.mat[i] !== R.MAT.TWIG || !wears(fr, i)) continue; n++; if (fr.snow[i] < 255) { w++; if (!n4(i, fr.w, fr.part.length).some(j => fr.part[j] >= 0 && fr.snow[j] < 255)) lone++; } } if (n >= TWIG_FEW) share.push(w / n); thin.push(lone); }
      o.push([share.every(q => q >= TWIG_SNOW[0] && q <= TWIG_SNOW[1]) && add.every(n => n <= 0) && thin.every(n => n === 0), h + ': ' + share.map(pct).join(', ') + (share.length ? ' of the twig px are white under full snow (' + TWIG_SNOW.map(pct).join(' to ') + '); ' : 'hardly a twig; ') + add.reduce((a, b) => a + Math.max(0, b), 0) + ' pieces of wood cut loose at three covers in every leaf state; ' + thin.reduce((a, b) => a + b, 0) + ' lone white px']); } return o;
  },
  snowline(k) {  // a tree that drops its leaves: its thick bare limbs carry a broken white line under full snow
    const sp = R.byKey[k]; if (sp.evergreen || sp.dead) return [[true, 'its snow is pass 6\'s']]; const o = []; let e = 0, w = 0, long = 0, bad = 0; for (const h of sp.habits) for (let v = 0; v < R.variantsOf(k, h); v++) { const s = M.snowLine(R, frame(k, h, v, 'bare')); e += s.edge; w += s.edge * s.share; long = Math.max(long, s.longest); if (s.edge >= 30 && (s.share < 0.6 || s.share > 0.95)) bad++; }
    return e < 30 ? [[true, 'its limbs are too thin to hold a line (' + e + ' px of edge in all)']] : [[bad === 0 && long <= 22, pct(w / e) + ' of ' + e + ' px of upper edge is white on limbs 3 px thick or more (60 to 95 % on every drawing), the longest stretch ' + long + ' px (22 or less); ' + bad + ' drawings outside']];
  },
  southside(k) { // who may stand south of a path: a wood's broadleaves and white pine, whose bare trunks hide nobody
    const sp = R.byKey[k]; if (sp.lying) return [[true, 'lies on the ground']]; const o = []; for (const h of sp.habits) { const d = Array.from({ length: R.variantsOf(k, h) }, (_, v) => M.southOf(R, frame(k, h, v, sp.dead ? 'bare' : 'full'))), must = h === 'mature' && (!sp.conifer || k === 'WhitePine'); o.push([!must || Math.min(...d) >= 4, h + ': nobody is hidden on a path up to ' + d.join(', ') + ' m north of it' + (must ? ' (4 or more)' : '')]); } return o;
  },
  fruit(k) {     // fruit: whole clusters, only on a species that bears, only where it belongs
    const sp = R.byKey[k]; let other = 0, small = 0, pieces = 0; const per = [];
    each(k, (fr, h, v, sh) => { const W = fr.w, N = W * fr.h, F = (i) => fr.part[i] >= 0 && fr.mat[i] === R.MAT.FRUIT, lab = new Uint8Array(N); let c = 0; for (let i0 = 0; i0 < N; i0++) { if (!F(i0) || lab[i0]) continue; if (!sp.fruit) { other++; continue; } const P = [], q = [i0]; lab[i0] = 1; while (q.length) { const i = q.pop(); P.push(i); for (const j of n4(i, W, N)) if (F(j) && !lab[j]) { lab[j] = 1; q.push(j); } } const S = new Set(P); pieces++; c++; if (!P.some(i => S.has(i + 1) && S.has(i + W) && S.has(i + W + 1))) small++; } if (sp.fruit) per.push(sh + ' ' + c); });
    return sp.fruit ? [[small === 0 && pieces > 0, pieces + ' fruit clusters, ' + small + ' that cannot hold a 2 x 2: ' + per.join(', ')]] : [[other === 0, other + ' fruit px on a species that bears none']];
  },
  twopicture(k) { // two pictures a year: at every leaf step nothing floats, nothing is a dot, and the steps nest
    const sp = R.byKey[k]; if (sp.evergreen) return [[true, 'one picture all year']]; const o = []; let loose = 0, lpx = 0, dots = 0, wdots = 0, sliver = 0, n = 0, frames = 0, nest = 0, off = 0; const sh = {}, cov = [];
    for (const h of sp.habits) for (let v = 0; v < R.variantsOf(k, h); v++) { let was = null; const full = R.frame(k, { habit: h, variant: v, shape: 'full' }), area = full.order.reduce((a, q) => a + (q > 0 ? 1 : 0), 0);
      for (const st of R.LEAF_STEPS.filter(l => l.cut > 0 && l.cut < 254)) { const fr = R.twoPicture(k, { habit: h, variant: v, step: st.name }), W = fr.w, N = W * fr.h, F = isF(fr); frames++;
        const r = loosePieces(fr, null); loose += r.pieces; lpx += r.px; let c = 0; for (let i = 0; i < N; i++) if (F(i)) { c++; if (was && !was(i)) nest++; } was = F; (sh[st.name] = sh[st.name] || []).push(c / area); if (Math.abs(c / area - st.share) > 0.08) off++;
        const lab = new Int32Array(N).fill(-1); let id = 0; for (let i0 = 0; i0 < N; i0++) { if (!F(i0) || fr.leaf[i0] < 0 || lab[i0] >= 0) continue; const Lf = fr.leaf[i0], P = [], q = [i0]; lab[i0] = id; while (q.length) { const i = q.pop(); P.push(i); for (const j of n4(i, W, N)) if (lab[j] < 0 && F(j) && fr.leaf[j] === Lf) { lab[j] = id; q.push(j); } } if (!P.some(i => (i % W) < W - 1 && lab[i + 1] === id && lab[i + W] === id && lab[i + W + 1] === id)) sliver++; id++; }
        const nrm = R.channel(fr, 'normal'), form = R.channel(fr, 'form'), K = (i) => fr.part[i] < 0 ? -1 : ((nrm[i * 4] * 256 + nrm[i * 4 + 1]) * 256 + nrm[i * 4 + 2]) * 65536 + form[i * 4 + 2] * 256 + form[i * 4 + 3];
        for (let i = 0; i < N; i++) { const a = K(i); if (a === -1) continue; n++; if (n4(i, W, N).some(j => K(j) === a) || (!F(i) && d4(i, W, N).some(j => K(j) === a))) continue; if (F(i)) dots++; else wdots++; } }
      // the four-picture shapes, for comparison: how much of each the two pictures already hold
      for (const q of ['thin', 'fall']) { const a = frame(k, h, v, q), b = frame(k, h, v, 'bare'); let t = 0, in2 = 0; for (let i = 0; i < a.part.length; i++) { if (a.part[i] < 0) continue; t++; if (full.leaf[i] === a.leaf[i] && full.part[i] >= 0 && full.mat[i] === a.mat[i] || (b.part[i] >= 0 && b.mat[i] === a.mat[i])) in2++; } cov.push(in2 / t); } }
    o.push([loose === 0, frames + ' crowns at the leaf steps between full and bare: ' + loose + ' pieces (' + lpx + ' px) float']); o.push([sliver === 0 && dots === 0, sliver + ' leaf pieces without a 2 x 2, ' + dots + ' leaf dots of ' + n + ' px; ' + wdots + ' wood px alone in a hole (measured)']);
    o.push([nest === 0, nest + ' leaves that go and come back between steps']); o.push([off === 0, 'share of the crown out: ' + Object.keys(sh).map(s => s + ' ' + pct(Math.min(...sh[s])) + ' to ' + pct(Math.max(...sh[s]))).join(', ') + ' (70, 45, 20 %, within 8)']);
    o.push([true, 'of the separate thin and fall pictures\' px, ' + pct(Math.min(...cov)) + ' to ' + pct(Math.max(...cov)) + ' are already in full or bare']);
    let bad = 0; const met = new Set(); for (let d = 0; d < 112; d += 0.25) for (const u of [0, 0.3, 0.7, 1]) { const a = R.leavesAt(k, d, u), b = R.seasonAt(k, d, u); met.add(a.step); if ((b.shape === 'full') !== (a.step === 'full') || (b.shape === 'bare') !== (a.step === 'none')) bad++; } o.push([bad === 0 && met.size === 5, 'over the year a tree meets the steps ' + [...met].join(', ') + '; ' + bad + ' days where a step and the season table disagree']); return o;
  },
  // ---- PASS 7's OWN ------------------------------------------------------------------------------------------
  outlines(k) {  // two drawings of one species are different trees
    const sp = R.byKey[k], con = !!sp.conifer, lim = con ? [0.80, 0.70] : [0.75, 0.60], o = [], D = []; if (sp.dead && sp.pieces) return [[true, 'one-off pieces: compared by eye']];
    for (const h of sp.habits) for (let v = 0; v < R.variantsOf(k, h); v++) D.push([h, v, frame(k, h, v, sp.shapes[0])]);
    for (const same of [true, false]) { let top = 0, at = '', n = 0; for (let i = 0; i < D.length; i++) for (let j = i + 1; j < D.length; j++) { if ((D[i][0] === D[j][0]) !== same) continue; n++; const s = M.shared(D[i][2], D[j][2]); if (s > top) { top = s; at = D[i][0] + ' ' + (D[i][1] + 1) + ' and ' + D[j][0] + ' ' + (D[j][1] + 1); } }
      if (n) o.push([top <= lim[same ? 0 : 1], (same ? 'within a habit' : 'between habits') + ', ' + n + ' pairs: at most ' + top.toFixed(2) + ' shared (' + at + '), limit ' + lim[same ? 0 : 1].toFixed(2)]); }
    return o;
  },
  trunks(k) {    // broadleaf: mature bare for 45 % or more of its height, yard 25 % or less
    const sp = R.byKey[k]; if (sp.conifer || sp.dead) return [[true, 'not a broadleaf']]; const o = [];
    for (const h of sp.habits) { const b = []; for (let v = 0; v < R.variantsOf(k, h); v++) b.push(M.bareTrunk(frame(k, h, v, 'full'))); const ok = h === 'mature' ? Math.min(...b) >= 0.45 : h === 'yard' ? Math.max(...b) <= 0.25 : true; o.push([ok, h + ': bare for ' + b.map(pct).join(', ') + ' of the height' + (h === 'mature' ? ' (45 % or more)' : h === 'yard' ? ' (25 % or less)' : ' (measured)')]); }
    return o;
  },
  headroom(k) {  // a person 1.8 m tall stands under the outer boughs of a broadleaf yard tree
    const sp = R.byKey[k]; if (sp.conifer || sp.dead || !sp.grow.yard) return [[true, 'no broadleaf yard tree']]; const o = [], need = 1.8 * R.PPU;
    for (let v = 0; v < R.variantsOf(k, 'yard'); v++) { const T = R.model(k, { habit: 'yard', variant: v }), out = T.clumps.filter(C => !C.heart && Math.hypot(C.c[0] - 0, C.c[1]) > T.trunkR * 2 + 10); let lo = 1e9; for (const C of out) for (const e of [{ o: [0, 0, 0], r: C.r }, ...C.lobes]) lo = Math.min(lo, C.c[2] + e.o[2] - e.r[2]);
      o.push([lo >= need, 'yard ' + (v + 1) + ': the lowest outer leaf is ' + (lo / R.PPU).toFixed(2) + ' m above the ground (1.80 or more)']); }
    return o;
  },
  coast(k) {     // the crown stands right of the foot by 12 % of its width or more
    const sp = R.byKey[k]; if (!sp.grow.coast) return [[true, 'no coast form']]; const b = []; for (let v = 0; v < R.variantsOf(k, 'coast'); v++) b.push(M.lean(frame(k, 'coast', v, 'full')));
    const hs = b.map((_, v) => { const m = frame(k, 'coast', v, 'full'); return M.box(m).h; }), base = sp.real * R.M2PX * R.CE; return [[Math.min(...b) >= 0.12, 'the crown\'s middle stands ' + b.map(pct).join(', ') + ' of its width right of the foot (12 % or more)'], [hs.every(h => h / base >= 0.30 && h / base <= 0.70), 'height ' + hs.map(h => pct(h / base)).join(', ') + ' of the full-grown tree\'s (a third to two thirds)']];
  },
  masses(k) {    // the largest leaf mass has three times the area of the smallest, or more
    const sp = R.byKey[k]; if (sp.conifer || sp.dead) return [[true, 'not a broadleaf crown']]; return sp.habits.map(h => { const r = []; for (let v = 0; v < R.variantsOf(k, h); v++) { const m = M.masses(R, frame(k, h, v, 'full')); r.push(m[0] / m[m.length - 1]); } return [Math.min(...r) >= 3, h + ': largest over smallest ' + r.map(q => q.toFixed(1)).join(', ') + ' (3 or more)']; });
  },
  feet(k) {      // the foot grips: 1.8 times the trunk on broadleaf yard trees, 1.5 on mature; no level cut
    const sp = R.byKey[k]; if (sp.pieces) return [[true, 'one-off pieces']]; return sp.habits.map(h => { const r = [], lv = [], lim = sp.conifer || sp.dead ? 1.35 : h === 'yard' ? 1.8 : 1.5; let hid = 0; for (let v = 0; v < R.variantsOf(k, h); v++) { const f = M.foot(frame(k, h, v, sp.shapes[0])); if (f.hidden) { hid++; continue; } r.push(f.ratio); lv.push(f.level); }
      return [(!r.length || Math.min(...r) >= lim) && (!lv.length || Math.max(...lv) <= 0.5), h + ': foot over trunk ' + (r.map(q => q.toFixed(2)).join(', ') || '-') + ' (' + lim + ' or more); longest level run ' + (lv.map(pct).join(', ') || '-') + ' of the foot (50 % or less)' + (hid ? '; ' + hid + ' SKIPPED: boughs hide the trunk' : '')]; });
  },
  leafsize(k) {  // the mean leaf never larger, for its crown, than on pass 6's maple, or already the finest leaf pass 6 draws
    const sp = R.byKey[k]; if (sp.dead) return [[true, 'no leaves']]; return sp.habits.map(h => { const r = []; let ok = true; for (let v = 0; v < R.variantsOf(k, h); v++) { const fr = frame(k, h, v, 'full'), l = M.leafSize(fr), b = M.box(fr, M.isC), q = l.side / Math.sqrt(b.w * b.h); r.push(l.px.toFixed(1) + ' px, ' + (100 * q).toFixed(2) + ' %'); if (q > LEAF_MAPLE && l.px > (sp.conifer ? LEAF_FLOOR_CONIFER : LEAF_FLOOR)) ok = false; }
      return [ok, h + ': mean leaf and its side over the crown\'s ' + r.join(' · ') + ' (pass 6\'s maple ' + (100 * LEAF_MAPLE).toFixed(2) + ' %; or no leaf over ' + (sp.conifer ? LEAF_FLOOR_CONIFER : LEAF_FLOOR) + ' px)']; });
  },
  light(k) {     // measured, not judged: the share of leaves in the two darkest tones at noon (pass 6: 0.55-0.67)
    const sp = R.byKey[k]; if (sp.dead) return [[true, '-']]; return sp.habits.map(h => { const r = []; for (let v = 0; v < R.variantsOf(k, h); v++) { const b = M.bands(R, frame(k, h, v, 'full'), SKIES.noon); r.push(b[0] + b[1]); } return [true, h + ': two darkest tones hold ' + r.map(pct).join(', ') + ' of the leaves at noon; sky inside the crown ' + r.map((_, v) => pct(M.open(frame(k, h, v, 'full')))).join(', ')]; });
  },
  litter(k) {    // what lies on the ground: whole leaves, no dots, on the palette; it fills as the crown empties and goes under the snow
    if (!R.LITTER[k]) return [[true, 'drops no leaves']]; const o = [], fr = R.litter(k), W = fr.w, N = W * fr.h, pal = new Set(Object.values(R.PALETTE).map(h => h.toLowerCase())), px = {}, block = new Set(), tone = (i) => fr.mat[i] * 16 + fr.brk[i]; let n = 0, dots = 0, off = 0, up = 0;
    for (let i = 0; i < N; i++) { const l = fr.leaf[i]; if (l < 0) continue; n++; px[l] = (px[l] || 0) + 1; if (i % W < W - 1 && i + W < N && fr.leaf[i + 1] === l && fr.leaf[i + W] === l && fr.leaf[i + W + 1] === l) block.add(l); if (!n4(i, W, N).some(j => fr.leaf[j] >= 0 && tone(j) === tone(i))) dots++; if (fr.occ[i] || Math.abs(fr.nv[i * 3 + 1] + R.CE) > 1e-6) up++; }
    const loose = Object.keys(px).filter(l => !block.has(+l)).length; o.push([n > 0 && loose === 0 && dots === 0 && up === 0, 'the patch: ' + Object.keys(px).length + ' leaves of ' + (n / Object.keys(px).length).toFixed(0) + ' px, ' + loose + ' without a 2 x 2, ' + dots + ' px alone in a tone, ' + up + ' px not lying flat; it covers ' + pct(n / (Math.PI / 4 * (W - 4) * (fr.h - 4))) + ' of the ground under the crown']);
    const lies = (q) => { const a = R.litterAt(k, q); let c = 0; for (let i = 0; i < N; i++) if (a.part[i] >= 0) c++; return c / n; }, steps = R.LEAF_STEPS.map(s => [s.name, lies({ step: s.name }), 1 - s.share]);
    o.push([steps.every(([, a, b], i) => Math.abs(a - b) <= 0.12 && (!i || a > steps[i - 1][1])), 'on the ground: ' + steps.map(([s, a, b]) => s + ' ' + pct(a) + ' (gone from the crown ' + pct(b) + ')').join(', ')]);
    const sn = [0.2, 0.3, 0.6].map(s => lies({ step: 'none', snow: s })); o.push([sn[0] === 1 && sn[1] > 0.05 && sn[1] < 0.95 && sn[2] === 0, 'under snow: ' + sn.map(pct).join(', ') + ' to be seen at 20 %, 30 %, 60 % cover']);
    const cut = (s) => R.leafStep(s).cut, first = R.byKey[k].year.find(y => R.STATES[y[0]].shape === 'fall')[1]; let early = 0, back = 0, lain = 0; for (const u of [0, 0.25, 0.5, 0.75, 1]) { let was = 0, prev = -1; for (let d = first - 20; d < first + 112 - 20; d++) { const day = (d + 112) % 112, own = R.seasonAt(k, day, u).day, c = cut(R.litterOn(k, day, u)); if (own < first && c) early++; if (own >= first && own > prev && c < was) back++; if (c === 254) lain++; was = c; prev = own; } }
    o.push([early === 0 && back === 0 && lain > 0, 'over the year, five trees: ' + early + ' days with leaves down before the first falls or after winter, ' + back + ' on which some climb back, ' + (lain / 5).toFixed(0) + ' days with all of them down']);
    const a = R.channel(fr, 'albedo'); let bits = 0; const bad = (b) => { const M = b.w * b.h, c = (i) => b.rgba[i * 4 + 3] ? b.rgba[i * 4] << 16 | b.rgba[i * 4 + 1] << 8 | b.rgba[i * 4 + 2] : -1; let two = false, z = 0; for (let i = 0; i < M; i++) { if (c(i) < 0) continue; if (!n4(i, b.w, M).some(j => c(j) >= 0)) z++; if (i % b.w < b.w - 1 && i + b.w < M && c(i + 1) >= 0 && c(i + b.w) >= 0 && c(i + b.w + 1) >= 0) two = true; if (!pal.has('#' + c(i).toString(16).padStart(6, '0'))) z++; } const tones = new Set(); for (let i = 0; i < M; i++) if (c(i) >= 0) { tones.add(c(i)); if ((c(i) & 255) > (c(i) >> 16) + 12) z++; } return z || !two || tones.size !== 1; };
    for (let i = 0; i < N; i++) if (a[i * 4 + 3] && !pal.has('#' + [0, 1, 2].map(q => a[i * 4 + q].toString(16).padStart(2, '0')).join(''))) off++; for (let f = 0; f < 4; f++) { for (let v = 0; v <= (R.byKey[k].peaks || []).length; v++) if (bad(R.leafBit(k, f, { variant: v }))) bits++; if (bad(R.snowBit(f))) bits++; }
    const h = () => sha1(R.channel(R.litter(k), 'form')); o.push([off === 0 && bits === 0 && h() === h(), off + ' px off the palette; ' + bits + ' frames of the falling leaf or the snow with a loose px, no 2 x 2, a second tone or a blue one; drawn twice, the same bytes']); return o;
  },
  same(k) {      // the same seed draws the same tree: two bakes, from cold, byte for byte
    const sp = R.byKey[k], h = sp.habits[0], bake = () => { R.clearCache(); const H = crypto.createHash('sha256'); for (const hb of sp.habits) for (const sh of bakedShapes(sp)) { const v = R.variantsOf(k, hb) - 1, fr = R.frame(k, { habit: hb, variant: v, shape: sh }); for (const c of ['albedo', 'normal', 'form', 'snow']) H.update(Buffer.from(R.channel(fr, c).buffer)); } return H.digest('hex'); }; const a = bake(), b = bake();
    return [[a === b, 'two cold bakes: ' + a.slice(0, 16) + (a === b ? ' twice' : ' and ' + b.slice(0, 16))]];
  },
};
const LEAF_MAPLE = 0.0200, LEAF_FLOOR = 9.0, LEAF_FLOOR_CONIFER = 11.0;
const TWIG_SNOW = [0.12, 0.45], TWIG_FEW = 60;       // the share of a tree's bare or dead twig px that is white at full cover, where it has that many
// pieces of a drawing (8-connected) that do not reach the foot; `keep` (or null) says which pixels are there
function loosePieces(fr, keep) {
  const W = fr.w, N = W * fr.h, on = (i) => fr.part[i] >= 0 && (!keep || keep(i)), lab = new Uint8Array(N); let foot = -1, bd = 1e9; for (let i = 0; i < N; i++) if (on(i)) { const d = Math.hypot(i % W - fr.pivot[0], (i / W | 0) - fr.pivot[1]); if (d < bd) { bd = d; foot = i; } }
  if (foot < 0) return { pieces: 0, px: 0 }; const fill = (i0) => { const q = [i0]; let n = 0; lab[i0] = 1; while (q.length) { const i = q.pop(); n++; for (const j of n4(i, W, N).concat(d4(i, W, N))) if (!lab[j] && on(j)) { lab[j] = 1; q.push(j); } } return n; }; fill(foot); let pieces = 0, px = 0; for (let i = 0; i < N; i++) if (on(i) && !lab[i]) { pieces++; px += fill(i); } return { pieces, px };
}

const ALL = {
  contract() {   // what the game depends on is what pass 6 has
    const o = []; (0, eval)(fs.readFileSync(path.join(RIGS, 'treeIsoRig6.js'), 'utf8')); const P = globalThis.TreeRig6, eq = (n, a, b) => o.push([JSON.stringify(a) === JSON.stringify(b), n + (JSON.stringify(a) === JSON.stringify(b) ? ' as in pass 6' : ': ' + JSON.stringify(a) + ' != pass 6 ' + JSON.stringify(b))]);
    for (const c of ['PPU', 'SCALE', 'ELEV', 'BANDS', 'BAND_CUT', 'YEAR_DAYS', 'MAT', 'MAT_KEYS', 'MAT_ALL', 'SNOW_RAMP', 'STAGES', 'STATES', 'SNOW_WIND', 'HEIGHT_STEP_M', 'EAST_STEP_M', 'KEYLINE_DEFAULT', 'REF_KEY']) eq(c, R[c], P[c]);
    let tones = 0; for (const t in P.PALETTE) if (R.PALETTE[t] !== P.PALETTE[t]) tones++; const add = Object.keys(R.PALETTE).filter(t => !(t in P.PALETTE)); o.push([tones === 0 && add.length <= 4, 'the palette keeps pass 6\'s ' + Object.keys(P.PALETTE).length + ' tones and adds ' + add.length + ' (at most 4): ' + add.map(t => t + ' ' + R.PALETTE[t]).join(', ')]);
    for (const s of P.SPECIES) { const m = R.byKey[s.key]; if (!m) { o.push([false, s.key + ' is missing']); continue; } eq(s.key + ' true metres', [m.real, m.crown, m.dbh], [s.real, s.crown, s.dbh]); eq(s.key + ' year table', [m.year, m.turnDays, m.stagger], [s.year, s.turnDays, s.stagger]); eq(s.key + ' states', m.states, s.states); eq(s.key + ' ramp rows', R.rampRows(s.key), P.rampRows(s.key));
      let d = 0; for (let day = 0; day < 112; day += 0.5) for (const u of [0.1, 0.5, 0.9]) if (JSON.stringify(R.seasonAt(s.key, day, u)) !== JSON.stringify(P.seasonAt(s.key, day, u)) || R.peakOf(s.key, u) !== P.peakOf(s.key, u)) d++; o.push([d === 0, s.key + ': seasonAt and the peak pick answer as pass 6 on 672 days and trees (' + d + ' differ)']); }
    let threw = 0; for (const f of [() => R.frame('NoSuchTree'), () => R.frame('RedMaple', { habit: 'nosuch' })]) try { f(); } catch (e) { threw++; } o.push([threw === 2, 'an unknown species or habit throws']);
    const src = fs.readFileSync(path.join(RIGS, 'treeIsoRig7.js'), 'utf8').replace(/\/\*[\s\S]*?\*\//g, '').replace(/\/\/.*$/gm, ''); o.push([!/Math\.random|Date\.|new Date|performance\.|require\(|import\s|await |async |TreeRig4|TreeMaps4|TreeRig6/.test(src), 'the rig uses no clock, no unseeded random, no package, nothing awaited, and no older rig']);
    return o;
  },
  greens() {     // no two species share both their mid and their lit summer tone
    const o = [], by = new Map(); for (const k of KEYS) { const sp = R.byKey[k]; if (sp.dead) continue; const r = R.rampOf(k, 'summer').folA, id = r[2] + ' / ' + r[3]; by.set(id, (by.get(id) || []).concat(k)); } for (const [id, ks] of by) o.push([ks.length === 1, id + ': ' + ks.join(', ')]); return o;
  },
  memory() {     // the whole of pass 7 against today's eleven
    const o = []; let t = 0, t4 = 0; for (const k of KEYS) { const sp = R.byKey[k], c = []; let s = 0; for (const h of sp.habits) { const q = R.sheetSpec(k, h), b = q.w * q.h * BYTES * bakedShapes(sp).length / 1e6; s += b; t4 += q.w * q.h * BYTES * sp.shapes.length / 1e6; c.push(h + ' ' + q.variants + ' x ' + q.cell.join(' x ') + ' x ' + bakedShapes(sp).length + ' = ' + b.toFixed(2)); } t += s; o.push([true, k + ' ' + s.toFixed(2) + ' MB: ' + c.join(' · ')]); }
    { let g = 0; for (const k of Object.keys(R.LITTER)) { const f = R.litter(k); g += f.w * f.h * BYTES / 1e6 + R.BIT_CELL[0] * R.BIT_CELL[1] * 16 * (1 + (R.byKey[k].peaks || []).length) / 1e6; } g += R.SNOW_CELL[0] * R.SNOW_CELL[1] * 16 / 1e6; t += g; t4 += g; o.push([true, 'what falls ' + g.toFixed(2) + ' MB: a ground patch and a falling leaf for each leaf-dropping tree, and a clump of snow']); }
    o.unshift([t + (globalThis.__extraMB || 0) <= LIMIT_MB, 'the whole of pass 7: ' + t.toFixed(2) + ' MB of ' + LIMIT_MB + ' at ' + BYTES + ' bytes a px, two pictures a leaf-dropping tree (with four pictures it would be ' + t4.toFixed(2) + ')']); return o;
  },
  footprints() { // every piece of dead wood has its shape on the ground, and it is where the wood lies
    const o = []; for (const k of KEYS) { const sp = R.byKey[k]; if (!sp.dead) continue; for (const h of sp.habits) for (let v = 0; v < R.variantsOf(k, h); v++) { const F = R.footprintOf(k, { habit: h, variant: v }), T = R.model(k, { habit: h, variant: v }), P = R.PPU; let out = 0, n = 0, len = 0;
      const dist = (x, y, q) => { const a = q.at || q.from, b = q.at || q.to, dx = b[0] - a[0], dy = b[1] - a[1], L = dx * dx + dy * dy, t = L ? Math.max(0, Math.min(1, ((x - a[0]) * dx + (y - a[1]) * dy) / L)) : 0; return Math.hypot(x - a[0] - dx * t, y - a[1] - dy * t) - q.radius; }, pts = [];
      for (const l of T.limbs) { if (l.dead || l.root || l.level > 0 || Math.max(l.r0, l.r1) < 2.5) continue; for (let i = 0; i <= 8; i++) { const t = i / 8, u = 1 - t, p = [0, 1, 2].map(j => u * u * l.a[j] + 2 * u * t * l.c[j] + t * t * l.b[j]), rad = l.r0 + (l.r1 - l.r0) * t; if (p[2] - rad > (sp.lying ? 6 : 1)) continue; n++; pts.push([p[0] / P, p[1] / P]); if (!F.some(q => dist(p[0] / P, p[1] / P, q) <= 1.5 / P)) out++; } }
      let bare = 0; for (const q of F) if (q.kind === 'capsule') { len = Math.max(len, Math.hypot(q.to[0] - q.from[0], q.to[1] - q.from[1])); if (k === 'RootPlate' && q === F[0]) continue; for (let i = 0; i <= 20; i++) { const x = q.from[0] + (q.to[0] - q.from[0]) * i / 20, y = q.from[1] + (q.to[1] - q.from[1]) * i / 20; if (!pts.some(p => Math.hypot(p[0] - x, p[1] - y) < 0.35)) bare++; } }
      o.push([F.length > 0 && n > 0 && out === 0 && bare === 0, k + ' ' + (v + 1) + ': ' + F.map(q => q.kind + (q.at ? ' of ' + q.radius + ' m' : ' ' + Math.hypot(q.to[0] - q.from[0], q.to[1] - q.from[1]).toFixed(2) + ' m long, ' + q.radius + ' m to a side') + ', ' + q.height + ' m high').join(' + ') + '; ' + out + ' of ' + n + ' points where thick wood touches the ground lie outside it, ' + bare + ' of it with no wood']); } }
    return o;
  },
  // every new rule, broken on purpose in memory: its check must then fail
  broken() {
    const o = [], tryIt = (name, spoil, run) => { const undo = spoil(); R.clearCache(); MEMO.clear(); let r; try { r = run(); } finally { undo(); R.clearCache(); MEMO.clear(); } const f = r.filter(q => !q[0]); o.push([f.length > 0, name + ' → ' + (f.length ? 'fails, as it should: ' + f[0][1] : 'STILL PASSES')]); };
    const set = (obj, key, val) => { const was = obj[key]; obj[key] = val; return () => { obj[key] = was; }; }, G = (k, h) => R.byKey[k].grow[h];
    tryIt('outlines: a species\' second drawing given the first one\'s frame', () => { const f = R.frame; R.frame = (k, q) => f(k, Object.assign({}, q, { variant: 0 })); return () => { R.frame = f; }; }, () => PER.outlines('WhiteSpruce'));
    tryIt('trunks: the maple\'s crown let down to a quarter of its height in the wood', () => set(G('RedMaple', 'mature'), 'clear', 0.25), () => PER.trunks('RedMaple'));
    tryIt('headroom: the yard maple\'s crown let down to 4 % of its height', () => { const g = G('RedMaple', 'yard'), was = Object.assign({}, g), v = g.v; Object.assign(g, { clear: 0.04, belly: 0, v: v.map(q => Object.assign({}, q, { clear: 0.04 })) }); return () => Object.assign(g, was); }, () => PER.headroom('RedMaple'));
    tryIt('coast: the white spruce grown without the wind', () => set(G('WhiteSpruce', 'coast'), 'sweep', null), () => PER.coast('WhiteSpruce'));
    tryIt('masses: every leaf mass of the maple one size', () => set(G('RedMaple', 'mature'), 'sizes', G('RedMaple', 'mature').sizes.map(() => 0.3)), () => PER.masses('RedMaple'));
    tryIt('feet: the maple\'s roots cut to stubs', () => set(G('RedMaple', 'yard'), 'roots', { n: 3, reach: -0.4, rise: 0.3 }), () => PER.feet('RedMaple'));
    { const ks = KEYS.filter(k => !R.byKey[k].dead); if (ks.length > 1) tryIt('greens: one species given another\'s summer', () => set(R.byKey[ks[1]].ramps, 'summer', R.byKey[ks[0]].ramps.summer), () => ALL.greens()); }
    tryIt('leafsize: the broad leaf put on the small apple', () => set(G('AppleTree', 'yard'), 'grain', 'broad'), () => PER.leafsize('AppleTree'));
    tryIt('memory: 70 MB more', () => { globalThis.__extraMB = 70; return () => { globalThis.__extraMB = 0; }; }, () => ALL.memory());
    tryIt('same: a tree that remembers how often it was drawn', () => { const f = R.frame; let n = 0; R.frame = (k, q) => { const fr = f(k, q); fr.snow[fr.pivot[1] * fr.w + fr.pivot[0]] = n++ & 63; fr.part[fr.pivot[1] * fr.w + fr.pivot[0]] = 0; return fr; }; return () => { R.frame = f; }; }, () => PER.same('WhiteSpruce'));
    tryIt('twopicture: the hold numbers scattered leaf by leaf', () => { const f = R.twoPicture; R.twoPicture = (k, q) => { const cut = R.leafStep(q.step).cut, full = R.frame(k, { habit: q.habit, variant: q.variant, shape: 'full' }), fr = R.frame(k, { habit: q.habit, variant: q.variant, shape: 'bare' }), off = fr.parts.length; fr.parts = fr.parts.concat(full.parts); for (let i = 0; i < fr.part.length; i++) { const n = full.leaf[i] >= 0 ? 1 + (full.leaf[i] * 7919) % 254 : full.order[i]; if (!full.order[i] || n <= cut) continue; fr.part[i] = full.part[i] + off; for (const c of ['face', 'mat', 'occ', 'brk', 'order', 'leaf', 'depth', 'snow', 'hz']) fr[c][i] = full[c][i]; for (let c = 0; c < 3; c++) fr.nv[i * 3 + c] = full.nv[i * 3 + c]; } return fr; }; return () => { R.twoPicture = f; }; }, () => PER.twopicture('MountainAsh'));
    tryIt('litter: the leaves on the ground cut to crumbs', () => { const f = R.litter; R.litter = (k) => { const fr = f(k); for (let i = 0; i < fr.leaf.length; i++) if (i % 3 || (i / fr.w | 0) % 2) { fr.leaf[i] = -1; fr.part[i] = -1; } return fr; }; return () => { R.litter = f; }; }, () => PER.litter('RedMaple'));
    tryIt('twigsnow: every twig white right through', () => { const f = R.frame; R.frame = (k, q) => { const fr = f(k, q); fr.snow = fr.snow.map((s, i) => fr.part[i] >= 0 && fr.mat[i] === R.MAT.TWIG && (i % fr.w) % 9 < 3 ? 128 : s); return fr; }; return () => { R.frame = f; }; }, () => PER.twigsnow('WhiteBirch'));
    tryIt('twigsnow: a dead spruce with no snow on its twigs', () => { const f = R.frame; R.frame = (k, q) => { const fr = f(k, q); fr.snow = fr.snow.map((s, i) => fr.part[i] >= 0 && fr.mat[i] === R.MAT.TWIG && fr.sp.dead ? 255 : s); return fr; }; return () => { R.frame = f; }; }, () => PER.twigsnow('DeadSpruce'));
    tryIt('snowline: the snow brushed off every limb', () => { const f = R.frame; R.frame = (k, q) => { const fr = f(k, q); fr.snow = fr.snow.map((s, i) => fr.part[i] >= 0 && fr.parts[fr.part[i]].kind === 'limb' ? 255 : s); return fr; }; return () => { R.frame = f; }; }, () => PER.snowline('RedOak'));
    tryIt('southside: the wood maple grown as the yard one', () => set(R.byKey.RedMaple.grow, 'mature', Object.assign({}, G('RedMaple', 'yard'), { v: [0, 1, 0, 1].map(i => G('RedMaple', 'yard').v[i]) })), () => PER.southside('RedMaple'));
    tryIt('footprints: a fallen trunk that lost its footprint', () => { const f = R.footprintOf; R.footprintOf = () => []; return () => { R.footprintOf = f; }; }, () => ALL.footprints());
    return o;
  },
  // THE BAKE: _treeBake7.js run whole, in memory, and what it writes against the sidecars; then thin and fall on request
  async bakes() {
    const W = require('./write.js'), got = {}, o = []; let text = null, bad = 0, r = null; (0, eval)(fs.readFileSync(path.join(RIGS, '_treeBake7.js'), 'utf8'));
    r = await globalThis.TREE_BAKE7({ dir: 'bake/', writeText: async (p, t) => { text = t; }, writePng: async (p, w, h, b) => { got[p] = [w, h]; if (b.length !== w * h * 4) bad++; } });
    const want = KEYS.reduce((n, k) => n + 1 + R.byKey[k].habits.length * 5 * bakedShapes(R.byKey[k]).length + (R.LITTER[k] ? 6 : 0), 1); o.push([r.files === want && Object.keys(got).length === want && bad === 0, 'the bake runs whole: ' + r.files + ' PNGs (want ' + want + ': five a shape, two shapes for a leaf-dropper, one for the rest, a ramp table a species, six for what falls from a leaf-dropper and one for the snow); ' + bad + ' with a buffer that is not w x h x 4']);
    o.push([r.over.length === 0, 'sheets over 2048 px: ' + (r.over.join(', ') || 'none') + '; the widest ' + Math.max(...Object.values(got).map(q => q[0])) + ' px, the tallest ' + Math.max(...Object.values(got).map(q => q[1])) + ' px']);
    const J = JSON.parse(text); let n = 0; const miss = [], stale = [], rigSha = sha(path.join(RIGS, 'treeIsoRig7.js'));
    for (const k of KEYS) { if (!fs.existsSync(W.FILE(k))) { miss.push(k + ' has no sidecar: node checks/run.js sidecars'); continue; } const sc = JSON.parse(fs.readFileSync(W.FILE(k), 'utf8')), js = J.species[k], cmp = (what, a, b) => { n++; if (JSON.stringify(a) !== JSON.stringify(b)) miss.push(k + ' ' + what + ': bake ' + JSON.stringify(a) + ', sidecar ' + JSON.stringify(b)); };
      if (sc.derivedFromRigSha256 !== rigSha) stale.push(k); cmp('shapes', js.shapes, sc.SHAPES); cmp('habits', js.habits, Object.keys(sc.HABITS)); cmp('ramp rows', js.rampRows, Object.keys(sc.RAMPS.by_state)); for (const row of js.rampRows) cmp('ramp ' + row, js.ramps[row], sc.RAMPS.by_state[row]); if (R.LITTER[k]) { const F = J.falls.species[k]; cmp('litter cell', F.cell, sc.LITTER.cell_px); cmp('litter pivot', F.pivot, sc.LITTER.pivot_px); cmp('litter sheet', got['bake/' + k + '_litter_form.png'], F.cell); }
      cmp('ramp table', got['bake/' + k + '_ramps.png'], [R.matKeysOf(k).length * 4, js.rampRows.length]);
      for (const h of js.habits) { const t = J.trees[k + '/' + h], S = sc.HABITS[h].SPRITE; cmp(h + ' drawings', t.drawings, sc.HABITS[h].drawings); cmp(h + ' cell', t.cell, S.cell_px); cmp(h + ' pivot', t.pivot, S.pivot_px); cmp(h + ' anchor', t.trunkAnchor, S.trunk_anchor); cmp(h + ' sheet', t.sheet, S.sheet_px); if (t.footprints) cmp(h + ' footprints', t.footprints, sc.HABITS[h].FOOTPRINT.map(q => q.shapes));
        for (const sh of t.shapes) for (const c of ['', '_mask', '_normal', '_form', '_snow']) cmp(h + ' ' + sh + c, got['bake/' + k + '_' + h + '_' + sh + c + '.png'], t.sheet); } }
    o.push([miss.length === 0, 'bake against the sidecars (shapes, habits, drawings, cell, pivot, anchor, sheet sizes, ramps, footprints): ' + (n - miss.length) + ' of ' + n + ' agree' + (miss.length ? '; ' + miss.slice(0, 5).join('; ') : '')]); o.push([stale.length === 0, 'every sidecar was written from this rig' + (stale.length ? ': NOT ' + stale.join(', ') : '')]);
    const four = {}; let top = 0; await globalThis.TREE_BAKE7({ dir: 'q/', year: 'four', species: ['WhiteBirch', 'AppleTree'], channels: ['albedo', 'form'], writeText: async () => {}, writePng: async (p, w, h, b) => { four[p] = 1; if (/_form/.test(p)) for (let i = 2; i < b.length; i += 4) if (b[i] & 128) top++; } });
    o.push([['WhiteBirch_mature_thin.png', 'WhiteBirch_coast_fall_form.png', 'AppleTree_yard_thin.png', 'AppleTree_yard_fall.png'].every(f => four['q/' + f]), 'thin and fall are still written on request (year: "four")']); o.push([top === 0, 'the top bit of form B is clear in every form sheet of that bake (' + top + ' px)']);
    return o;
  },
  sums() {
    const f = path.join(KIT, 'SHA256SUMS.txt'); if (!fs.existsSync(f)) return [[false, 'SHA256SUMS.txt is missing: node checks/run.js sums']];
    return fs.readFileSync(f, 'utf8').trim().split('\n').map(l => { const [h, rel] = l.split('  '), p = path.resolve(KIT, rel); if (!fs.existsSync(p)) return [false, rel + ' is missing']; const head = fs.readFileSync(p).subarray(0, 200).toString('latin1'), ptr = /^version https:\/\/git-lfs/.test(head) && /oid sha256:([0-9a-f]{64})/.exec(head); return [ptr ? ptr[1] === h : sha(p) === h, rel + (ptr ? ' (an LFS pointer: its own sum compared)' : '')]; });
  },
};
module.exports = { PER, ALL, R, KEYS, frame, loosePieces };

// ---- the runner ------------------------------------------------------------------------------------------------
async function main() {
  const args = process.argv.slice(2), oi = args.indexOf('--only'); let keys = KEYS; if (oi >= 0) { keys = args[oi + 1].split(','); args.splice(oi, 2); }
  if (args[0] === '--child') { const job = JSON.parse(args[1]), out = []; for (const c of job.checks) { let r; try { r = await (job.key ? PER[c](job.key) : ALL[c]()); } catch (e) { r = [[false, 'threw: ' + (e.stack || e).split('\n').slice(0, 3).join(' | ')]]; } out.push([c, job.key, r]); } process.stdout.write(JSON.stringify(out)); return; }
  if (args[0] === 'table') return console.log(require('./write.js').table());
  for (const cmd of ['sidecars', 'bake']) if (args[0] === cmd) return require('./write.js')[cmd](args[1]);
  if (args[0] === 'sums' && args.length === 1) return require('./write.js').sums();
  const want = args.length ? args : Object.keys(PER).concat(Object.keys(ALL)), per = want.filter(c => PER[c]), all = want.filter(c => ALL[c]), jobs = [];
  const unknown = want.filter(c => !PER[c] && !ALL[c]); if (unknown.length) { console.error('no such check: ' + unknown.join(' ')); process.exit(2); }
  // `same` clears the caches, so it runs last in its child
  if (per.length) for (const key of keys) { const h = Math.ceil(per.length / 2), srt = per.slice().sort((a, b) => (a === 'same') - (b === 'same')); jobs.push({ key, checks: srt }); }
  for (const c of all) jobs.unshift({ checks: [c] });
  const res = {}, N = +(process.env.JOBS || Math.min(4, os.cpus().length)); let at = 0; const t0 = Date.now();
  await Promise.all(Array.from({ length: N }, async () => { while (at < jobs.length) { const j = jobs[at++]; const txt = await new Promise((ok) => cp.execFile(process.execPath, [__filename, '--child', JSON.stringify(j)], { maxBuffer: 1 << 27 }, (e, so, se) => ok(so || JSON.stringify(j.checks.map(c => [c, j.key, [[false, 'child died: ' + se.slice(-300)]]]))))); for (const [c, k, r] of JSON.parse(txt)) (res[c] = res[c] || []).push([k, r]); } }));
  let bad = 0; fs.mkdirSync(path.join(__dirname, 'out'), { recursive: true });
  for (const c of want) { const rows = (res[c] || []).sort((a, b) => KEYS.indexOf(a[0]) - KEYS.indexOf(b[0])).flatMap(([k, r]) => r.map(([ok, t]) => [ok, (k ? k + ' · ' : '') + t])), f = rows.filter(r => !r[0]); bad += f.length;
    if (c !== 'sums' && oi < 0) fs.writeFileSync(path.join(__dirname, 'out', c + '.txt'), rows.map(([ok, t]) => (ok ? 'ok    ' : 'FAIL  ') + t).join('\n') + '\n'); console.log((f.length ? 'FAIL ' : 'ok   ') + c.padEnd(11) + (rows.length - f.length) + ' of ' + rows.length); for (const r of f.slice(0, 12)) console.log('       ' + r[1]); }
  console.log((bad ? bad + ' FAILED' : 'all passed') + ' in ' + ((Date.now() - t0) / 1000).toFixed(0) + ' s'); process.exit(bad ? 1 : 0);
}
if (require.main === module) main();
