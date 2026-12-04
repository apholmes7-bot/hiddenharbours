'use strict';
/* bake.cjs: the warm-glass _glow overlay of every Nine Mile Creek building on main that has window glass.
     node docs/art/rigs/nmc-warm-glass/bake.cjs [--only <name>[,<name>...]]
   Node 18+, built-ins only. No Unity, no browser. For each building (lib/buildings.cjs): re-render its day picture through
   its own kit and stop if it is not byte-identical to the committed one; relight the same frames at night with every emitter
   on; paint the panes by the warm-glass rule (warmGlass.cjs); write, beside the day picture:
     <day name>_glow.png        only the pixels the lights change at night (warm-glass panes, lamp lenses), transparent
                                everywhere else; the day picture's size, cells and pivots
     <day name>_glow.png.meta   TextureImporter, PPU 32, point, uncompressed, no mips; one sprite per day sprite, same rect and
                                pivot, named <day sprite name>_glow. An existing meta keeps its GUID and sprite ids.
   and in this folder glow.manifest.json (every overlay's size, cells, pivots, panes and treatments) and sources.json (the
   sha256 of every script loaded and of every picture's pixels). The same inputs always write the same bytes.
   The day pictures, their metas and every kit are only read. */
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const BL = require('./lib/buildings.cjs'), { png } = require('./lib/png.cjs'), M = require('./lib/meta.cjs'), WG = require('./warmGlass.cjs');
const ROOT = BL.ROOT, rel = (f) => path.relative(ROOT, f).split(path.sep).join('/');
const shaPx = (a) => crypto.createHash('sha256').update(Buffer.from(a.buffer, a.byteOffset, a.byteLength)).digest('hex');
const r3 = (v) => Math.round(v * 1000) / 1000;

function tally(list, f) { const t = {}; for (const x of list) { const k = f(x); t[k] = (t[k] || 0) + 1; } return Object.fromEntries(Object.entries(t).sort()); }
/* the day picture's sprites, with each pivot as picture pixels from the top-left */
function daySprites(b, H) {
  const meta = M.readOr(BL.dayFile(b) + '.meta'); if (!meta) throw new Error(b.name + ': no day .meta');
  return M.sheetSprites(meta).map(s => Object.assign(s, { pivotPx: [r3(s.x + s.px * s.w), r3(H - (s.y + s.py * s.h))] }));
}
function entry(m, sprites) {
  const b = m.b, panes = m.cells.flatMap(c => c.panes), wins = m.cells.flatMap(c => c.windows);
  return { name: b.name, label: b.label, route: b.route, day: rel(BL.dayFile(b)), glow: rel(BL.glowFile(b)), sizePx: [m.w, m.h], sizeMetres: [r3(m.w / 32), r3(m.h / 32)],
    sprites: sprites.map(s => ({ day: s.name, glow: s.name + '_glow', rectUnity: [s.x, s.y, s.w, s.h], pivotUnity: [s.px, s.py], pivotPx: s.pivotPx })),
    cells: m.cells.map(c => ({ cell: c.cell, rigDir: c.dir, rectPx: [c.x, c.y, c.cw, c.ch], panes: c.panes.length, windows: c.windows.length,
      steps: tally(c.panes, p => (p.level === 2 ? 'dim ' : '') + p.steps + (p.steps === 1 ? ' step' : ' steps')), treatments: tally(c.windows, v => v.treat), unframedLeftUnlit: c.unframed.map(u => ({ boxNative: u.box, px: u.px })) })),
    panesSeen: panes.length, windowsSeen: wins.length, litPixels: m.litPixels, glowSha256Pixels: shaPx(m.glow), daySha256Pixels: shaPx(m.day) };
}

