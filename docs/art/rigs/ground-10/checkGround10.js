/* Hidden Harbours: the checks on ground pass 10. No Unity here: these are on the bytes the driver writes and nothing else.

     node docs/art/rigs/ground-10/checkGround10.js            every check, on a fresh bake
     node docs/art/rigs/ground-10/checkGround10.js --brief    failures and the summary only

   Each check runs three ways:
     OURS     on this pass's tiles; it must pass
     TODAY    the ones the brief stars, on today's tiles; there it must FAIL, or it is not measuring the complaint
     BROKEN   on a copy spoilt on purpose; it must FAIL, or it is not a check
   Exit code 0 only when all three hold. */
'use strict';
const fs = require('fs'), path = require('path'), os = require('os');
const L = require('./lib/load10.js'), png = require('./lib/png10.js');
L.kit(); const TL = globalThis.TerrainLight6, K8 = globalThis.PxKit8;
const N = 256, NN = N * N, brief = process.argv.includes('--brief'), KINDS = ['albedo', 'normal', 'light', 'detail'];

// ---- the measures ------------------------------------------------------------------------------------------------
const key = (a, i) => a[i * 4] << 16 | a[i * 4 + 1] << 8 | a[i * 4 + 2], lum = (a, i) => .299 * a[i * 4] + .587 * a[i * 4 + 1] + .114 * a[i * 4 + 2];
const sd = (v) => { const m = v.reduce((p, q) => p + q, 0) / v.length; return Math.sqrt(v.reduce((p, q) => p + (q - m) ** 2, 0) / v.length); };
const MEASURE = {};
MEASURE.mean = (a) => { const m = [0, 0, 0]; for (let i = 0; i < NN; i++) for (let k = 0; k < 3; k++) m[k] += a[i * 4 + k] / NN; return m; };
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);
/* share of texels that match none of their four neighbours, the tile wrapping */
MEASURE.lone = function (a) { let n = 0; for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const v = key(a, y * N + x); if (key(a, y * N + (x + 1 & 255)) !== v && key(a, y * N + (x - 1 & 255)) !== v && key(a, (y + 1 & 255) * N + x) !== v && key(a, (y - 1 & 255) * N + x) !== v) n++; } return 100 * n / NN; };
MEASURE.colours = (a) => { const s = new Set(); for (let i = 0; i < NN; i++) s.add(key(a, i)); return s.size; };
/* red minus green of each half-metre square: how far the furthest lies from the tile's own average, in standard deviations */
MEASURE.point = function (a) { const q = []; for (let Y = 0; Y < 16; Y++) for (let X = 0; X < 16; X++) { let s = 0; for (let y = 0; y < 16; y++) for (let x = 0; x < 16; x++) { const i = ((Y * 16 + y) * N + X * 16 + x) * 4; s += a[i] - a[i + 1]; } q.push(s / 256); } const m = q.reduce((p, v) => p + v, 0) / q.length, d = sd(q) || 1; return Math.max(...q.map(v => Math.abs(v - m) / d)); };
MEASURE.rows = function (a) { const r = new Array(N).fill(0), c = new Array(N).fill(0); for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const l = lum(a, y * N + x) / N; r[y] += l; c[x] += l; } return sd(r) / sd(c); };
for (const f of ['lone', 'colours', 'point', 'rows', 'mean']) { const g = MEASURE[f], seen = new Map(); MEASURE[f] = (a) => { if (!seen.has(a)) seen.set(a, g(a)); return seen.get(a); }; }
const { lone, colours, point, rows, mean } = MEASURE;
/* the step across a join, against the steps between neighbouring lines inside the two tiles: mean over the 256 texels of the
   join. down = the tiles are stacked. Returns the join over the largest inside step: at most 1 is no seam. */
const INSIDE = new Map();
function join(a, b, down) {
  const at = (t, u, v) => (down ? v * N + u : u * N + v) * 4, step = (s, i, t, j) => { let q = 0; for (let u = 0; u < N; u++) { const p = at(s, u, i), r = at(t, u, j); q += Math.hypot(s[p] - t[r], s[p + 1] - t[r + 1], s[p + 2] - t[r + 2]); } return q / N; };
  const inside = (t) => { const m = INSIDE.get(t) || INSIDE.set(t, {}).get(t); if (m[down] == null) { m[down] = 0; for (let i = 0; i < N - 1; i++) m[down] = Math.max(m[down], step(t, i, t, i + 1)); } return m[down]; };
  return step(a, N - 1, b, 0) / Math.max(inside(a), inside(b));
}

