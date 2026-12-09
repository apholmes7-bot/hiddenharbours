#!/usr/bin/env node
/* Hidden Harbours — character kit 12.4: tools/likeness.cjs. Who reads as the same person at 1x: EVERY pair of the cast, across cuts.
     node tools/likeness.cjs            the ranked table before and after data/villagers.proposal.json `likeness.changes`, the gate,
                                        the sheets under renders/villagers/ and renders/villagers/likeness.json
     node tools/likeness.cjs --try '{"lionel_cormier":{"clothes":{"hatCol":"white"}}}'   score a what-if (replaces likeness.changes; writes nothing)
   The cast: the villagers of the outfits table (read like tools/villagers.cjs reads it), Armand Chiasson from `armandBody`, and the
   default player (the fisher preset). Everyone is rig 12 as proposed: outfit, owner decisions, person row.
   THE SCORE of a pair, 0 (nothing alike) to 1 (the same picture), the mean of two views (S: front, SE: three-quarter), idle frame 0, 1x:
     0.30 x silhouette: pixels both figures cover / pixels either covers, at the same pivot
     0.70 x colour: three bands of each figure's own height (top 20 %: head and hat; next 40 %: torso; bottom 40 %: legs), weights
            0.3, 0.4, 0.3; a band scores 1 - dE / 30 (not below 0), dE the CIE76 distance between the two bands' mean Lab colours.
   Two people who live in the same place meet all day, so in the ranked table their pair counts double (rank = score x 2). The default
   player stands beside everyone: every pair with the player counts as the same place.
   THE GATE: no two people of the same place at or above GATE (see `gate` in the report for the number and why). */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), zlib = require('zlib'), cp = require('child_process');
const ROOT = path.resolve(__dirname, '..'), abs = (p) => path.join(ROOT, p), argv = process.argv.slice(2);
const REF = 'origin/main', REL = 'docs/art/rigs/villager-outfits-kit/outfits.json', onDisk = path.resolve(ROOT, '../../villager-outfits-kit/outfits.json');
const OUT = fs.existsSync(onDisk) ? JSON.parse(fs.readFileSync(onDisk, 'utf8')) : JSON.parse(cp.execFileSync('git', ['show', REF + ':' + REL], { cwd: ROOT, maxBuffer: 1 << 26 }).toString('utf8'));
for (const s of ['.js', '.poses.js']) vm.runInThisContext(fs.readFileSync(abs('Art/characterIsoRig12' + s), 'utf8'), { filename: 'characterIsoRig12' + s });
const C = globalThis.CharacterIso12, K = require('./kit.js');
const PROP = JSON.parse(fs.readFileSync(abs('data/villagers.proposal.json'), 'utf8'));
const TABLE = { outfit: 'OUTFITS', shirt: 'SHIRTS', hatCol: 'HATCOLS', apronCol: 'APRONS' };
for (const r of OUT.castRamps || []) { C.palettes[TABLE[r.axis]][r.key] = r.ramp.slice(); if (C.OPTIONS[r.axis].indexOf(r.key) < 0) C.OPTIONS[r.axis].push(r.key); }
const GATE = 0.62, W = { sil: 0.30, col: 0.70, bands: [[0.20, 0.3], [0.40, 0.4], [0.40, 0.3]], dE: 30 }, VIEWS = [[4, 'S'], [3, 'SE']];
const place = (w) => /^St Peters/.test(w) ? 'St Peters' : /Nine Mile/.test(w) ? 'Nine Mile Creek' : /golf/i.test(w) ? 'Heron View golf' : w;
const DECIDED = PROP.outfitDecisions || {}, BODY = ['shape', 'age', 'height', 'weight', 'sex', 'frame'];
/* the cast as rows { key, name, place, base, outfit, person } */
function cast(changes) { const rows = [];
  for (const d of OUT.characters) { let base = d.base, outfit = d.outfit; if (outfit === 'current') { const own = PROP[d.key + 'Body']; if (own) { base = own.base; outfit = own.outfit; } else outfit = {}; }
    rows.push({ key: d.key, name: d.name, place: place(d.where), base, outfit: Object.assign({}, outfit, DECIDED[d.key] || {}), person: Object.assign({}, PROP.people[d.key] || {}) }); }
  const a = PROP.armandBody; rows.push({ key: 'armand_chiasson', name: a.name, place: place(a.where), base: a.base, outfit: Object.assign({}, a.outfit), person: Object.assign({}, a.person) });
  rows.push({ key: 'player', name: 'The default player', place: '*', base: 'fisher', outfit: {}, person: { headSize: 'big', stance: 'plain' } });
  for (const r of rows) { const ch = (changes || {})[r.key]; if (!ch) continue; if (ch.clothes) Object.assign(r.outfit, ch.clothes); if (ch.person) { const p = Object.assign({}, ch.person); if (p.core) { r.base = p.core; delete p.core; } Object.assign(r.person, p); } }
  return rows; }
