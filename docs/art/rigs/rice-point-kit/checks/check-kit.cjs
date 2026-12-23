'use strict';
/* check-kit.cjs: one Rice Point group's kit and its bake (group A unless --group names another). Node 18+, built-ins only (git for the LFS rule).
     node docs/art/rigs/rice-point-kit/checks/check-kit.cjs [--group A..E]
   Draws every picture again (every tile of the deck, crib face and fender runs too) from the Rice Point key scene records and holds it against what is committed: the PNGs, the night
   overlays, the metas, the sidecars, the manifest and the pin tables; and holds the pictures to the look rules. One PASS or FAIL
   line per check, then one RESULT line. */
const fs = require('fs'), path = require('path'), cp = require('child_process'), H = require('../lib/host.cjs'), BK = require('../bake.cjs');
let n = 0, bad = 0; const row = (ok, id, msg) => { n++; if (!ok) bad++; console.log((ok ? 'PASS' : 'FAIL') + '  ' + id + (msg ? '  ' + msg : '')); };
const G = BK.use(require('../lib/groups.cjs').fromArgs(process.argv).G.id), LIBRX = new RegExp('^' + G.lib + '\\b');
const ART = path.join(H.ROOT, BK.ART), today = JSON.parse(fs.readFileSync(path.join(ART, G.manifest), 'utf8')), ctx = H.load(G), P = BK.plan(ctx), done = BK.drawAll(ctx, P);
const tsv = (f) => fs.readFileSync(path.join(H.KIT, G.pins, f), 'utf8').trim().split('\n').slice(1).map(l => l.split('\t'));
console.log('group ' + G.id + ': ' + G.what + ' (' + G.lib + ')');

// 1. sources: the kit scripts and the records are the ones the bake read
row(JSON.stringify(today.kit.scripts) === JSON.stringify(H.scriptHashes(G)), 'scripts', 'the manifest’s script hashes are the files on disk');
row(P.scenes.every(s => today.recordsRead.find(t => t.id === s.id && t.sha256Lf === s.sha256Lf)), 'records', 'the manifest’s record hashes are the seven KeySceneDef assets on disk');
row(today.kit.recordReader.sha256Lf === H.sha(H.lf(path.join(H.RIGS, 'nmc-shore-kit/lib/keyScene.cjs'))), 'record-reader', 'the shared record reader is the one the bake used');

// 2. rows: every RptHarbour row of every record is baked, and nothing else
const mine = P.scenes.flatMap(s => s.rec.rows.filter(r => LIBRX.test(r.kit)).map(r => r.id)), baked = today.rows.map(r => r.id);
row(mine.length === G.rows && JSON.stringify(mine.slice().sort()) === JSON.stringify(baked.slice().sort()), 'rows', mine.length + ' ' + G.lib + ' rows: ' + today.rows.length + ' baked on ' + today.sprites.length + ' sprites (' + BK.placements(P).length + ' places, the runs tiled); ' + today.notBakedHere.length + ' rows of the same scenes drawn elsewhere');
const TURNED = (q) => ['gearStore', 'iceHouse', 'iceChute'].includes(q.piece);   // the two buildings on the angled head follow it (the director's change of 12-23)
const HUNG = (r) => !!(ctx[G.lib].KINDS[r.piece] || {}).hung;   // a ladder or the pump: it faces the water, as its row says
const mineRows = P.scenes.flatMap(s => s.rec.rows).filter(r => LIBRX.test(r.kit)), runRows = mineRows.filter(r => r.options['rpt.run'] != null), TURNS = [-27.9, 62.1];
row(mineRows.every(r => r.options['rpt.group'] === G.id) && mineRows.filter(r => r.options['rpt.run'] == null && !TURNED(r)).every(r => r.options['rpt.rotDeg'] == null && (HUNG(r) ? r.dir === +r.options.face : r.dir === 4)) && mineRows.filter(TURNED).every(r => +r.options['rpt.rotDeg'] === -27.9 && r.dir === 4) && P.sprites.every(sp => sp.tile || sp.rot === (TURNED(sp) ? -27.9 : 0)), 'square', 'every group ' + G.id + ' building and prop stands square to the grid, facing 4 (south, to the camera), unturned' + (mineRows.some(HUNG) ? '; only the ladders and the pump are turned, each drawn at its own row’s facing, and the gear store, the ice house and its chute, turned with the wharf' : ''));
if (G.id === 'A') row(runRows.length === 6 && runRows.every(r => TURNS.includes(+r.options['rpt.rotDeg'])) && P.sprites.filter(sp => sp.tile).every(sp => TURNS.includes(sp.rot) && ['deck', 'cribFace', 'fender'].includes(sp.piece)), 'runs-on-the-face', runRows.length + ' run rows (the deck, the crib faces, the fender run), each turned onto the wharf’s 28 degree face (rpt.rotDeg -27.9 along u, 62.1 along v), and only those');
if (G.id === 'A') { const js = (v) => typeof v === 'string' ? JSON.parse(v) : v, man = new Map(today.rows.map(r => [r.id, r])); let ok = true, n = 0, floor = 9;
  for (const r of runRows) { const list = js(r.options['rpt.tiles']), run = js(r.options['rpt.run']), m = man.get(r.id); if (!m || !m.tiles || m.tiles.length !== list.length) { ok = false; continue; }
    list.forEach((t, k) => { n++; const q = m.tiles[k]; if (q.at[0] !== t[0] || q.at[1] !== t[1] || q.z !== t[2] || !today.sprites.some(sp => sp.name === q.sprite)) ok = false; for (const b of t.slice(3)) { floor = Math.min(floor, b); if (b > t[2] + Math.abs(run.slope * run.L / 2) + 2e-3) ok = false; } });
    if (run.at !== 'joints' && list.length !== run.tiles) ok = false; }
  const tt = tsv('tiles.tsv'); row(ok && tt.length === n && floor >= -2.6 - 1e-9, 'tiles', n + ' tiles laid as their records list them (place, deck height, sprite; pins/tiles.tsv the same); every face’s bed under its deck and no deeper than ' + floor + ' (0.4 under the spring low)'); }