// ---- the results --------------------------------------------------------------------------------------------------
let bad = 0, ran = 0; const table = [];
const say = (s) => { if (!brief) console.log(s); };
const head = (s) => say('\n' + s);
function must(ok, what) { ran++; if (!ok) { bad++; console.log('  FAIL  ' + what); } else say('  ok    ' + what); return ok; }
const f1 = (v) => v.toFixed(1), f2 = (v) => v.toFixed(2);

/* each rule: takes a set {name: {albedo, ..}} plus what it needs, returns a list of complaints (empty = passes) */
const LIMIT = { lone: 7, colours: 30, step: 8, lawn: 15, point: 3.5, rows: 2, memory: 84, night: 7, lit: 5 };
const RULE = {
  speckle: (s, names) => names.filter(n => lone(s[n].albedo) > LIMIT.lone).map(n => `${n} ${f1(lone(s[n].albedo))} %`),
  colours: (s, names) => names.filter(n => colours(s[n].albedo) > LIMIT.colours).map(n => `${n} ${colours(s[n].albedo)}`),
  apart: (s, pairs) => pairs.filter(([a, b, d]) => dist(mean(s[a].albedo), mean(s[b].albedo)) < d).map(([a, b, d]) => `${a} and ${b} ${f1(dist(mean(s[a].albedo), mean(s[b].albedo)))}, needs ${d}`),
  /* the same distances in all four seasons: every texel's palette and band read from its light map, its colour from the season's row */
  year: (s, S, pairs) => ['spring', 'summer', 'autumn', 'winter'].flatMap(q => {
    const rows = {}; for (const r of S.rows) (rows[r.tile] = rows[r.tile] || [])[r.palette] = r[q].map(h => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16)));
    const at = (n) => { const m = [0, 0, 0], L = s[n].light; for (let i = 0; i < NN; i++) { const v = L[i * 4 + 3], c = rows[n][v >> 3][v & 7]; for (let k = 0; k < 3; k++) m[k] += c[k] / NN; } return m; };
    return pairs.map(([a, b, d]) => [a, b, d, dist(at(a), at(b))]).filter(p => p[3] < p[2]).map(p => `${q}: ${p[0]} and ${p[1]} ${f1(p[3])}, needs ${p[2]}`);
  }),
  point: (s, names) => names.filter(n => point(s[n].albedo) > LIMIT.point).map(n => `${n} ${f2(point(s[n].albedo))} sd`),
  rows: (s, names) => names.filter(n => rows(s[n].albedo) > LIMIT.rows).map(n => `${n} ${f2(rows(s[n].albedo))}`),
  seams: (s, pairs) => { const out = []; for (const [a, b] of pairs) for (const down of [false, true]) for (const k of KINDS) { const j = join(s[a][k], s[b][k], down); if (j > 1.0001) out.push(`${a} ${down ? 'above' : 'left of'} ${b}, ${k}: ${f2(j)} of the largest step inside`); } return out; },
  contract: (dir, R) => {
    const out = [], B = require('./lib/bake10.js')(TL), names = new Set();
    if (R.version !== 1 || R.size !== N || R.ladder.join() !== '_Lo,,_Hi' || !Array.isArray(R.tipDirections) || R.tipDirections.length !== 8) out.push('the head of TerrainRelight.json');
    const want = ['name', 'key', 'step', 'palettes', 'heightMin', 'heightMax', 'heightRange', 'pondMax', 'sha256'].join();
    for (const t of R.tiles) {
      if (names.has(t.name)) out.push(t.name + ' twice'); names.add(t.name);
      if (Object.keys(t).join() !== want) out.push(t.name + ': its fields'); const P = t.palettes.length / 5;
      if (!Number.isInteger(P) || P < 1 || P > 16) { out.push(`${t.name}: ${P} palettes`); continue; }
      if (!t.palettes.every(c => /^#[0-9a-f]{6}$/.test(c))) out.push(t.name + ': a colour is not #rrggbb');
      const m = {};
      for (const k of KINDS) { const f = path.join(dir, t.name + (k === 'albedo' ? '' : '_' + k) + '.png'); if (!fs.existsSync(f)) { out.push('missing ' + path.basename(f)); continue; } const im = png.read(f); if (im.w !== N || im.h !== N) { out.push(`${path.basename(f)} is ${im.w} x ${im.h}`); continue; } if (B.sha(im.rgba) !== t.sha256[k]) out.push(path.basename(f) + ': its checksum'); m[k] = im.rgba; }
      if (Object.keys(m).length < 4) continue; let e1 = 0, e2 = 0, e3 = 0;
      for (let i = 0; i < NN; i++) {
        if (m.albedo[i * 4 + 3] !== 255) e1++; const v = m.light[i * 4 + 3], p = v >> 3, b = v & 7; if (p >= P || b > 4) { e2++; continue; }
        const c = '#' + key(m.albedo, i).toString(16).padStart(6, '0'), at = t.palettes.slice(p * 5, p * 5 + 5).indexOf(c); if (at < 0 || at > b || at < b - 2) e3++;
      }
      if (e1) out.push(`${t.name}: ${e1} texels are not opaque`); if (e2) out.push(`${t.name}: ${e2} texels point outside the palettes`); if (e3) out.push(`${t.name}: ${e3} texels are not the colour their palette and band say`);
    }
    return out;
  },
  seasons: (R, S) => {
    const out = [], l = (h) => .299 * parseInt(h.slice(1, 3), 16) + .587 * parseInt(h.slice(3, 5), 16) + .114 * parseInt(h.slice(5, 7), 16); let i = 0;
    const total = R.tiles.reduce((n, t) => n + t.palettes.length / 5, 0); if (S.rows.length !== total) out.push(`${S.rows.length} rows for ${total} palettes`);
    for (const t of R.tiles) for (let p = 0; p < t.palettes.length / 5; p++, i++) {
      const r = S.rows[i]; if (!r) continue; const id = `row ${i} (${t.name} ${p})`; if (r.tile !== t.name || r.palette !== p) out.push(id + ' is out of order');
      for (const q of ['spring', 'summer', 'autumn', 'winter']) { const v = r[q]; if (!Array.isArray(v) || v.length !== 5 || !v.every(c => /^#[0-9a-f]{6}$/.test(c))) { out.push(`${id}: ${q}`); continue; } for (let b = 1; b < 5; b++) if (l(v[b]) <= l(v[b - 1])) out.push(`${id}: ${q}, band ${b} is not lighter than the one below`); }
      if (r.summer.join() !== t.palettes.slice(p * 5, p * 5 + 5).join()) out.push(id + ': summer is not what was baked');
    }
    return out;
  },
  /* the night option, under the kit's own night: neighbouring grasses at least LIMIT.night apart in every season, and thin turf not
     brighter than crisp lawn by more than LIMIT.lit, or it would look lit */
  night: (rows, G10) => {
    const sky = globalThis.WeatherSky.at({ time: 22.75 }), out = [], rgb = (h) => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16)), lum = (c) => c[0] * .3 + c[1] * .59 + c[2] * .11;
    for (const q of G10.SEASONS) {
      const at = (key, step, own) => {
        const b = G10.build(key, step), n = G10.TILES.find(t => t.key === key && t.step === step).name;
        b.tile.pals = b.roles.map((r, p) => { const v = own ? rows.find(x => x.tile === n && x.palette === p)[q] : G10.ramp(r, q); if (!TL.CLASS_OF.has(v[2])) TL.CLASS_OF.set(v[2], G10.ROLES[r][0]); return v.map(rgb); });
        return mean(TL.relight(TL.gbuf(b.tile, { relief: b.relief }), sky));
      };
      const g = [0, 1, 2].map(s => at('grass', s, 1)), lawn = at('lawn', 2, 0);
      for (const k of [0, 1]) if (dist(g[k], g[k + 1]) < LIMIT.night) out.push(`${q}: steps ${k + 1} and ${k + 2} ${f1(dist(g[k], g[k + 1]))}, needs ${LIMIT.night}`);
      if (lum(g[0]) > lum(lawn) + LIMIT.lit) out.push(`${q}: thin turf ${f1(lum(g[0]) - lum(lawn))} brighter than the lawn, at most ${LIMIT.lit}`);
    }
    return out;
  },
  memory: (n) => n > LIMIT.memory ? [`${n} steps of ${LIMIT.memory}`] : [],
  same: (A, B) => { const a = fs.readdirSync(A).sort(), b = fs.readdirSync(B).sort(); if (a.join() !== b.join()) return ['the file lists differ']; return a.filter(f => !fs.readFileSync(path.join(A, f)).equals(fs.readFileSync(path.join(B, f)))); },
};

(async function () {
  // what pass 9 thinks its colours are, before a line of ours has loaded
  const kit9 = {}; for (const m of JSON.parse(fs.readFileSync(path.join(L.RIGS, 'terrain', 'materials.json'), 'utf8')).materials) if (m.px) kit9[m.key] = m.name;
  for (const k of Object.keys(kit9)) for (let s = 0; s < 3; s++) K8.build(k, s, { pass: 8 }); const class9 = new Map(TL.CLASS_OF);
  L.kit(['groundRig10.js']); const G10 = globalThis.GroundRig10, { bake } = require('./bakeGround10.js'), B = require('./lib/bake10.js')(TL);
  const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'ground10-')), A = path.join(tmp, 'a'), Z = path.join(tmp, 'b');
  try {
    const [one] = await Promise.all([bake(A, { jobs: 2 }), bake(Z, { jobs: 2, reverse: true })]), R = JSON.parse(fs.readFileSync(path.join(A, 'TerrainRelight.json'))), S = JSON.parse(fs.readFileSync(path.join(A, 'GroundSeasons.json')));
    const ours = {}; for (const t of R.tiles) { ours[t.name] = {}; for (const k of KINDS) ours[t.name][k] = png.read(path.join(A, t.name + (k === 'albedo' ? '' : '_' + k) + '.png')).rgba; }
    const T = G10.TILES, of = (...k) => T.filter(t => k.includes(t.key)).map(t => t.name), name = (k, s, v) => T.find(t => t.key === k && t.step === s && t.variant === (v | 0)).name;

    // today's tiles: pass 9's from the kit, and the live lawn, which came before the kit
    const today = {}, put = (k) => { for (let s = 0; s < 3; s++) { const b = K8.build(k, s, { pass: 8 }); today[kit9[k] + G10.STEPS[s]] = B.maps(k, k, s, b.tile, b.relief).maps; } };
    for (const k of ['grass', 'marsh', 'ripple', 'foreshore']) put(k);
    const art = path.join(L.RIGS, '..', '..', '..', 'Assets', '_Project', 'Art', 'Terrain'); let lawn = true;
    for (const s of G10.STEPS) { try { today['Lawn' + s] = { albedo: png.read(path.join(art, 'Lawn' + s + '.png')).rgba }; } catch (e) { lawn = false; } }
    if (!lawn) console.log('  note  Assets/_Project/Art/Terrain/Lawn*.png is a Git LFS pointer here; today\'s lawn is left out');
    const old = (...k) => k.flatMap(m => G10.STEPS.map(s => m + s)).filter(n => today[n]);

    head('What each tile measures'); say('  ' + 'tile'.padEnd(18) + 'lone %  colours  worst square  rows:cols  average');
    for (const n of Object.keys(ours)) { const a = ours[n].albedo, r = [n, lone(a), colours(a), point(a), rows(a), mean(a)]; table.push(r); say(`  ${n.padEnd(18)}${f1(r[1]).padStart(5)}${String(r[2]).padStart(9)}${f2(r[3]).padStart(12)}${f2(r[4]).padStart(12)}    ${r[5].map(f1).join(' ')}`); }
    say('  today'); for (const n of Object.keys(today)) { const a = today[n].albedo; say(`  ${n.padEnd(18)}${f1(lone(a)).padStart(5)}${String(colours(a)).padStart(9)}${f2(point(a)).padStart(12)}${f2(rows(a)).padStart(12)}    ${mean(a).map(f1).join(' ')}`); }

    /* one rule, three ways */
    const three = (title, mine, now, broken) => {
      head(title); const c = mine(); must(!c.length, `ours${c.length ? ': ' + c.join('; ') : ''}`);
      if (now) { const c9 = now(); must(c9.length > 0, `today's tiles fail it${c9.length ? ' (' + c9.slice(0, 4).join('; ') + (c9.length > 4 ? ', ...' : '') + ')' : '. THEY DID NOT'}`); }
      const cb = broken(); must(cb.length > 0, `a spoilt copy fails it${cb.length ? ' (' + cb[0] + ')' : '. IT DID NOT'}`);
    };
    const copy = (a) => Uint8ClampedArray.from(a), spoil = (n, fn) => { const a = copy(ours[n].albedo); fn(a); return { [n]: { ...ours[n], albedo: a } }; }, rnd = (i, s) => globalThis.PxLang.hash2(i & 255, i >> 8, s);
    const NEW = of('grass', 'lawn', 'marsh', 'woodsfloor', 'heath', 'tilled'), G1 = name('grass', 1), FLAT = of('ripple', 'foreshore');
    three(`Speckle: at most ${LIMIT.lone} % of texels match none of their four neighbours`, () => RULE.speckle(ours, NEW), () => RULE.speckle(today, old('Grass', 'Lawn', 'Marsh')), () => RULE.speckle(spoil(G1, a => { for (let i = 0; i < NN; i++) if (rnd(i, 1) < .1) a[i * 4] += 9; }), [G1]));
    three(`Few colours: at most ${LIMIT.colours} in a tile`, () => RULE.colours(ours, Object.keys(ours)), () => RULE.colours(today, Object.keys(today)), () => RULE.colours(spoil(G1, a => { for (let i = 0; i < NN; i++) a[i * 4 + 2] = i & 63; }), [G1]));
    const steps = ['grass', 'woodsfloor', 'heath', 'tilled'].flatMap(k => [0, 1, 2].slice(0, 2).flatMap(s => [0, 1, 2].slice(0, G10.MATS[k].variants).map(v => [name(k, s, v), name(k, s + 1, v), LIMIT.step])));
    three(`Told apart: neighbouring steps ${LIMIT.step} apart, crisp lawn and middle grass ${LIMIT.lawn}`, () => RULE.apart(ours, [...steps, [name('lawn', 2), G1, LIMIT.lawn]]), () => RULE.apart(today, [['Grass_Lo', 'Grass', LIMIT.step], ['Grass', 'Grass_Hi', LIMIT.step], ...(lawn ? [['Lawn_Hi', 'Grass', LIMIT.lawn]] : [])]), () => RULE.apart({ a: ours[G1], b: ours[name('grass', 1, 1)] }, [['a', 'b', LIMIT.step]]));
    const all = [...[0, 1].map(k => [name('grass', k), name('grass', k + 1), LIMIT.step]), [name('lawn', 1), G1, LIMIT.lawn], [name('lawn', 2), G1, LIMIT.lawn]];
    three(`Told apart all year: in each season the three grasses ${LIMIT.step} apart, kept and crisp lawn ${LIMIT.lawn} from middle grass`, () => RULE.year(ours, S, all), null, () => {
      const W = JSON.parse(JSON.stringify(S)), g = W.rows.filter(r => r.tile === G1); W.rows.filter(r => r.tile === name('lawn', 1)).forEach((r, i) => { r.autumn = g[i % g.length].autumn; }); return RULE.year(ours, W, all); });
    three(`Nothing to point at: no half-metre square more than ${LIMIT.point} standard deviations from its tile`, () => RULE.point(ours, of('grass', 'lawn')), () => RULE.point(today, old('Grass')), () => RULE.point(spoil(G1, a => { for (let y = 100; y < 112; y++) for (let x = 60; x < 76; x++) a[(y * N + x) * 4] += 60; }), [G1]));
    three(`No rows: row averages spread at most ${LIMIT.rows} times as much as column averages`, () => RULE.rows(ours, FLAT), () => RULE.rows(today, old('Ripple', 'Foreshore')), () => RULE.rows(spoil(FLAT[1], a => { for (let y = 0; y < N; y++) if (y % 11 < 3) for (let x = 0; x < N; x++) a[(y * N + x) * 4 + 1] -= 12; }), [FLAT[1]]));
    const touch = []; for (const [k, M] of Object.entries(G10.MATS)) for (let s = 0; s < 3; s++) for (let a = 0; a < M.variants; a++) for (let b = 0; b < M.variants; b++) touch.push([name(k, s, a), name(k, s, b)]);
    three(`Seams: across a join no bigger a step than inside, all four maps, ${touch.length} pairs, both ways`, () => RULE.seams(ours, touch), null, () => { const a = copy(ours[G1].albedo); for (let y = 0; y < N; y++) for (let x = 0; x < 3; x++) a[(y * N + x) * 4] = 255 - a[(y * N + x) * 4]; return RULE.seams({ a: ours[G1], b: { ...ours[G1], albedo: a } }, [['a', 'b']]); });
    const twin = (() => { const out = []; for (let s = 0; s < 3; s++) for (let v = 1; v < 3; v++) { const a = ours[name('grass', s)].albedo, b = ours[name('grass', s, v)].albedo; let same = 0; for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const e = Math.min(x, y, N - 1 - x, N - 1 - y), eq = key(a, y * N + x) === key(b, y * N + x); if (e < 4 && !eq) { out.push(`${name('grass', s, v)} at ${x}, ${y}`); y = N; break; } if (eq) same++; } if (same / NN > .8) out.push(`${name('grass', s, v)} is ${f1(100 * same / NN)} % the first tile`); } return out; })();
    must(!twin.length, 'the three grass tiles share their outer 4 texels and differ inside' + (twin.length ? ': ' + twin.join('; ') : ''));

    head('Contract: sizes, opaque colour, palettes, bands, every file present with its checksum'); { const c = RULE.contract(A, R); must(!c.length, 'ours' + (c.length ? ': ' + c.join('; ') : '')); }
    const wreck = (what, fn) => { const d = path.join(tmp, 'w'); fs.rmSync(d, { recursive: true, force: true }); fs.mkdirSync(d); const r = JSON.parse(JSON.stringify(R)); r.tiles = r.tiles.slice(0, 1); const n = r.tiles[0].name; for (const k of KINDS) { const f = n + (k === 'albedo' ? '' : '_' + k) + '.png'; fs.copyFileSync(path.join(A, f), path.join(d, f)); } fn(d, r, n); const c = RULE.contract(d, r); must(c.length > 0, `a spoilt copy fails it: ${what}${c.length ? ' (' + c[0] + ')' : '. IT DID NOT'}`); };
    const redo = (d, r, n, k, fn) => { const f = path.join(d, n + (k === 'albedo' ? '' : '_' + k) + '.png'), im = png.read(f); fn(im.rgba); png.write(f, im.rgba, N, N); r.tiles[0].sha256[k] = B.sha(im.rgba); };
    wreck('a map missing', (d, r, n) => fs.unlinkSync(path.join(d, n + '_light.png'))); wreck('a checksum', (d, r) => { r.tiles[0].sha256.normal = 'f' + r.tiles[0].sha256.normal.slice(1); });
    wreck('a hole in the colour', (d, r, n) => redo(d, r, n, 'albedo', a => { a[3] = 254; })); wreck('a band past the ladder', (d, r, n) => redo(d, r, n, 'light', a => { a[3] = 7; })); wreck('a colour outside its palette', (d, r, n) => redo(d, r, n, 'albedo', a => { a[0] ^= 9; })); wreck('seventeen palettes', (d, r) => { while (r.tiles[0].palettes.length < 85) r.tiles[0].palettes.push('#101010'); });

    head('Seasons: every palette has four sets of five bands, dark to light'); { const c = RULE.seasons(R, S); must(!c.length, `ours, ${S.rows.length} palettes` + (c.length ? ': ' + c.slice(0, 6).join('; ') : '')); }
    for (const [what, fn] of [['two bands swapped', s => { const v = s.rows[3].autumn;[v[1], v[2]] = [v[2], v[1]]; }], ['a row missing', s => s.rows.splice(5, 1)], ['a season missing', s => delete s.rows[2].winter]]) { const s = JSON.parse(JSON.stringify(S)); fn(s); const c = RULE.seasons(R, s); must(c.length > 0, `a spoilt copy fails it: ${what}${c.length ? ' (' + c[0] + ')' : '. IT DID NOT'}`); }

    three(`The night option: the three grasses ${LIMIT.night} apart at night in every season, none of them looking lit`, () => RULE.night(S.nightOption.rows, G10), null, () => RULE.night(S.rows, G10));
    { const want = S.rows.filter(r => r.tile.startsWith('Grass')).map(r => r.tile + r.palette).join(), l = (h) => parseInt(h.slice(1, 3), 16) * .3 + parseInt(h.slice(3, 5), 16) * .59 + parseInt(h.slice(5), 16) * .11;
      must(S.nightOption.rows.map(r => r.tile + r.palette).join() === want && S.nightOption.rows.every(r => G10.SEASONS.every(q => r[q].length === 5 && r[q].every((c, b) => /^#[0-9a-f]{6}$/.test(c) && (!b || l(c) > l(r[q][b - 1]))))), 'one row for every grass palette, in order, five bands dark to light'); }

    head('Memory: one step with its four maps is 1 MB unpacked (256 x 256 x 4 bytes x 4 maps)');
    const base = Object.values(kit9), mine = {}; for (const t of T) mine[G10.MATS[t.key].name] = (mine[G10.MATS[t.key].name] || 0) + 1;
    const kept = base.filter(n => !mine[n]).length * 3, total = kept + T.length; for (const [n, c] of Object.entries(mine)) say(`        ${n.padEnd(12)}${c} MB${base.includes(n) ? ', in place of 3' : n === 'Lawn' ? ', in place of 3 colour maps with no relight' : ', new'}`);
    { const c = RULE.memory(total); must(!c.length, `pass 9 is ${base.length * 3} steps; this pass is ${T.length}, and ${kept} of pass 9's stay: ${total} of ${LIMIT.memory}`); must(RULE.memory(total + 4).length > 0, 'four steps more would fail it'); }

    head('Same seed, same ground: two bakes, one of them in reverse order'); { const c = RULE.same(A, Z); must(!c.length, `${fs.readdirSync(A).length} files, byte for byte` + (c.length ? ': ' + c.join(', ') : '')); const f = path.join(Z, G1 + '.png'), b = fs.readFileSync(f); b[b.length - 20] ^= 1; fs.writeFileSync(f, b); must(RULE.same(A, Z).length > 0, 'a single changed bit fails it'); }
    const src = fs.readFileSync(path.join(__dirname, 'groundRig10.js'), 'utf8'); must(!/Math\.random|Date\b|performance\.now/.test(src), 'no clock and no unseeded randomness in the rig');

    head('Pass 9 is untouched');
    { let moved = 0; for (const [h, c] of class9) if (TL.CLASS_OF.get(h) !== c) moved++; must(!moved, `loading this pass changes the surface class of none of pass 9's ${class9.size} colours` + (moved ? ': ' + moved + ' changed' : ''));
      const live = JSON.parse(fs.readFileSync(path.join(art, 'TerrainRelight.json'), 'utf8')), off = []; for (const [k, s] of [['grass', 1], ['dirt', 2], ['ripple', 0], ['shingle', 1], ['mud', 2]]) { const b = K8.build(k, s, { pass: 8 }), n = kit9[k] + G10.STEPS[s], w = live.tiles.find(t => t.name === n), g = B.maps(n, k, s, b.tile, b.relief).row; if (!w || JSON.stringify(w) !== JSON.stringify(g)) off.push(n); }
      must(!off.length, 'this pass\'s writer, given pass 9\'s own tiles, gives the rows and checksums the game ships today' + (off.length ? ': not ' + off.join(', ') : '')); }
    const doc = path.join(__dirname, 'bake', 'GroundSeasons.json'); if (fs.existsSync(doc)) { head('The committed documents'); for (const f of ['TerrainRelight.json', 'GroundSeasons.json']) must(fs.readFileSync(path.join(__dirname, 'bake', f)).equals(fs.readFileSync(path.join(A, f))), `bake/${f} is what the driver writes`); }
  } finally { fs.rmSync(tmp, { recursive: true, force: true }); }
  console.log(`\n${ran - bad} of ${ran} checks hold${bad ? ', ' + bad + ' DO NOT' : ''}. These are on the bytes only: the game has not been run.`);
  process.exit(bad ? 1 : 0);
})().catch(e => { console.error(e); process.exit(1); });
