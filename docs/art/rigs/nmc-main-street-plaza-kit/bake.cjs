'use strict';
/* bake.cjs: the sprites of Nine Mile Creek's main street and plaza, from the two scenes' own records.
     node docs/art/rigs/nmc-main-street-plaza-kit/bake.cjs [outDir]
   Node 18+, built-ins only. No Unity, no browser. For every piece of keyscene.nmc_main_street and keyscene.nmc_plaza that
   this kit draws it writes, into Assets/_Project/Art/Sprites/NineMileCreek/Town/ (or outDir, then without metas):
     <variant>.png          the piece by day, under the sky every Nine Mile Creek sheet uses; its pivot is its ground point
     <variant>_night.png    warm window glass in flat steps and nothing else, for a piece with windows; same size and pivot
     <variant>_glow.png     a lit sign's glowing letters, tubes and screens in flat bright colour, nothing else; same size and pivot
     nmcMainStreet.today.json, nmcPlaza.today.json   each scene's rows: the sprite, the place, the facing, the blocks
   and, beside this file, gameplay/<variant>.gameplay.json (collider, foot, sort, walk, doors, lights) and sources.json
   (every source's sha256 at LF, every picture's sha256). A variant is a kind, its options and its facing: rows that share
   all three share a sprite. A .meta is written once and afterwards only its rect and pivot change. */
const fs = require('fs'), path = require('path');
const H = require('./lib/host.cjs'), P = require('./lib/plan.cjs'), D = require('./lib/draw.cjs'), M = require('./lib/meta.cjs');
const OUT = path.resolve(process.argv[2] || path.join(H.ROOT, P.OUT_DIR)), METAS = !process.argv[2], GP = path.join(H.KIT, 'gameplay');
const json = (o) => JSON.stringify(o, null, 1) + '\n';
function writeSprite(name, im) { const file = path.join(OUT, name + '.png'); fs.writeFileSync(file, H.png(im.w, im.h, im.rgba));
  if (METAS) fs.writeFileSync(file + '.meta', M.spriteMeta(M.readOr(file + '.meta'), name, im.w, im.h, im.px / im.w, (im.h - im.py) / im.h)); return D.sha(im.rgba); }
const SPECS = JSON.parse(H.lf(path.join(H.KIT, 'vehicle-specs.json'))), VEHICLE = (piece) => piece === 'msCar' || piece === 'forklift';
/* one entry per vehicle row: its size, paint and where it is parked, for the mesh builder */
function vehicles(ctx, pl) { const RAMP = ctx.NmcStores.RAMP, hexOf = (m) => ({ ramp: m, body: RAMP[m][3], shade: RAMP[m][1] }), out = [];
  for (const sc of pl.scenes) for (const { piece: p, variant } of sc.rows) { if (!VEHICLE(p.piece) || !variant) continue; const o = P.rigOptions(p), D0 = SPECS.defaults;
    const spec = p.piece === 'msCar' ? SPECS.msCar[o.body || D0.msCarBody] : SPECS.forklift, paint = p.piece === 'msCar' ? [hexOf(o.paint || D0.msCarPaint), hexOf(D0.trimPaint)] : [hexOf(spec.paint), hexOf(spec.secondPaint)];
    const e = Object.assign({ id: p.id, scene: sc.id, kind: p.piece === 'msCar' ? 'car' : 'forklift' }, spec, { paint, parked: { at: p.at, z: p.z, dir: p.dir, facingDegrees: (p.dir - 4) * 45, standsOn: p.standsOn }, referencePicture: variant + '.png' }); delete e.secondPaint; if (p.piece !== 'msCar') e.paint = paint; out.push(e); }
  return out; }
