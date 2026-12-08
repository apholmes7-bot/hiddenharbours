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
     <day name>_lamps.json      the piece's lamps, which the night picture does NOT paint (it carries window glass only): each
     (+ .meta)                  lamp's position in metres in the piece's frame, its height, and its pixel position in every cell,
                                so the game can light it; string lights as strings (two end points and a bulb count)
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
/* the sprite (picture px rect, top-left origin) a picture pixel falls in */
const spriteAt = (sprites, H, p) => sprites.find(s => { const x0 = s.x, y0 = H - (s.y + s.h); return p[0] >= x0 && p[0] < x0 + s.w && p[1] >= y0 && p[1] < y0 + s.h; });
/* the lamp record of one building: every lamp of its model (merged across cells by its exact box centre), never painted */
const FRAME_NOTE = 'metres in the piece\u2019s own model frame: the origin is the piece\u2019s ground point, which is each cell\u2019s sprite pivot (the bake checks that the origin projects onto every pivot); x and y run across the ground along the kit\u2019s model axes and turn with the piece; height is metres above the ground. atPx is the lamp\u2019s centre in picture pixels (top-left origin) in that cell; fromPivotPx is atPx minus the sprite pivot (x right, y down; 32 px per metre on screen); shows is false where the building hides the lamp in that facing. A string light is its two end bulbs (ends, each with metres and height, and atPx / fromPivotPx per cell for both) and its bulb count: the bulbs hang evenly from one end to the other, the middle sagMetres below the straight line between the ends; shows is true where any of its bulbs shows. kind is the lamp\u2019s kind (sodium, metal_halide, led, fluorescent, incandescent, neon, marker) and colour the hex of the light it casts; a string has colours, a list that repeats bulb by bulb along it. fitting is the kit\u2019s own name for the fitting, kindFrom the rule that chose the kind. The art never paints the light. era is the building\u2019s era (rustic, mid or contemporary), which narrows the kinds: no metal halide or LED for rustic or mid, no neon or fluorescent for rustic, sodium on a rustic building only on a pole.';
function lampRecord(m, sprites) {
  const b = m.b, byKey = new Map(), r1 = (v) => Math.round(v * 10) / 10 + 0;
  // metres are only worth recording if the model's origin is the sprite's pivot in every cell: refuse to write otherwise
  for (const c of m.cells) { if (!c.originPx) continue; const s = spriteAt(sprites, m.h, c.originPx);
    if (!s || Math.abs(c.originPx[0] - s.pivotPx[0]) > 0.11 || Math.abs(c.originPx[1] - s.pivotPx[1]) > 0.11)
      throw new Error(b.name + ' cell ' + c.cell + ': the model origin lands at ' + c.originPx + ', not on the sprite pivot ' + (s ? s.pivotPx : 'none') + '. Nothing written.'); }
  let kit = []; if (b.route === 'plant') { const f = path.join(ROOT, b.folder, b.name.replace(/_exterior$/, '') + '.json');
    if (fs.existsSync(f)) { const J = JSON.parse(fs.readFileSync(f, 'utf8')), S = Object.values(J.sprites || {}).find(s => s && s.file === b.name + '.png'); kit = (S && S.lightsPx) || []; } }
  const strKey = new Map();
  for (const c of m.cells) for (const S of c.strings || []) { if (!strKey.has(S.key)) strKey.set(S.key, { S, cells: [] }); const sp = S.atPx.map(p => spriteAt(sprites, m.h, p)), s = sp[0] && sp[1] && sp[0] === sp[1] ? sp[0] : null;
    strKey.get(S.key).cells.push({ cell: c.cell, rigDir: c.dir, sprite: s ? s.name : null, atPx: S.atPx, fromPivotPx: s ? S.atPx.map(p => [r1(p[0] - s.pivotPx[0]), r1(p[1] - s.pivotPx[1])]) : null, shows: S.visible }); }
  const strings = [...strKey.values()].sort((p, q) => p.S.ends[0][0] - q.S.ends[0][0] || p.S.ends[0][1] - q.S.ends[0][1] || p.S.ends[1][0] - q.S.ends[1][0] || p.S.ends[1][1] - q.S.ends[1][1]).map((v, k) => ({ id: 'string.' + k, emitter: v.S.emitter, fitting: v.S.fitting, kind: v.S.kind, colours: v.S.colours, kindFrom: v.S.kindFrom, ends: v.S.ends.map(e => ({ metres: [e[0], e[1]], height: e[2] })), bulbs: v.S.bulbs,
    spacingMetres: v.S.spacing, sagMetres: v.S.sag, bulbSizeMetres: v.S.size, cells: v.cells }));
  for (const c of m.cells) for (const L of c.lamps) { if (!byKey.has(L.key)) byKey.set(L.key, { L, cells: [] }); const s = spriteAt(sprites, m.h, L.atPx);
    byKey.get(L.key).cells.push({ cell: c.cell, rigDir: c.dir, sprite: s ? s.name : null, atPx: L.atPx, fromPivotPx: s ? [r1(L.atPx[0] - s.pivotPx[0]), r1(L.atPx[1] - s.pivotPx[1])] : null, shows: L.visible }); }
  const lamps = [...byKey.values()].sort((p, q) => p.L.model[0] - q.L.model[0] || p.L.model[1] - q.L.model[1] || p.L.model[2] - q.L.model[2]).map((v, k) => {
    const near = kit.find(q => v.cells.some(c => Math.hypot(c.atPx[0] - q.atPx[0], c.atPx[1] - q.atPx[1]) <= 4));
    return Object.assign({ id: 'lamp.' + k, emitter: v.L.emitter, fitting: v.L.fitting, kind: v.L.kind, colour: v.L.colour, kindFrom: v.L.kindFrom }, v.L.guessed ? { guessed: true } : {}, { metres: [v.L.model[0], v.L.model[1]], height: v.L.model[2], sizeMetres: v.L.size }, near ? { kitLight: near.id } : {}, { cells: v.cells }); });
  return { schema: 'hidden-harbours/nmc-lamps@1', piece: b.name, label: b.label, day: rel(BL.dayFile(b)), glow: rel(BL.glowFile(b)), ppu: 32, era: b.era || null,
    note: 'The lamps and string lights of this piece. Its night picture (the _glow overlay) paints warm window glass and nothing else; the game lights each lamp and string listed here.',
    frame: FRAME_NOTE, lamps, strings };
}
function entry(m, sprites) {
  const b = m.b, panes = m.cells.flatMap(c => c.panes), wins = m.cells.flatMap(c => c.windows);
  return { name: b.name, label: b.label, route: b.route, day: rel(BL.dayFile(b)), glow: rel(BL.glowFile(b)), sizePx: [m.w, m.h], sizeMetres: [r3(m.w / 32), r3(m.h / 32)],
    sprites: sprites.map(s => ({ day: s.name, glow: BL.glowSprite(b, s.name), rectUnity: [s.x, s.y, s.w, s.h], pivotUnity: [s.px, s.py], pivotPx: s.pivotPx })),
    era: b.era || null, lampKinds: tally([...new Map(m.cells.flatMap(c => c.lamps.map(L => [L.key, L]))).values()], L => L.kind), lampsFile: rel(BL.lampsFile(b)), lamps: new Set(m.cells.flatMap(c => c.lamps.map(L => L.key))).size, strings: new Set(m.cells.flatMap(c => (c.strings || []).map(S => S.key))).size,
    cells: m.cells.map(c => ({ cell: c.cell, rigDir: c.dir, rectPx: [c.x, c.y, c.cw, c.ch], panes: c.panes.length, windows: c.windows.length, lampsShowing: c.lamps.filter(L => L.visible).length, stringsShowing: (c.strings || []).filter(S => S.visible).length,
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
    fs.writeFileSync(file + '.meta', M.sheetMeta(M.readOr(file + '.meta'), rel(file), sprites.map(s => ({ name: BL.glowSprite(b, s.name), x: s.x, y: s.y, w: s.w, h: s.h, px: s.px, py: s.py }))));
    const lf = BL.lampsFile(b); fs.writeFileSync(lf, JSON.stringify(lampRecord(m, sprites), null, 1) + '\n'); fs.writeFileSync(lf + '.meta', M.textMeta(M.readOr(lf + '.meta'), rel(lf)));
    const e = entry(m, sprites); done.push(e);
    console.log('WROTE ' + rel(file) + ' ' + m.w + 'x' + m.h + ', ' + e.cells.length + ' cell(s), ' + e.panesSeen + ' panes, ' + e.windowsSeen + ' windows, ' + e.lamps + ' lamps and ' + e.strings + ' strings recorded, ' + ((Date.now() - t) / 1000).toFixed(1) + ' s');
  }
  const order = BL.list().map(b => b.name), byOrder = (a, b) => order.indexOf(a.name) - order.indexOf(b.name);
  const manifest = { schema: 'hidden-harbours/nmc-warm-glass-manifest@1', rule: 'README.md, "The warm-glass rule"', ramp: WG.RAMP, ppu: 32,
    nightSky: BL.NIGHT_SKY, daySky: BL.DAY_SKY, shownOver: 'the day picture, from dusk to dawn, on the same pivot (alpha 0 or 255; warm window glass only: no lamp, no sign light, no light pool)',
    lamps: 'each building\u2019s <day name>_lamps.json: the lamps and string lights the night picture does not paint, for the game to light',
    buildings: done.sort(byOrder), noGlass: none.sort(byOrder) };
  fs.writeFileSync(manifestFile, JSON.stringify(manifest, null, 1) + '\n');
  const own = ['warmGlass.cjs', 'bake.cjs', 'lib/png.cjs', 'lib/meta.cjs', 'lib/buildings.cjs'].map(f => ({ path: 'docs/art/rigs/nmc-warm-glass/' + f, sha256Lf: BL.shaLf(path.join(BL.KIT, f)) }));
  const sources = { schema: 'hidden-harbours/nmc-warm-glass-sources@1', own, kits: BL.scriptPins(),
    records: ['nmcSetPieces.today.json', 'nmcSetPieces.contract.json'].map(f => 'Assets/_Project/Art/Sprites/NineMileCreek/SetPieces/' + f)
      .concat(['nmcShipyard.today.json', 'nmcShipyard.contract.json'].map(f => 'Assets/_Project/Art/Sprites/NineMileCreek/Yard/' + f), ['Assets/_Project/Art/Sprites/Buildings/NineMileCreek/Buildings.json'])
      .map(f => ({ path: f, sha256Lf: BL.shaLf(path.join(ROOT, f)) })),
    pictures: manifest.buildings.map(e => ({ day: e.day, daySha256Pixels: e.daySha256Pixels, glow: e.glow, glowSha256Pixels: e.glowSha256Pixels, lamps: e.lampsFile || null, lampsSha256Lf: e.lampsFile ? BL.shaLf(path.join(ROOT, e.lampsFile)) : null })) };
  fs.writeFileSync(path.join(BL.KIT, 'sources.json'), JSON.stringify(sources, null, 1) + '\n');
  console.log('DONE ' + done.length + ' overlays, ' + none.length + ' without glass, in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s');
}
module.exports = { daySprites, entry, lampRecord, spriteAt };