if (require.main === module) {
  const only = process.argv.includes('--only') ? process.argv[process.argv.indexOf('--only') + 1].split(',') : null, t0 = Date.now();
  const manifestFile = path.join(BL.KIT, 'glow.manifest.json'), old = fs.existsSync(manifestFile) ? JSON.parse(fs.readFileSync(manifestFile, 'utf8')) : { buildings: [] };
  const done = [], none = [];
  for (const b of BL.list()) {
    if (only && !only.includes(b.name)) { const keep = old.buildings.find(e => e.name === b.name); if (keep) done.push(keep); else { const n = (old.noGlass || []).find(e => e.name === b.name); if (n) none.push(n); } continue; }
    const t = Date.now(), m = BL.make(b);
    if (m.dayMismatch) throw new Error(b.name + ': the re-rendered day picture differs from the committed one in ' + m.dayMismatch + ' pixels; the overlay would not register. Nothing written.');
    if (!m.litPixels) { none.push({ name: b.name, label: b.label, day: rel(BL.dayFile(b)), why: 'its model has no window glass that shows in any facing' }); console.log('NONE  ' + b.name + ' (no glass in any facing)'); continue; }
    const sprites = daySprites(b, m.h), file = BL.glowFile(b);
    fs.writeFileSync(file, png(m.w, m.h, m.glow));
    fs.writeFileSync(file + '.meta', M.sheetMeta(M.readOr(file + '.meta'), rel(file), sprites.map(s => ({ name: s.name + '_glow', x: s.x, y: s.y, w: s.w, h: s.h, px: s.px, py: s.py }))));
    const e = entry(m, sprites); done.push(e);
    console.log('WROTE ' + rel(file) + ' ' + m.w + 'x' + m.h + ', ' + e.cells.length + ' cell(s), ' + e.panesSeen + ' panes, ' + e.windowsSeen + ' windows, ' + ((Date.now() - t) / 1000).toFixed(1) + ' s');
  }
  const order = BL.list().map(b => b.name), byOrder = (a, b) => order.indexOf(a.name) - order.indexOf(b.name);
  const manifest = { schema: 'hidden-harbours/nmc-warm-glass-manifest@1', rule: 'README.md, "The warm-glass rule"', ramp: WG.RAMP, ppu: 32,
    nightSky: BL.NIGHT_SKY, daySky: BL.DAY_SKY, shownOver: 'the day picture, from dusk to dawn, on the same pivot (alpha 0 or 255; only the pixels the lights change)',
    buildings: done.sort(byOrder), noGlass: none.sort(byOrder) };
  fs.writeFileSync(manifestFile, JSON.stringify(manifest, null, 1) + '\n');
  const own = ['warmGlass.cjs', 'bake.cjs', 'lib/png.cjs', 'lib/meta.cjs', 'lib/buildings.cjs'].map(f => ({ path: 'docs/art/rigs/nmc-warm-glass/' + f, sha256Lf: BL.shaLf(path.join(BL.KIT, f)) }));
  const sources = { schema: 'hidden-harbours/nmc-warm-glass-sources@1', own, kits: BL.scriptPins(),
    records: ['nmcSetPieces.today.json', 'nmcSetPieces.contract.json'].map(f => 'Assets/_Project/Art/Sprites/NineMileCreek/SetPieces/' + f)
      .concat(['nmcShipyard.today.json', 'nmcShipyard.contract.json'].map(f => 'Assets/_Project/Art/Sprites/NineMileCreek/Yard/' + f), ['Assets/_Project/Art/Sprites/Buildings/NineMileCreek/Buildings.json'])
      .map(f => ({ path: f, sha256Lf: BL.shaLf(path.join(ROOT, f)) })),
    pictures: manifest.buildings.map(e => ({ day: e.day, daySha256Pixels: e.daySha256Pixels, glow: e.glow, glowSha256Pixels: e.glowSha256Pixels })) };
  fs.writeFileSync(path.join(BL.KIT, 'sources.json'), JSON.stringify(sources, null, 1) + '\n');
  console.log('DONE ' + done.length + ' overlays, ' + none.length + ' without glass, in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s');
}
module.exports = { daySprites, entry };
