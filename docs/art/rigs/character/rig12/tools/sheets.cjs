#!/usr/bin/env node
/* Hidden Harbours — character kit 12.0: tools/sheets.cjs draws every proof sheet under renders/. Node 18 or later, built-ins only.
     node tools/sheets.cjs            every sheet (about two minutes)
     node tools/sheets.cjs audit      only renders/audit (rig 10.3 as it ships: the BEFORE)
     node tools/sheets.cjs proof      only renders/proof (before beside after, the new clips, the silhouettes, the line-up)
   BEFORE is rig 10.3, loaded from ../rig10 (not modified). AFTER is this kit with data/people.proposal.json laid over each preset.
   Every figure is CharacterIso.render() on a flat mid-grey ground (128,128,128), 32 px per metre; 4x is the 1x sheet scaled, nearest
   neighbour. A .gif plays a clip at its own frame time; if a sheet holds more than 256 colours the GIF (only) drops low colour bits. */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), zlib = require('zlib');
const ROOT = path.resolve(__dirname, '..'), abs = (p) => path.join(ROOT, p), want = process.argv[2] || 'all';
const load = (dir, n) => { for (const s of ['.js', '.poses.js']) vm.runInThisContext(fs.readFileSync(path.join(dir, 'Art/characterIsoRig' + n + s), 'utf8'), { filename: 'characterIsoRig' + n + s }); return globalThis['CharacterIso' + n]; };
const A = load(path.resolve(ROOT, '../rig10'), 10), C = load(ROOT, 12), K = require('./kit.js');
const PROP = JSON.parse(fs.readFileSync(abs('data/people.proposal.json'), 'utf8'));
const proposed = (k) => Object.assign(C.normBuild(k, { headSize: PROP.people[k].headSize, stance: PROP.people[k].stance }), { preset: null });
const GREY = [128, 128, 128], WHITE = [255, 255, 255], DIRS = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
/* ---- pixels ---- */
const mk = (W, H, bg) => { const o = new Uint8Array(W * H * 4); for (let i = 0; i < W * H; i++) { o[i * 4] = bg[0]; o[i * 4 + 1] = bg[1]; o[i * 4 + 2] = bg[2]; o[i * 4 + 3] = 255; } return { W, H, rgba: o }; };
function put(dst, R, dx, dy, o) { o = o || {}; const ox = o.ox || 0, oy = o.oy || 0, cw = o.cw || R.W0, ch = o.ch || R.H0;
  for (let y = 0; y < ch; y++) for (let x = 0; x < cw; x++) { const a = ((y + oy) * R.W0 + x + ox) * 4; if (!R.rgba[a + 3]) continue; const X = dx + x, Y = dy + y; if (X < 0 || Y < 0 || X >= dst.W || Y >= dst.H) continue;
    const d = (Y * dst.W + X) * 4; if (o.sil) { dst.rgba[d] = dst.rgba[d + 1] = dst.rgba[d + 2] = 0; } else { dst.rgba[d] = R.rgba[a]; dst.rgba[d + 1] = R.rgba[a + 1]; dst.rgba[d + 2] = R.rgba[a + 2]; } } }
const scale = (img, s) => { const o = mk(img.W * s, img.H * s, GREY); for (let y = 0; y < o.H; y++) for (let x = 0; x < o.W; x++) { const a = ((y / s | 0) * img.W + (x / s | 0)) * 4, d = (y * o.W + x) * 4; o.rgba[d] = img.rgba[a]; o.rgba[d + 1] = img.rgba[a + 1]; o.rgba[d + 2] = img.rgba[a + 2]; } return o; };
const draw = (R, c) => { const r = R.render(c); return { W0: R.W, H0: R.H, rgba: r.rgba }; };
/* a grid of cells; a cell is [rig, { build, clip, frame, dir }] or null. crop: the part of the 80 x 104 cell kept */
const TIGHT = { cw: 40, ch: 72, ox: 20, oy: 24 }, FULL = { cw: 80, ch: 104, ox: 0, oy: 0 };
function grid(rows, crop, o) { o = o || {}; const cols = Math.max(...rows.map((r) => r.length)), img = mk(crop.cw * cols, crop.ch * rows.length, o.bg || GREY);
  rows.forEach((row, ri) => row.forEach((c, ci) => { if (c) put(img, draw(c[0], c[1]), ci * crop.cw, ri * crop.ch, Object.assign({ sil: o.sil }, crop)); })); return img; }
