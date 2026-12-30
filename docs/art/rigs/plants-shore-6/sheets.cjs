#!/usr/bin/env node
/* Shore plant kit 6: draws the proof sheets under proof/. Node 18+, built-in modules only; takes a minute or two.
     node sheets.cjs            every sheet, each kind in its own process
     node sheets.cjs audit      today's shore plants (rig 5.1) at every depth, and today's floating and washed-up weed
     node sheets.cjs gate       today beside rig 6, three states, three times of day
     node sheets.cjs shore      a strip of shore 20 m wide at low, half and high tide
     node sheets.cjs flats      20 x 15 m of flats at low tide, today and rig 6
     node sheets.cjs kit        every species, stage, season, bed, stand and loose piece of rig 6
   TODAY is rig 5.1 and the two older weed rigs, loaded from their own folders and never written to. The light is a Node
   twin of the game's plant shader; the water is a plain stand-in (checks/lib.cjs: through), not the game's. */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), L = require('./checks/lib.cjs');
const { rig: R5 } = require('../plants/loadRig.cjs');
const run = (f) => vm.runInThisContext(fs.readFileSync(f, 'utf8'), { filename: path.basename(f) });
run(path.join(L.KIT, 'shorePlantRig6.js')); run(path.join(L.RIGS, 'driftWeedRig.js')); run(path.join(L.RIGS, 'seaweedRig.js'));
const R6 = globalThis.ShorePlantRig6, OLD = globalThis.DriftWeed, WASH = globalThis.Seaweed, want = process.argv[2] || 'all', on = (k) => want === 'all' || want === k;
const out = (c, name, k) => { const f = path.join(L.KIT, 'proof', name + '.' + k + 'x.png'); (k === 1 ? c : c.scaled(k)).save(f); console.log(path.relative(L.KIT, f), c.w * k + 'x' + c.h * k); };
const TER = path.join(L.REPO, 'Assets/_Project/Art/Terrain'), tiles = {};
const FALL = { Mud: [92, 72, 56], Sand: [196, 170, 124], Shelf: [120, 100, 84], Marsh: [74, 80, 46], Silt: [104, 92, 72], Marram: [170, 156, 110], Ledge: [120, 100, 90], Shingle: [130, 122, 110], Ripple: [176, 150, 112] };
function ground(name, x, y) { if (!(name in tiles)) { const f = path.join(TER, name + '.png'); tiles[name] = fs.existsSync(f) ? L.readPng(f) : null; if (!tiles[name]) console.log('  (no picture for ' + name + ', a flat colour stands in: run git lfs pull)'); } const t = tiles[name]; if (!t) return FALL[name] || [128, 116, 96]; const i = (((y % t.h) + t.h) % t.h * t.w + ((x % t.w) + t.w) % t.w) * 4; return [t.rgba[i], t.rgba[i + 1], t.rgba[i + 2]]; }

/* a frame, lit as the game lights it, or its flat colour when it is seen through the water */
const lit = (R, f, sky) => L.gameLit(R.view(f, 'unlit'), R.view(f, 'normal'), R.view(f, 'light'), sky.sun, sky.amt);
function plant(c, R, f, x, y, sky, depth, clarity) {
  const p = f.mdl.pivot; if (f.mdl.empty) return;
  if (depth != null) c.blit(R.view(f, 'unlit'), f.v.w, f.v.h, x - p.x, y - p.y, 1, (q) => L.grade(L.through(q.map(v => v * (0.35 + 0.65 * sky.lum)), depth, clarity == null ? 0.45 : clarity), sky));
  else c.blit(lit(R, f, sky), f.v.w, f.v.h, x - p.x, y - p.y, 1, (q) => L.grade(q, sky));
}
for (const k in L.SKIES) L.SKIES[k].lum = 1;
const SKY = L.SKIES, DEPTH = { dry: -0.85, awash: 0.5, covered: 1.5 };