function main() { fs.mkdirSync(OUT, { recursive: true }); fs.mkdirSync(GP, { recursive: true });
  const ctx = H.load(), pl = P.plan(ctx), t0 = Date.now(), pictures = {}, sides = {};
  for (const v of pl.variants.values()) { const im = D.render(ctx, v), f = D.facts(ctx, v, im), k = D.ink(im);
    const side = { schema: 'hidden-harbours/nmc-town-piece@1', key: v.name, piece: v.piece, source: v.source, scenes: [...v.scenes].sort(), rows: v.users, dir: v.dir, options: v.opts,
      bakeSky: P.DAY, ppu: 32, sprite: { file: v.name + '.png', w: im.w, h: im.h, pivotPx: [im.px, im.py], pivotUnity: [D.r3(im.px / im.w), D.r3((im.h - im.py) / im.h)], inkPx: [k.x0, k.y0, k.x1, k.y1] },
      units: 'metres from the pivot: +x east, +y north, as the row faces the piece (dir ' + v.dir + ')', foot: [0, 0] };
    pictures[v.name + '.png'] = writeSprite(v.name, im);
    if (f.windows > 0) { const n = D.render(ctx, v, { night: true }); if (n.w !== im.w || n.h !== im.h || n.px !== im.px || n.py !== im.py) throw new Error(v.name + ': the night picture is not the day picture’s size');
      pictures[v.name + '_night.png'] = writeSprite(v.name + '_night', n); side.sprite.night = v.name + '_night.png'; side.sprite.nightPanes = n.panes; }
    side.dotsFlattened = im.dots; if (VEHICLE(v.piece)) side.referenceOnly = 'a vehicle: built as a driveable mesh, this picture does not ship (see vehicles.json)';
    { const g = D.render(ctx, v, { glow: true }); if (g.signs.length) { pictures[v.name + '_glow.png'] = writeSprite(v.name + '_glow', g); side.sprite.glow = v.name + '_glow.png';
        side.signs = g.signs.map(sg => ({ id: sg.id, glowSprite: v.name + '_glow', kind: sg.kind, part: sg.part, emitter: sg.emitter, colours: sg.colours, rectPx: sg.rectPx, castLight: sg.castLight, on: sg.on })); } }
    Object.assign(side, f); fs.writeFileSync(path.join(GP, v.name + '.gameplay.json'), json(side)); sides[v.name] = side;
    console.log('WROTE ' + v.name + ' ' + im.w + 'x' + im.h + (f.windows > 0 ? ' +night' : '')); }
  for (const sc of pl.scenes) { const rows = sc.rows.map(({ piece: p, route: r, variant }) => { const row = { id: p.id, kind: p.kind, kit: p.kit, piece: p.piece, at: p.at, z: p.z, dir: p.dir, standsOn: p.standsOn, recordSortY: p.sortY };
      if (!variant) return Object.assign(row, { sprite: null, drawnBy: r.why }); const s = sides[variant];
      return Object.assign(row, { sprite: variant, night: s.sprite.night ? variant + '_night' : null, glow: s.sprite.glow ? variant + '_glow' : null, referenceOnly: VEHICLE(p.piece) || undefined, sortY: s.sort ? D.r3(p.at[1] + s.sort.southEdgeMetres) : p.sortY, colliders: s.colliders || [], walk: s.walk }); });
    const today = { schema: 'hidden-harbours/nmc-town-today@1', scene: sc.id, record: sc.asset, recordSha256Lf: H.shaText(path.join(H.ROOT, sc.asset)), placedInRecord: sc.record.placed, spriteFolder: P.OUT_DIR, ppu: 32,
      note: 'One row per piece of the record, in its order. sprite is the picture under spriteFolder (pivot = the piece’s ground point, so the place is the position); null where another route draws the piece.', rows };
    const f = path.join(OUT, sc.key + '.today.json'); fs.writeFileSync(f, json(today)); if (METAS) fs.writeFileSync(f + '.meta', M.textMeta(M.readOr(f + '.meta'))); }
  if (METAS) fs.writeFileSync(path.join(H.KIT, 'vehicles.json'), json({ schema: 'hidden-harbours/nmc-town-vehicles@1', note: SPECS.note + ' dir is the record’s facing (4 = the model’s own, nose south); facingDegrees is its turn from that. paint: the body colour first, then the trim.', vehicles: vehicles(ctx, pl) }));
  if (METAS) { const keep = new Set(Object.keys(pictures)); for (const f of fs.readdirSync(OUT)) if (f.endsWith('.png') && !keep.has(f)) { fs.unlinkSync(path.join(OUT, f)); if (fs.existsSync(path.join(OUT, f + '.meta'))) fs.unlinkSync(path.join(OUT, f + '.meta')); console.log('REMOVED ' + f + ' (no row draws it now)'); }
    for (const f of fs.readdirSync(GP)) if (!sides[f.replace('.gameplay.json', '')]) { fs.unlinkSync(path.join(GP, f)); console.log('REMOVED gameplay/' + f); }
    fs.writeFileSync(path.join(H.KIT, 'sources.json'), json({ schema: 'hidden-harbours/nmc-town-sources@1', note: 'Every file the bake loads, at LF, and every picture it wrote (sha256 of the RGBA pixels). checks/check-kit.cjs holds the bake to these.',
      scripts: H.FILES.map(f => ({ path: 'docs/art/rigs/' + f, sha256Lf: H.shaText(path.join(H.RIGS, f)) })), records: pl.scenes.map(s => ({ scene: s.id, path: s.asset, sha256Lf: H.shaText(path.join(H.ROOT, s.asset)) })), pictures })); }
  console.log('DONE ' + pl.variants.size + ' variants, ' + Object.keys(pictures).length + ' pictures in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s' + (METAS ? '' : ' (a scratch out dir: no metas, no sources.json)')); }
if (require.main === module) main();