const written = [];
function png(img, file) { fs.mkdirSync(path.dirname(abs(file)), { recursive: true }); fs.writeFileSync(abs(file), K.pngBytes(img.W, img.H, zlib.deflateSync(Buffer.from(K.scanlines(img.W, img.H, img.rgba)), { level: 9 }))); written.push(file); }
const both = (img, stem, s) => { png(img, stem + '.1x.png'); png(scale(img, s || 4), stem + '.' + (s || 4) + 'x.png'); };
/* ---- GIF89a, one global palette, LZW ---- */
function gif(frames, delaysCs, file) { const W = frames[0].W, H = frames[0].H; let shift = 0, pal, idx;
  for (;;) { pal = new Map(); idx = frames.map((f) => { const o = new Uint8Array(W * H); for (let i = 0; i < W * H; i++) { const k = ((f.rgba[i * 4] >> shift) << 16) | ((f.rgba[i * 4 + 1] >> shift) << 8) | (f.rgba[i * 4 + 2] >> shift); let n = pal.get(k); if (n == null) { n = pal.size; pal.set(k, n); } o[i] = n & 255; } return o; }); if (pal.size <= 256) break; shift++; }
  const out = [], w16 = (v) => out.push(v & 255, (v >> 8) & 255), str = (s) => { for (const ch of s) out.push(ch.charCodeAt(0)); };
  str('GIF89a'); w16(W); w16(H); out.push(0xF7, 0, 0); const tab = new Uint8Array(768); for (const [k, n] of pal) { tab[n * 3] = ((k >> 16) & 255) << shift; tab[n * 3 + 1] = ((k >> 8) & 255) << shift; tab[n * 3 + 2] = (k & 255) << shift; } for (const b of tab) out.push(b);
  out.push(0x21, 0xFF, 11); str('NETSCAPE2.0'); out.push(3, 1, 0, 0, 0);
  idx.forEach((px, fi) => { out.push(0x21, 0xF9, 4, 0x04); w16(delaysCs[fi % delaysCs.length]); out.push(0, 0, 0x2C); w16(0); w16(0); w16(W); w16(H); out.push(0, 8);
    const clear = 256, eoi = 257, data = []; let size = 9, next = 258, cur = 0, bits = 0, dict = new Map();
    const emit = (c) => { cur |= c << bits; bits += size; while (bits >= 8) { data.push(cur & 255); cur >>>= 8; bits -= 8; } };
    emit(clear); let pre = px[0];
    for (let i = 1; i < px.length; i++) { const k = px[i], key = (pre << 8) | k, hit = dict.get(key); if (hit != null) { pre = hit; continue; }
      emit(pre); if (next === 4096) { emit(clear); dict = new Map(); size = 9; next = 258; } else { if (next >= (1 << size)) size++; dict.set(key, next++); } pre = k; }
    emit(pre); emit(eoi); if (bits > 0) data.push(cur & 255);
    for (let i = 0; i < data.length; i += 255) { const n = Math.min(255, data.length - i); out.push(n); for (let j = 0; j < n; j++) out.push(data[i + j]); } out.push(0); });
  out.push(0x3B); fs.mkdirSync(path.dirname(abs(file)), { recursive: true }); fs.writeFileSync(abs(file), Buffer.from(out)); written.push(file); }
const frames = (R, clip) => R.ANIMS[R.clipDef(clip).anim].frames, eight = (R, b, clip, f) => [0, 1, 2, 3, 4, 5, 6, 7].map((d) => [R, { build: b, clip, frame: f, dir: d }]);
const report = { schema: 'hidden-harbours/character-proof@1', rig: 'characterIsoRig12.js', before: 'rig 10.3 (../rig10)', after: 'rig 12.4 with data/people.proposal.json', ground: GREY, dirs: DIRS, sheets: {} };

/* ================= the audit: rig 10.3 as it ships ================= */
if (want === 'all' || want === 'audit') {
  for (let p = 0; p < 3; p++) both(grid(A.CAST.slice(p * 10, p * 10 + 10).map((k) => eight(A, k, 'idle', 0)), TIGHT), 'renders/audit/idle8.' + (p + 1));
  report.sheets['audit/idle8.N'] = 'rig 10.3, ten builds a sheet in CAST order, idle f0, columns N NE E SE S SW W NW';
  for (const k of ['deckboss', 'boy', 'nan']) { const names = A.clipNames().filter((n) => A.ANIMS[n]); png(grid(names.map((n) => Array.from({ length: frames(A, n) }, (_, f) => [A, { build: k, clip: n, frame: f, dir: 3 }])), FULL), 'renders/audit/clips.' + k + '.1x.png');
    png(scale(grid(['idle', 'walk', 'run', 'idleShift', 'idleScratch', 'idleHips', 'idleLook', 'idlePockets', 'idleSky'].map((n) => Array.from({ length: frames(A, n) }, (_, f) => [A, { build: k, clip: n, frame: f, dir: 3 }])), TIGHT), 3), 'renders/audit/clips.' + k + '.base.3x.png');
    report.sheets['audit/clips.' + k] = { rows: names, cell: [80, 104], dir: 'SE', note: 'every clip of rig 10.3, one row each, every frame; .base.3x is the base group alone' }; } }