// ---- 1. the audit ---------------------------------------------------------------------------------------------------------
function audit() {
  const keys = R6.SPECIES.map(s => s.key).filter(k => k in R5.byKey), T = R6.TIDE, rows = []; let H = 16;
  for (const k of keys) { const f = T.map(w => R5.frame(k, { water: w, season: 'summer', stage: 'mature', variant: 0 })), up = Math.max(...f.map(q => q.mdl.empty ? 0 : q.mdl.pivot.y)), dn = Math.max(...f.map(q => q.mdl.empty ? 0 : q.v.h - q.mdl.pivot.y)); rows.push({ k, f, y: H + up }); H += up + dn + 6; }
  const c = new L.Canvas(660, H + 128, '#8f8264'); T.forEach((t, i) => c.text(t === -0.85 ? 'dry' : t + ' m', 142 + i * 108, 5));
  for (const r of rows) { c.text(r.k, 3, r.y - 4); r.f.forEach((f, i) => plant2(c, R5, f, 152 + i * 108, r.y)); }
  function plant2(c, R, f, x, y) { if (!f.mdl.empty) c.blit(R.view(f, 'unlit'), f.v.w, f.v.h, x - f.mdl.pivot.x, y - f.mdl.pivot.y); }
  c.rect(0, H, 660, 90, '#4f7d80'); c.text('floating', 3, H + 4); let x = 60, y = H + 3; for (const k of Object.keys(OLD.SPECIES)) { OLD.SPECIES[k].variants.forEach((v, i) => { const q = OLD.render(k, { variant: i }, 'living'); if (x + q.w > 656) { x = 60; y += 44; } c.blit(q.rgba, q.w, q.h, x, y); x += q.w + 4; }); }
  c.text('washed up', 3, H + 98); x = 60; for (const t of ['wisp', 'clump', 'mat']) for (const [v, e] of [['a', 'float'], ['b', 'float'], ['a', 'beach']]) { const q = WASH.render(t, v, e); c.blit(q.rgba, q.w, q.h, x, H + 96); x += q.w + 6; }
  out(c, 'audit-today', 1); out(c, 'audit-today', 4);
}

