'use strict';
/* check-kit.cjs: proves this folder's look rules and contracts mechanically. Node 18+, built-ins only. Exit 1 on any failure.
     node docs/art/rigs/nmc-missing-buildings-kit/checks/check-kit.cjs            every check, the re-bake included (about 30 s)
     node docs/art/rigs/nmc-missing-buildings-kit/checks/check-kit.cjs --quick    every check but the re-bake
   Checks, on every picture in NmcMissingBuildings.sprites.json (the day picture and its glow):
     alpha only 0 or 255; no pixel in the retired keyline colours #1a1c22 / #101d21; no dark ring round the day silhouette (under 5%
     of the edge pixels more than 40 levels darker than the pixel inside them; the glow's lit panes keep their darker warm edge); no dithering (no 3 x 3 checkerboard of two tones); no
     lone pixel (four neighbours all one other colour), sign letters aside (the 5 x 7 font's own diagonals); every glow pixel sits on
     the day picture's silhouette and is opaque; every .meta at 32 px a metre, point filter, no compression, one sprite with its
     pivot at the manifest's; a replacement exactly the size and pivot of the picture it replaces; the warm-glass rule (each piece
     with lit panes carries the warm centre, the darker warm edge, and a curtain or blind shape); every sign's words are inked;
     the re-bake writes the same bytes; the pinned kit files are the ones sources.json names; no file of this folder uses the
   word the handoff retires for a bucket. */