/* ================= the proof ================= */
if (want === 'all' || want === 'proof') {
  /* 1. the three figures, idle at 8 headings: before over after */
  const THREE = ['fisher', 'boy', 'nan']; both(grid(THREE.flatMap((k) => [eight(A, k, 'idle', 0), eight(C, proposed(k), 'idle', 0)]), TIGHT), 'renders/proof/three.idle8.before-after');
  report.sheets['proof/three.idle8.before-after'] = 'rows: fisher 10.3, fisher 12.3 as proposed, boy 10.3, boy 12.3, nan 10.3, nan 12.3; columns N NE E SE S SW W NW';
  /* 2. the options on the three: head sizes, stances */
  for (const k of THREE) { both(grid(C.PERSON_OPTIONS.headSize.map((h) => eight(C, Object.assign({}, C.normBuild(k), { preset: null, headSize: h }), 'idle', 0)), TIGHT), 'renders/proof/options.headSize.' + k);
    both(grid(C.PERSON_OPTIONS.stance.map((s) => eight(C, Object.assign({}, proposed(k), { stance: s }), 'idle', 0)), TIGHT), 'renders/proof/options.stance.' + k); }
  report.sheets['proof/options.headSize.<key>'] = 'rows ' + C.PERSON_OPTIONS.headSize.join(', ') + '; 8 headings'; report.sheets['proof/options.stance.<key>'] = 'rows ' + C.PERSON_OPTIONS.stance.join(', ') + ' (at the proposed head size); 8 headings';
  /* 3. the clips: new ones, and the 10.3 fidgets started from a stance. rows = 8 headings, columns = frames */
  const CLIPS = [['idleStretch', 'nan'], ['idleStretch', 'fisher'], ['idleCap', 'boy'], ['idleCap', 'oldsalt'], ['idleBounce', 'boy'], ['idleBounce', 'girl'], ['stanceOut', 'nan'], ['stanceIn', 'nan'], ['stanceOut', 'skipper'], ['stanceIn', 'cutter'], ['walkStooped', 'nan'], ['walkStooped', 'oldsalt'], ['idleShift', 'fisher'],
    ['idleScratch', 'boatwright'], ['idleLook', 'nan'], ['idleSky', 'harbourmaster'], ['idleShift', 'girl'], ['idleHips', 'ginny'], ['idlePockets', 'fisher']];
  for (const [clip, k] of CLIPS) { const b = proposed(k), n = frames(C, clip), ms = C.ANIMS[clip].ms, stem = 'renders/proof/clip.' + clip + '.' + k;
    both(grid([0, 1, 2, 3, 4, 5, 6, 7].map((d) => Array.from({ length: n }, (_, f) => [C, { build: b, clip, frame: f, dir: d }])), TIGHT), stem, 3);
    gif(Array.from({ length: n }, (_, f) => scale(grid([eight(C, b, clip, f)], TIGHT), 4)), [Math.round(ms / 10)], stem + '.4x.gif');
    report.sheets['proof/clip.' + clip + '.' + k] = { build: k, stance: b.stance, headSize: b.headSize, frames: n, ms, rows: DIRS, gif: '8 headings in a row, N first, at 4x, ' + ms + ' ms a frame' }; }
  /* 4. silhouettes, front three-quarter (SE), before and after, and a count */
  const silRows = (R, of) => [0, 15].map((i) => R.CAST.slice(i, i + 15).map((k) => [R, { build: of(k), clip: 'idle', frame: 0, dir: 3 }]));
  both(grid(silRows(A, (k) => k), TIGHT, { sil: true, bg: WHITE }), 'renders/proof/silhouettes.before'); both(grid(silRows(C, proposed), TIGHT, { sil: true, bg: WHITE }), 'renders/proof/silhouettes.after');
  /* the count: two silhouettes are "alike" when, laid pivot on pivot, the pixels they share are more than ALIKE of the pixels either has */
  const ALIKE = 0.80, mask = (R, b) => { const r = R.render({ build: b, clip: 'idle', frame: 0, dir: 3 }), m = new Uint8Array(R.W * R.H); let n = 0; for (let i = 0; i < m.length; i++) if (r.rgba[i * 4 + 3]) { m[i] = 1; n++; } return { m, n }; };
  const count = (R, of) => { const M = R.CAST.map((k) => mask(R, of(k))), near = R.CAST.map(() => ({ iou: 0, to: null })); let pairs = 0;
    for (let i = 0; i < M.length; i++) for (let j = i + 1; j < M.length; j++) { let both = 0; for (let p = 0; p < M[i].m.length; p++) if (M[i].m[p] && M[j].m[p]) both++; const iou = both / (M[i].n + M[j].n - both); if (iou > ALIKE) pairs++;
      if (iou > near[i].iou) near[i] = { iou, to: R.CAST[j] }; if (iou > near[j].iou) near[j] = { iou, to: R.CAST[i] }; }
    return { alikePairs: pairs, standAlone: near.filter((n) => n.iou <= ALIKE).length, of: M.length, nearest: Object.fromEntries(R.CAST.map((k, i) => [k, { to: near[i].to, shared: +near[i].iou.toFixed(3) }])) }; };
  report.silhouettes = { measure: 'idle f0 at SE, pivot on pivot; shared = pixels in both / pixels in either; alike when shared > ' + ALIKE + '; standAlone = builds alike to no other', before: count(A, (k) => k), after: count(C, proposed) };
  report.sheets['proof/silhouettes.before|after'] = 'the thirty in CAST order, fifteen a row, idle f0 at SE, filled black on white';
  /* 5. the wharf line-up: eight people, each at a heading and an idle moment of their own */
  const LINE = [['oldsalt', 3, 'idleSky', 9], ['nan', 4, 'idleStretch', 8], ['boy', 5, 'idleBounce', 4], ['deckboss', 4, 'idle', 2], ['ginny', 3, 'idleHips', 7], ['harbourmaster', 5, 'idleCap', 8], ['girl', 4, 'idleLook', 5], ['hand', 2, 'idle', 0]];
  const STEP = 36, LW = STEP * 8 + 24, LH = 84, lineup = (cells) => { const img = mk(LW, LH, GREY); cells.forEach((c, i) => put(img, draw(c[0], c[1]), 12 + i * STEP - 22, 4 - 20, FULL)); return img; };
  both(lineup(LINE.map(([k, d]) => [A, { build: k, clip: 'idle', frame: 0, dir: d }])), 'renders/proof/lineup.before'); both(lineup(LINE.map(([k, d, clip, f]) => [C, { build: proposed(k), clip, frame: f, dir: d }])), 'renders/proof/lineup.after');
  report.sheets['proof/lineup.before|after'] = { people: LINE.map(([k, d, clip, f]) => ({ build: k, dir: DIRS[d], after: clip + ' f' + f })), before: 'rig 10.3, everyone on idle f0', gif: 'lineup.after.4x.gif: 14 s at 100 ms a step; each person loops idle and plays the fidget above once, at a start of their own' };
  { const T = 140, at = (k, clip, t, start) => { const idleF = Math.floor(t * 100 / C.ANIMS.idle.ms) % C.ANIMS.idle.frames; if (clip === 'idle') return ['idle', idleF]; const n = C.ANIMS[clip].frames, f = Math.floor((t - start) * 100 / C.ANIMS[clip].ms); return (f >= 0 && f < n) ? [clip, f] : ['idle', idleF]; };
    const fr = []; for (let t = 0; t < T; t++) fr.push(scale(lineup(LINE.map(([k, d, clip], i) => { const [c, f] = at(k, clip, t, 8 + ((i * 37) % 80)); return [C, { build: proposed(k), clip: c, frame: f, dir: d }]; })), 4)); gif(fr, [10], 'renders/proof/lineup.after.4x.gif');
    const fb = []; for (let t = 0; t < 6; t++) fb.push(scale(lineup(LINE.map(([k, d]) => [A, { build: k, clip: 'idle', frame: t, dir: d }])), 4)); gif(fb, [17], 'renders/proof/lineup.before.4x.gif'); }
  /* 6. the children, the faces on the darkest skins, the materials and the specks; then the thirty as proposed */
  both(grid(['boy', 'girl', 'paperboy'].map((k) => eight(A, k, 'idle', 0).concat(eight(C, proposed(k), 'idle', 0))), TIGHT), 'renders/proof/children.before-after');
  report.sheets['proof/children.before-after'] = 'rows boy, girl, paperboy; left 8 headings rig 10.3, right 8 rig 12 as proposed (big head, proportions child)';
  both(grid(['oldsalt', 'deckboss', 'girl', 'ferry', 'diver', 'swimmer'].map((k) => [2, 3, 4, 5, 6].map((d) => [A, { build: k, clip: 'idle', frame: 0, dir: d }]).concat([2, 3, 4, 5, 6].map((d) => [C, { build: proposed(k), clip: 'idle', frame: 0, dir: d }]))), TIGHT), 'renders/proof/faces.dark-skin.before-after');
  report.sheets['proof/faces.dark-skin.before-after'] = 'rows oldsalt, deckboss, girl, ferry, diver, swimmer; left five columns rig 10.3 at E SE S SW W, right five rig 12 as proposed (12.4: 10.3 own deep and ebony ramps and black hair again, colour for colour)';
  /* 12.2: the brim and the beard (BRIM_BEARD), and the cap-and-beard faces: Orrin Vale is the skipper's body in the outfit pull request 1685 gives him */
  { const rowsCB = ['oldsalt', 'diver', 'monger', 'skipper'].map((k) => [2, 3, 4, 5, 6].map((d) => [A, { build: k, clip: 'idle', frame: 0, dir: d }]).concat([2, 3, 4, 5, 6].map((d) => [C, { build: proposed(k), clip: 'idle', frame: 0, dir: d }])));
    both(grid(rowsCB, TIGHT), 'renders/proof/faces.cap-beard.before-after');
    report.sheets['proof/faces.cap-beard.before-after'] = 'rows oldsalt, diver, monger, skipper; left five columns rig 10.3 at E SE S SW W, right five rig 12.4 as proposed (BRIM_BEARD). Orrin Vale, like for like in his outfit, is renders/villagers/faces.cap-beard.before-after';
    const HK = C.CAST10.concat(Object.keys(C.BUILDS)).filter((k, i, a) => a.indexOf(k) === i && C.BUILDS[k] && ['hood', 'kerchief'].indexOf(C.normBuild(C.BUILDS[k]).hat) >= 0);
    both(grid(HK.map((k) => [7, 0, 1].map((d) => [A, { build: k, clip: 'idle', frame: 0, dir: d }]).concat([7, 0, 1].map((d) => [C, { build: proposed(k), clip: 'idle', frame: 0, dir: d }]))), TIGHT), 'renders/proof/hoods.back.before-after');
    report.sheets['proof/hoods.back.before-after'] = 'rows ' + HK.join(', ') + ' (every hood and kerchief build); left three columns rig 10.3 at NW N NE, right three rig 12.4 as proposed at the big head (HAIR_UNDER: no hair bands on the back of the head under a kerchief)'; }
  { const KIDS = ['boy', 'girl', 'paperboy'], up = (k) => Object.assign({}, proposed(k), { headSize: 'huge' });
    both(grid(KIDS.map((k) => eight(C, proposed(k), 'idle', 0).concat(eight(C, up(k), 'idle', 0))), TIGHT), 'renders/proof/headSize.children-test');
    report.sheets['proof/headSize.children-test'] = 'rows ' + KIDS.join(', ') + '; left 8 headings as proposed (big, x1.28), right 8 one step beyond (huge, x1.42). A test only: no preset or villager uses huge'; }
  report.materials = require('./kit.js').materialsReport(C, C.CAST.map((k) => [k, proposed(k)]));
  /* 12.3: the nine skins on the fisher, the hats at every head size, every garment in every stance */
  { const SK = C.OPTIONS.skin.filter((k) => A.OPTIONS.skin.indexOf(k) >= 0);
    both(grid(SK.map((sk) => [3, 4, 5].map((d) => [A, { build: Object.assign({}, A.normBuild('fisher'), { preset: null, skin: sk }), clip: 'idle', frame: 0, dir: d }]).concat([3, 4, 5].map((d) => [C, { build: Object.assign({}, proposed('fisher'), { skin: sk }), clip: 'idle', frame: 0, dir: d }]))), TIGHT), 'renders/proof/faces.nine-skins.fisher.before-after');
    /* 12.4: the same person on rig 10.3 and on rig 12, every skin ramp, the body's own head size and stance (nothing proposed laid over),
       so only the rig differs; and how many skin pixels sit on each tone of the ramp, 8 headings */
    { const WHO2 = ['hand', 'skipper', 'nan'], same = (R, k, sk) => Object.assign({}, R.normBuild(k), { preset: null, skin: sk }), tones = {};
      both(grid(SK.map((sk) => [].concat(...WHO2.map((k) => [3, 4].map((d) => [A, { build: same(A, k, sk), clip: 'idle', frame: 0, dir: d }]).concat([3, 4].map((d) => [C, { build: same(C, k, sk), clip: 'idle', frame: 0, dir: d }]))))), TIGHT), 'renders/proof/skins.rig10-rig12');
      report.sheets['proof/skins.rig10-rig12'] = 'rows ' + SK.join(', ') + '; for each of ' + WHO2.join(', ') + ': rig 10.3 at SE, S then rig 12.4 at SE, S; the same build on both, regular head, plain stance';
      const hexAt = (r, i) => '#' + [0, 1, 2].map((c) => r.rgba[i * 4 + c].toString(16).padStart(2, '0')).join('');
      for (const k of WHO2) for (const sk of SK) { const row = {}; for (const [R, nm] of [[A, 'rig10'], [C, 'rig12']]) { const ramp = R.palettes.SKINS[sk], hist = ramp.map(() => 0);
          for (let d = 0; d < 8; d++) { const r = R.render({ build: same(R, k, sk), clip: 'idle', frame: 0, dir: d }); for (let i = 0; i < r.face.length; i++) { const f = r.faces[r.face[i]]; if (!f || f.pt || !/^skin/.test(f.mat)) continue; const t = ramp.indexOf(hexAt(r, i)); if (t >= 0) hist[t]++; } } row[nm] = hist; }
        row.sameRamp = JSON.stringify(A.palettes.SKINS[sk]) === JSON.stringify(C.palettes.SKINS[sk]); (tones[k] = tones[k] || {})[sk] = row; }
      report.skinTones = { note: 'skin pixels on each tone of the skin ramp (darkest first), idle frame 0 over 8 headings, the same build on rig 10.3 and rig 12.4. No LONE rule changes a skin facet (LONE_SKIN). deep and ebony are 10.3 ramps again (sameRamp true on every row).', blackHairRampSameAsRig10: JSON.stringify(A.palettes.HAIRS.black) === JSON.stringify(C.palettes.HAIRS.black), per: tones }; }
    /* 12.4: every preset's materials against rig 10.3's, ramp for ramp (the stubble is one flat tone by decision and is left out), and the
       deck boss's head: rig 10.3, rig 12 as it was (the lifted skin ramp and jet hair), rig 12 now */
    { const sig = (m) => m.ramp.join(',') + (m.fixed ? '' : ' off' + (m.off || 0)), differ = {};
      for (const k of A.CAST) { const a = A.buildOf(A.normBuild(k)).mats, c = C.buildOf(C.normBuild(k)).mats, d = Object.keys(a).filter((m) => m !== 'stub' && (!c[m] || sig(a[m]) !== sig(c[m]))); if (d.length) differ[k] = d; }
      report.rampParity = { note: 'every material of every preset has the same ramp and the same tone offset on rig 12.4 as on rig 10.3; `stub` is left out (one flat skin tone on rig 12, by decision)', presets: A.CAST.length, presetsThatDiffer: differ };
      const was = Object.assign({}, C.normBuild('deckboss'), { preset: null, skin: 'deep_light', hair: 'jet' }), now = Object.assign({}, C.normBuild('deckboss'), { preset: null });
      both(grid([[2, 3, 4, 5, 6].map((d) => [A, { build: 'deckboss', clip: 'idle', frame: 0, dir: d }]), [2, 3, 4, 5, 6].map((d) => [C, { build: was, clip: 'idle', frame: 0, dir: d }]), [2, 3, 4, 5, 6].map((d) => [C, { build: now, clip: 'idle', frame: 0, dir: d }])], TIGHT), 'renders/proof/deckboss.rig10-before-after', 6);
      report.sheets['proof/deckboss.rig10-before-after'] = 'the deck boss at E, SE, S, SW, W. Row 1 rig 10.3; row 2 rig 12 as it was (skin deep_light, hair jet); row 3 rig 12 now (skin deep, hair black: 10.3 own ramps)';
      if (Object.keys(differ).length) console.log('RAMP PARITY FAILS: ' + JSON.stringify(differ)); else console.log('ramp parity: all ' + A.CAST.length + ' presets match rig 10.3 (stubble aside)'); }
    report.sheets['proof/faces.nine-skins.fisher.before-after'] = 'rows ' + SK.join(', ') + ' (the skins the creator offers) on the fisher; left three columns rig 10.3 at SE S SW, right three rig 12.4 at the big head';
    const HATK = C.OPTIONS.hat.filter((h) => h !== 'none');
    for (const hs of C.PERSON_OPTIONS.headSize) both(grid(HATK.map((h) => eight(C, C.normBuild(Object.assign({}, C.BUILDS.fisher, { hat: h }), { headSize: hs }), 'idle', 0)), TIGHT), 'renders/proof/hats.headSize.' + hs, 3);
    report.sheets['proof/hats.headSize.<size>'] = 'one sheet per head size (' + C.PERSON_OPTIONS.headSize.join(', ') + '); rows every hat, hood and kerchief (' + HATK.join(', ') + ') on the fisher; 8 headings';
    const GK = C.OPTIONS.garment, onWho = (g) => (C.GARMENTS[g].fem ? 'ginny' : 'fisher');
    for (const hs of ['regular', 'large', 'big']) for (const stn of C.PERSON_OPTIONS.stance) both(grid(GK.map((g) => eight(C, C.normBuild(Object.assign({}, C.BUILDS[onWho(g)], { garment: g, hat: 'none' }), { headSize: hs, stance: stn }), 'idle', 0)), TIGHT), 'renders/proof/garments.' + hs + '.' + stn, 3);
    report.sheets['proof/garments.<headSize>.<stance>'] = 'one sheet per head size (regular, large, big) and stance (' + C.PERSON_OPTIONS.stance.join(', ') + '): fifteen sheets; rows every garment (' + GK.join(', ') + '), on the fisher, or on ginny where the garment is marked fem; bareheaded; 8 headings'; }
  { const K2 = require('./kit.js'), per = {}; let total = 0; for (const k of C.CAST) { per[k] = K2.specksList(C, proposed(k)); total += per[k].total; }
    report.specks = { cleanUp: 'DELETED in 12.4. The dots are fixed in the mesh (LONE: sn, b and material per face, numbers the bake already reads) only. The view rule LONE_TONE is OFF here and in every sheet (the game does not take it), so the sheets show what the game will show. render({ countSpecks: true }) only counts what is left; it changes no pixel', counted: 'every pixel the clean-up would flatten: the thirty as proposed, idle frame 0 at 8 headings (240 renders), as cell pixels [x, y] per heading', total, core: C.CAST10.reduce((n, k) => n + per[k].total, 0), per }; }
  for (let p = 0; p < 3; p++) both(grid(C.CAST.slice(p * 10, p * 10 + 10).map((k) => eight(C, proposed(k), 'idle', 0)), TIGHT), 'renders/proof/proposed.idle8.' + (p + 1));
  /* 12.4: the creator's new hair colours, greying steps, hair styles and beards, on the four bodies the player can pick */
  { const WHO = ['fisher', 'skipper', 'deckboss', 'hand'], NS = ['fade', 'shoulder', 'receding', 'thin'], NB = ['walrus', 'curtain'], NC = ['chestnut', 'strawberry', 'ash'];
    const on = (k, o) => C.normBuild(Object.assign({}, C.BUILDS[k], o), { headSize: 'big' }), HATS = C.OPTIONS.hat.filter((h) => h !== 'none');
    const bases = C.OPTIONS.hair.filter((h) => !/_g[12]$/.test(h) && C.GREYING.greys.indexOf(h) < 0);
    both(grid(NS.map((h) => ({ hairStyle: h, hat: 'none' })).concat(NB.map((bd) => ({ beard: bd, hat: 'none' }))).map((o) => [].concat(...WHO.map((k) => [3, 4, 5, 0].map((d) => [C, { build: on(k, o), clip: 'idle', frame: 0, dir: d }])))), TIGHT), 'renders/proof/creator.styles-beards');
    report.sheets['proof/creator.styles-beards'] = 'rows: hair styles ' + NS.join(', ') + ', then beards ' + NB.join(', ') + '; columns: ' + WHO.join(', ') + ', each at SE, S, SW and N (from behind); bareheaded, big head';
    both(grid(bases.map((h) => [].concat(...WHO.map((k) => [h, h + '_g1', h + '_g2'].map((c) => [C, { build: on(k, { hair: c, hat: 'none', hairStyle: C.BUILDS[k].hairStyle === 'buzz' ? 'crop' : C.BUILDS[k].hairStyle }), clip: 'idle', frame: 0, dir: 4 }])))), TIGHT), 'renders/proof/creator.greying');
    report.sheets['proof/creator.greying'] = 'rows: ' + bases.join(', ') + '; columns: ' + WHO.join(', ') + ', each in the colour, its first grey (_g1) and mostly grey (_g2), facing S, bareheaded (the deck boss in a crop so the hair shows)';
    both(grid(NC.map((h) => [].concat(...WHO.map((k) => [3, 4, 5, 0].map((d) => [C, { build: on(k, { hair: h, hat: 'none' }), clip: 'idle', frame: 0, dir: d }])))), TIGHT), 'renders/proof/creator.colours');
    report.sheets['proof/creator.colours'] = 'rows: the new colours ' + NC.join(', ') + '; columns: ' + WHO.join(', ') + ' at SE, S, SW, N';
    for (const [f, v] of NS.map((h) => ['hairStyle', h]).concat(NB.map((bd) => ['beard', bd]))) both(grid(HATS.map((h) => eight(C, on('fisher', { [f]: v, hat: h }), 'idle', 0)), TIGHT), 'renders/proof/creator.hats.' + v, 3);
    report.sheets['proof/creator.hats.<option>'] = 'one sheet per new hair style and beard; rows every hat, hood and kerchief (' + HATS.join(', ') + ') on the fisher; 8 headings; big head';
    /* a cap must sit well away from every hair colour: mean distance between the three middle tones of the two ramps (redmean). The two
       pairs the owner saw read as one at 1x (oat cap on grey hair: bald; straw hat on blond hair: hair) set the threshold. */
    const hx = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16)), rm = (a, b) => { const p = hx(a), q = hx(b), r = (p[0] + q[0]) / 2, dr = p[0] - q[0], dg = p[1] - q[1], db = p[2] - q[2]; return Math.sqrt((2 + r / 256) * dr * dr + 4 * dg * dg + (2 + (255 - r) / 256) * db * db); };
    const far = (hair, hat) => { const A = C.palettes.HAIRS[hair], B = C.palettes.HATCOLS[hat]; return Math.round(([1, 2, 3].reduce((s2, i) => s2 + rm(A[i], B[i]), 0) / 3) * 10) / 10; };
    const HC = Object.keys(C.palettes.HATCOLS), limit = Math.max(far('grey', 'oat'), far('blond', 'straw')), close = [];
    for (const h of C.OPTIONS.hair) for (const c of HC) { const d = far(h, c); if (d <= limit) close.push({ hair: h, hat: c, distance: d, new: /_g[12]$/.test(h) || NC.indexOf(h) >= 0 }); }
    close.sort((a, b) => a.distance - b.distance);
    const NEWH = C.OPTIONS.hair.filter((h) => /_g[12]$/.test(h) || NC.indexOf(h) >= 0);
    both(grid(NEWH.map((h) => HC.map((c) => [C, { build: on('fisher', { hair: h, hairStyle: 'crop', hat: 'ballcap', hatCol: c }), clip: 'idle', frame: 0, dir: 3 }])), TIGHT), 'renders/proof/creator.hair-vs-hats');
    C.HAT_BAND.on = false; C.clearCache();
    both(grid(NEWH.map((h) => HC.map((c) => [C, { build: on('fisher', { hair: h, hairStyle: 'crop', hat: 'ballcap', hatCol: c }), clip: 'idle', frame: 0, dir: 3 }])), TIGHT), 'renders/proof/creator.hair-vs-hats.before');
    C.HAT_BAND.on = true; C.clearCache();
    report.sheets['proof/creator.hair-vs-hats.before'] = 'the same sheet without the darker band where the hat meets the hair (HAT_BAND off): what it was';
    both(grid(C.OPTIONS.skin.map((sk) => [].concat(...['hand', 'skipper'].map((k) => eight(C, on(k, { skin: sk, beard: 'stubble', hat: 'none' }), 'idle', 0)))), TIGHT), 'renders/proof/creator.stubble', 3);
    report.sheets['proof/creator.stubble'] = 'rows: every skin (' + C.OPTIONS.skin.join(', ') + '); columns: the hand then the skipper in stubble at the 8 headings, bareheaded, big head';
    report.sheets['proof/creator.hair-vs-hats'] = 'rows: every 12.4 hair colour (' + NEWH.join(', ') + '); columns: a ball cap in each hat colour (' + HC.join(', ') + '); the fisher in a crop, facing SE, big head';
    report.creator = { hairVsHat: { method: 'mean redmean distance between tones 1 to 3 of the hair ramp and of the hat ramp', limit, limitFrom: { 'grey hair, oat cap': far('grey', 'oat'), 'blond hair, straw hat': far('blond', 'straw') }, readAsOne: close }, hairColours: NC, greying: { steps: ['_g1', '_g2'], of: bases, mix: C.GREYING }, hairStyles: NS, beards: NB, villagerOnly: [] }; }
  report.sheets['proof/proposed.idle8.N'] = 'rig 12.4 as proposed, ten builds a sheet in CAST order, idle f0, 8 headings (the AFTER of audit/idle8.N)';
  fs.writeFileSync(abs('renders/proof/report.json'), JSON.stringify(report, null, 1)); written.push('renders/proof/report.json');
  console.log('silhouettes: before ' + report.silhouettes.before.standAlone + ' / 30 stand alone (' + report.silhouettes.before.alikePairs + ' alike pairs); after ' + report.silhouettes.after.standAlone + ' / 30 (' + report.silhouettes.after.alikePairs + ' alike pairs)'); }
console.log(written.length + ' files written under renders/');