// ---- 2. the gate -----------------------------------------------------------------------------------------------------------
/* one patch of weed about 4.5 m across: today, singles in a clump as the game scatters them; rig 6, one bed and singles round it */
function patchToday(key, n, sd) { const r = L.mulberry(sd), a = []; for (let i = 0; i < 400 && a.length < n; i++) { const x = (r() - 0.5) * 140, y = (r() - 0.5) * 84; if (x * x / 4900 + y * y / 1764 > 1) continue; if (a.every(q => Math.hypot(q.x - x, (q.y - y) * 1.3) > 24)) a.push({ x, y, key, v: r() * 4 | 0, stage: r() < 0.72 ? 'mature' : 'young' }); } return a.sort((p, q) => p.y - q.y); }
function patchNew(key, piece, n, sd, small) { const r = L.mulberry(sd), a = [{ x: 0, y: small ? 14 : -4, key: piece, v: 1, stage: 'mature' }]; for (let i = 0; i < 400 && a.length < n + 1; i++) { const th = r() * 6.283, q = 1 + r() * 0.35, x = Math.cos(th) * 58 * q, y = Math.sin(th) * 34 * q; if (a.slice(1).every(q2 => Math.hypot(q2.x - x, q2.y - y) > 26)) a.push({ x, y, key, v: r() * 4 | 0, stage: r() < 0.45 ? 'mature' : 'young' }); } return a.sort((p, q) => p.y - q.y); }
function gate() {
  const items = [['KnottedWrack', 'KnottedWrack.bed3', 'Mud', 15], ['SugarKelp', 'SugarKelp.bed3', 'Silt', 8], ['Eelgrass', 'Eelgrass.bed3', 'Silt', 12], ['Cordgrass', 'Cordgrass.stand3', 'Marsh', 9]];
  const PW = 176, PH = 128, states = ['dry', 'awash', 'covered'], skies = ['noon', 'sunset', 'night'];
  for (const [key, piece, tile, n] of items) {
    const c = new L.Canvas(34 + PW * 6, 16 + PH * 3, '#22282a'), was = patchToday(key, n, 11), now = patchNew(key, piece, key === 'SugarKelp' ? 2 : 5, 5, key === 'Cordgrass');
    skies.forEach((s, i) => { c.text(s + ', today', 38 + i * 2 * PW, 5); c.text(s + ', rig 6', 38 + (i * 2 + 1) * PW, 5); });
    states.forEach((st, j) => {
      const w = key === 'Cordgrass' ? [-0.85, 0.5, 1][j] : DEPTH[st]; c.text(key === 'Cordgrass' ? ['dry', '0.5 m', '1 m'][j] : st, 2, 20 + j * PH);
      skies.forEach((s, i) => [was, now].forEach((list, q) => {
        const p = new L.Canvas(PW, PH), sky = SKY[s];
        for (let y = 0; y < PH; y++) for (let x = 0; x < PW; x++) { let g = ground(tile, x + 40, y + 90); if (w < 0) g = g.map(v => v * 0.9); else g = L.through(g, w, 0.15); p.rect(x, y, 1, 1, L.grade(g, sky)); }
        for (const a of list) { const R = q ? R6 : R5, f = R.frame(a.key, { water: w, season: 'summer', stage: a.stage, variant: a.v }), under = st === 'covered' && key !== 'Cordgrass'; plant(p, R, f, Math.round(PW / 2 + a.x), Math.round(PH / 2 + a.y + (key === 'Cordgrass' ? 26 : 0)), sky, under ? w : null); }
        c.blit(p.d, PW, PH, 34 + (i * 2 + q) * PW, 16 + j * PH);
      }));
    });
    for (let i = 1; i < 6; i++) c.rect(34 + i * PW - 1, 16, i % 2 ? 1 : 2, PH * 3, '#22282a'); for (let j = 1; j < 3; j++) c.rect(34, 15 + j * PH, PW * 6, 1, '#22282a');
    out(c, 'gate-' + key, 1); out(c, 'gate-' + key, 2);
  }
  /* the floating clump, and the shapes alone on a plain ground with nothing over them: the picture the rig itself makes */
  const c = new L.Canvas(420, 74, '#22282a'); skies.forEach((s, i) => { c.text(s, 4 + i * 140, 4); for (let y = 14; y < 74; y++) for (let x = 0; x < 138; x++) c.rect(x + i * 140, y, 1, 1, L.grade([62, 112, 118], SKY[s])); const a = OLD.render('Bladderwrack', { variant: 1 }, 'living'); c.blit(a.rgba, a.w, a.h, 12 + i * 140, 24, 1, (q) => L.grade(q, SKY[s])); const f = R6.loose('float', 'Bladderwrack', { variant: 1 }); c.blit(lit(R6, f, SKY[s]), f.v.w, f.v.h, 74 + i * 140, 24, 1, (q) => L.grade(q, SKY[s])); });
  out(c, 'gate-floating', 1); out(c, 'gate-floating', 4);
  const rows = [['KnottedWrack', 'KnottedWrack.bed3'], ['SugarKelp', 'SugarKelp.bed3'], ['Eelgrass', 'Eelgrass.bed3'], ['Cordgrass', 'Cordgrass.stand2']], g = new L.Canvas(760, 660, '#8f8264'); let y = 14; ['dry', 'awash', 'covered'].forEach((s, i) => c && g.text(s, 90 + i * 240, 4));
  for (const [k, b] of rows) { const cells = [-0.85, 0.5, 1].flatMap(w => [R6.frame(k, { water: w, variant: 1 }), R6.frame(b, { water: w, variant: 0 })]), up = Math.max(...cells.map(f => f.mdl.pivot.y)), dn = Math.max(...cells.map(f => f.v.h - f.mdl.pivot.y)); g.text(k, 3, y + 2); cells.forEach((f, i) => g.blit(R6.view(f, 'unlit'), f.v.w, f.v.h, 60 + (i >> 1) * 240 + (i % 2 ? 118 : 0) - f.mdl.pivot.x + (i % 2 ? 40 : 10), y + up - f.mdl.pivot.y)); y += up + dn + 12; }
  const h = new L.Canvas(760, y, '#8f8264'); h.blit(g.d, 760, y, 0, 0); out(h, 'gate-shapes', 1); out(h, 'gate-shapes', 3);
}

// ---- 3. the strip of shore --------------------------------------------------------------------------------------------------
/* 20 m wide, 15 m from the dune to the kelp, heights in metres from the middle of the tide. The ground is flat to the eye, as
   in the game: the height only says how deep the water stands. Low 2.2 m below, high 2.2 m above. */
