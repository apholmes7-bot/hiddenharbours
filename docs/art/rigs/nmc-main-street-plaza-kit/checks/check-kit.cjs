'use strict';
/* check-kit.cjs: holds the main street and plaza bake to its sources.
     node docs/art/rigs/nmc-main-street-plaza-kit/checks/check-kit.cjs
   Node 18+, built-ins only. One PASS or FAIL line per check, then one RESULT line; exit 1 on any FAIL. It re-draws every day
   picture through the rigs and compares it with the committed PNG, so a source edit without a re-bake fails here. */
const fs = require('fs'), path = require('path');
const H = require('../lib/host.cjs'), P = require('../lib/plan.cjs'), D = require('../lib/draw.cjs');
let n = 0, bad = 0; const row = (ok, id, msg) => { n++; if (!ok) bad++; console.log((ok ? 'PASS' : 'FAIL') + '  ' + id + (msg && !ok ? '  ' + msg : '')); };
const DIR = path.join(H.ROOT, P.OUT_DIR), GP = path.join(H.KIT, 'gameplay'), src = JSON.parse(H.lf(path.join(H.KIT, 'sources.json')));
/* the retired outline's colours: the house keyline and the light pass's own KEYLINE */
const OUTLINE = [[0x1a, 0x1c, 0x22], [0x10, 0x1d, 0x21]];
const ctx = H.load(), pl = P.plan(ctx), NS = ctx.NmcStores, SP = ctx.NmcSetPieces;

{ const off = src.scripts.filter(s => H.shaText(path.join(H.ROOT, s.path)) !== s.sha256Lf).map(s => s.path); row(!off.length && src.scripts.length === H.FILES.length, 'sources: every script the bake loads is the one pinned', off.join(', '));
  const offR = src.records.filter(s => H.shaText(path.join(H.ROOT, s.path)) !== s.sha256Lf).map(s => s.path); row(!offR.length && src.records.length === 2, 'sources: both scene records are the ones pinned', offR.join(', ')); }
row(NS.S === 32 && SP.PPU === 32, 'one texel size: every rig draws at 32 px to the metre');
{ const pail = H.FILES.filter(f => /nmc-main-street-plaza-kit/.test(f) && /pail/i.test(H.lf(path.join(H.RIGS, f)))); row(!pail.length, 'words: no "pail" in this kit’s sources (the word is bucket)', pail.join(', ')); }

for (const sc of pl.scenes) { const today = JSON.parse(H.lf(path.join(DIR, sc.key + '.today.json'))), ids = sc.record.pieces.map(p => p.id);
  row(today.scene === sc.id && JSON.stringify(today.rows.map(r => r.id)) === JSON.stringify(ids), sc.id + ': the manifest holds every piece of the record once, by its id, in the record’s order (' + ids.length + ')');
  row(new Set(ids).size === ids.length, sc.id + ': no id twice');
  const lost = sc.rows.filter(r => r.route.route === 'missing').map(r => r.piece.id); row(!lost.length, sc.id + ': no piece without a source', lost.join(', '));
  const wrong = today.rows.filter((r, i) => (r.sprite || null) !== (sc.rows[i].variant || null) || (r.sprite && !fs.existsSync(path.join(DIR, r.sprite + '.png')))).map(r => r.id); row(!wrong.length, sc.id + ': every drawn row names a picture that exists', wrong.join(', '));
  row(sc.record.placed === false && today.placedInRecord === false, sc.id + ': the record still says Placed 0 (placing is the editor step)'); }