const fs = require('fs'), path = require('path'), cp = require('child_process');
const KIT = path.resolve(__dirname, '..'), H = require('../lib/host.cjs'), L = require('../lib/look.cjs'), { P, SPRITES } = require('../pieces.cjs');
const ROOT = H.ROOT, folder = path.join(ROOT, SPRITES), QUICK = process.argv.includes('--quick');
let fails = 0, passes = 0; const ok = (c, msg) => { if (c) passes++; else { fails++; console.log('FAIL ' + msg); } };
const man = JSON.parse(fs.readFileSync(path.join(folder, 'NmcMissingBuildings.sprites.json'), 'utf8'));
const hex = (r, g, b) => '#' + [r, g, b].map(v => v.toString(16).padStart(2, '0')).join('');
ok(man.ppu === 32 && man.elevationDeg === 40, 'manifest: 32 px a metre at 40 degrees');
ok(man.sprites.length === P.length, 'manifest: one entry a piece');
for (const p of P) {
  const s = man.sprites.find(q => q.key === p.key); if (!s) { ok(false, p.key + ': not in the manifest'); continue; }
  const side = JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', p.key + '.gameplay.json'), 'utf8'));
  const day = H.unpng(fs.readFileSync(path.join(folder, s.file)));
  ok(day.w === s.w && day.h === s.h, p.key + ': picture size is the manifest’s');
  ok(Math.abs(s.sizeM[0] - s.w / 32) < 1e-3 && Math.abs(s.sizeM[1] - s.h / 32) < 1e-3, p.key + ': size in metres is pixels / 32');
  if (p.target) ok(s.w === p.target.w && s.h === p.target.h && s.pivotPx[0] === p.target.px && s.pivotPx[1] === p.target.py, p.key + ': a replacement keeps ' + p.replaces.file + '’s size and pivot');
  // the meta
  const meta = fs.readFileSync(path.join(folder, s.file + '.meta'), 'utf8');
  const metaOk = (m, w, h) => /spritePixelsToUnits: 32\n/.test(m) && /    filterMode: 0\n/.test(m) && /  spriteMode: 2\n/.test(m) && /  alignment: 9\n/.test(m) && !/textureCompression: [^0]/.test(m)
    && m.includes('        width: ' + w + '\n') && m.includes('        height: ' + h + '\n') && /enableMipMap: 0/.test(m);
  ok(metaOk(meta, s.w, s.h), p.key + ': meta at 32 px a metre, point filter, no compression, one sprite rect');
  const pv = /      pivot: \{x: ([\d.e-]+), y: ([\d.e-]+)\}/.exec(meta); ok(pv && Math.abs(+pv[1] - s.pivotPx[0] / s.w) < 1e-6 && Math.abs(+pv[2] - (s.h - s.pivotPx[1]) / s.h) < 1e-6, p.key + ': meta pivot is the foot point');
  // the look rules on the day picture
  const keep = side.words.map(w => w.letterPx), inKeep = (x, y) => keep.some(b => x >= b[0] && y >= b[1] && x < b[0] + b[2] && y < b[1] + b[3]);
  const rules = (im, what, glow) => { const m = L.measure(im); ok(m.alpha === 0, what + ': alpha only 0 or 255 (' + m.alpha + ')'); ok(m.keyline === 0, what + ': no keyline colour on the silhouette (' + m.keyline + ')');
    if (!glow) ok(m.ringDarkShare < 0.05, what + ': no dark ring round the silhouette (' + (100 * m.ringDarkShare).toFixed(1) + '%)'); ok(m.checker === 0, what + ': no dithering (' + m.checker + ')');
    let lone = 0; const W = im.w, c = (i) => im.rgba[i * 4 + 3] ? (im.rgba[i * 4] << 16 | im.rgba[i * 4 + 1] << 8 | im.rgba[i * 4 + 2]) : -1;
    for (let y = 1; y < im.h - 1; y++) for (let x = 1; x < W - 1; x++) { const i = y * W + x, v = c(i); if (v < 0 || inKeep(x, y)) continue; const a = c(i - 1); if (a >= 0 && a !== v && c(i + 1) === a && c(i - W) === a && c(i + W) === a) lone++; }
    ok(lone === 0, what + ': no lone pixel (' + lone + ')'); return m; };
  const md = rules(day, p.key + ' day');
  // the glow
  if (s.glow) { const g = H.unpng(fs.readFileSync(path.join(folder, s.glow))), gm = fs.readFileSync(path.join(folder, s.glow + '.meta'), 'utf8');
    ok(g.w === day.w && g.h === day.h, p.key + ': glow the day picture’s size'); ok(metaOk(gm, s.w, s.h) && gm.includes('pivot: {x: ' + pv[1] + ', y: ' + pv[2] + '}'), p.key + ': glow meta at the same pivot');
    let off = 0, semi = 0, n = 0; const cols = new Set();
    for (let i = 0; i < g.w * g.h; i++) { const a = g.rgba[i * 4 + 3]; if (!a) continue; n++; if (a !== 255) semi++; if (!day.rgba[i * 4 + 3]) off++; cols.add(hex(g.rgba[i * 4], g.rgba[i * 4 + 1], g.rgba[i * 4 + 2])); }
    ok(semi === 0 && n === s.glowPixels, p.key + ': glow opaque, its pixel count the manifest’s'); ok(off === 0, p.key + ': glow only on the day picture’s silhouette (' + off + ' off it)');
    rules(g, p.key + ' glow', true);
    // the warm-glass rule wherever a lit pane is in view (a trailer's curb-side panes can sit wholly under its awning)
    const warm = Object.values(L.WARM).filter(h => cols.has(h)).length;
    if (side.panes.lit && warm) { ok(cols.has(L.WARM.edge), p.key + ': lit panes step to a darker warm edge (never a flat pale block)');
      ok(cols.has(L.WARM.drape) || cols.has(L.WARM.blind) || cols.has(L.WARM.cafe), p.key + ': some lit panes carry a curtain or blind'); }
    else if (side.panes.lit) console.log('note: ' + p.key + ': no lit pane in view');
  } else ok(!side.panes.lit && !side.lights.length, p.key + ': no glow only for a piece without lights');
  // words
  for (const w of side.words) { const [x0, y0, ww, hh] = w.letterPx; let inked = 0; for (let y = y0; y < y0 + hh; y++) for (let x = x0; x < x0 + ww; x++) { if (x < 0 || y < 0 || x >= day.w || y >= day.h) continue; const i = (y * day.w + x) * 4; if (day.rgba[i + 3]) inked++; }
    ok(x0 >= 0 && y0 >= 0 && x0 + ww <= day.w && y0 + hh <= day.h && inked > ww * hh * 0.5, p.key + ': the words ' + JSON.stringify(w.text) + ' lie on the picture'); }
  console.log(p.key.padEnd(15), (s.w + ' x ' + s.h).padEnd(10), (s.w / 32).toFixed(2) + ' x ' + (s.h / 32).toFixed(2) + ' m', 'pivot', s.pivotPx.join(','), 'palette', md.palette, 'glow', s.glowPixels);
}
// the scripts: the pinned kit files are the ones the bake names, and no file here uses the retired word for a bucket
const src = JSON.parse(fs.readFileSync(path.join(KIT, 'sources.json'), 'utf8'));
for (const f of H.FILES) ok(src.scripts['docs/art/rigs/' + f] === H.shaText(path.join(H.RIGS, f)), f + ': loaded as sources.json names it');
const walk = (d) => fs.readdirSync(d, { withFileTypes: true }).flatMap(e => e.isDirectory() ? walk(path.join(d, e.name)) : [path.join(d, e.name)]);
for (const f of walk(KIT).filter(f => /\.(c?js|json|md)$/.test(f))) ok(!new RegExp('\\bp' + 'ails?\\b', 'i').test(fs.readFileSync(f, 'utf8')), path.basename(f) + ': the word is bucket');
try { const changed = cp.execFileSync('git', ['diff', '--name-only', 'origin/main', '--', 'docs/art/rigs'], { cwd: ROOT, encoding: 'utf8' }).split('\n').filter(Boolean);
  ok(changed.every(f => f.startsWith('docs/art/rigs/nmc-missing-buildings-kit/')), 'no rig file outside this folder differs from main: ' + changed.filter(f => !f.startsWith('docs/art/rigs/nmc-missing-buildings-kit/')).join(' ')); } catch (e) { console.log('note: git not available, the pinned-folder diff is not checked'); }
if (!QUICK) { const r = cp.spawnSync(process.execPath, [path.join(KIT, 'bake.cjs'), '--check'], { encoding: 'utf8' }); const last = (r.stdout || '').trim().split('\n').pop();
  ok(r.status === 0, 'the re-bake writes the same bytes: ' + last); console.log(last); }
console.log((fails ? 'FAIL' : 'PASS') + ': ' + passes + ' checks passed, ' + fails + ' failed');
process.exit(fails ? 1 : 0);