const SW = 640, SH = 480;
const vnoise = (x, y, g, sd) => { const h = (i, j) => { let n = Math.imul(i, 73856093) ^ Math.imul(j, 19349663) ^ Math.imul(sd, 83492791); n = Math.imul(n ^ n >>> 13, 0x5bd1e995); return ((n ^ n >>> 15) >>> 0) / 4294967296; }, X = Math.floor(x / g), Y = Math.floor(y / g), f = x / g - X, k = y / g - Y, u = f * f * (3 - 2 * f), v = k * k * (3 - 2 * k), l = (a, b, t) => a + (b - a) * t; return l(l(h(X, Y), h(X + 1, Y), u), l(h(X, Y + 1), h(X + 1, Y + 1), u), v); };
function height(x, y) {
  const t = y / SH, marsh = Math.max(0, Math.min(1, (x - 400) / 90)), base = [[0, 3.6], [0.13, 2.55], [0.24, 1.75], [0.42, -0.10], [0.72, -1.35], [0.86, -2.15], [1, -2.75]], mar = [[0, 3.4], [0.12, 2.2], [0.28, 1.25], [0.46, 0.45], [0.60, -0.7], [0.78, -1.7], [0.88, -2.2], [1, -2.75]];
  const at = (L2) => { for (let i = 1; i < L2.length; i++) if (t <= L2[i][0]) { const a = L2[i - 1], b = L2[i]; return a[1] + (b[1] - a[1]) * (t - a[0]) / (b[0] - a[0]); } return L2[L2.length - 1][1]; };
  return at(base) * (1 - marsh) + at(mar) * marsh + (vnoise(x, y, 90, 3) - 0.5) * 0.62 + (vnoise(x, y, 34, 5) - 0.5) * 0.24;
}
function shoreTile(x, y, h) { const j = (vnoise(x, y, 18, 9) - 0.5) * 0.4, m = x + (vnoise(x, y, 40, 21) - 0.5) * 90; if (h + j > 2.45) return 'Marram'; if (m > 425 && h + j > 0.15) return 'Marsh'; if (h + j > 0.35) return 'Sand'; if (m < 250 && h + j > -1.75) return 'Shelf'; if (m > 425) return 'Mud'; return h + j > -1.5 ? 'Ripple' : 'Silt'; }
function shorePlants() {
  const r = L.mulberry(77), all = [], put = (key, x, y, o) => { const p = Object.assign({ key, x: Math.round(x), y: Math.round(y), v: all.length * 3 % 4, stage: 'mature' }, o || {}); all.push(p); return p; };
  /* beds first, wide apart, in the thick of each kind's own ground; then stands; then singles over the rims and between */
  const free = (x, y, d, set) => all.every(q => (set && q.set !== set) || Math.hypot(q.x - x, (q.y - y) * 1.4) > d + (q.rad || 8));
  const scatter = (keys, rad, n, ok, o) => { for (let i = 0, c = 0; i < n * 60 && c < n; i++) { const x = 8 + r() * (SW - 16), y = 10 + r() * (SH - 20), h = height(x, y); if (!ok(x, y, h) || !free(x, y, rad * 0.8)) continue; const k = keys[(all.length + (r() * 2 | 0)) % keys.length]; put(k, x, y, Object.assign({ rad, v: r() * 4 | 0 }, o && o(r))); c++; } };
  const rock = (x) => x < 262, mid = (x) => x >= 262 && x < 420, mar = (x) => x >= 420;
  scatter(['KnottedWrack.bed5'], 58, 2, (x, y, h) => rock(x) && x > 50 && h < -0.35 && h > -1.25);
  scatter(['KnottedWrack.bed3', 'Bladderwrack.bed3'], 36, 6, (x, y, h) => (rock(x) || (mar(x) && x < 600)) && x > 30 && h < -0.15 && h > -1.6);
  scatter(['KnottedWrack.bed2', 'Bladderwrack.bed2'], 22, 9, (x, y, h) => (!mid(x) || r() < 0.15) && h < 0.0 && h > -1.6);
  scatter(['SugarKelp.bed5'], 54, 3, (x, y, h) => h < -2.1 && y < SH - 16); scatter(['SugarKelp.bed3'], 34, 5, (x, y, h) => h < -2.0);
  scatter(['Eelgrass.bed5', 'Eelgrass.bed3'], 40, 5, (x, y, h) => !rock(x) && h < -1.35 && h > -2.2); scatter(['Eelgrass.bed2'], 20, 5, (x, y, h) => !rock(x) && h < -1.1 && h > -2.2);
  scatter(['Cordgrass.stand3'], 40, 6, (x, y, h) => x > 440 && h > 0.15 && h < 1.1); scatter(['Cordgrass.stand2'], 22, 8, (x, y, h) => x > 425 && h > 0.05 && h < 1.2);
  scatter(['SeaLavender.stand3'], 34, 2, (x, y, h) => x > 450 && x < 610 && h > 1.15 && h < 1.9); scatter(['SaltmeadowHay.stand3'], 38, 5, (x, y, h) => x > 440 && h > 1.2 && h < 2.1); scatter(['SaltmeadowHay.stand2', 'BlackRush.stand2'], 20, 7, (x, y, h) => x > 430 && h > 1.15 && h < 2.2);
  scatter(['MarramGrass.line3', 'MarramGrass.stand3'], 36, 7, (x, y, h) => h > 2.5);
  scatter(['HorsetailKelp.bed3', 'HorsetailKelp.bed2'], 26, 3, (x, y, h) => h < -2.35 && y < SH - 12); scatter(['HorsetailKelp'], 16, 4, (x, y, h) => h < -2.3);
  const st = (q) => ({ stage: q() < 0.35 ? 'mature' : q() < 0.6 ? 'young' : 'seedling' });
  scatter(['MarramGrass'], 13, 34, (x, y, h) => h > 2.45, st); scatter(['Cordgrass'], 12, 18, (x, y, h) => x > 415 && h > -0.1 && h < 1.2, st);
  /* the marsh's near edge: low young tufts out in front of the stands, thinning onto the mud */
  for (let x = 424; x < SW - 6; x += 9) for (let k = 0; k < 2; k++) { let y = 150; while (y < SH - 60 && height(x, y) > (k ? 0.02 : 0.20)) y++; if (r() < (k ? 0.45 : 0.75)) put('Cordgrass', x + r() * 8 - 4, y + r() * 9 - 3, { rad: 5, v: r() * 4 | 0, stage: r() < (k ? 0.75 : 0.45) ? 'seedling' : 'young' }); }
  scatter(['KnottedWrack', 'Bladderwrack'], 11, 30, (x, y, h) => (!mid(x) || r() < 0.10) && h < 0.05 && h > -1.7, st); scatter(['SugarKelp'], 18, 6, (x, y, h) => h < -1.95, st); scatter(['Eelgrass'], 12, 12, (x, y, h) => !rock(x) && h < -1.1, st);
  scatter(['IrishMoss.bed2'], 18, 4, (x, y, h) => rock(x) && h < -1.2 && h > -2.05); scatter(['Dulse'], 7, 9, (x, y, h) => rock(x) && h < -1.3 && h > -2.1, st); scatter(['IrishMoss', 'SeaLettuce'], 8, 20, (x, y, h) => !mid(x) && h < -0.9 && h > -2.0, st); scatter(['BeachPea'], 22, 3, (x, y, h) => h > 2.45 && x < 420); scatter(['Glasswort.stand2', 'Glasswort'], 14, 6, (x, y, h) => x > 415 && h > 0.0 && h < 0.8);
  return all.sort((a, b) => a.y - b.y);
}
/* the wrack line: walk the high-tide mark from the west edge and lay pieces nose to tail, each the best fit of those not just used */
function wrackLine() {
  const mark = []; for (let x = 0; x <= 432; x++) { let y = 0; for (; y < SH; y++) if (height(x, y) < 2.02) break; mark[x] = y; }
  const sm = mark.map((_, i) => { let s = 0, n = 0; for (let k = -10; k <= 10; k++) if (mark[i + k] != null) { s += mark[i + k]; n++; } return s / n; }), out2 = [], last = []; let x = -8, y = sm[0];
  while (x < 400) {
    let best = null, bs = 1e9; for (let i = 0; i < R6.LOOSE.line.length; i++) { if (last.includes(i)) continue; const f = R6.loose('line', i), X = x + f.to[0] - f.from[0], Y = y + f.to[1] - f.from[1], t = sm[Math.max(0, Math.min(432, Math.round(X)))], s = Math.abs(Y - t) + i * 0.01; if (s < bs) { bs = s; best = [i, f, X, Y]; } }
    const [i, f, X, Y] = best; out2.push({ f, x: Math.round(x), y: Math.round(y) });
    last.push(i); if (last.length > 4) last.shift(); x = X - 4; y = Y * 0.6 + sm[Math.max(0, Math.min(432, Math.round(X)))] * 0.4;
  }
  /* it does not stop dead: a thin length, then scraps further and further apart */
  const thin = R6.loose('line', 5); out2.push({ f: thin, x: Math.round(x), y: Math.round(y) }); x += thin.to[0] - thin.from[0]; y += (thin.to[1] - thin.from[1]) * 0.5;
  [[7, 1, 0], [19, -2, 3], [36, 2, 1], [58, -1, 4]].forEach(([dx, dy, v]) => { const f = R6.loose('scrap', v, { variant: v }); out2.push({ f, x: Math.round(x + dx), y: Math.round(y + dy), scrap: 1 }); });
  return out2;
}
function shore() {
  run(path.join(L.RIGS, 'character/rig12/Art/characterIsoRig12.js')); run(path.join(L.RIGS, 'character/rig12/Art/characterIsoRig12.poses.js'));
  const C = globalThis.CharacterIso12, PROP = JSON.parse(fs.readFileSync(path.join(L.RIGS, 'character/rig12/data/people.proposal.json'), 'utf8')), b = Object.assign(C.normBuild('fisher', { headSize: PROP.people.fisher.headSize, stance: PROP.people.fisher.stance }), { preset: null }), man = C.render({ build: b, clip: 'idle', frame: 0, dir: 3 });
  const plants = shorePlants(), line = wrackLine(), H = new Float32Array(SW * SH), G = []; for (let y = 0; y < SH; y++) for (let x = 0; x < SW; x++) { const h = H[y * SW + x] = height(x, y); G.push(ground(shoreTile(x, y, h), x, y)); }
  const sheets = {};
  for (const [name, tide] of [['low', -2.2], ['half', 0], ['high', 2.2]]) for (const s of name === 'half' ? ['noon'] : ['noon', 'sunset', 'night']) {
    const c = new L.Canvas(SW, SH), sky = SKY[s];
    for (let i = 0; i < SW * SH; i++) { const d = tide - H[i]; let g = G[i]; if (d <= 0) { const wet = H[i] < 2.05 ? 0.86 : 1; g = g.map(v => v * wet * (d > -0.10 ? 0.86 : 1)); } else { g = L.through(g.map(v => v * 0.86), d, 0.15); if (d < 0.05) g = g.map((v, k) => v + ([214, 226, 220][k] - v) * 0.55); } const o = i * 4, q = L.grade(g, sky); c.d[o] = q[0]; c.d[o + 1] = q[1]; c.d[o + 2] = q[2]; c.d[o + 3] = 255; }
    const over = (p) => tide - height(Math.max(0, p.x), p.y);
    /* as the game does it: a plant whose top is under the water is drawn through it; the rest stand on top, sorted by their feet */
    const fr = plants.map(p => { const w = over(p), f = R6.frame(p.key, { water: w, season: 'summer', stage: p.stage, variant: p.v }), hM = R6.cellOf(p.key, { water: w, season: 'summer', stage: p.stage, variant: p.v }).metres; return { p, f, w, under: w >= hM }; });
    for (const q of fr) if (q.under) plant(c, R6, q.f, q.p.x, q.p.y, sky, q.w);
    for (const q of line) { const f = q.f; if (over({ x: Math.max(0, q.x), y: q.y }) > 0.25) continue; const at = q.scrap ? [f.v.w >> 1, f.v.h >> 1] : f.from; c.blit(lit(R6, f, sky), f.v.w, f.v.h, q.x - at[0], q.y - at[1], 1, (k) => L.grade(k, sky)); }
    const top = fr.filter(q => !q.under).map(q => ({ y: q.p.y, go: () => plant(c, R6, q.f, q.p.x, q.p.y, sky) })), mx = 330, my = name === 'high' ? 92 : name === 'half' ? 170 : 300;
    top.push({ y: my, go: () => c.blit(man.rgba, man.W || man.w || 80, man.H || man.h || 104, mx - 40, my - 90, 1, (k) => L.grade(k, sky)) });
    top.sort((a, q) => a.y - q.y).forEach(q => q.go());
    const drift = name === 'low' ? [] : name === 'half' ? [['Bladderwrack', 1, 352, 330], ['TornMat', 0, 470, 420]] : [['Bladderwrack', 1, 300, 250], ['SugarKelp', 1, 420, 330], ['Eelgrass', 1, 210, 380], ['TornMat', 1, 520, 420]];
    for (const [k, v, x, y] of drift) { const f = R6.loose('float', k, { variant: v }); c.blit(lit(R6, f, sky), f.v.w, f.v.h, x - f.anchors.buoy.px[0], y - f.anchors.buoy.px[1], 1, (q) => L.grade(q, sky)); }
    out(c, 'shore-' + name + '-' + s, 1); if (s === 'noon') { out(c, 'shore-' + name + '-' + s, 2); sheets[name] = c; }
  }
}