function buildOf(r) { const o = Object.assign({}, C.BUILDS[r.base], r.outfit, { label: r.name }), q = r.person; if (q.body) for (const f of BODY) o[f] = q.body[f]; if (q.head) o.head = q.head;
  return Object.assign(C.normBuild(o, { headSize: q.headSize || 'big', stance: q.stance || 'plain' }), { preset: null }); }
/* ---- measuring ---- */
const lab = (r, g, b) => { const f = (v) => { v /= 255; return v <= 0.04045 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); }, R = f(r), G = f(g), B = f(b);
  const g3 = (t) => t > 0.008856 ? Math.cbrt(t) : 7.787 * t + 16 / 116, x = g3((0.4124 * R + 0.3576 * G + 0.1805 * B) / 0.95047), y = g3(0.2126 * R + 0.7152 * G + 0.0722 * B), z = g3((0.0193 * R + 0.1192 * G + 0.9505 * B) / 1.08883);
  return [116 * y - 16, 500 * (x - y), 200 * (y - z)]; };
function measure(build) { return VIEWS.map(([d]) => { const r = C.render({ build, clip: 'idle', frame: 0, dir: d }), N = r.W * r.H, mask = new Uint8Array(N); let y0 = r.H, y1 = -1;
  for (let i = 0; i < N; i++) if (r.rgba[i * 4 + 3]) { mask[i] = 1; const y = (i / r.W) | 0; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  const h = y1 - y0 + 1, cuts = [y0, y0 + Math.round(h * 0.20), y0 + Math.round(h * 0.60), y1 + 1], bands = [];
  for (let b = 0; b < 3; b++) { let R = 0, G = 0, B = 0, n = 0; for (let y = cuts[b]; y < cuts[b + 1]; y++) for (let x = 0; x < r.W; x++) { const i = y * r.W + x; if (!mask[i]) continue; R += r.rgba[i * 4]; G += r.rgba[i * 4 + 1]; B += r.rgba[i * 4 + 2]; n++; }
    bands.push(n ? lab(R / n, G / n, B / n) : [0, 0, 0]); }
  return { mask, bands, rgba: r.rgba, W: r.W, H: r.H }; }); }
function score(A, B) { let s = 0; for (let v = 0; v < VIEWS.length; v++) { const a = A[v], b = B[v]; let both = 0, any = 0; for (let i = 0; i < a.mask.length; i++) { if (a.mask[i] && b.mask[i]) both++; if (a.mask[i] || b.mask[i]) any++; }
    let col = 0; W.bands.forEach(([, w], k) => { const p = a.bands[k], q = b.bands[k]; col += w * Math.max(0, 1 - Math.hypot(p[0] - q[0], p[1] - q[1], p[2] - q[2]) / W.dE); });
    s += W.sil * (any ? both / any : 0) + W.col * col; } return s / VIEWS.length; }
function table(rows) { const M = rows.map((r) => measure(buildOf(r))), out = [];
  for (let i = 0; i < rows.length; i++) for (let j = i + 1; j < rows.length; j++) { const same = rows[i].place === rows[j].place || rows[i].place === '*' || rows[j].place === '*', sc = Math.round(score(M[i], M[j]) * 1000) / 1000;
    out.push({ a: rows[i].key, b: rows[j].key, score: sc, samePlace: same, rank: Math.round(sc * (same ? 2 : 1) * 1000) / 1000 }); }
  out.sort((x, y) => y.rank - x.rank || y.score - x.score); return { pairs: out, M }; }
const NAMED = [['wendell_arsenault', 'lionel_cormier'], ['wendell_arsenault', 'leo_arsenault'], ['lionel_cormier', 'leo_arsenault'], ['monique_landry', 'dougie_macneil'], ['basil', 'armand_chiasson'], ['yvette_doiron', 'alma_boudreau'], ['hector_bernard', 'claudette_boudreau'],
  ['mara_fenwick', 'vey_corren'], ['mara_fenwick', 'tobin_rell'], ['mara_fenwick', 'pell_wickett'], ['tobin_rell', 'vey_corren'], ['tobin_rell', 'pell_wickett'], ['vey_corren', 'pell_wickett'], ['odile_marchand', 'player'], ['odile_marchand', 'marguerite_leblanc'], ['leo_arsenault', 'orrin_vale']];
const find = (T, a, b) => T.pairs.find((p) => (p.a === a && p.b === b) || (p.a === b && p.b === a));
const gateOf = (T) => T.pairs.filter((p) => p.samePlace && p.score >= GATE);

if (argv.includes('--try')) { const ch = JSON.parse(argv[argv.indexOf('--try') + 1]), T = table(cast(ch)); for (const [a, b] of NAMED) { const p = find(T, a, b); console.log(p.score.toFixed(3) + (p.samePlace ? ' same ' : '      ') + a + ' / ' + b); }
  console.log('gate ' + GATE + ': ' + (gateOf(T).map((p) => p.a + '/' + p.b + ' ' + p.score).join(', ') || 'clear')); console.log('top: ' + T.pairs.slice(0, 14).map((p) => p.a + '/' + p.b + ' ' + p.score + (p.samePlace ? '*' : '')).join(', ')); process.exit(0); }

const CH = (PROP.likeness || {}).changes || {}, before = table(cast({})), after = table(cast(CH)), rowsB = cast({}), rowsA = cast(CH), nameOf = Object.fromEntries(rowsA.map((r) => [r.key, r.name]));
/* ---- sheets ---- */
const GREY = 128, CW = 40, CH2 = 72, OX = 20, OY = 24;
function sheet(cells, cols) { const rowsN = Math.ceil(cells.length / cols), Wd = cols * CW, Hd = rowsN * CH2, px = new Uint8Array(Wd * Hd * 4).fill(GREY); for (let i = 3; i < px.length; i += 4) px[i] = 255;
  cells.forEach((m, n) => { if (!m) return; const cx = (n % cols) * CW, cy = ((n / cols) | 0) * CH2; for (let y = 0; y < CH2; y++) for (let x = 0; x < CW; x++) { const a = ((y + OY) * m.W + x + OX) * 4; if (!m.rgba[a + 3]) continue; const d = ((cy + y) * Wd + cx + x) * 4; px[d] = m.rgba[a]; px[d + 1] = m.rgba[a + 1]; px[d + 2] = m.rgba[a + 2]; } });
  return { W: Wd, H: Hd, rgba: px }; }
const scale = (img, s) => { const o = new Uint8Array(img.W * s * img.H * s * 4); for (let y = 0; y < img.H * s; y++) for (let x = 0; x < img.W * s; x++) { const a = ((y / s | 0) * img.W + (x / s | 0)) * 4, d = (y * img.W * s + x) * 4; o[d] = img.rgba[a]; o[d + 1] = img.rgba[a + 1]; o[d + 2] = img.rgba[a + 2]; o[d + 3] = 255; } return { W: img.W * s, H: img.H * s, rgba: o }; };
const png = (img, file) => { fs.mkdirSync(path.dirname(abs(file)), { recursive: true }); fs.writeFileSync(abs(file), K.pngBytes(img.W, img.H, zlib.deflateSync(Buffer.from(K.scanlines(img.W, img.H, img.rgba)), { level: 9 }))); };
const both = (img, stem) => { png(img, stem + '.1x.png'); png(scale(img, 4), stem + '.4x.png'); };
const ix = (rows, k) => rows.findIndex((r) => r.key === k);
/* each named pair: before (S, SE of one, S, SE of the other), a gap, then after */
{ const PAIRS = [['wendell_arsenault', 'lionel_cormier', 'leo_arsenault'], ['monique_landry', 'dougie_macneil'], ['basil', 'armand_chiasson'], ['yvette_doiron', 'alma_boudreau'], ['hector_bernard', 'claudette_boudreau'], ['mara_fenwick', 'tobin_rell', 'vey_corren', 'pell_wickett'], ['odile_marchand', 'player']], cells = [], cols = 17;
  for (const grp of PAIRS) { const row = []; for (const T of [[before, rowsB], [after, rowsA]]) { for (const k of grp) { const m = T[0].M[ix(T[1], k)]; row.push(m[0], m[1]); } while (row.length % 9 !== 8 && row.length < 8) row.push(null); if (row.length < 9) { while (row.length < 9) row.push(null); } } while (row.length < cols) row.push(null); cells.push(...row.slice(0, cols)); }
  both(sheet(cells, cols), 'renders/villagers/likeness.pairs.before-after'); }
/* the cast by place, front and three-quarter, before and after */
for (const [tag, T, rows] of [['before', before, rowsB], ['after', after, rowsA]]) { const cells = [], cols = 18;
  for (const pl of ['St Peters', 'Nine Mile Creek', 'Heron View golf', '*']) for (const v of [0, 1]) { const row = rows.map((r, i) => r.place === pl ? T.M[i][v] : null).filter(Boolean); while (row.length < cols) row.push(null); cells.push(...row); }
  both(sheet(cells, cols), 'renders/villagers/likeness.by-place.' + tag); }
/* Odile beside Marguerite (both of St Peters): Marguerite, then Odile in teal (the table on main), in plum (the proposal before this one), in rose (now); S then SE each */
const odile = {}; { const cells = [], om = (col) => { const rows = cast(Object.assign({}, CH, { odile_marchand: { clothes: { outfit: col } } })), T = table(rows.filter((r) => r.key === 'odile_marchand' || r.key === 'marguerite_leblanc')); odile[col] = T.pairs[0].score; return T.M; };
  for (const col of ['teal', 'plum', 'rose']) { const M = om(col); if (!cells.length) cells.push(M[0][0], M[0][1], null); const o = M[1]; cells.push(o[0], o[1], null); }
  both(sheet(cells, cells.length), 'renders/villagers/likeness.odile-marguerite'); }
const top = (T) => T.pairs.slice(0, 40).map((p) => ({ a: nameOf[p.a], b: nameOf[p.b], score: p.score, samePlace: p.samePlace, rank: p.rank }));
const named = NAMED.map(([a, b]) => ({ a: nameOf[a], b: nameOf[b], samePlace: find(before, a, b).samePlace, before: find(before, a, b).score, after: find(after, a, b).score }));
const report = { schema: 'hidden-harbours/character-likeness@1', rig: 'characterIsoRig12.js', revision: C.revision,
  method: { views: VIEWS.map((v) => v[1]), frame: 'idle 0, 1x, rig 12 as proposed', score: '0.30 x silhouette overlap (both / either, same pivot) + 0.70 x colour; colour = three bands of the figure\'s own height (top 20 %, next 40 %, bottom 40 %; weights 0.3, 0.4, 0.3), each 1 - dE76 / 30 of the bands\' mean Lab colours, not below 0; mean of the two views', rank: 'score x 2 for two people of the same place; the default player is of every place', cast: rowsA.length + ' figures: ' + (rowsA.length - 2) + ' villagers of the outfits table, Armand Chiasson, the default player' },
  gate: { sameplaceAtOrAbove: GATE, why: 'Before the changes the five pairs named as the same person or the same kind of person on the same or a like body are the top five of the whole table, from ' + find(before, 'wendell_arsenault', 'lionel_cormier').score + ' down to ' + find(before, 'hector_bernard', 'claudette_boudreau').score + ', and the highest same-place pair nobody named is ' + before.pairs.filter((p) => p.samePlace && !NAMED.some(([a, b]) => (p.a === a && p.b === b) || (p.a === b && p.b === a)))[0].score + '. The gate sits between the two. It is a narrow gap: a pair just under it is still worth a look.', before: gateOf(before).map((p) => ({ a: nameOf[p.a], b: nameOf[p.b], score: p.score })), after: gateOf(after).map((p) => ({ a: nameOf[p.a], b: nameOf[p.b], score: p.score })) },
  named, odileBesideMarguerite: { note: 'score of the pair with Odile\'s cardigan and skirt in each colour; Marguerite wears plum', score: odile }, rankedBefore: top(before), rankedAfter: top(after),
  sheets: { 'likeness.pairs.before-after': 'one row per named group; left: before, each person at S then SE; right: after, the same order. Rows: Wendell, Lionel, Leo; Monique, Dougie; Basil, Armand; Yvette, Alma; Hector, Claudette; Mara, Tobin, Vey, Pell; Odile, the default player', 'likeness.odile-marguerite': 'Marguerite at S, SE; then Odile at S, SE in teal (main), in plum (the proposal before), in rose (now)', 'likeness.by-place.before|after': 'rows: St Peters at S, at SE; Nine Mile Creek at S, at SE; the golf course at S, at SE; the default player at S, at SE' },
  changes: CH };
fs.writeFileSync(abs('renders/villagers/likeness.json'), JSON.stringify(report, null, 1));
for (const n of named) console.log((n.before.toFixed(3)) + ' -> ' + n.after.toFixed(3) + (n.samePlace ? ' same  ' : '       ') + n.a + ' / ' + n.b);
console.log('gate ' + GATE + ' before: ' + (report.gate.before.map((p) => p.a + ' / ' + p.b + ' ' + p.score).join('; ') || 'clear'));
console.log('gate ' + GATE + ' after: ' + (report.gate.after.map((p) => p.a + ' / ' + p.b + ' ' + p.score).join('; ') || 'clear'));
console.log(report.gate.after.length ? 'RESULT: FAIL' : 'RESULT: PASS'); process.exitCode = report.gate.after.length ? 1 : 0;