const names = [...pl.variants.keys()], files = fs.readdirSync(DIR).filter(f => f.endsWith('.png'));
{ const want = new Set(Object.keys(src.pictures)), stale = files.filter(f => !want.has(f)), gone = [...want].filter(f => !files.includes(f)); row(!stale.length && !gone.length, 'pictures: the folder holds exactly the pinned ' + want.size, 'stale ' + stale.join(' ') + ' missing ' + gone.join(' ')); }
const fail = { redraw: [], pin: [], alpha: [], outline: [], bounds: [], side: [], meta: [], night: [], lfs: [], dots: [], glass: [], lamps: [], trim: [], glow: [] };
const GLASS = Object.values(D.GLASS);
for (const v of pl.variants.values()) { const f = path.join(DIR, v.name + '.png'); if (!fs.existsSync(f)) { fail.pin.push(v.name); continue; }
  const raw = fs.readFileSync(f); if (raw.subarray(0, 7).toString('latin1') === 'version') { fail.lfs.push(v.name); continue; }
  const im = H.unpng(raw), live = D.render(ctx, v), s = D.sha(im.rgba);
  if (s !== src.pictures[v.name + '.png']) fail.pin.push(v.name); if (D.sha(live.rgba) !== s || live.w !== im.w || live.h !== im.h) fail.redraw.push(v.name);
  const k = D.ink(im); if (k.part) fail.alpha.push(v.name);
  let hit = 0; D.edgePixels(im, (r, g, b) => { for (const o of OUTLINE) if (r === o[0] && g === o[1] && b === o[2]) hit++; }); if (hit) fail.outline.push(v.name + ' x' + hit);
  const sidePath = path.join(GP, v.name + '.gameplay.json'), side = fs.existsSync(sidePath) ? JSON.parse(H.lf(sidePath)) : null;
  if (!side || side.sprite.w !== im.w || side.sprite.h !== im.h || side.sprite.pivotPx[0] !== live.px || side.sprite.pivotPx[1] !== live.py || JSON.stringify(side.rows) !== JSON.stringify(v.users)) fail.side.push(v.name);
  if (!k.n || live.px < 0 || live.px > im.w || live.py < 0 || live.py > im.h || k.x0 < 0 || k.y1 >= im.h) fail.bounds.push(v.name);
  const meta = fs.existsSync(f + '.meta') ? H.lf(f + '.meta') : '';
  if (!new RegExp('name: ' + v.name + '\\n      rect:\\n        serializedVersion: 2\\n        x: 0\\n        y: 0\\n        width: ' + im.w + '\\n        height: ' + im.h + '\\n').test(meta) || !/spritePixelsToUnits: 32\n/.test(meta) || !/filterMode: 0\n/.test(meta)) fail.meta.push(v.name);
  if (live.dotsLeft) fail.dots.push(v.name + ' x' + live.dotsLeft);
  if (live.trimTones > 1) fail.trim.push(v.name + ' x' + live.trimTones);
  const nf = path.join(DIR, v.name + '_night.png'), wins = side ? side.windows : 0;
  if (!wins) { if (fs.existsSync(nf)) fail.night.push(v.name + ' (no window, yet a night picture)'); }
  else if (!fs.existsSync(nf)) fail.night.push(v.name);
  else { const ni = H.unpng(fs.readFileSync(nf)), ns = D.sha(ni.rgba), nl = D.render(ctx, v, { night: true });
    if (ni.w !== im.w || ni.h !== im.h || ns !== src.pictures[v.name + '_night.png'] || D.sha(nl.rgba) !== ns) fail.night.push(v.name);
    let other = 0, lit = 0; for (let q = 0; q < ni.rgba.length; q += 4) { if (!ni.rgba[q + 3]) continue; lit++; if (ni.rgba[q + 3] !== 255 || !GLASS.some(c => c[0] === ni.rgba[q] && c[1] === ni.rgba[q + 1] && c[2] === ni.rgba[q + 2])) other++; }
    if (other || !lit) fail.glass.push(v.name + ' x' + other); }
  if (side && (D.model(ctx, v).lamps.length !== (side.lights || []).length || (side.lights || []).some(l => !l.type || !/^#[0-9a-f]{6}$/.test(l.colour)))) fail.lamps.push(v.name);
  { const gl = D.render(ctx, v, { glow: true }), gf = path.join(DIR, v.name + '_glow.png'), want = gl.signs.length > 0;
    if (want !== fs.existsSync(gf)) fail.glow.push(v.name + (want ? ' (no glow picture)' : ' (a glow picture, no lit sign)'));
    else if (want) { const gi = H.unpng(fs.readFileSync(gf)), cols = new Set(gl.signs.flatMap(sg => sg.colours)); let other = 0;
      for (let q = 0; q < gi.rgba.length; q += 4) { if (!gi.rgba[q + 3]) continue; const hx = '#' + [gi.rgba[q], gi.rgba[q + 1], gi.rgba[q + 2]].map(n => n.toString(16).padStart(2, '0')).join(''); if (gi.rgba[q + 3] !== 255 || !cols.has(hx)) other++; }
      if (gi.w !== im.w || gi.h !== im.h || D.sha(gi.rgba) !== D.sha(gl.rgba) || D.sha(gi.rgba) !== src.pictures[v.name + '_glow.png'] || other) fail.glow.push(v.name);
      const sd = side && side.signs || []; if (sd.length !== gl.signs.length || sd.some(sg => !sg.id || sg.glowSprite !== v.name + '_glow' || !sg.kind || !sg.colours.length || !sg.castLight || !sg.castLight.radiusMetres || !sg.on)) fail.glow.push(v.name + ' (sign data)'); } } }
row(!fail.lfs.length, 'pictures: real PNG bytes, not LFS pointers (' + names.length + ' variants)', fail.lfs.join(' '));
row(!fail.pin.length, 'pictures: each committed PNG holds the pinned pixels', fail.pin.join(' '));
row(!fail.redraw.length, 'pictures: each day picture is what the rigs draw today', fail.redraw.join(' '));
row(!fail.alpha.length, 'pictures: every pixel is clear or solid (no soft edge)', fail.alpha.join(' '));
row(!fail.outline.length, 'pictures: no silhouette pixel in the retired outline colours #1a1c22 / #101d21', fail.outline.join(' '));
row(!fail.bounds.length, 'pictures: each has ink and its pivot inside it', fail.bounds.join(' '));
row(!fail.side.length, 'sidecars: one per variant, agreeing with its picture and its rows', fail.side.join(' '));
row(!fail.meta.length, 'metas: one sprite the picture’s size, 32 px to the unit, point filter', fail.meta.join(' '));
row(!fail.dots.length, 'flat tones: no dot (a pixel with none of its own colour beside it) outside lettering', fail.dots.join(' '));
row(!fail.trim.length, 'flat tones: every coping, sill, awning and plain band holds one tone per face', fail.trim.join(' '));
row(!fail.night.length, 'night: every piece with windows has a night picture of the day picture’s size, as drawn today; no other piece has one', fail.night.join(' '));
row(!fail.glass.length, 'night: a night picture holds warm glass in its flat steps and nothing else (no lamp, no sign light, no pool)', fail.glass.join(' '));
row(!fail.lamps.length, 'lamps: every lamp of a model is listed in its sidecar with its type and a colour, for the game to light', fail.lamps.join(' '));
{ const bulbs = [], kinds = new Map(); for (const v of pl.variants.values()) { const C = D.model(ctx, v); if (C.out.some(f => f.tag && /\.bulb$/.test(f.tag))) bulbs.push(v.name);
    const side = JSON.parse(H.lf(path.join(GP, v.name + '.gameplay.json'))); if ((C.strings || []).length !== (side.strings || []).length || (side.strings || []).some(q => q.bulbs < 2 || !q.colours.length)) bulbs.push(v.name + ' (string data)');
    for (const sg of side.signs || []) { if (sg.kind === 'lit screen') continue; const k = sg.kind + '|' + sg.colours.join(','), who = v.piece + (v.piece === 'msBlock' ? ':' + v.name : ''); if (kinds.has(k) && kinds.get(k) !== who) bulbs.push(v.name + ' shares a sign design with ' + kinds.get(k)); kinds.set(k, who); } }
  { const era = []; for (const v of pl.variants.values()) { const side = JSON.parse(H.lf(path.join(GP, v.name + '.gameplay.json'))); if (!['rustic', 'mid', 'contemporary'].includes(side.era) || side.era !== D.eraOf(v)) era.push(v.name + ' (no era)');
      if (side.era === 'rustic' && ((side.signs || []).length || side.sprite.glow || (side.lights || []).some(l => !/^(incandescent|high-pressure sodium)$/.test(l.type)))) era.push(v.name); }
    row(!era.length, 'era: every sidecar records one; a rustic building has no glow picture and only incandescent or sodium lamps', era.join(' ')); }
  row(!bulbs.length, 'string lights: no bulb is painted, each string is in its sidecar; no two businesses share a lit sign’s design and colours', bulbs.join(' ')); }
row(!fail.glow.length, 'lit signs: each has a glow picture of the day picture’s size in its own flat colours and nothing else, and its data in the sidecar; no other piece has one', fail.glow.join(' '));
{ const LR = ctx.NmcLookRules, grown = []; for (const ch of 'ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789') for (const s of [2, 3, 5]) { const g = LR.glyph(ch, s), f = NS.FONT[ch]; let same = !!f;
    for (let r = 0; same && r < 7 * s; r++) for (let c = 0; c < 5 * s; c++) if (g[r][c] !== ((f[Math.floor(r / s)] >> (4 - Math.floor(c / s))) & 1)) { same = false; break; } if (same) grown.push(ch + '@' + s); }
  row(!grown.length && NS.lib.letters === LR.letters && NS.lib.textTex === LR.textTex, 'lettering: every large letter is drawn at its size, one art pixel per pixel, never the small font grown', grown.join(' '));
  const big = []; for (const v of pl.variants.values()) { if (v.piece !== 'grocery' && v.piece !== 'lumber') continue; const C = D.model(ctx, v), tall = C.out.filter(f => f.tag === 'show.sign').some(f => { const xs = f.v.map(p => p[0]), zs = f.v.map(p => p[2]); return Math.max(...zs) - Math.min(...zs) > 1.5 / (32 * NS.lib.CE40) && Math.max(...xs) - Math.min(...xs) > 0; }); if (tall) big.push(v.name); }
  row(!big.length, 'lettering: the two stores’ words are rebuilt from one-pixel rows (no grown letter box left)', big.join(' ')); }
{ const V = JSON.parse(H.lf(path.join(H.KIT, 'vehicles.json'))).vehicles, rows = pl.scenes.flatMap(sc => sc.rows.filter(r => r.variant && (r.piece.piece === 'msCar' || r.piece.piece === 'forklift')).map(r => r.piece)), bad = [];
  for (const p of rows) { const e = V.find(q => q.id === p.id); if (!e || !(e.lengthM > 0 && e.widthM > 0 && e.heightM > 0 && e.wheelbaseM > 0 && e.wheelDiameterM > 0) || !e.bodyStyle || !e.modelEra || !e.paint.length || !e.paint.every(c => /^#[0-9a-f]{6}$/.test(c.body)) || e.parked.at[0] !== p.at[0] || e.parked.at[1] !== p.at[1] || e.parked.dir !== p.dir) bad.push(p.id); }
  const flagged = [...pl.variants.values()].filter(v => (v.piece === 'msCar' || v.piece === 'forklift') && !JSON.parse(H.lf(path.join(GP, v.name + '.gameplay.json'))).referenceOnly).map(v => v.name);
  row(V.length === rows.length && !bad.length && !flagged.length, 'vehicles: every car and the forklift has its size, paint and parked place in vehicles.json, and its picture is marked reference only (' + rows.length + ')', bad.concat(flagged).join(' ')); }
{ const dup = pl.scenes.flatMap(sc => sc.rows.filter(r => P.family(r.piece.kit) === 'NmcSetPieces' && r.variant).map(r => r.piece.id)); row(!dup.length, 'shared set pieces: none is baked a second time here', dup.join(' ')); }
{ const stale = fs.readdirSync(GP).filter(f => !pl.variants.has(f.replace('.gameplay.json', ''))); row(!stale.length, 'sidecars: none without a variant', stale.join(' ')); }

// ---- the shop fronts: a door, a sign under goosenecks, windows that light
{ const noDoor = [], noLamp = [], noWin = [];
  for (const v of pl.variants.values()) { if (v.piece !== 'msBlock') continue; const C = D.model(ctx, v), shops = ['bays', 'chamBays', 'chamWBays', 'east', 'west'].flatMap(k => v.opts[k] || []).filter(b => b && b.s).length;
    const doors = C.st.filter(s => s.verb === 'enter').length, goose = C.out.filter(f => f.tag === 'shop.goose').length, wins = new Set(C.out.map(f => f.em).filter(e => e && /^win:/.test(e))).size;
    if (doors < shops || (!shops && !C.out.some(f => f.tag === 'door.flats' || f.tag === 'shop.door'))) noDoor.push(v.name); if ((shops && goose < shops * 2) || (v.opts.frieze && C.out.filter(f => f.tag === 'sign.goose').length < 2)) noLamp.push(v.name); if (!wins) noWin.push(v.name); }
  row(!noDoor.length, 'shop fronts: every shop bay has its door (an enter station), every block a door', noDoor.join(' ')); row(!noLamp.length, 'shop fronts: two goosenecks over every shop sign and every frieze board', noLamp.join(' ')); row(!noWin.length, 'blocks: every one has windows that light at night', noWin.join(' '));
  for (const k of ['grocery', 'lumber']) { const v = [...pl.variants.values()].find(q => q.piece === k), C = v && D.model(ctx, v); row(!!C && C.out.some(f => f.tag === 'sign.goose') && C.st.some(s => s.verb === 'enter'), 'the ' + k + ': a door and goosenecks over its sign'); } }
console.log('RESULT ' + (bad ? 'FAIL' : 'PASS') + '  ' + (n - bad) + '/' + n);
process.exit(bad ? 1 : 0);