if (want === 'all') { for (const k of ['audit', 'gate', 'shore', 'flats', 'kit']) require('child_process').spawn(process.execPath, [__filename, k], { stdio: 'inherit' }).on('close', c => { if (c) process.exitCode = 1; }); return; }
if (on('audit')) audit();
if (on('gate')) gate();
// ---- 4. the flats: 20 x 15 m at low tide, the pattern the eye first meets --------------------------------------------------------
function flats() {
  const W = 640, H = 480, r = L.mulberry(5), put = [], F = (x, y) => vnoise(x, y, 150, 31) * 0.7 + vnoise(x, y, 60, 32) * 0.3, kind = (x, y) => vnoise(x + 900, y, 200, 8) > 0.52 ? 'KnottedWrack' : 'Bladderwrack';
  /* today: singles in clumps, thick in the middle, as the game scatters them */
  const was = []; for (let i = 0; i < 9000; i++) { const x = r() * W, y = r() * H, f = F(x, y); if (f < 0.50) continue; if (was.every(q => Math.hypot(q.x - x, (q.y - y) * 1.3) > (f > 0.60 ? 21 : 34))) was.push({ x, y, key: kind(x, y), v: r() * 4 | 0, stage: f > 0.58 ? 'mature' : 'young' }); }
  /* rig 6: a bed where a clump is thick, smaller ones toward its rim, singles outside; no picture within 4 m of its twin */
  for (const [b, rad, lo, n] of [['bed5', 62, 0.66, 40], ['bed3', 38, 0.60, 60], ['bed2', 22, 0.54, 70], ['', 11, 0.48, 160]]) for (let i = 0, c = 0; i < n * 60 && c < n; i++) { const x = r() * W, y = r() * H; if (F(x, y) < lo || put.some(q => Math.hypot(q.x - x, (q.y - y) * 1.5) < (q.rad + rad) * 0.66)) continue; const k = kind(x, y), key = b ? k + '.' + b : k, o = [0, 1, 2, 3].filter(v => put.every(q => q.key !== key || q.v !== v || Math.hypot(q.x - x, q.y - y) > 128)); if (!o.length) continue; put.push({ x, y, rad, key, v: o[r() * o.length | 0], stage: b || r() < 0.5 ? 'mature' : 'young' }); c++; }
  for (const [name, R, list] of [['today', R5, was], ['rig6', R6, put]]) { const c = new L.Canvas(W, H); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) c.rect(x, y, 1, 1, L.grade(ground('Ripple', x, y).map(v => v * 0.86), SKY.noon)); list.sort((a, b) => a.y - b.y).forEach(p => plant(c, R, R.frame(p.key, { water: -0.85, season: 'summer', stage: p.stage, variant: p.v }), Math.round(p.x), Math.round(p.y), SKY.noon)); out(c, 'flats-' + name, 1); }
}

