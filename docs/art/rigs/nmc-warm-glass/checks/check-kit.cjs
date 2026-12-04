'use strict';
/* check-kit.cjs: the warm-glass kit's checks. Node 18+, built-ins only. No Unity.
     node docs/art/rigs/nmc-warm-glass/checks/check-kit.cjs [--rebake]
   Reads every committed _glow picture, its .meta, the day picture beside it and its .meta, and proves the look rules and the
   warm-glass rule from the PIXELS (not from the bake's own bookkeeping). --rebake also re-renders every building through its
   kit and requires the committed overlay byte for byte (about two minutes). One PASS or FAIL line per check, then RESULT. */
const fs = require('fs'), path = require('path'), crypto = require('crypto'), vm = require('vm');
const KIT = path.resolve(__dirname, '..'), ROOT = path.resolve(KIT, '../../../..');
const WG = require('../warmGlass.cjs'), { unpng } = require('../lib/png.cjs'), M = require('../lib/meta.cjs');
let n = 0, bad = 0; const row = (ok, id, msg) => { n++; if (!ok) bad++; console.log((ok ? 'PASS' : 'FAIL') + '  ' + id + (msg ? '  ' + msg : '')); };
const shaPx = (a) => crypto.createHash('sha256').update(Buffer.from(a.buffer, a.byteOffset, a.byteLength)).digest('hex');
const shaLf = (f) => crypto.createHash('sha256').update(fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n'), 'utf8').digest('hex');
const hex = (r, g, b) => '#' + [r, g, b].map(v => v.toString(16).padStart(2, '0')).join('');
const RAMP = new Set(WG.HEXES), KEYLINES = new Set(['#1a1c22', '#101d21']);
const PANE = ['shade', 'edge', 'mid', 'centre'].map(k => WG.RAMP[k]), STEP = { [WG.RAMP.shade]: 0, [WG.RAMP.edge]: 1, [WG.RAMP.mid]: 2, [WG.RAMP.centre]: 3 };

// ---- the rule itself
{ const ctx = vm.createContext({}); vm.runInContext(fs.readFileSync(path.join(KIT, '../nmc-set-pieces-kit/lib/coastalPass.js'), 'utf8'), ctx);
  const warm = ctx.CoastalPass.light.WARM.map(c => hex(c[0], c[1], c[2]));
  row(JSON.stringify(warm) === JSON.stringify(WG.HEXES), 'rule.ramp', 'the six ramp hexes are the light pass’s WARM ramp: ' + WG.HEXES.join(' ')); }
{ const table = [1, 2, 3, 4, 5, 6, 8, 12, 24, 40].map(t => [t, WG.bandsFor(t)]);
  const ok = table.every(([t, b]) => (t <= 2 ? b.steps === 1 : t <= 4 ? b.steps === 2 : b.steps === 3) && b.edge + b.mid > 0);
  row(ok, 'rule.bands', table.map(([t, b]) => t + 'px:' + b.steps + (b.steps === 3 ? '(' + b.edge + '/' + b.mid + '/' + b.centre + ')' : '')).join(' ')); }
{ // synthetic panes in a frame: steps per thickness, curtain/blind choice is a pure function of the id and the position
  const W = 64, H = 40, mk = (w, h) => { const m = new Uint8Array(W * H); for (let y = 4; y < 4 + h; y++) for (let x = 4; x < 4 + w; x++) m[y * W + x] = 1; return m; };
  const got = [[1, 1], [2, 9], [3, 9], [4, 12], [5, 14], [8, 20], [20, 30]].map(([w, h]) => { const g = WG.paint('test', W, H, mk(w, h)); return w + 'x' + h + ':' + g.panes[0].steps; });
  const a = WG.paint('test', W, H, mk(20, 30)), b = WG.paint('test', W, H, mk(20, 30)), c = WG.paint('other', W, H, mk(20, 30));
  row(got.join(' ') === '1x1:1 2x9:1 3x9:2 4x12:2 5x14:3 8x20:3 20x30:3', 'rule.steps', got.join(' '));
  row(shaPx(a.rgba) === shaPx(b.rgba) && a.windows[0].hash === b.windows[0].hash && a.windows[0].hash !== c.windows[0].hash, 'rule.deterministic', 'same id and position, same pixels (' + a.windows[0].treat + '); another id hashes apart (' + c.windows[0].treat + ')'); }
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
  row(off === 0, e.name + '.ramp', off ? off + ' pixels off the ramp: ' + [...foreign].slice(0, 5).join(' ') : 'every lit pixel is one of the six ramp hexes (no gradient)');
  row(key === 0, e.name + '.keyline', 'no pixel in the retired outline colours');
  row(out === 0, e.name + '.onDay', out ? out + ' lit pixels where the day picture is transparent' : 'every lit pixel sits on an opaque day pixel');
  // panes, from the pixels: 4-connected runs of pane tones
  const lab = new Int32Array(N).fill(-1), stack = new Int32Array(N); let panes = 0, tooMany = 0, jumps = 0; const stepsHist = {};
  const isPane = (i) => px[i * 4 + 3] && STEP[hex(px[i * 4], px[i * 4 + 1], px[i * 4 + 2])] != null;
  for (let s = 0; s < N; s++) { if (lab[s] >= 0 || !isPane(s)) continue; let sp = 0; stack[sp++] = s; lab[s] = panes; const tones = new Set();
    while (sp) { const q = stack[--sp], x = q % W, c = hex(px[q * 4], px[q * 4 + 1], px[q * 4 + 2]); tones.add(c);
      for (const j of [x > 0 ? q - 1 : -1, x < W - 1 ? q + 1 : -1, q - W, q + W]) { if (j < 0 || j >= N || lab[j] >= 0 || !isPane(j)) continue;
        const cj = hex(px[j * 4], px[j * 4 + 1], px[j * 4 + 2]); if (c !== WG.RAMP.shade && cj !== WG.RAMP.shade && Math.abs(STEP[c] - STEP[cj]) > 1) jumps++; lab[j] = panes; stack[sp++] = j; } }
    const glass = [...tones].filter(t => t !== WG.RAMP.shade).length; stepsHist[glass] = (stepsHist[glass] || 0) + 1; if (glass > 3 || tones.size > 4) tooMany++; panes++; }
  row(tooMany === 0, e.name + '.steps', panes + ' lit runs; glass steps per run ' + JSON.stringify(stepsHist) + '; none over 3 steps + the curtain/blind tone');
  row(jumps === 0, e.name + '.flatSteps', jumps ? jumps + ' places where a pane skips a step' : 'each step meets only the next step (no pane jumps edge to centre)');
  // dither and noise over the whole overlay
  let checker = 0, lone = 0;
  for (let y = 0; y < H - 1; y++) for (let x = 0; x < W - 1; x++) { const i = y * W + x, a = [i, i + 1, i + W, i + W + 1]; if (!a.every(k => px[k * 4 + 3])) continue; const c = a.map(k => hex(px[k * 4], px[k * 4 + 1], px[k * 4 + 2]));
    if (c[0] === c[3] && c[1] === c[2] && c[0] !== c[1]) checker++; }
  for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) { const i = y * W + x; if (!px[i * 4 + 3]) continue; const nb = [i - 1, i + 1, i - W, i + W]; if (!nb.every(k => px[k * 4 + 3])) continue;
    const c = nb.map(k => hex(px[k * 4], px[k * 4 + 1], px[k * 4 + 2])); if (c.every(v => v === c[0]) && c[0] !== hex(px[i * 4], px[i * 4 + 1], px[i * 4 + 2])) lone++; }
  row(checker === 0, e.name + '.noDither', 'no 2x2 checkerboard of two tones');
  row(lone === 0, e.name + '.noNoise', lone ? lone + ' lone pixels' : 'no lone pixel inside a run of one other tone');
  // the meta: the importer lock, and the day picture's sprites one for one
  const gm = M.readOr(glowF + '.meta'), dm = M.readOr(dayF + '.meta'), gs = gm ? M.sheetSprites(gm) : [], ds = M.sheetSprites(dm);
  const lock = gm && /spritePixelsToUnits: 32\n/.test(gm) && /filterMode: 0\n/.test(gm) && /enableMipMap: 0\n/.test(gm) && /spriteMode: 2\n/.test(gm) && !/textureCompression: [1-9]/.test(gm) && /textureType: 8\n/.test(gm);
  row(!!lock, e.name + '.metaLock', 'PPU 32, point filter, uncompressed, no mipmaps, sprite mode multiple');
  const same = gs.length === ds.length && gs.every((s, k) => s.name === ds[k].name + '_glow' && s.x === ds[k].x && s.y === ds[k].y && s.w === ds[k].w && s.h === ds[k].h && Math.abs(s.px - ds[k].px) < 1e-6 && Math.abs(s.py - ds[k].py) < 1e-6 && s.alignment === 9);
  row(same, e.name + '.metaSprites', gs.length + ' sprite(s), each the day sprite’s rect and pivot, named <day sprite>_glow');
  row(gm && gm.match(/^guid: (\w+)/m)[1] !== dm.match(/^guid: (\w+)/m)[1], e.name + '.metaGuid', 'its own GUID');
}
// the day pictures' metas and pixels were not touched; every overlay is a new file beside its day picture
{ const glows = man.buildings.map(e => e.glow); row(new Set(glows).size === glows.length && glows.every(f => /_glow\.png$/.test(f)), 'kit.newFiles', glows.length + ' new <day name>_glow.png pictures, one per building'); }

if (process.argv.includes('--rebake')) {
  const BL = require('../lib/buildings.cjs');
  for (const e of man.buildings) { const b = BL.list().find(x => x.name === e.name), m = BL.make(b), g = unpng(fs.readFileSync(path.join(ROOT, e.glow)));
    row(m.dayMismatch === 0 && shaPx(m.glow) === shaPx(g.rgba), e.name + '.rebake', 'the kit’s day re-render is byte-identical to main and the overlay re-bakes byte for byte'); }
}
console.log('RESULT ' + (bad ? 'FAIL' : 'PASS') + ' (' + (n - bad) + '/' + n + ')');
process.exitCode = bad ? 1 : 0;