row(new Set(baked).size === baked.length && baked.every(id => /^[a-z]+\.rpt_[a-z0-9_]+$/.test(id)), 'ids', 'every row id is unique and type.snake_case');
row(JSON.stringify(tsv('rows.tsv').map(r => r[0]).sort()) === JSON.stringify(baked.concat(today.notBakedHere.map(r => r.id)).sort()) && tsv('sprites.tsv').length === today.sprites.length, 'pin-tables', 'pins/rows.tsv and pins/sprites.tsv list the same rows and sprites as the manifest');
row(P.scenes.every(s => !s.rec.placed) && P.scenes.every(s => !/PlacementIds:\s*\n\s+- /.test(fs.readFileSync(path.join(H.ROOT, s.file), 'utf8'))), 'unplaced', 'every Rice Point record is still Placed: 0, with no row placed');
row(P.scenes.every(s => /\n    Words: \[\]/.test(fs.readFileSync(path.join(H.ROOT, s.file), 'utf8')) && !/\n    Words:\s*\n\s+- /.test(fs.readFileSync(path.join(H.ROOT, s.file), 'utf8'))), 'words-empty', 'no record carries words: the sign words are painted into the pictures');

// 3. each picture: drawn again, byte for byte the committed PNG; its night overlay; its meta; its sidecar; the look rules
const isKey = (p, i) => BK.OLD_KEYLINES.some(k => p[i] === k[0] && p[i + 1] === k[1] && p[i + 2] === k[2]);
const lone = [], dots = [], unlit = []; let same = 0, nightOk = 0, metaOk = 0, sideOk = 0, keyPx = 0, half = 0, checker = 0, warmMin = 9, flatMax = 0, lightsOk = 0; const fails = [];
for (const { sp, d, f } of done) { const file = path.join(ART, sp.name + '.png'), disk = fs.existsSync(file) ? fs.readFileSync(file) : null, fresh = H.png(f.w, f.h, f.day), pin = today.files[sp.name + '.png'];
  if (disk && fresh.equals(disk) && pin && pin.sha256 === H.sha(disk) && pin.w === f.w && pin.h === f.h) same++; else fails.push(sp.name + ': png');
  const img = disk ? H.unpng(disk) : { w: 0, h: 0, rgba: [] }, px = img.rgba;
  for (let i = 0; i < img.w * img.h; i++) { const a = px[i * 4 + 3]; if (a !== 0 && a !== 255) half++; if (a && isKey(px, i * 4)) keyPx++; }
  // no dither: a dithered fill is a checkerboard of two tones, so its 3 x 3 checker patches come in touching runs; a lone patch is
  // counted here and caught by no-dots below
  const at = (x, y) => (y * img.w + x) * 4, eq = (i, j) => px[i] === px[j] && px[i + 1] === px[j + 1] && px[i + 2] === px[j + 2] && px[i + 3] === px[j + 3], hits = new Set();
  for (let y = 1; y + 1 < img.h; y++) for (let x = 1; x + 1 < img.w; x++) { const c = at(x, y); if (!px[c + 3]) continue; const o = [at(x - 1, y), at(x + 1, y), at(x, y - 1), at(x, y + 1)], dg = [at(x - 1, y - 1), at(x + 1, y - 1), at(x - 1, y + 1), at(x + 1, y + 1)];
    if (!eq(o[0], c) && o.every(k => eq(k, o[0])) && dg.every(k => eq(k, c))) hits.add(y * img.w + x); }
  for (const i of hits) { if (hits.has(i + 1) || hits.has(i + img.w)) checker++; else lone.push(sp.name + ' ' + (i % img.w) + ',' + (i / img.w | 0)); }
  // no dots (look rule 1): every patch of one colour, eight-connected, is at least the bake's MIN_SHAPE pixels, signs excepted
  // (their letters are one art pixel per pixel); the night overlay too
  const sign = new Set(); for (let i = 0; i < d.w * d.h; i++) if (/^sign\.(letter|board)$/.test(d.TAGS[d.tg[i]] || '')) { const x = i % d.w - (d.px - f.px), y = (i / d.w | 0) - (d.py - f.py); if (x >= 0 && y >= 0 && x < f.w && y < f.h) sign.add(y * f.w + x); }
  for (const [nm, P2] of [['', px], [' night', f.night]]) { if (!P2) continue; const lab = new Int32Array(f.w * f.h).fill(-1), col = (i) => P2[i * 4] << 16 | P2[i * 4 + 1] << 8 | P2[i * 4 + 2];
    for (let s0 = 0; s0 < f.w * f.h; s0++) { if (P2[s0 * 4 + 3] !== 255 || lab[s0] >= 0) continue; const part = [s0]; lab[s0] = s0;
      for (let k = 0; k < part.length; k++) { const i = part[k], x = i % f.w, y = i / f.w | 0; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= f.w || Y >= f.h) continue; const j = Y * f.w + X; if (lab[j] < 0 && P2[j * 4 + 3] === 255 && col(j) === col(s0)) { lab[j] = s0; part.push(j); } } }
      if (part.length < BK.MIN_SHAPE && !part.every(i => sign.has(i))) dots.push(sp.name + nm + ' ' + (s0 % f.w) + ',' + (s0 / f.w | 0) + ' (' + part.length + ' px)'); } }
  // no pinholes or slits: a transparent patch inside the drawing (the picture's edge does not reach it), under MIN_SHAPE pixels or
  // one pixel wide all along, shows the ground through as a dot or a line
  { const W = img.w, Hh = img.h, op = (x, y) => x >= 0 && y >= 0 && x < W && y < Hh && px[(y * W + x) * 4 + 3] === 255, seen = new Uint8Array(W * Hh), N4 = [[1, 0], [-1, 0], [0, 1], [0, -1]];
    const flood = (start) => { const l = start.slice(); for (const s of l) seen[s] = 1; for (let k = 0; k < l.length; k++) { const x = l[k] % W, y = l[k] / W | 0; for (const [dx, dy] of N4) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= Hh) continue; const j = Y * W + X; if (!seen[j] && !op(X, Y)) { seen[j] = 1; l.push(j); } } } return l; };
    const edge = []; for (let x = 0; x < W; x++) for (const y of [0, Hh - 1]) if (!op(x, y) && !seen[y * W + x]) edge.push(y * W + x); for (let y = 0; y < Hh; y++) for (const x of [0, W - 1]) if (!op(x, y) && !seen[y * W + x]) edge.push(y * W + x); flood([...new Set(edge)]);
    for (let s = 0; s < W * Hh; s++) { if (seen[s] || op(s % W, s / W | 0)) continue; const c = flood([s]);
      if (c.length < BK.MIN_SHAPE || c.every(i => { const x = i % W, y = i / W | 0; return (op(x - 1, y) && op(x + 1, y)) || (op(x, y - 1) && op(x, y + 1)); })) dots.push(sp.name + ' hole ' + (s % W) + ',' + (s / W | 0) + ' (' + c.length + ' px)'); } }
  // flat stepped tones: a material shows its ramp steps, so a picture's colours stay few
  const cols = new Set(); for (let i = 0; i < img.w * img.h; i++) if (px[i * 4 + 3]) cols.add(px[i * 4] << 16 | px[i * 4 + 1] << 8 | px[i * 4 + 2]); flatMax = Math.max(flatMax, cols.size);
  // the night overlay: the same size, only lit pixels, and for each window two or three warm steps
  const nf = path.join(ART, sp.name + '_night.png'), hasN = fs.existsSync(nf);
  if (f.night) { const nb = hasN ? fs.readFileSync(nf) : null, ni = nb ? H.unpng(nb) : null; let only = !!ni && ni.w === f.w && ni.h === f.h && nb.equals(H.png(f.w, f.h, f.night)) && today.files[sp.name + '_night.png'].sha256 === H.sha(nb);
    if (ni) for (let i = 0; i < ni.w * ni.h && only; i++) { const a = ni.rgba[i * 4 + 3]; if (a !== 0 && a !== 255) only = false; }
    if (only) nightOk++; else fails.push(sp.name + ': night');
    const byWin = new Map(); for (let i = 0; i < d.w * d.h; i++) { if (!d.lit[i]) continue; const em = d.EM[d.emAt[i]] || ''; if (!/^win:/.test(em)) continue; if (!byWin.has(em)) byWin.set(em, new Set()); byWin.get(em).add(d.night[i * 4] << 16 | d.night[i * 4 + 1] << 8 | d.night[i * 4 + 2]); }
    for (const s of byWin.values()) warmMin = Math.min(warmMin, s.size);
    for (let i = 0; i < d.w * d.h; i++) if (d.lit[i] && !/^win:/.test(d.EM[d.emAt[i]] || '')) { unlit.push(sp.name); break; }
  } else if (hasN) fails.push(sp.name + ': a night file with nothing lit'); else nightOk++;
  // the meta: PPU 32, point filter, no compression, the pivot where the bake put it
  const meta = fs.existsSync(file + '.meta') ? fs.readFileSync(file + '.meta', 'utf8') : '', pv = /\n      pivot: \{x: ([\d.]+), y: ([\d.]+)\}/.exec(meta);
  if (/spritePixelsToUnits: 32\n/.test(meta) && /filterMode: 0\n/.test(meta) && /\n  textureCompression|textureCompression: 0/.test(meta) && !/textureCompression: [1-9]/.test(meta) && pv && Math.abs(+pv[1] - f.px / f.w) < 1e-6 && Math.abs(+pv[2] - (f.h - f.py) / f.h) < 1e-6 && new RegExp('width: ' + f.w + '\\n').test(meta) && new RegExp('height: ' + f.h + '\\n').test(meta)) metaOk++; else fails.push(sp.name + ': meta');
  // the sidecar: as the bake writes it, its pins agree, colliders closed, lights the model's lamps
  const sf = path.join(H.KIT, 'gameplay', sp.name + '.gameplay.json'), text = JSON.stringify(BK.sidecar(ctx, sp, d, f, P), null, 1) + '\n', sc = JSON.parse(text);
  if (fs.existsSync(sf) && fs.readFileSync(sf, 'utf8') === text && today.sidecars[sp.name + '.gameplay.json'] === H.sha(Buffer.from(text, 'utf8')) && sc.colliders.every(c => c.pts.length >= 3)) sideOk++; else fails.push(sp.name + ': sidecar');
  if (sc.light.lights.length === d.lamps.length && (!sc.sign || sc.light.lights.length >= 1) && sc.light.lights.every(l => BK.LAMP_KINDS.includes(l.kind) && /^#[0-9a-f]{6}$/.test(l.colour))
    && (!(sc.defType === 'BuildingDef' || sc.light.lights.length) || ['rustic', 'mid', 'contemporary'].includes(sc.era)) && (sc.era !== 'rustic' || sc.light.lights.every(l => l.kind === 'incandescent' || l.kind === 'high-pressure sodium' && l.onPole))) lightsOk++; else fails.push(sp.name + ': lights'); }
