#!/usr/bin/env node
// Tree kit checks, pass 6 — Node 18+, no packages. Run from anywhere:
//   node checks/run.js            every check → checks/out/<name>.txt, one line each; exit 1 on any failure
//   node checks/run.js sidecars   (re)write docs/art/rigs/gameplay/trees/treeIsoRig6.<Species>.gameplay.json
//   node checks/run.js sums       (re)write SHA256SUMS.txt        ·  node checks/run.js bake <dir>   a full bake
//   (the `bakes` check runs the same full bake in memory, writes nothing, and holds it against the sidecars)
'use strict';
const fs = require('fs'), path = require('path'), crypto = require('crypto'), L = require('./lib.js');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..', 'rigs');
for (const f of ['weatherSky.js', 'treeIsoRig4.js', 'treeMaps4.js', 'treeIsoRig6.js', '_treeBake6.js']) (0, eval)(fs.readFileSync(path.join(RIGS, f), 'utf8'));
const R = globalThis.TreeRig6, R4 = globalThis.TreeRig4, WS = globalThis.WeatherSky;
const sha = (p) => crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const KEYS = R.SPECIES.map(s => s.key), DEF = { full: 'summer', thin: 'leafout', fall: 'fall', bare: 'bare' };
const eachFrame = (fn, sway, extra) => { for (const k of KEYS) for (const st of R.STAGE_KEYS) for (const sh of R.byKey[k].shapes) for (let v = 0; v < R.VARIANTS; v++) for (const f of (sway ? [0, 1, 2, 3] : [0])) fn(R.frame(k, { stage: st, shape: sh, variant: v, sway: f, wind: 0.8, ...(extra || {}) }), k, st, sh, v, f); };
const CHECKS = {
  contract() {   // what the game depends on is what pass 4 has
    const o = []; const eq = (n, a, b) => o.push([JSON.stringify(a) === JSON.stringify(b), n + ': ' + JSON.stringify(a) + (JSON.stringify(a) === JSON.stringify(b) ? '' : ' != pass 4 ' + JSON.stringify(b))]);
    eq('PPU', R.PPU, R4.PPU); eq('SCALE', R.SCALE, R4.SCALE); eq('ELEV', R.ELEV, R4.ELEV); eq('STAGES', R.STAGES, R4.STAGES); eq('VARIANTS', R.VARIANTS, R4.VARIANTS); eq('KEYLINE_DEFAULT', R.KEYLINE_DEFAULT, R4.KEYLINE_DEFAULT);
    const own = (k) => !!R.byKey[k].form4;   // a species pass 6 adds (the apple): its form is pass 4's builder drawing pass 6's form4, lent in memory
    for (const k of KEYS) { const a = R.byKey[k];
      if (own(k)) { o.push([!R4.SPECIES.some(s => s.key === k), k + ' is pass 6\'s own species: not in pass 4\'s species list (pass 4 and what the game bakes from it are untouched); its form is drawn by pass 4\'s builder from pass 6\'s form4, lent by key in memory']); continue; }
      const b = R4.byKey[k]; o.push([!!b, k + ' is a pass 4 species key']); if (b) { eq(k + ' true height m', a.real, b.real); eq(k + ' true crown m', a.crown, b.crown); eq(k + ' true dbh m', a.dbh, b.dbh); eq(k + ' latin', a.latin, b.latin); } }
    for (const k of KEYS) for (const st of R.STAGE_KEYS) { const s = R.sheetSpec(k, R.STAGES[st]); o.push([s.fits, k + '/' + st + ' cell ' + s.cell.join('x') + ' pivot ' + s.pivot.join(',') + ' sway sheet ' + s.w + 'x' + s.h + ' fits 2048']); eq(k + '/' + st + ' metres', s.metres, +((own(k) ? R.byKey[k] : R4.byKey[k]).real * R4.SCALE * R.STAGES[st]).toFixed(2)); }
    let threw = false; try { R.sheetSpec('RedMaple', 'mature'); } catch (e) { threw = true; } o.push([threw, 'sheetSpec refuses a stage NAME (pass 4 returned a degenerate cell)']);
    threw = false; try { R.frame('NoSuchTree'); } catch (e) { threw = true; } o.push([threw, 'an unknown species key throws (pass 4 drew the default tree)']);
    return o;
  },
  palette() {    // every ramp tone and every albedo pixel is a palette tone
    const o = [], pal = new Set(Object.values(R.PALETTE).map(h => h.toLowerCase())), used = new Set();
    for (const k of KEYS) for (const [, st, v] of R.rampRows(k)) { const r = R.rampOf(k, st, { variant: v }); for (const m of R.matKeysOf(k)) if (r[m]) for (const t of r[m]) { o.push([t in R.PALETTE, k + ' ' + st + ' ' + m + ' tone ' + t]); used.add(t); } }
    let off = 0, n = 0;
    eachFrame((fr, k) => { for (const st of R.byKey[k].states) { if (R.STATES[st].shape !== fr.shape) continue; const a = R.channel(fr, 'albedo', { state: st }); for (let i = 0; i < a.length; i += 4) { if (!a[i + 3]) continue; n++; if (a[i + 3] !== 255) off++; const h = '#' + [a[i], a[i + 1], a[i + 2]].map(v => v.toString(16).padStart(2, '0')).join(''); if (!pal.has(h)) off++; } } });
    o.push([off === 0, n + ' albedo pixels over every species, stage, shape, state and variant: ' + off + ' off the palette or not binary alpha']);
    const ext = [...used].filter(t => R.PALETTE_EXTENSION.includes(t));
    o.push([true, 'tones used: ' + used.size + ' (' + (used.size - ext.length) + ' from the 22-colour master ramp, ' + ext.length + ' tree extension: ' + ext.join(' ') + ')']);
    return o;
  },
  shapes() {     // leaves are clusters; nothing the engine can tell apart is a single pixel
    const o = []; let frames = 0, pieces = 0, sliver = 0, dots = 0, px = 0, lv = 0, loneSnow = 0, twigSnow = 0, removed = 0;
    eachFrame((fr) => { frames++; lv += fr.leaves; removed += fr.removed; const W = fr.w, N = W * fr.h, isF = (i) => fr.part[i] >= 0 && fr.parts[fr.part[i]].kind === 'clump';
      // CLUSTER: every connected piece of one leaf holds a 2 x 2 block of that leaf
      const lab = new Int32Array(N).fill(-1), st = []; let id = 0;
      for (let i0 = 0; i0 < N; i0++) { if (!isF(i0) || fr.leaf[i0] < 0 || lab[i0] >= 0) continue; const L = fr.leaf[i0], P = []; lab[i0] = id; st.push(i0);
        while (st.length) { const i = st.pop(); P.push(i); const x = i % W; for (const j of [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W]) if (j >= 0 && j < N && lab[j] < 0 && isF(j) && fr.leaf[j] === L) { lab[j] = id; st.push(j); } }
        pieces++; if (!P.some(i => (i % W) < W - 1 && lab[i + 1] === id && lab[i + W] === id && lab[i + W + 1] === id)) sliver++; id++; }
      // NO DOTS: the engine tells pixels apart by normal, form B (material, step, self-shadow) and form A (turn order)
      const nrm = R.channel(fr, 'normal'), form = R.channel(fr, 'form'), key = (i) => fr.part[i] < 0 ? -1 : ((nrm[i * 4] * 256 + nrm[i * 4 + 1]) * 256 + nrm[i * 4 + 2]) * 65536 + form[i * 4 + 2] * 256 + form[i * 4 + 3];
      for (let i = 0; i < N; i++) { if (fr.part[i] < 0) continue; px++; const k = key(i), x = i % W, wood = !isF(i), at = (j, ok) => ok && j >= 0 && j < N && key(j) === k;   // wood: a diagonal stroke is a line too
        if (!(at(i - 1, x > 0) || at(i + 1, x < W - 1) || at(i - W, true) || at(i + W, true) || (wood && (at(i - W - 1, x > 0) || at(i - W + 1, x < W - 1) || at(i + W - 1, x > 0) || at(i + W + 1, x < W - 1))))) dots++; }
      for (const cover of [64, 128, 200]) { const S = (j) => j >= 0 && j < N && fr.part[j] >= 0 && fr.snow[j] <= cover; for (let i = 0; i < N; i++) { if (!S(i)) continue; const x = i % W;
        if (fr.mat[i] === R.MAT.TWIG) twigSnow++;
        if (isF(i) && ![x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W].some(j => S(j) && isF(j) && fr.leaf[j] === fr.leaf[i] && (fr.leaf[i] >= 0 || fr.parts[fr.part[j]].m === fr.parts[fr.part[i]].m))) loneSnow++; } } });
    o.push([sliver === 0, frames + ' frames, ' + Math.round(lv / frames) + ' leaves a frame: ' + sliver + ' of ' + pieces + ' leaf pieces cannot hold a 2 x 2 block of their leaf']);
    o.push([dots === 0, dots + ' of ' + px + ' tree px are a single pixel of their own value (normal, material, step, self-shadow, turn order): lines allowed (wood may run diagonally), dots never']);
    o.push([loneSnow === 0, 'snow on the leaves, 3 cover steps: ' + loneSnow + ' snowed foliage px without a snowed 4-neighbour of their own leaf (one leaf\'s snow is one tone, so none is a dot)']);
    o.push([twigSnow === 0, 'snow on the twigs, 3 cover steps: ' + twigSnow + ' px (twigs stay bark; snow lies on thick limbs and in forks)']);
    o.push([true, removed + ' px of foliage dropped by the tidy for having no foliage neighbour to fold into (measured)']);
    return o;
  },
  steps() {      // light is stepped: one normal per leaf and per mass's dark, four tones at most (five on foliage, with the tip), under every proof sky
    const o = []; let maxN = 0, maxD = 0, maxTones = 0, maxFol = 0, litN = 0, litDots = 0;
    const skies = [WS.at({ time: 5.9 }), WS.at({ time: 11.5 }), WS.at({ time: 19.2 }), WS.at({ time: 14, cloud: 1, rain: 0.8 }), WS.at({ time: 22.75 })];
    for (const k of KEYS) for (const sh of R.byKey[k].shapes) { const fr = R.frame(k, { stage: 'mature', shape: sh, variant: 0 });
      const nrm = R.channel(fr, 'normal'), per = new Map(), dark = new Map();
      for (let i = 0; i < fr.w * fr.h; i++) { if (fr.part[i] < 0 || fr.parts[fr.part[i]].kind !== 'clump') continue; const n = nrm[i * 4] << 16 | nrm[i * 4 + 1] << 8 | nrm[i * 4 + 2];
        const M = fr.leaf[i] >= 0 ? per : dark, id = fr.leaf[i] >= 0 ? fr.leaf[i] : fr.parts[fr.part[i]].m, s = M.get(id) || new Set(); s.add(n); M.set(id, s); }
      for (const s of per.values()) maxN = Math.max(maxN, s.size); for (const s of dark.values()) maxD = Math.max(maxD, s.size);
      for (const sky of skies) { const lit = R.light(fr, sky, { state: DEF[sh] }), byMat = new Map(); for (let i = 0; i < fr.w * fr.h; i++) { if (fr.part[i] < 0) continue; const s = byMat.get(fr.mat[i]) || new Set(); s.add(lit[i * 4] << 16 | lit[i * 4 + 1] << 8 | lit[i * 4 + 2]); byMat.set(fr.mat[i], s); } for (const [m, s] of byMat) if (/^fol/.test(R.MAT_ALL[m])) maxFol = Math.max(maxFol, s.size); else maxTones = Math.max(maxTones, s.size);
        const W = fr.w, col = (j) => lit[j * 4] << 16 | lit[j * 4 + 1] << 8 | lit[j * 4 + 2];
        for (let i = 0; i < W * fr.h; i++) { if (fr.part[i] < 0 || fr.parts[fr.part[i]].kind !== 'clump') continue; litN++; const c = col(i), x = i % W;
          if (![x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W].some(j => j >= 0 && j < W * fr.h && fr.part[j] >= 0 && col(j) === c)) litDots++; } } }
    o.push([maxN === 1, 'most distinct normals on one leaf: ' + maxN + ' (one)']);
    o.push([maxD === 1, 'most distinct normals on one mass\'s dark between the leaves: ' + maxD + ' (one)']);
    o.push([maxTones <= R.BANDS && maxFol <= R.BANDS + 1, 'most distinct lit tones of one material on one tree, over five skies: wood ' + maxTones + ' (bands: ' + R.BANDS + '), foliage ' + maxFol + ' (bands + the tip: ' + (R.BANDS + 1) + ')']);
    o.push([litDots === 0, 'lit foliage, every shape, five skies: ' + litDots + ' of ' + litN + ' px are a single pixel of their own tone (leaf edges and tips are lines, never dots)']);
    return o;
  },
  lit() {        // single pixels of their own colour in the LIT output, per species and state, at the season strip's sky
    const o = [], sky = WS.at({ time: 14 }), rows = []; let fT = 0, sT = 0, wT = 0, nT = 0;
    const count = (fr, l) => { const W = fr.w, N = W * fr.h, c = (j) => (l[j * 4] << 16) | (l[j * 4 + 1] << 8) | l[j * 4 + 2]; let f = 0, s = 0, w = 0, n = 0;
      for (let i = 0; i < N; i++) { if (fr.part[i] < 0) continue; n++; const x = i % W, me = c(i), wood = fr.parts[fr.part[i]].kind !== 'clump', at = (j, ok) => ok && j >= 0 && j < N && fr.part[j] >= 0 && c(j) === me;
        if (at(i - 1, x > 0) || at(i + 1, x < W - 1) || at(i - W, true) || at(i + W, true)) continue;
        if (wood && (at(i - W - 1, x > 0) || at(i - W + 1, x < W - 1) || at(i + W - 1, x > 0) || at(i + W + 1, x < W - 1))) continue;   // a twig's diagonal stroke is a line
        if (l.snowed && l.snowed[i]) s++; else if (wood) w++; else f++; }
      return { f, s, w, n }; };
    for (const k of KEYS) { const sp = R.byKey[k], cells = [];
      const runs = sp.states.map(st => [st, { stage: 'mature', state: st }, {}]);
      for (let v = 1; v <= (sp.peaks || []).length; v++) runs.push(['peak/' + (v + 1), { stage: 'mature', state: 'peak' }, { u: { variant: v } }]);
      const win = sp.evergreen ? 'summer' : 'bare';
      for (const c of [0.26, 0.55, 0.9]) runs.push([win + '+snow ' + c, { stage: 'mature', state: win }, { snow: c }]);
      if (sp.winterLeaves) runs.push(['pole bare+snow 0.6', { stage: 'pole', state: 'bare' }, { snow: 0.6 }]);
      for (const [name, fo, lo] of runs) { const fr = R.frame(k, Object.assign({ variant: 0 }, fo)), l = R.light(fr, sky, Object.assign({ state: fo.state }, lo));
        if (lo.snow) { const sb = Math.round(lo.snow * 254); l.snowed = fr.snow.map(v => v <= sb ? 1 : 0); }
        const r = count(fr, l); fT += r.f; sT += r.s; wT += r.w; nT += r.n; cells.push(name + ' ' + r.f + '/' + r.s + '/' + r.w); }
      rows.push(k + ': ' + cells.join(' · ')); }
    o.push([fT === 0 && sT === 0, 'lit, mature variant 0, every state, peak colour and snow cover, afternoon sky: ' + fT + ' foliage, ' + sT + ' snow and ' + wT + ' wood px of ' + nT + ' tree px are a single pixel of their own colour (foliage and snow must be 0)']);
    for (const r of rows) o.push([true, r + '   (foliage/snow/wood single px)']);
    return o;
  },
  hue() {        // shade, dawn, overcast and night stay in each tree's own greens and browns: no tree pixel reads navy or teal
    const o = [], skies = { dawn: WS.at({ time: 5.9 }), noon: WS.at({ time: 11.5 }), sunset: WS.at({ time: 19.2 }), storm: WS.at({ time: 14, cloud: 1, rain: 0.8 }), overcast: WS.at({ time: 13, cloud: 1 }), night: WS.at({ time: 22.75 }) };
    let blue = 0, n = 0; const per = [];
    for (const name in skies) { let b = 0, m = 0;
      for (const k of KEYS) for (const st of R.byKey[k].states.filter(s => ['summer', 'bare', 'peak'].includes(s))) for (const snow of [0, 0.8]) {
        const fr = R.frame(k, { stage: 'mature', variant: 0, state: st, snow }), l = R.light(fr, skies[name], { state: st, snow }), sb = Math.round(snow * 254);
        for (let i = 0; i < fr.part.length; i++) { if (fr.part[i] < 0 || (snow && fr.snow[i] <= sb)) continue; m++; if (l[i * 4 + 2] >= l[i * 4 + 1] && l[i * 4 + 2] > l[i * 4]) b++; } }
      per.push(name + ' ' + b); blue += b; n += m; }
    o.push([blue === 0, 'tree px (snow itself aside) that read navy or teal, blue at least green and above red: ' + KEYS.length + ' species, summer, bare and peak, bare and under 0.8 snow, six skies: ' + blue + ' of ' + n + ' (' + per.join(', ') + ')']);
    return o;
  },
  bark() {       // quiet bark: grain is a few streaks one step from what is beside them, never two; never the lightest by the darkest
    const o = [], skies = { noon: WS.at({ time: 11.5 }), afternoon: WS.at({ time: 14 }), sunset: WS.at({ time: 19.2 }), overcast: WS.at({ time: 13, cloud: 1 }) };
    let far = 0, pairs = 0, ends = 0, all = 0, farAll = 0, gpx = 0, bpx = 0; const per = [];
    for (const k of KEYS) { const sp = R.byKey[k], st = sp.evergreen ? 'summer' : 'bare'; let kg = 0, kb = 0;
      for (let v = 0; v < R.VARIANTS; v++) { const fr = R.frame(k, { stage: 'mature', variant: v, state: st }), W = fr.w, N = W * fr.h;
        const bark = (i) => fr.part[i] >= 0 && fr.parts[fr.part[i]].kind !== 'clump' && fr.mat[i] === R.MAT.BARK;
        for (let i = 0; i < N; i++) if (bark(i)) { kb++; if (fr.brk[i]) kg++; }
        for (const name in skies) { const B = R.light(fr, skies[name], { state: st }).band;
          for (let i = 0; i < N; i++) { if (!bark(i)) continue; const x = i % W;
            for (const j of [x < W - 1 ? i + 1 : -1, i + W]) { if (j < 0 || j >= N || !bark(j) || fr.chain[j] !== fr.chain[i]) continue; all++;
              const d = Math.abs(B[i] - B[j]); if (d === 3) ends++; if (d >= 2) farAll++; if (fr.brk[i] || fr.brk[j]) { pairs++; if (d >= 2) far++; } } } } }
      gpx += kg; bpx += kb; per.push(k + ' ' + (100 * kg / kb).toFixed(1) + '%'); }
    o.push([far === 0, 'bark beside grain, ' + KEYS.length + ' species, mature, four variants, noon, afternoon, sunset and overcast: ' + far + ' of ' + pairs + ' neighbouring pairs two or more bark tones apart (must be 0)']);
    o.push([farAll === 0 && ends === 0, 'bark anywhere along one limb, its segment joins included (light strips and self-shadow edges too): ' + farAll + ' of ' + all + ' neighbouring pairs two or more tones apart; ' + ends + ' the lightest beside the darkest']);
    o.push([true, 'share of the bark the grain darkens (one step, never up): ' + (100 * gpx / bpx).toFixed(1) + '% overall; ' + per.join(', ')]);
    return o;
  },
  joined() {     // nothing floats: every tree pixel, wood or leaf, is one piece with the trunk's foot, in every shape and sway pose
    const o = []; let frames = 0, loose = 0, px = 0, wpx = 0, hung = 0, cut = 0; const where = new Map();
    eachFrame((fr, k, st, sh, v, f) => { frames++; hung += fr.hung; cut += fr.cutWood; const W = fr.w, H = fr.h, N = W * H, isT = (i) => fr.part[i] >= 0, isW = (i) => isT(i) && fr.parts[fr.part[i]].kind !== 'clump';
      let foot = -1, bd = 1e9; for (let i = 0; i < N; i++) if (isT(i)) { const d = Math.hypot(i % W - fr.pivot[0], (i / W | 0) - fr.pivot[1]); if (d < bd) { bd = d; foot = i; } }
      const lab = new Int32Array(N).fill(-1), size = [], wood = []; let n = 0;
      for (let i0 = 0; i0 < N; i0++) { if (!isT(i0) || lab[i0] >= 0) continue; lab[i0] = n; size.push(0); wood.push(0); const q = [i0];
        while (q.length) { const i = q.pop(), x = i % W, y = i / W | 0; size[n]++; if (isW(i)) wood[n]++;
          for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const j = Y * W + X; if (isT(j) && lab[j] < 0) { lab[j] = n; q.push(j); } } }
        n++; }
      for (let c = 0; c < n; c++) if (c !== lab[foot]) { loose++; px += size[c]; wpx += wood[c]; const w = k + ' ' + st + ' ' + sh; where.set(w, (where.get(w) || 0) + 1); } }, true);
    let gaps = 0, worst = 0;
    for (const k of KEYS) for (const st of R.STAGE_KEYS) for (let v = 0; v < R.VARIANTS; v++) { const T = R.frame(k, { stage: st, variant: v, shape: R.byKey[k].shapes[R.byKey[k].shapes.length - 1] }).T, Ls = T.limbs.filter(L => !L.spray);
      for (const L of Ls) { if (L.level === 0 && L.a[2] <= 0.5) continue; let best = 1e9;
        for (const M of Ls) { if (M === L) continue; for (let s = 0; s <= 24; s++) { const t = s / 24, u = 1 - t, P = [0, 1, 2].map(j => u * u * M.a[j] + 2 * u * t * M.c[j] + t * t * M.b[j]); best = Math.min(best, Math.hypot(P[0] - L.a[0], P[1] - L.a[1], P[2] - L.a[2]) - (M.r0 + (M.r1 - M.r0) * t)); } }
        if (best > 1.5) gaps++; worst = Math.max(worst, best); } }
    o.push([loose === 0, frames + ' frames, every shape, four sway poses: ' + loose + ' pieces (' + px + ' px, ' + wpx + ' of them wood) apart from the trunk\'s piece (must be 0)' + (loose ? ': ' + [...where].map(([w, c]) => w + ' ' + c).join(', ') : '')]);
    o.push([true, hung + ' px of leaves fell (thin, fall and winter-leaf shapes, and stray bits of full crowns) and ' + cut + ' px of wood specks went, for touching nothing joined to the trunk (measured)']);
    o.push([gaps === 0, 'limbs (twigs aside) that start more than 1.5 px off the wood before them, every species, stage and variant: ' + gaps + ' (must be 0); the widest start ' + Math.max(0, worst).toFixed(1) + ' px off its parent\'s surface']);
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
  lamp() {       // a lamp 2 m east, head 2.5 m up: mass by mass by distance, in the tree's own ramp, never above the head plus 1 m; a high crown on its lowest masses' lower faces, one step, never above the head plus 2 m
    const o = [], night = WS.at({ time: 22.75 }), LP = { east: 2, south: 0.4, up: 2.5, range: 7, intensity: 1.15 }, cap1 = (LP.up + 1) * R.PPU, mr = 1.0 * R.M2PX, M8 = R.M2PX * R.HEIGHT_STEP_M;
    const crown = (fr) => { let b = 1e9; for (const P of fr.parts) if (P.kind === 'clump') b = Math.min(b, Math.round(P.c[2] / M8) * M8 - mr); return b; };
    for (const k of KEYS) { const sp = R.byKey[k];
      for (const st of sp.evergreen ? ['summer'] : ['summer', 'bare']) {
        const fr = R.frame(k, { stage: 'mature', variant: 0, state: st }), l = R.light(fr, night, { state: st, lamps: [LP] }), N = fr.w * fr.h;
        const hc = crown(fr) > cap1, cap = hc ? (LP.up + 2) * R.PPU : cap1;
        let f1 = 0, f2 = 0, w = 0, tan = 0, high = 0, wr = 0; const per = new Map();
        for (let i = 0; i < N; i++) { const s = l.lamp[i]; if (fr.part[i] < 0) continue; const P = fr.parts[fr.part[i]], fol = P.kind === 'clump';
          if (fol) { if (!per.has(fr.part[i])) per.set(fr.part[i], new Set()); per.get(fr.part[i]).add(s); } else if (fr.hz[i] <= cap && fr.hz[i] >= (LP.up - 1) * R.PPU) wr++;
          if (!s) continue;
          if (fol) { if (s === 2) f2++; else f1++; if (st === 'summer' && l[i * 4] > l[i * 4 + 1]) tan++; if (P.c[2] - mr > cap) high++; } else w++; }
        const split = hc ? 0 : [...per.values()].filter(v => v.size > 1).length;   // a high crown lights lower faces, leaf by leaf
        o.push([(w > 0 || wr < 50) && tan === 0 && high === 0 && split === 0 && !(hc && f2), k + ' ' + st + ': ' + (hc ? 'high crown, lower faces: ' : '') + 'foliage ' + f2 + ' px two steps, ' + f1 + ' one step; wood ' + w + ' px (trunk near side, twigs) of ' + wr + ' showing within 1 m of the head height (lit wherever 50 or more show); ' + tan + ' lit summer foliage px redder than green (must be 0: its own greens, not tan); ' + high + ' px on masses whose bottom is above the lamp head + ' + (hc ? 2 : 1) + ' m; ' + (hc ? 'two steps on a high crown must be 0' : split + ' masses split by the lit edge')]); } }
    // every size of the trees whose crowns start high: the lowest masses light, one step on a high crown
    for (const k of ['RedMaple', 'WhiteBirch', 'RedOak', 'TremblingAspen', 'WhitePine']) { const c = []; let bad = 0;
      for (const st of R.STAGE_KEYS) { const fr = R.frame(k, { stage: st, variant: 0, state: 'summer' }), l = R.light(fr, night, { state: 'summer', lamps: [LP] }), hc = crown(fr) > cap1; let n1 = 0, n2 = 0;
        for (let i = 0; i < l.lamp.length; i++) if (fr.part[i] >= 0 && fr.parts[fr.part[i]].kind === 'clump') { if (l.lamp[i] === 1) n1++; else if (l.lamp[i] === 2) n2++; }
        if (hc && n2) bad++; c.push(st + ' ' + n2 + '/' + n1 + (hc ? ' (high crown)' : '')); }
      o.push([bad === 0, k + ' summer, every size, lamp-lit foliage px two steps / one step: ' + c.join(', ')]); }
    return o;
  },
  shadow() {     // the shadow is the silhouette sheared from the foot: it meets the trunk at every sun; no disc
    const o = [];
    for (const k of KEYS) for (const sh of R.byKey[k].shapes) {
      const fr = R.frame(k, { stage: 'mature', variant: 0, shape: sh }), W = fr.w, px = fr.pivot[0], py = fr.pivot[1];
      const tree = (X, Y) => { const x = X + px, y = Y + py; return x >= 0 && y >= 0 && x < W && y < fr.h && fr.part[y * W + x] >= 0; };
      for (const t of [11.5, 16.5, 18.6]) { const c = R.castShadow(fr, WS.at({ time: t })), at = (X, Y) => { const x = X - c.x0, y = Y - c.y0; return x >= 0 && y >= 0 && x < c.w && y < c.h && c.a[y * c.w + x] === 1; };
        let meet = 0, n = 0; for (const v of c.a) n += v;
        for (const [X, Y] of c.foot.px) for (const [ex, ey] of [[1, 0], [-1, 0], [0, 1], [1, 1], [-1, 1]]) if (!tree(X + ex, Y + ey) && at(X + ex, Y + ey)) meet++;
        o.push([meet > 0, k + ' ' + sh + ' at ' + t + ' h: the shadow meets the trunk foot (' + meet + ' foot-side px), ' + n + ' px of shadow']); }
      // no sun (overcast, storm, a dark night): only the root-flare shade is left. It must be small, flare-shaped and lopsided, not a disc
      const c = R.castShadow(fr, { sunW: [0, 0, -1] }); let vis = 0, xa = 1e9, xb = -1e9, l = 0, r = 0;
      for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) { if (!c.a[y * c.w + x]) continue; const X = x + c.x0, Y = y + c.y0; if (tree(X, Y)) continue; vis++; xa = Math.min(xa, X); xb = Math.max(xb, X); if (X < 0) l++; else if (X > 0) r++; }
      const wide = xb - xa + 1, tw = c.foot.tw;
      o.push([vis > 0 && wide <= Math.ceil(tw * 1.5) + 1 && l !== r, k + ' ' + sh + ' with no sun: ' + vis + ' px of root-flare shade show, ' + wide + ' px wide against a trunk ' + tw + ' px wide (at most 1.5 widths), ' + l + ' left of the axis and ' + r + ' right (lopsided)']);
    }
    return o;
  },
  fruit() {      // the apple's fruit and blossom: whole clusters, placed, only where and when they belong
    const o = []; let other = 0, wrongShape = 0, pieces = 0, small = 0, big = 0, notRed = 0; const per = [];
    eachFrame((fr, k, st, sh) => { const W = fr.w, N = W * fr.h, F = (i) => fr.part[i] >= 0 && fr.mat[i] === R.MAT.FRUIT;
      let n = 0; for (let i = 0; i < N; i++) if (F(i)) n++; if (!n) return;
      if (!R.byKey[k].fruit) { other += n; return; } if (sh !== 'full') { wrongShape += n; return; }
      const lab = new Int32Array(N).fill(-1); let id = 0; const lit = st === 'mature' ? R.light(fr, WS.at({ time: 14 }), { state: 'fruit' }) : null;
      for (let i0 = 0; i0 < N; i0++) { if (!F(i0) || lab[i0] >= 0) continue; const P = [], q = [i0]; lab[i0] = id;
        while (q.length) { const i = q.pop(); P.push(i); const x = i % W; for (const j of [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W]) if (j >= 0 && j < N && F(j) && lab[j] < 0) { lab[j] = id; q.push(j); } }
        pieces++; if (!P.some(i => (i % W) < W - 1 && lab[i + 1] === id && lab[i + W] === id && lab[i + W + 1] === id)) small++; if (P.length > 9) big++;
        if (lit && P.some(i => !(lit[i * 4] > lit[i * 4 + 1] * 1.4))) notRed++; id++; }
      if (st === 'mature' && fr.sway === 0) per.push(id); });
    o.push([other === 0, 'fruit px on a species that bears none: ' + other + ' (must be 0)']);
    o.push([wrongShape === 0, 'fruit px on a thin, fall or bare shape: ' + wrongShape + ' (must be 0: apples hang in the full crown only)']);
    o.push([small === 0, pieces + ' apples over every stage, variant and sway pose: ' + small + ' cannot hold a 2 x 2 block (must be 0: whole clusters, never a dot)']);
    o.push([big === 0, 'apples over 3 x 3 (9 px): ' + big + ' (must be 0: two touching apples would read as one blot)']);
    o.push([notRed === 0, 'mature apples lit in the ripe state, afternoon: ' + notRed + ' with a pixel that is not clearly red (red over 1.4 x green)']);
    o.push([per.length > 0 && Math.min(...per) >= 12 && Math.max(...per) <= 16, 'apples on a mature tree, four variants: ' + per.join(', ') + ' (a few, placed, enough to show at game zoom: 12 to 16)']);
    for (const k of KEYS.filter(k => R.byKey[k].fruit)) { const sp = R.byKey[k], same = (a, b) => JSON.stringify(a) === JSON.stringify(b);
      const hid = sp.states.filter(st => st !== 'fruit' && !same(R.rampOf(k, st).fruit, R.rampOf(k, st).folA));
      o.push([hid.length === 0, k + ': the fruit wears its leaves\' ramp in every state but the ripe one (' + (hid.length ? 'not in ' + hid.join(' ') : 'so no apple shows before or after') + ')']);
      const bl = R.rampOf(k, 'blossom'), pale = (t) => /^bl|^foam$/.test(t), n = (r) => r.filter(pale).length;
      o.push([n(bl.folA) >= 2 && n(bl.folB) >= 2 && !pale(bl.folA[0]) && !pale(bl.folB[0]), k + ' blossom: pale pink and white over every mass (folA ' + bl.folA.join(' ') + ', folB ' + bl.folB.join(' ') + '), the shade step green so leaf shows between the clusters']); }
    return o;
  },  budget() {     // texture memory, pass 4 as shipped against pass 6, mature, four variants at rest
    const o = [], MB = (b) => (b / 1048576).toFixed(2); let t4 = 0, t6 = 0, t6l = 0;
    o.push([true, 'RGBA32 = 4 B/px, snow as R8 = 1 B/px. Pass 4 per season with its own maps: albedo mask normal wind phase + snow = 21 B/px; a borrowed-map autumn = 4 B/px.']);
    o.push([true, 'Pass 6 per shape: albedo mask normal form + snow = 17 B/px (lean: 13 B/px once the engine colours from the ramp table and drops the albedo sheet).']);
    for (const k of KEYS.filter(k => !R.byKey[k].form4)) { const sp = R.byKey[k], c4 = R4.cellOf(R4.byKey[k], 1), px4 = c4.w * c4.h * 4, b4 = px4 * (21 + 21 + (R4.byKey[k].fall ? 4 : 0)), n4 = 12 + (R4.byKey[k].fall ? 1 : 0);
      const c6 = R.cellOf(k, 'mature'), px6 = c6.w * c6.h * 4, b6 = px6 * 17 * sp.shapes.length, b6l = px6 * 13 * sp.shapes.length; t4 += b4; t6 += b6; t6l += b6l;
      o.push([true, k + ': pass 4 cell ' + c4.w + 'x' + c4.h + ', ' + n4 + ' sheets, ' + px4 + ' px a sheet, ' + MB(b4) + ' MB for 3 seasons  ->  pass 6 cell ' + c6.w + 'x' + c6.h + ', ' + (5 * sp.shapes.length) + ' sheets + a ' + (R.MAT_KEYS.length * 4) + 'x' + R.rampRows(k).length + ' ramp table (a row a state and a row per extra peak colour), ' + px6 + ' px a sheet, ' + MB(b6) + ' MB (lean ' + MB(b6l) + ' MB) for ' + sp.states.length + ' states']); }
    for (const k of KEYS.filter(k => R.byKey[k].form4)) { const sp = R.byKey[k], c6 = R.cellOf(k, 'mature'), px6 = c6.w * c6.h * 4, b6 = px6 * 17 * sp.shapes.length, b6l = px6 * 13 * sp.shapes.length; t6 += b6; t6l += b6l;
      o.push([true, k + ': no pass 4 tree (pass 6\'s own)  ->  pass 6 cell ' + c6.w + 'x' + c6.h + ', ' + (5 * sp.shapes.length) + ' sheets + a ' + (R.matKeysOf(k).length * 4) + 'x' + R.rampRows(k).length + ' ramp table, ' + px6 + ' px a sheet, ' + MB(b6) + ' MB (lean ' + MB(b6l) + ' MB) for ' + sp.states.length + ' states']); }
    o.push([true, KEYS.length + ' species, mature: pass 4 ' + MB(t4) + ' MB (' + KEYS.filter(k => !R.byKey[k].form4).length + ' species)  ->  pass 6 ' + MB(t6) + ' MB (lean ' + MB(t6l) + ' MB)']);
    let a6 = 0, a6l = 0, a4 = 0, sheets = 0; for (const k of KEYS) { const sp = R.byKey[k]; for (const st of R.STAGE_KEYS) { const c6 = R.cellOf(k, st), px6 = c6.w * c6.h * 4; a6 += px6 * 17 * sp.shapes.length; a6l += px6 * 13 * sp.shapes.length; sheets += 5 * sp.shapes.length;
      if (!sp.form4) { const c4 = R4.cellOf(R4.byKey[k], R.STAGES[st]), px4 = c4.w * c4.h * 4; a4 += px4 * (21 + 21 + (R4.byKey[k].fall ? 4 : 0)); } } sheets++; }
    o.push([true, KEYS.length + ' species, ALL FOUR STAGES (what the bake writes, ' + sheets + ' sheets with the ramp tables): pass 6 ' + MB(a6) + ' MB (lean ' + MB(a6l) + ' MB); pass 4 at the same four stages would be ' + MB(a4) + ' MB (the game imports pass 4 mature only)']);
    return o;
  },
  // THE BAKE: _treeBake6.js run whole, in memory (rest layout, every species, stage and shape), and what it writes
  // against the sidecars. A bake that throws, or drifts from the sidecars the game reads, fails here.
  async bakes() {
    const o = [], got = {}; let text = null, bad = 0, r = null, err = null;
    try { r = await globalThis.TREE_BAKE6({ dir: 'bake/', layout: 'rest', log: () => {}, writeText: async (p, t) => { text = t; },
      writePng: async (p, w, h, b) => { got[p] = [w, h]; if (b.length !== w * h * 4) bad++; } }); } catch (e) { err = e; }
    if (err) return [[false, 'the bake throws: ' + (err && err.message)]];
    const want = KEYS.reduce((n, k) => n + 1 + R.STAGE_KEYS.length * 5 * R.byKey[k].shapes.length, 0);
    o.push([r.files === want && Object.keys(got).length === want && bad === 0, 'the bake runs whole: ' + r.files + ' PNGs (want ' + want + ': five a shape for every species, stage and shape, and a ramp table a species); ' + bad + ' with a buffer that is not w x h x 4']);
    o.push([r.over.length === 0, 'sheets over 2048 px: ' + (r.over.join(', ') || 'none')]);
    let J = null; try { J = JSON.parse(text); } catch (e) { /* reported below */ }
    o.push([!!J, 'Trees6.json written and parses']); if (!J) return o;
    let n = 0; const miss = [];
    for (const k of KEYS) {
      const sc = JSON.parse(fs.readFileSync(path.join(RIGS, 'gameplay', 'trees', 'treeIsoRig6.' + k + '.gameplay.json'), 'utf8')), js = J.species[k];
      const cmp = (what, a, b) => { n++; if (JSON.stringify(a) !== JSON.stringify(b)) miss.push(k + ' ' + what + ': bake ' + JSON.stringify(a) + ', sidecar ' + JSON.stringify(b)); };
      cmp('shapes', js.shapes, sc.SHAPES); cmp('ramp rows', js.rampRows, Object.keys(sc.RAMPS.by_state)); cmp('peak colours', js.peakVariants, sc.RAMPS.peak_variants);
      for (const row of js.rampRows) cmp('ramp ' + row, js.ramps[row], sc.RAMPS.by_state[row]);
      cmp('ramp table size', got['bake/' + k + '_ramps.png'], [R.matKeysOf(k).length * 4, js.rampRows.length]);
      for (const st of R.STAGE_KEYS) { const t = J.trees[k + '/' + st], S = sc.STAGES[st].SPRITE;
        cmp(st + ' cell', t.cell, S.cell_px); cmp(st + ' pivot', t.pivot, S.pivot_px); cmp(st + ' trunk anchor', t.trunkAnchor, S.trunk_anchor);
        cmp(st + ' rest sheet', t.sheet, S.rest_sheet_px); cmp(st + ' shapes', t.shapes, sc.SHAPES);
        for (const sh of t.shapes) for (const c of ['', '_mask', '_normal', '_form', '_snow']) cmp(st + ' ' + sh + c + ' size', got['bake/' + k + '_' + st + '_' + sh + c + '.png'], t.sheet); }
    }
    o.push([miss.length === 0, 'bake against the sidecars, every species and stage (cell, pivot, trunk anchor, rest sheet size, shapes, every sheet\'s size, ramp rows and tones, peak colours, ramp table size): ' + (n - miss.length) + ' of ' + n + ' agree' + (miss.length ? '; ' + miss.slice(0, 6).join('; ') : '')]);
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
  for (const k of KEYS) { const sp = R.byKey[k], ramps = {}; for (const [row, st, v] of R.rampRows(k)) { const r = R.rampOf(k, st, { variant: v }); ramps[row] = {}; for (const m of R.matKeysOf(k)) if (r[m]) ramps[row][m] = r[m].map(t => R.PALETTE[t]); }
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
      SPECIES: Object.assign({ name: sp.name, latin: sp.latin, form: sp.form, evergreen: sp.evergreen, true_height_m: sp.real, true_crown_m: sp.crown, true_dbh_m: sp.dbh, variants: R.VARIANTS },
        sp.form4 ? { form_source: 'pass 6\'s own species: drawn by pass 4\'s broadleaf builder from treeIsoRig6.js form4 (lent in memory, never written to pass 4), then pass 6\'s OLD_FORM (lean, droop) and twig form', fruit: !!sp.fruit } : {}),
      SHAPES: sp.shapes, STATES: Object.fromEntries(sp.states.map(s => [s, { shape: R.STATES[s].shape, wind_share: R.STATES[s].wind }])),
      YEAR: { year_days: R.YEAR_DAYS, day_0: 'the first day of EarlySpring', table: sp.year.map(([state, day]) => ({ state, first_day: day })), turn_days: sp.turnDays, stagger_days: sp.stagger,
        law: 'day_for_tree = day − (u − 0.5) · stagger_days, u the per-tree number 0–1. The state is the last table row at or before that day. Over the turn_days before a row whose shape is the same, turn = 1 − days_left / turn_days and a clump whose form.A byte ≤ turn · 255 wears the next state\'s ramp. A row with a different shape is a sheet swap on its day. TreeRig6.seasonAt is the reference.' },
      RAMPS: { materials: R.matKeysOf(k), bands: ['shade', 'half', 'lit', 'key'], by_state: ramps, peak_variants: 1 + (sp.peaks || []).length, peak_pick: 'variant = floor(frac(u · 4.618) · peak_variants), u the per-tree number that also staggers the year; variant 0 is the plain state row, variant v ≥ 1 the row named state/(v+1)' },
      LIGHT: { baked: false, bands: R.BANDS, law: 'TreeRig6.light: exposure = sky · (0.56 + 0.30 · up-facing) · skyShade[s] + sun · max(0, N·L) · sunShade[s] · 0.8 (+ sun · 0.4 · (−N·L)^0.7 · sunShade[s] on foliage turned away), cut at ' + R.BAND_CUT.join(' / ') + ' into four bands; the form tone step moves the band (a step up never into key, none under snow); leaf edges from the normal sheet: away from the sun one band down, toward it on a key leaf the tip; tone = ramp[state][material][band] × the sky colour for the band. The kit README has the exact rule.', band_cut: R.BAND_CUT, sky_shade: [1, 0.80, 0.60], sun_shade: [1, 0.70, 0.40] },
      STAGES,
      WIND: { sway_rows: R.SWAY, foot_fixed: true, species: { bend: sp.wind[0], limb_sway_px_per_300px: sp.wind[1] }, state_share: 'STATES.*.wind_share', snow_share: R.SNOW_WIND, law: 'trunk ∝ (height / H)^1.8, zero at the ground; each limb group sways on its own phase; clumps move whole.' },
      SHADOW: { method: 'the game\'s SpriteShadow: the sprite alpha sheared from the pivot. No shadow sheet is baked; the current shape\'s albedo alpha is the caster.', contact: 'none: no disc and no ground-contact pool. The only seat is the ROOT-FLARE SHADE, part of the cast shadow (TreeRig6.castShadow): the trunk\'s bottom 3 rows shifted one and two px toward the shadow side (straight down and a little east with no sun), clipped to 1.5 trunk widths, in the shadow\'s flat tone. The game\'s soft ground-contact pool is expected off for trees (SpriteShadow.CastsGroundContact false).', reference: 'TreeRig6.castShadow(frame, sky)' },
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
  for (const n of names) { const rows = await CHECKS[n](), bad = rows.filter(r => !r[0]).length; failed += bad;
    if (n !== 'sums') fs.writeFileSync(path.join(KIT, 'checks', 'out', n + '.txt'), rows.map(r => (r[0] ? 'ok    ' : 'FAIL  ') + r[1]).join('\n') + '\n');
    console.log(n.padEnd(9), bad ? bad + ' FAILED of ' + rows.length : 'passed (' + rows.length + ')'); }
  process.exitCode = failed ? 1 : 0;
})().catch(e => { console.error(e); process.exitCode = 2; });