// ---- 5. the whole kit ----------------------------------------------------------------------------------------------------------------
function kit() {
  /* rows of frames set on their roots, a label before each */
  const sheet = (name, rows, bg, k) => { let H = 6, W = 0; const laid = rows.map(([label, fr]) => { const up = Math.max(...fr.map(f => f.mdl.pivot.y)), dn = Math.max(...fr.map(f => f.v.h - f.mdl.pivot.y)), y = H + 8 + up; H = y + dn + 5; W = Math.max(W, 6 + fr.reduce((a, f) => a + f.v.w + 6, 0), 8 + label.length * 6); return { label, fr, y, up }; }); const c = new L.Canvas(Math.max(W, 200), H, bg); for (const q of laid) { c.text(q.label, 4, q.y - q.up - 7, '#2a2a24'); let x = 6; for (const f of q.fr) { c.blit(R6.view(f, 'unlit'), f.v.w, f.v.h, x, q.y - f.mdl.pivot.y); x += f.v.w + 6; } } out(c, name, 1); if (k) out(c, name, k); };
  const F = (key, o) => R6.frame(key, Object.assign({ season: 'summer', stage: 'mature', variant: 0 }, o)), V = [0, 1, 2, 3], sea = R6.SPECIES.filter(s => s.sea), dry = R6.SPECIES.filter(s => !s.sea), poses = (k) => [...new Set(R6.TIDE.map(w => R6.poseOf(k, w)))];
  sheet('kit-sea', sea.flatMap(s => [[s.name + ': ' + poses(s.key).join(', ') + '. then young and seedling, dry and covered', poses(s.key).flatMap(p => V.map(v => F(s.key, { variant: v, pose: p }))).concat(['young', 'seedling'].flatMap(g => ['dry', 'covered'].map(p => F(s.key, { stage: g, pose: p, variant: 1 }))))]]), '#a08f70', 3);
  for (const s of sea.filter(q => (q.key + '.bed5') in R6.PIECES)) sheet('beds-' + s.key, poses(s.key).flatMap(p => [[p + ', fresh', V.map(v => F(s.key + '.bed3', { variant: v, pose: p })).concat(V.map(v => F(s.key + '.bed2', { variant: v, pose: p })))], [p + ', 5 m, the last worn', V.map(v => F(s.key + '.bed5', { variant: v, pose: p, season: v === 3 ? 'winter' : 'summer' }))]]), p6(s.key), 2);
  sheet('beds-drape', ['dry', 'awash', 'covered'].map(p => ['drape over a ledge, ' + p, V.map(v => F('KnottedWrack.drape3', { variant: v, pose: p })).concat(V.map(v => F('KnottedWrack.drape2', { variant: v, pose: p })))]), '#a08f70', 2);
  sheet('beds-HorsetailKelp', poses('HorsetailKelp').map(p => [p, V.map(v => F('HorsetailKelp.bed3', { variant: v, pose: p })).concat(V.map(v => F('HorsetailKelp.bed2', { variant: v, pose: p })))]), '#a08f70', 2);
  sheet('raked', ['KnottedWrack', 'Bladderwrack', 'IrishMoss'].flatMap(k => [[R6.byKey[k].name + ': the bed, dry', V.map(v => F(k + '.bed3', { variant: v }))], ['just raked, the same wet or dry', V.map(v => F(k + '.cut3', { variant: v }))], ['half grown back, dry then covered', V.map(v => F(k + '.half3', { variant: v })).concat(V.map(v => F(k + '.half3', { variant: v, pose: 'covered' })))]]), '#8d8272', 2);
  function p6() { return '#a08f70'; }
  const yr = (key) => R6.SEASONS.map((s, i) => F(key, { season: s, variant: i }));
  sheet('kit-marsh', dry.map(s => [s.name + ': spring, summer, autumn, winter; young, seedling' + (poses(s.key).length > 1 ? '; standing in 0.5 and 1 m' : ''), yr(s.key).concat([F(s.key, { stage: 'young', variant: 1 }), F(s.key, { stage: 'seedling', variant: 2 })], poses(s.key).slice(1).map(p => F(s.key, { pose: p })))]), '#b8ab88', 3);
  sheet('stands', Object.keys(R6.PIECES).filter(k => !R6.byKey[k.split('.')[0]].sea && !/2$/.test(k)).map(k => [k + ': the year', yr(k)]), '#b8ab88', 2);
  sheet('stands-small', Object.keys(R6.PIECES).filter(k => !R6.byKey[k.split('.')[0]].sea && /2$/.test(k)).map(k => [k + ': four of them', V.map(v => F(k, { variant: v }))]), '#b8ab88', 2);
  /* loose weed */
  const c = new L.Canvas(470, 470, '#4f7d80'); let y = 10; c.text('floating: today, then rig 6 living, golden, bleached', 4, 3); for (const k of Object.keys(R6.LOOSE.float)) { const S = OLD.SPECIES[k]; let x = 4; S.variants.forEach((v, i) => { const q = OLD.render(k, { variant: i }, 'living'); c.blit(q.rgba, q.w, q.h, x, y); x += q.w + 2; }); x = 214; S.variants.forEach((v, i) => { const f = R6.loose('float', k, { variant: i }); c.blit(R6.view(f, 'unlit'), f.v.w, f.v.h, x, y); x += f.v.w + 2; }); y += S.cell.h; x = 214; for (const row of ['golden', 'bleached']) { S.variants.slice(0, 2).forEach((v, i) => { const f = R6.loose('float', k, { variant: i, row }); c.blit(R6.view(f, 'unlit'), f.v.w, f.v.h, x, y); x += f.v.w; }); } y += S.cell.h + 2; }
  c.rect(0, y, 470, 470 - y, '#b39d74'); c.text('washed up: today, then rig 6', 4, y + 3, '#2a2a24'); let x = 4; for (const t of ['wisp', 'clump', 'mat']) for (const v of ['a', 'b']) { const q = WASH.render(t, v, 'beach'); c.blit(q.rgba, q.w, q.h, x, y + 12); x += q.w + 4; } x = 214; for (const t of ['wisp', 'clump', 'mat']) for (const v of V) { const f = R6.loose('washed', t, { variant: v }); c.blit(R6.view(f, 'unlit'), f.v.w, f.v.h, x, y + 12); x += f.v.w + 3; } y += 40; c.text('the eight lengths of wrack line, and six scraps', 4, y, '#2a2a24'); y += 9; x = 4; let mh = 0; for (let i = 0; i < 8; i++) { const f = R6.loose('line', i); if (x + f.v.w > 466) { x = 4; y += mh + 3; mh = 0; } c.blit(R6.view(f, 'unlit'), f.v.w, f.v.h, x, y); x += f.v.w + 5; mh = Math.max(mh, f.v.h); } for (let i = 0; i < 6; i++) { const f = R6.loose('scrap', i); if (x + f.v.w > 466) { x = 4; y += mh + 3; mh = 0; } c.blit(R6.view(f, 'unlit'), f.v.w, f.v.h, x, y + 8); x += f.v.w + 5; } y += mh + 6;
  const h = new L.Canvas(470, y); h.blit(c.d, 470, 470, 0, 0); out(h, 'kit-loose', 1); out(h, 'kit-loose', 3);
}

if (on('shore')) shore();
if (on('flats')) flats();
if (on('kit')) kit();