row(same === done.length, 'pngs', same + '/' + done.length + ' pictures drawn again are byte for byte the committed PNGs, and the manifest’s sha256');
row(nightOk === done.length, 'night', 'every lit piece has a night overlay the same size as its day picture, only lit pixels, and nothing else has one');
row(!unlit.length, 'night-glass', 'the night pictures carry window glass and nothing else: no lamp, sign or light pool' + (unlit.length ? ' (not so: ' + unlit.join(', ') + ')' : ''));
if (warmMin === 9) row(true, 'warm-steps', 'no piece of group ' + G.id + ' has a lit window, so there are no warm steps to count');
else row(warmMin >= 2 && warmMin <= 3, 'warm-steps', 'every lit window shows ' + warmMin + ' or more warm steps (two or three, never one pale block)');
row(metaOk === done.length, 'metas', 'every sprite imports at 32 PPU, point filter, no compression, with the bake’s rect and pivot');
row(sideOk === done.length, 'sidecars', 'every sidecar is what the bake writes, pinned in the manifest, its colliders closed');
// a later stage's picture: the same size and pivot as today's, placed by no row, each sidecar naming the other (only where a piece has stages)
const staged = done.filter(q => q.sp.stageOf);
if (staged.length) row(staged.every(({ sp, f }) => { const t = sp.stageOf.f, a = JSON.parse(fs.readFileSync(path.join(H.KIT, 'gameplay', sp.stageOf.name + '.gameplay.json'), 'utf8')), b = JSON.parse(fs.readFileSync(path.join(H.KIT, 'gameplay', sp.name + '.gameplay.json'), 'utf8'));
  return f.w === t.w && f.h === t.h && f.px === t.px && f.py === t.py && !today.rows.some(r => r.sprite === sp.name) && a.stages && a.stages.later.some(s => s.sprite === sp.name + '.png') && b.stage && b.stage.today.sprite === sp.stageOf.name + '.png'; }),
  'stages', staged.map(q => q.sp.name).join(', ') + ': a later stage\u2019s picture, the same size and pivot as today\u2019s, placed by no row, each sidecar naming the other');
