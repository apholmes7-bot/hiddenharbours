'use strict';
/* check-kit.cjs: the warm-glass kit's checks. Node 18+, built-ins only. No Unity.
     node docs/art/rigs/nmc-warm-glass/checks/check-kit.cjs [--rebake]
   Reads every committed _glow picture, its .meta, the day picture beside it and its .meta, and proves the look rules and the
   warm-glass rule from the PIXELS (not from the bake's own bookkeeping): window glass only (no lamp, sign light or light pool),
   two or three flat steps, no speck, and every lamp recorded in the piece's _lamps.json instead of painted. --rebake also re-renders every building through its
   kit and requires the committed overlay byte for byte (about two minutes). One PASS or FAIL line per check, then RESULT. */
const fs = require('fs'), path = require('path'), crypto = require('crypto'), vm = require('vm');
const KIT = path.resolve(__dirname, '..'), ROOT = path.resolve(KIT, '../../../..');
const WG = require('../warmGlass.cjs'), { unpng } = require('../lib/png.cjs'), M = require('../lib/meta.cjs'), BL0 = require('../lib/buildings.cjs');
let n = 0, bad = 0; const row = (ok, id, msg) => { n++; if (!ok) bad++; console.log((ok ? 'PASS' : 'FAIL') + '  ' + id + (msg ? '  ' + msg : '')); };
const shaPx = (a) => crypto.createHash('sha256').update(Buffer.from(a.buffer, a.byteOffset, a.byteLength)).digest('hex');
const shaLf = (f) => crypto.createHash('sha256').update(fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n'), 'utf8').digest('hex');
const hex = (r, g, b) => '#' + [r, g, b].map(v => v.toString(16).padStart(2, '0')).join('');
const RAMP = new Set(WG.HEXES), KEYLINES = new Set(['#1a1c22', '#101d21']);
const PANE = ['shade', 'edge', 'mid', 'centre'].map(k => WG.RAMP[k]), STEP = { [WG.RAMP.shade]: 0, [WG.RAMP.edge]: 1, [WG.RAMP.mid]: 2, [WG.RAMP.centre]: 3 };

// ---- the rule itself
{ const ctx = vm.createContext({}); vm.runInContext(fs.readFileSync(path.join(KIT, '../nmc-set-pieces-kit/lib/coastalPass.js'), 'utf8'), ctx);
  const warm = ctx.CoastalPass.light.WARM.map(c => hex(c[0], c[1], c[2]));
  row(JSON.stringify(warm.slice(WG.WARM_FROM, WG.WARM_FROM + 4)) === JSON.stringify(WG.HEXES), 'rule.ramp', 'the four glass tones are the light pass’s WARM[1..4]: ' + WG.HEXES.join(' ') + ' (its lamp tones ' + warm[0] + ' ' + warm[5] + ' are never written)'); }
{ const table = [1, 2, 3, 4, 5, 6, 8, 12, 24, 40].map(t => [t, WG.bandsFor(t)]);
  const ok = table.every(([t, b]) => (t <= 2 ? b.steps === 1 : t <= 4 ? b.steps === 2 : b.steps === 3) && b.edge + b.mid > 0);
  row(ok, 'rule.bands', table.map(([t, b]) => t + 'px:' + b.steps + (b.steps === 3 ? '(' + b.edge + '/' + b.mid + '/' + b.centre + ')' : '')).join(' ')); }
{ // synthetic panes in a frame: steps per thickness, curtain/blind choice is a pure function of the id and the position
  const W = 64, H = 40, mk = (w, h) => { const m = new Uint8Array(W * H); for (let y = 4; y < 4 + h; y++) for (let x = 4; x < 4 + w; x++) m[y * W + x] = 1; return m; };
  const got = [[1, 1], [2, 9], [3, 9], [4, 12], [5, 14], [8, 20], [20, 30]].map(([w, h]) => { const g = WG.paint('test', W, H, mk(w, h)); return w + 'x' + h + ':' + g.panes[0].steps; });
  const a = WG.paint('test', W, H, mk(20, 30)), b = WG.paint('test', W, H, mk(20, 30)), c = WG.paint('other', W, H, mk(20, 30));
  row(got.join(' ') === '1x1:1 2x9:1 3x9:2 4x12:2 5x14:3 8x20:3 20x30:3', 'rule.steps', got.join(' '));
  row(shaPx(a.rgba) === shaPx(b.rgba) && a.windows[0].hash === b.windows[0].hash && a.windows[0].hash !== c.windows[0].hash, 'rule.deterministic', 'same id and position, same pixels (' + a.windows[0].treat + '); another id hashes apart (' + c.windows[0].treat + ')'); }
{ // specks: skewed panes (as a side wall draws them) under every treatment come out with no pixel alone in its tone
  const W = 48, H = 40, mk = (w, h, k) => { const m = new Uint8Array(W * H); for (let y = 4; y < 4 + h; y++) for (let x = 4; x < 4 + w; x++) m[y * W + x + Math.floor((y - 4) / k)] = 1; return m; };
  let specks = 0, n = 0; const treats = new Set();
  for (const [w, h, k] of [[6, 14, 2], [9, 20, 2], [12, 18, 3], [16, 24, 1], [7, 9, 1], [20, 30, 4]]) for (let t = 0; t < 24; t++) { const g = WG.paint('speck' + t, W, H, mk(w, h, k)); n++; g.windows.forEach(v => treats.add(v.treat.split(' ')[0]));
    for (let q = 0; q < W * H; q++) { if (!g.rgba[q * 4 + 3]) continue; const x = q % W, y = (q - x) / W, c = g.rgba.slice(q * 4, q * 4 + 3).join(); let same = false;
      for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, Y = y + dy, j = Y * W + X; if ((dx || dy) && X >= 0 && Y >= 0 && X < W && Y < H && g.rgba[j * 4 + 3] && g.rgba.slice(j * 4, j * 4 + 3).join() === c) same = true; }
      if (!same) specks++; } }
  row(specks === 0, 'rule.noSpeck', n + ' skewed panes (' + [...treats].sort().join(', ') + '): ' + specks + ' pixels alone in their tone'); }
{ // string lights: two sagging strings meeting at a pole become two strings (the pole bulb the end of both); lamps that are not
  // bulbs, or not evenly spaced, or of another emitter, stay lamps
  const L = [], add = (x, y, z, emitter, size) => L.push({ key: [x, y, z].join(','), emitter, model: [x, y, z], size, atPx: [x * 10, y * 10], visible: true, px: 1 }), B = [0.09, 0.09, 0.08];
  for (let k = 0; k <= 8; k++) add(+(k * 0.75).toFixed(2), 5, +(3.5 - 0.3 * Math.sin(Math.PI * k / 8)).toFixed(2), 'lamp', B);   // 9 bulbs along x
  for (let k = 1; k <= 5; k++) add(6, +(5 - k * 1.2).toFixed(2), +(3.5 - 0.3 * Math.sin(Math.PI * k / 5)).toFixed(2), 'lamp', B); // 5 more along y from the pole
  add(-3, 0, 2.9, 'lamp', [0.06, 0.1, 0.06]); add(-3, 0.7, 2.9, 'lamp', [0.06, 0.1, 0.06]); add(-3, 0.9, 2.9, 'lamp', [0.06, 0.1, 0.06]); add(-3, 1.6, 2.9, 'lamp', [0.06, 0.1, 0.06]); // uneven
  add(10, 0, 3, 'lamp', [0.2, 0.16, 0.12]); add(11, 0, 3, 'lamp', [0.2, 0.16, 0.12]); add(12, 0, 3, 'lamp', [0.2, 0.16, 0.12]);   // evenly spaced, but not bulbs
  add(20, 0, 3, 'lamp:a', B); add(21, 0, 3, 'lamp:b', B); add(22, 0, 3, 'lamp:a', B);                                         // mixed emitters
  const S = WG.stringsOf(L), got = S.strings.map(t => t.bulbs + '@' + t.ends.map(e => e[0] + ',' + e[1]).join('-')).join(' ');
  row(S.strings.length === 2 && got === '9@0,5-6,5 6@6,-1-6,5' && S.lamps.length === 10 && S.strings.every(t => t.sag > 0.25 && t.atPx.length === 2), 'rule.strings',
    'string lights become strings (two ends, a bulb count, a sag): ' + got + '; ' + S.lamps.length + ' lamps left as lamps (uneven, not bulbs, mixed emitters)'); }
{ // lamp kinds: the fitting and the place choose the kind, and each kind its own hex
  const k = (fitting, emitter, lights, material) => WG.lampKind({ fitting, emitter, material }, lights);
  const cases = [[k('dock.lamp', 'lamp:bay0'), 'sodium'], [k('lamp.intake1.lens', 'lamp', 'work'), 'metal_halide'], [k('pole.flood', 'lamp', 'new'), 'led'],
    [k('canopy.tube', 'lamp'), 'fluorescent'], [k('porch.lens', 'lamp'), 'incandescent'], [k('entry.lamp', 'lamp:front'), 'sodium'], [k('entry.lamp', 'lamp:door'), 'incandescent'],
    [k('nav.red.lens', 'lamp'), 'marker'], [k('neon.open', 'lamp'), 'neon'], [k('mystery', 'lamp'), 'incandescent']];
  const bad = cases.filter(([g, want]) => g.kind !== want || !/^#[0-9a-f]{6}$/.test(g.colour)).map(([g, want]) => want + '->' + g.kind);
  const red = k('nav.red.lens', 'lamp').colour === WG.MARKER.red, guess = k('mystery', 'lamp').guessed === true && !k('porch.lens', 'lamp').guessed;
  row(!bad.length && red && guess && Object.values(WG.LAMP_KINDS).every(h => /^#[0-9a-f]{6}$/.test(h)), 'rule.lampKinds',
    bad.length ? 'wrong kinds: ' + bad.join(', ') : cases.length + ' fittings take their kinds (' + Object.keys(WG.LAMP_KINDS).join(', ') + '), each a hex; a red navigation lens is red; an unnamed fitting is flagged as guessed'); }
{ // eras (round 7): the same fittings in a rustic, a mid and a contemporary building
  const k = (fitting, emitter, lights, era) => WG.lampKind({ fitting, emitter }, lights, era).kind;
  const got = [k('lamp.intake1.lens', 'lamp', 'work', 'mid'), k('lamp.public.lens', 'lamp', 'work', 'mid'), k('dock.lamp', 'lamp:bay0', 'old', 'rustic'), k('entry.lamp', 'lamp:front', 'old', 'rustic'),
    k('street.pole.head', 'lamp', 'old', 'rustic'), k('neon.open', 'lamp', 'old', 'rustic'), k('neon.open', 'lamp', 'old', 'mid'), k('canopy.tube', 'lamp', 'old', 'rustic'), k('pole.flood', 'lamp', 'work', 'contemporary'), k('canopy.tube', 'lamp', 'new', 'contemporary')];
  const want = ['sodium', 'fluorescent', 'incandescent', 'incandescent', 'sodium', 'incandescent', 'neon', 'incandescent', 'metal_halide', 'led'];
  // and no era ever gets a refused kind, whatever the fitting or place
  let refused = 0; for (const era of WG.ERAS) for (const f of ['pole.flood', 'dock.lamp', 'neon.open', 'canopy.tube', 'porch.lens', 'sign.lens', 'lights.bulb', 'mystery', 'clearance']) for (const l of ['old', 'work', 'new'])
    if (!WG.ERA_KINDS[era].includes(k(f, 'lamp', l, era))) refused++;
  row(JSON.stringify(got) === JSON.stringify(want) && refused === 0, 'rule.eras', 'fittings take the kinds their era allows (' + got.join(', ') + '); ' + refused + ' refused kinds over every era, fitting and place'); }
{ // picture mode finds the panes the tags find, on a re-rendered hall (no frame given)
  const BL = require('../lib/buildings.cjs'), b = BL.list().find(x => x.name === 'NmcCommunityHall_exterior'), c = BL.cellsOf(b, 1, 1)[0], r = BL.renderCell(b, c);
  const p = WG.fromPictures(b.name, { w: r.w, h: r.h, rgba: r.day }, { w: r.w, h: r.h, rgba: r.night });
  const mask = new Uint8Array(r.w * r.h); for (let i = 0; i < mask.length; i++) { const l = r.glow.labels[i]; if (l >= 0) mask[i] = r.glow.panes[l].level; }
  const u = WG.paint(b.name, r.w, r.h, mask, { rgba: r.night });
  row(p.panes.length === r.glow.panes.length && shaPx(p.rgba) === shaPx(u.rgba), 'rule.pictureMode', 'two pictures alone find the hall’s ' + p.panes.length + ' panes, pixel for pixel the tagged panes (keyed by position instead of face)'); }

// ---- the committed pictures
const man = JSON.parse(fs.readFileSync(path.join(KIT, 'glow.manifest.json'), 'utf8')), src = JSON.parse(fs.readFileSync(path.join(KIT, 'sources.json'), 'utf8'));
row(man.buildings.length >= 1, 'kit.manifest', man.buildings.length + ' overlays, ' + man.noGlass.length + ' buildings without glass');
row(src.own.every(s => shaLf(path.join(ROOT, s.path)) === s.sha256Lf) && src.kits.every(s => shaLf(path.join(ROOT, s.path)) === s.sha256Lf) && src.records.every(s => shaLf(path.join(ROOT, s.path)) === s.sha256Lf),
  'kit.sources', 'sources.json pins this kit’s ' + src.own.length + ' scripts, the ' + src.kits.length + ' kit scripts it loads and ' + src.records.length + ' bake records as they stand');
for (const e of man.buildings) {
  const dayF = path.join(ROOT, e.day), glowF = path.join(ROOT, e.glow), day = unpng(fs.readFileSync(dayF)), g = unpng(fs.readFileSync(glowF)), W = g.w, H = g.h, N = W * H, px = g.rgba, dp = day.rgba;
  row(W === day.w && H === day.h && W === e.sizePx[0] && H === e.sizePx[1], e.name + '.size', W + 'x' + H + ' = the day picture (' + (W / 32) + ' x ' + (H / 32) + ' m at 32 px/m)');
  row(shaPx(dp) === e.daySha256Pixels, e.name + '.dayUntouched', 'the day picture’s pixels are the ones the overlay was baked on');
  let alpha = 0, off = 0, out = 0, key = 0, lit = 0; const foreign = new Set();
  for (let i = 0; i < N; i++) { const a = px[i * 4 + 3]; if (a !== 0 && a !== 255) alpha++; if (!a) continue; lit++; const c = hex(px[i * 4], px[i * 4 + 1], px[i * 4 + 2]);
    if (!RAMP.has(c)) { off++; foreign.add(c); } if (KEYLINES.has(c)) key++; if (!dp[i * 4 + 3]) out++; }
  row(alpha === 0, e.name + '.alpha', 'alpha 0 or 255 only (' + lit + ' lit pixels)');
  row(off === 0, e.name + '.glassOnly', off ? off + ' pixels that are not glass tones: ' + [...foreign].slice(0, 5).join(' ') : 'every lit pixel is one of the four glass tones: no lamp lens, sign light or light pool, no gradient');
  row(key === 0, e.name + '.keyline', 'no pixel in the retired outline colours');
  row(out === 0, e.name + '.onDay', out ? out + ' lit pixels where the day picture is transparent' : 'every lit pixel sits on an opaque day pixel');
  // panes, from the pixels: 4-connected runs of pane tones
  const lab = new Int32Array(N).fill(-1), stack = new Int32Array(N), runPx = []; let panes = 0, tooMany = 0, jumps = 0; const stepsHist = {};
  const isPane = (i) => px[i * 4 + 3] && STEP[hex(px[i * 4], px[i * 4 + 1], px[i * 4 + 2])] != null;
  for (let s = 0; s < N; s++) { if (lab[s] >= 0 || !isPane(s)) continue; let sp = 0; stack[sp++] = s; lab[s] = panes; const tones = new Set(); runPx[panes] = 0;
    while (sp) { const q = stack[--sp], x = q % W, c = hex(px[q * 4], px[q * 4 + 1], px[q * 4 + 2]); tones.add(c); runPx[panes]++;
      for (const j of [x > 0 ? q - 1 : -1, x < W - 1 ? q + 1 : -1, q - W, q + W]) { if (j < 0 || j >= N || lab[j] >= 0 || !isPane(j)) continue;
        const cj = hex(px[j * 4], px[j * 4 + 1], px[j * 4 + 2]); if (c !== WG.RAMP.shade && cj !== WG.RAMP.shade && Math.abs(STEP[c] - STEP[cj]) > 1) jumps++; lab[j] = panes; stack[sp++] = j; } }
    const glass = [...tones].filter(t => t !== WG.RAMP.shade).length; stepsHist[glass] = (stepsHist[glass] || 0) + 1; if (glass > 3 || tones.size > 4) tooMany++; panes++; }
  row(tooMany === 0, e.name + '.steps', panes + ' lit runs; glass steps per run ' + JSON.stringify(stepsHist) + '; none over 3 steps + the curtain/blind tone');
  row(jumps === 0, e.name + '.flatSteps', jumps ? jumps + ' places where a pane skips a step' : 'each step meets only the next step (no pane jumps edge to centre)');
  // dither and noise over the whole overlay
  let checker = 0, lone = 0;
  for (let y = 0; y < H - 1; y++) for (let x = 0; x < W - 1; x++) { const i = y * W + x, a = [i, i + 1, i + W, i + W + 1]; if (!a.every(k => px[k * 4 + 3])) continue; const c = a.map(k => hex(px[k * 4], px[k * 4 + 1], px[k * 4 + 2]));
    if (c[0] === c[3] && c[1] === c[2] && c[0] !== c[1]) checker++; }
  // rule 1: no speck. In a lit run of 3 px or more, every pixel has one of its 8 neighbours in the run in its own tone (a run of
  // 1-2 px is one tone; a diagonal line of one tone is a line, not a speck)
  for (let i = 0; i < N; i++) { if (!px[i * 4 + 3] || lab[i] < 0 || runPx[lab[i]] < 3) continue; const x = i % W, y = (i - x) / W, c = hex(px[i * 4], px[i * 4 + 1], px[i * 4 + 2]); let same = false;
    for (let dy = -1; dy <= 1 && !same; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, Y = y + dy, j = Y * W + X; if ((dx || dy) && X >= 0 && Y >= 0 && X < W && Y < H && lab[j] === lab[i] && hex(px[j * 4], px[j * 4 + 1], px[j * 4 + 2]) === c) { same = true; break; } }
    if (!same) lone++; }
  row(checker === 0, e.name + '.noDither', 'no 2x2 checkerboard of two tones');
  row(lone === 0, e.name + '.noSpeck', lone ? lone + ' pixels alone in their tone' : 'no speck: in every run of 3 px or more each pixel touches its own tone (8 neighbours)');
  // the lamp record: every lamp of the piece, in metres and in pixels, none painted
  const lf = path.join(ROOT, e.lampsFile || ''), L = e.lampsFile && fs.existsSync(lf) ? JSON.parse(fs.readFileSync(lf, 'utf8')) : null; let lbad = [];
  if (!L) lbad.push('no lamp record'); else {
    if (L.schema !== 'hidden-harbours/nmc-lamps@1' || L.piece !== e.name || L.lamps.length !== e.lamps) lbad.push('header or count');
    for (const a of L.lamps) { if (!(a.metres.length === 2 && a.metres.every(Number.isFinite) && Number.isFinite(a.height) && a.height > 0)) lbad.push(a.id + ' position');
      if (!a.cells.length) lbad.push(a.id + ' no cell');
      for (const c of a.cells) { const cell = e.cells.find(q => q.cell === c.cell), sp = e.sprites.find(q => q.day === c.sprite);
        if (!cell || !sp) { lbad.push(a.id + ' cell ' + c.cell); continue; } const [cx, cy, cw, ch] = cell.rectPx;
        if (!(c.atPx[0] >= cx && c.atPx[0] < cx + cw && c.atPx[1] >= cy && c.atPx[1] < cy + ch)) lbad.push(a.id + ' outside cell ' + c.cell);
        if (Math.abs(c.atPx[0] - sp.pivotPx[0] - c.fromPivotPx[0]) > 0.11 || Math.abs(c.atPx[1] - sp.pivotPx[1] - c.fromPivotPx[1]) > 0.11) lbad.push(a.id + ' pivot offset ' + c.cell);
        const X = Math.floor(c.atPx[0]), Y = Math.floor(c.atPx[1]); if (c.shows && !dp[(Y * W + X) * 4 + 3]) lbad.push(a.id + ' on a transparent day pixel in cell ' + c.cell); } } }
  row(lbad.length === 0, e.name + '.lamps', lbad.length ? lbad.slice(0, 4).join('; ') : (L.lamps.length + ' lamps recorded in ' + path.basename(lf) + ' (metres, height, a pixel position and pivot offset per cell), none painted'));
  // string lights: each a string (two end points in metres with a height, a bulb count, both ends' pixels per cell), none left
  // as single bulbs; no fire recorded
  const sbad = [], ST = (L && L.strings) || [];
  if (L && (!Array.isArray(L.strings) || ST.length !== e.strings)) sbad.push('strings missing or count');
  for (const t of ST) { const ok = t.ends.length === 2 && t.ends.every(q => q.metres.length === 2 && q.metres.every(Number.isFinite) && Number.isFinite(q.height) && q.height > 0);
    if (!ok) { sbad.push(t.id + ' ends'); continue; }
    if (!(Number.isInteger(t.bulbs) && t.bulbs >= WG.STRING_MIN)) sbad.push(t.id + ' bulbs');
    const span = Math.hypot(t.ends[1].metres[0] - t.ends[0].metres[0], t.ends[1].metres[1] - t.ends[0].metres[1]); if (Math.abs(span / (t.bulbs - 1) - t.spacingMetres) > 0.011) sbad.push(t.id + ' spacing');
    if (!(t.sagMetres >= 0) || !t.cells.length) sbad.push(t.id + ' sag or cells');
    for (const c of t.cells) { const cell = e.cells.find(q => q.cell === c.cell), sp = e.sprites.find(q => q.day === c.sprite);
      if (!cell || !sp || c.atPx.length !== 2 || c.fromPivotPx.length !== 2) { sbad.push(t.id + ' cell ' + c.cell); continue; } const [cx, cy, cw, ch] = cell.rectPx;
      c.atPx.forEach((p, k) => { if (!(p[0] >= cx && p[0] < cx + cw && p[1] >= cy && p[1] < cy + ch)) sbad.push(t.id + ' end ' + k + ' outside cell ' + c.cell);
        if (Math.abs(p[0] - sp.pivotPx[0] - c.fromPivotPx[k][0]) > 0.11 || Math.abs(p[1] - sp.pivotPx[1] - c.fromPivotPx[k][1]) > 0.11) sbad.push(t.id + ' end ' + k + ' pivot offset ' + c.cell); }); } }
  row(sbad.length === 0, e.name + '.strings', sbad.length ? sbad.slice(0, 4).join('; ') : ST.length + ' string lights recorded as strings (' + ST.reduce((n, t) => n + t.bulbs, 0) + ' bulbs): two end points (metres, height, both ends’ pixels and pivot offsets per cell) and a bulb count each');
  const fires = L ? L.lamps.concat(ST).filter(a => /^fire(:|$)/.test(a.emitter)).length : 0;
  row(!!L && fires === 0, e.name + '.noFire', fires ? fires + ' fire entries recorded (a fire is not a lamp)' : 'no fire (stove) entry in the lamp record');
  // every lamp a kind from the list and a hex colour; every string a non-empty list of hex colours (rounds 5 and 6)
  const KINDS = Object.keys(WG.LAMP_KINDS), HEX = /^#[0-9a-f]{6}$/, kbad = [];
  for (const a of (L ? L.lamps : [])) if (!KINDS.includes(a.kind) || !HEX.test(a.colour || '')) kbad.push(a.id + ' ' + a.kind + ' ' + a.colour);
  for (const t of ST) { if (!KINDS.includes(t.kind)) kbad.push(t.id + ' kind ' + t.kind); if (!Array.isArray(t.colours) || !t.colours.length || !t.colours.every(c => HEX.test(c))) kbad.push(t.id + ' colours'); }
  const kt = {}; for (const a of (L ? L.lamps : [])) kt[a.kind] = (kt[a.kind] || 0) + 1;
  row(!!L && kbad.length === 0, e.name + '.lampKinds', kbad.length ? kbad.slice(0, 4).join('; ') : 'every lamp has a kind and a hex colour (' + (Object.entries(kt).map(([q, n]) => n + ' ' + q).join(', ') || 'no lamps') + ')' + (ST.length ? '; every string a colour list (' + ST.map(t => t.colours.join(' ')).join(' / ') + ')' : ''));
  // the era (round 7): recorded, and no lamp or string of a kind it refuses
  const era = L && L.era, eraBad = [];
  if (!WG.ERAS.includes(era) || era !== e.era) eraBad.push('era ' + era); else for (const a of L.lamps.concat(ST)) {
    if ((era === 'rustic' || era === 'mid') && (a.kind === 'metal_halide' || a.kind === 'led')) eraBad.push(a.id + ' ' + a.kind);
    if (era === 'rustic' && (a.kind === 'neon' || a.kind === 'fluorescent')) eraBad.push(a.id + ' ' + a.kind); }
  row(eraBad.length === 0, e.name + '.era', eraBad.length ? eraBad.slice(0, 4).join('; ') : 'era ' + era + ' recorded; no lamp of a kind it refuses (' + (era === 'contemporary' ? 'any kind' : era === 'mid' ? 'no metal halide or LED' : 'no metal halide, LED, neon or fluorescent') + ')');
  // any three single lamps of one emitter and one bulb size, the middle one halfway between the other two, would be a string
  // left as bulbs: none may be
  let loose = 0; const LL = L ? L.lamps : [];
  for (let i = 0; i < LL.length; i++) for (let j = 0; j < LL.length; j++) { if (i === j) continue; const a = LL[i], b = LL[j]; if (a.emitter !== b.emitter || a.sizeMetres.join() !== b.sizeMetres.join() || Math.max(...a.sizeMetres) > WG.STRING_BULB) continue;
    const half = Math.hypot(b.metres[0] - a.metres[0], b.metres[1] - a.metres[1]) / 2; if (!half || half > WG.STRING_GAP) continue; const mid = [(a.metres[0] + b.metres[0]) / 2, (a.metres[1] + b.metres[1]) / 2];
    if (LL.some((c, k) => k !== i && k !== j && c.emitter === a.emitter && c.sizeMetres.join() === a.sizeMetres.join() && Math.hypot(c.metres[0] - mid[0], c.metres[1] - mid[1]) <= WG.STRING_TOL * half)) loose++; }
  row(!!L && loose === 0, e.name + '.noLooseBulbs', loose ? loose / 2 + ' runs of three single lamps that are a string light recorded bulb by bulb' : 'no string light recorded bulb by bulb (no three like bulbs evenly in a row among the single lamps)');
  const lm = M.readOr(lf + '.meta'); row(!!lm && /^TextScriptImporter:/m.test(lm) && /^guid: [0-9a-f]{32}$/m.test(lm), e.name + '.lampsMeta', 'the lamp record has its own text-asset .meta');
  // the meta: the importer lock, and the day picture's sprites one for one
  const gm = M.readOr(glowF + '.meta'), dm = M.readOr(dayF + '.meta'), gs = gm ? M.sheetSprites(gm) : [], ds = M.sheetSprites(dm);
  const lock = gm && /spritePixelsToUnits: 32\n/.test(gm) && /filterMode: 0\n/.test(gm) && /enableMipMap: 0\n/.test(gm) && /spriteMode: 2\n/.test(gm) && !/textureCompression: [1-9]/.test(gm) && /textureType: 8\n/.test(gm);
  row(!!lock, e.name + '.metaLock', 'PPU 32, point filter, uncompressed, no mipmaps, sprite mode multiple');
  const bOf = BL0.list().find(x => x.name === e.name);
  const same = !!bOf && gs.length === ds.length && gs.every((s, k) => s.name === BL0.glowSprite(bOf, ds[k].name) && s.x === ds[k].x && s.y === ds[k].y && s.w === ds[k].w && s.h === ds[k].h && Math.abs(s.px - ds[k].px) < 1e-6 && Math.abs(s.py - ds[k].py) < 1e-6 && s.alignment === 9);
  row(same, e.name + '.metaSprites', gs.length + ' sprite(s), each the day sprite’s rect and pivot, named <day sprite>_glow');
  row(gm && gm.match(/^guid: (\w+)/m)[1] !== dm.match(/^guid: (\w+)/m)[1], e.name + '.metaGuid', 'its own GUID');
}
// the day pictures' metas and pixels were not touched; every overlay is a new file beside its day picture
{ const glows = man.buildings.map(e => e.glow), lamps = man.buildings.map(e => e.lampsFile);
  row(new Set(glows).size === glows.length && glows.every(f => /_glow\.png$/.test(f)) && lamps.every(f => /_lamps\.json$/.test(f)), 'kit.newFiles', glows.length + ' new <day name>_glow.png pictures and ' + lamps.length + ' <day name>_lamps.json records, one per building');
  // no overlay may take the name of a lit sign's glow picture (the set pieces kit names those <sheet>_glow too)
  const signs = new Set(), TODAY = path.join(ROOT, 'Assets/_Project/Art/Sprites/NineMileCreek/SetPieces/nmcSetPieces.today.json');
  if (fs.existsSync(TODAY)) for (const m of fs.readFileSync(TODAY, 'utf8').matchAll(/"glowSprite"\s*:\s*"([^"]+)"/g)) signs.add(m[1]);
  const clash = glows.map(f => path.basename(f, '.png')).filter(s => signs.has(s));
  row(clash.length === 0, 'kit.noSignClash', clash.length ? 'overlay(s) named like a lit sign glow: ' + clash.join(', ') : 'no overlay shares a name with any of the ' + signs.size + ' lit sign glow(s) the set pieces kit names'); }

if (process.argv.includes('--rebake')) {
  const BL = require('../lib/buildings.cjs'), BK = require('../bake.cjs');
  for (const e of man.buildings) { const b = BL.list().find(x => x.name === e.name), m = BL.make(b), g = unpng(fs.readFileSync(path.join(ROOT, e.glow)));
    const rec = JSON.stringify(BK.lampRecord(m, BK.daySprites(b, m.h)), null, 1) + '\n', on = fs.readFileSync(path.join(ROOT, e.lampsFile), 'utf8').replace(/\r\n/g, '\n');
    row(m.dayMismatch === 0 && shaPx(m.glow) === shaPx(g.rgba) && rec === on, e.name + '.rebake', 'the kit’s day re-render is byte-identical to main, and the overlay and the lamp record re-bake byte for byte'); }
}
console.log('RESULT ' + (bad ? 'FAIL' : 'PASS') + ' (' + (n - bad) + '/' + n + ')');
process.exitCode = bad ? 1 : 0;