row(lightsOk === done.length, 'lights', 'every sidecar lists its model’s lamps, each with its kind (rounds 5 and 6) and a hex colour; every building with words has a lamp over them; every building and lit piece gives its era, and a rustic one only warm lamps (round 7)');
row(keyPx === 0, 'no-keyline', keyPx + ' pixels in a retired outline colour');
row(half === 0, 'hard-alpha', half + ' half-transparent pixels (every pixel is drawn or empty)');
row(!dots.length, 'no-dots', dots.length + ' patches of one colour under ' + BK.MIN_SHAPE + ' pixels, day or night, outside the signs, and no pinhole or one-pixel slit of nothing inside a drawing (look rule 1: no dots, texture in flat shapes)' + (dots.length ? ' (' + dots.slice(0, 12).join('; ') + (dots.length > 12 ? '; ...' : '') + ')' : ''));
row(checker === 0, 'no-dither', checker + ' touching checkerboard patches (a dithered fill); ' + lone.length + ' lone crossing' + (lone.length === 1 ? '' : 's') + (lone.length ? ' (' + lone.join('; ') + ')' : ''));
row(flatMax <= 160, 'flat-tones', 'at most ' + flatMax + ' colours in one picture (flat ramp steps under one light, no gradients)');
const ppu = done.every(q => q.sp.dir === 4) && today.bake.ppu === 32 && today.bake.outline === false;
row(ppu, 'one-scale', 'every picture drawn at 32 px a metre, dir 4, no outline, shown at scale 1 (the manifest’s bake block)');
// 4. LFS: every picture this bake writes is stored through Git LFS
const attr = (f) => { try { return cp.execFileSync('git', ['check-attr', 'filter', '--', f], { cwd: H.ROOT, encoding: 'utf8' }); } catch (e) { return ''; } };
row(Object.keys(today.files).every(f => /filter: lfs/.test(attr(path.join(BK.ART, f)))), 'lfs', 'every PNG of the bake is under a Git LFS rule in .gitattributes');
if (fails.length) console.log('  ' + fails.join('\n  '));
console.log('RESULT ' + (bad ? 'FAIL' : 'PASS') + '  ' + (n - bad) + '/' + n + ' checks');
process.exit(bad ? 1 : 0);
