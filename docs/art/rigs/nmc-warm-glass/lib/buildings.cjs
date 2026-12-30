'use strict';
/* buildings.cjs: every Nine Mile Creek building picture on main that has window glass, re-rendered through its own kit
   (unmodified, loaded into a vm context) so the warm-glass pass can find each pane from the light pass's own tags.
   Node 18+, built-ins only. Shared by bake.cjs, checks/check-kit.cjs and review/contact-sheet.cjs.

   Each building re-renders its DAY picture first and compares it, pixel for pixel, with the picture committed on main:
   the _glow overlay is only written when the re-render is byte-identical, so every overlay pixel sits on the day picture's
   own pixel. Then the same frame is relit under the night sky with every emitter on, and warmGlass.cjs paints the panes.

   Four routes, one per kit family:
     plant     nmc-fish-plant-kit (+ nmc-community-hall-kit): one picture at dir 4 (Buildings/NineMileCreek/<Name>_exterior)
     setPiece  nmc-set-pieces-kit: an 8-facing sheet cut by its contract (NineMileCreek/SetPieces/SetPiece_<key>)
     wharf     wharf-building-kit-v2: an 8-facing sheet cut by Buildings.json (Buildings/NineMileCreek/NmcWharf_<name>)
     shipyard  nmc-shipyard-kit: an 8-facing sheet cut by its contract (NineMileCreek/Yard/SetPiece_<key>). This kit's light
               has no emitters, so its panes are the pixels of its glass material ('sy.glass'), and
               the ones that face up (a roof light) are dim glass. */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const WG = require('../warmGlass.cjs'), { unpng } = require('./png.cjs');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const SPR = 'Assets/_Project/Art/Sprites';
const DAY_SKY = { time: 14, cloud: 0.1, wind: 0.3 }, NIGHT_SKY = { time: 22.5, cloud: 0.05 };
const SHOW_DIR = 4;
const ROOF_NZ = 0.5;   // shipyard route: a glass pixel whose normal points more up than this is a roof light (dim glass)
const lf = (f) => fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n');
const shaLf = (f) => crypto.createHash('sha256').update(lf(f), 'utf8').digest('hex');
const json = (rel) => JSON.parse(fs.readFileSync(path.join(ROOT, rel), 'utf8'));

const SP_TODAY = SPR + '/NineMileCreek/SetPieces/nmcSetPieces.today.json', SP_CONTRACT = SPR + '/NineMileCreek/SetPieces/nmcSetPieces.contract.json';
const SY_TODAY = SPR + '/NineMileCreek/Yard/nmcShipyard.today.json', SY_CONTRACT = SPR + '/NineMileCreek/Yard/nmcShipyard.contract.json';
const WH_RECORD = SPR + '/Buildings/NineMileCreek/Buildings.json';
const SCRIPTS = {
  plant: ['nmc-set-pieces-kit/lib/weatherSky.js', 'nmc-set-pieces-kit/lib/coastalPass.js', 'nmc-set-pieces-kit/nmcSetPieces.js', 'nmc-fish-plant-kit/nmcFishPlant.js', 'nmc-community-hall-kit/nmcCommunityHall.js'],
  setPiece: () => json(SP_TODAY).kit.scripts.map(s => 'nmc-set-pieces-kit/' + s.path),
  wharf: ['wharf-building-kit-v2/lib/weatherSky.js', 'wharf-building-kit-v2/lib/coastalPass.js', 'building-lifecycle-kit/buildingLifecycleRig.js', 'wharf-building-kit-v2/wharfBuildingRig2.geo.js', 'wharf-building-kit-v2/wharfBuildingRig2.js'],
  shipyard: () => json(SY_TODAY).kit.scripts.map(s => path.posix.normalize('nmc-shipyard-kit/' + s.path)),
};
const scriptsOf = (route) => typeof SCRIPTS[route] === 'function' ? SCRIPTS[route]() : SCRIPTS[route];
const CTX = {};
function context(route) {
  if (CTX[route]) return CTX[route];
  const ctx = vm.createContext({ console });
  for (const f of scriptsOf(route)) vm.runInContext(lf(path.join(RIGS, f)), ctx, { filename: path.basename(f) });
  if (route === 'plant') ctx.NmcCommunityHall.install(ctx.NmcFishPlant);
  return (CTX[route] = ctx);
}

/* the list: every NMC building picture on main whose model has window glass (the wharf buildings are all listed; one whose
   glass shows in no facing is reported and gets no overlay) */
function list() {
  const out = [
    { name: 'NmcFishPlant_exterior', route: 'plant', key: 'fishPlant', opts: { doors: 'closed' }, folder: SPR + '/Buildings/NineMileCreek', label: 'the fish plant', lights: 'work', era: 'mid' },
    { name: 'NmcCommunityHall_exterior', route: 'plant', key: 'communityHall', opts: { text: 'THE PARISH HALL' }, folder: SPR + '/Buildings/NineMileCreek', label: 'the community hall', era: 'rustic' },
  ];
  // era, from each building's own age and look: the office trailer is a 1960s-70s build, the fish market an old buyer on
  // the wharf; the patio restaurant (The Sandbar) is ruled contemporary, with its neon OPEN sign.
  // glowAs: the restaurant's sheet already has a lit-sign overlay on main, SetPiece_restaurant_glow.png (the OPEN sign, by
  // the set pieces kit), so its window overlay takes its own stem and never overwrites the sign's picture
  for (const [key, label, era, glowAs] of [['officeTrailer', 'the harbourmaster’s office trailer', 'mid'], ['restaurant', 'the restaurant', 'contemporary', 'SetPiece_restaurant_windows'], ['fishMarket', 'the fish market', 'rustic']])
    out.push(Object.assign({ name: 'SetPiece_' + key, route: 'setPiece', key, folder: SPR + '/NineMileCreek/SetPieces', label, era }, glowAs ? { glowAs } : {}));
  for (const r of json(WH_RECORD).buildings)
    out.push({ name: r.sheet.replace(/\.png$/, ''), route: 'wharf', key: r.key, record: r, folder: SPR + '/Buildings/NineMileCreek', label: r.key, era: 'rustic' });   // the old wharf sheds and buyers
  out.push({ name: 'SetPiece_shed', route: 'shipyard', key: 'shed', glass: 'sy.glass', folder: SPR + '/NineMileCreek/Yard', label: 'the shipyard’s boat shed', lights: 'work', era: 'mid' });   // a corrugated steel work shed
  return out;
}
const dayFile = (b) => path.join(ROOT, b.folder, b.name + '.png');
const glowName = (b) => (b.glowAs || b.name) + '_glow';
/* the overlay sprite of one day sprite: <day sprite>_glow, or with the stem swapped where the building has glowAs */
const glowSprite = (b, day) => (b.glowAs && day.startsWith(b.name) ? b.glowAs + day.slice(b.name.length) : day) + '_glow';
const glowFile = (b) => path.join(ROOT, b.folder, glowName(b) + '.png');
const lampsFile = (b) => path.join(ROOT, b.folder, b.name + '_lamps.json');

/* the cells of a building's picture: [{ cell, dir, x, y, cw, ch, cropX, cropY, pivotPx, variant }] in picture pixels */
function cellsOf(b, dayW, dayH) {
  if (b.route === 'plant') return [{ cell: 0, dir: SHOW_DIR, x: 0, y: 0, cw: dayW, ch: dayH, cropX: 0, cropY: 0, pivotPx: null, variant: -1 }];
  if (b.route === 'wharf') { const r = b.record, ccw = (r.convention || 'CounterClockwise') === 'CounterClockwise';
    return Array.from({ length: r.facings }, (_, k) => ({ cell: k, dir: ccw ? (r.facings - k) % r.facings * (8 / r.facings) : k * (8 / r.facings), x: (k % r.cols) * r.cellW, y: Math.floor(k / r.cols) * r.cellH,
      cw: r.cellW, ch: r.cellH, cropX: r.cropX, cropY: r.cropY, pivotPx: [r.pivotX, r.pivotY], variant: -1 })); }
  const C = json(b.route === 'setPiece' ? SP_CONTRACT : SY_CONTRACT), P = C.pieces.find(p => p.key === b.key);
  return P.frames.map(f => ({ cell: f.cell, dir: f.rigDir, x: (f.cell % P.cols) * P.cellW, y: Math.floor(f.cell / P.cols) * P.cellH, cw: P.cellW, ch: P.cellH,
    cropX: f.cropX, cropY: f.cropY, pivotPx: [f.pivotX, f.pivotY], nativeW: f.nativeW, nativeH: f.nativeH, variant: Math.floor(f.cell / C.facings) - 1 }));
}

/* one cell, natively. night = the kit's own lit picture under the night sky (lit 1; the fish plant's roof lights at its
   own half; the wharf rig's windows forced on, since its lamp rule darkens a shed nobody is in): the BEFORE of the review.
   dark = the same night with every emitter off (the base the overlay is shown on in the review; the game lights the lamps).
    { w, h, ox, oy, day, night, dark, glow } where (ox, oy) is where the native frame's (0, 0) lands in the cell's
   uncropped native canvas (the crop then cuts cropX, cropY from that canvas) */
function renderCell(b, c) {
  const ctx = context(b.route), WS = ctx.WeatherSky, DAY = WS.at(DAY_SKY), NIGHT = WS.at(NIGHT_SKY), CPL = ctx.CoastalPass && ctx.CoastalPass.light;
  if (b.route === 'plant') { const NF = ctx.NmcFishPlant, R = NF.render(b.key, c.dir, Object.assign({ sky: DAY, lit: 0 }, b.opts)), n = NF.relight(R.frame, NIGHT, { lit: 1 }), dark = NF.relight(R.frame, NIGHT, { lit: 0 });
    return { w: R.w, h: R.h, ox: 0, oy: 0, day: R.rgba, night: n, dark, originPx: [R.frame.C.ox, R.frame.C.oy], glow: WG.glowOf(b.name, { w: R.w, h: R.h, rgba: n, frame: R.frame }, { lights: b.lights, era: b.era }) }; }
  if (b.route === 'setPiece') { const T = json(SP_TODAY), P = T.pieces.find(p => p.key === b.key), V = c.variant >= 0 ? P.variants[c.variant] : P;
    const R = ctx.NmcSetPieces.render(b.key, c.dir, Object.assign({ sky: WS.at(T.bake.sky), lit: T.bake.lit, outline: T.bake.outline }, V.options)), n = ctx.NmcSetPieces.relight(R.frame, NIGHT, { lit: 1 }), dark = ctx.NmcSetPieces.relight(R.frame, NIGHT, { lit: 0 });
    return { w: R.w, h: R.h, ox: 0, oy: 0, day: R.rgba, night: n, dark, originPx: [R.frame.C.ox, R.frame.C.oy], glow: WG.glowOf(b.name, { w: R.w, h: R.h, rgba: n, frame: R.frame }, { lights: b.lights, era: b.era }) }; }
  if (b.route === 'wharf') { const WB = ctx.WharfBuilding2, opts = vm.runInContext(b.record.optionsJs, ctx), fr = WB.frame(c.dir, opts);
    const day = WB.relight(fr, CPL.skyOf(opts), { outline: !!opts.outline }), n = WB.relight(fr, NIGHT, { emit: () => 1, lights: [] }), dark = WB.relight(fr, NIGHT, { emit: () => 0, lights: [] });
    return { w: fr.W, h: fr.H, ox: fr.x0, oy: fr.y0, day, night: n, dark, originPx: [fr.C.ox, fr.C.oy], glow: WG.glowOf(b.name, { w: fr.W, h: fr.H, rgba: n, frame: fr }, { lights: b.lights, era: b.era }) }; }
  if (b.route === 'shipyard') { const T = json(SY_TODAY), W = ctx.WharfRig2, Y = ctx.NmcShipyard, p = Y.parts[b.key];
    // flat tones: main's shipyard rig now draws flat by default, but the yard sheets on main were baked before that ruling and
    // their record names no flat option; the re-render draws them as committed (bake.flat, else the old picture). The glass
    // and its frame do not depend on it (the cleanup never moves the silhouette), and the registration check below catches a
    // sheet re-baked flat without the record saying so.
    const flat = T.bake.flat != null ? !!T.bake.flat : false;
    const fr = W.frame(p.modelKey, { dir: c.dir, ppu: Y.PPU, season: 'summer', stage: 'weathered', tide: 0, flat }), day = W.view(fr, 'lit', WS.at(T.bake.sky), { outline: !!T.bake.outline, flat });
    const n = W.view(fr, 'lit', NIGHT, { flat }), MI = fr.mdl.MI, gi = Array.isArray(MI) ? MI.indexOf(b.glass) : MI[b.glass], N = fr.w * fr.h, mask = new Uint8Array(N), keys = new Int32Array(N).fill(-1);
    // glass the day picture shows (the frame holds parts the kit's view leaves out); glass facing up (a roof light) is dim glass
    for (let i = 0; i < N; i++) if (fr.gb.a[i] && day[i * 4 + 3] && fr.gb.mi[i] === gi) { mask[i] = fr.gb.nz[i] > ROOF_NZ ? 2 : 1; keys[i] = fr.gb.fid[i]; }
    const out = { w: fr.w, h: fr.h, ox: 0, oy: 0, day, night: n, dark: n, originPx: null, glow: WG.fromMask(b.name, fr.w, fr.h, mask, keys, { rgba: day }) }; W.clearCache(); return out; }
  throw new Error('unknown route ' + b.route);
}
/* copy a native cell's crop into a picture-sized buffer at the cell's place (the sheet slicers' BlitCropped, top-left rows) */
function blit(dst, W, H, c, src, sw, sh, ox, oy) {
  for (let y = 0; y < c.ch; y++) { const sy = c.cropY + y - oy; if (sy < 0 || sy >= sh) continue;
    for (let x = 0; x < c.cw; x++) { const sx = c.cropX + x - ox; if (sx < 0 || sx >= sw) continue; const s = (sy * sw + sx) * 4, d = ((c.y + y) * W + c.x + x) * 4;
      if (!src[s + 3]) continue; dst[d] = src[s]; dst[d + 1] = src[s + 1]; dst[d + 2] = src[s + 2]; dst[d + 3] = src[s + 3]; } }
}

/* the whole building: its committed day picture, the re-rendered day (checked), the night as the light pass draws it today
   (before), the same night unlit (dark), the _glow overlay (after), the panes and the lamps (picture px). o.only = 'show' renders only the show-face cell (dir 4), o.only = 'cell' only cell o.cell (the review). */
function make(b, o) {
  o = o || {}; const dayPic = unpng(fs.readFileSync(dayFile(b))), W = dayPic.w, H = dayPic.h, N = W * H;
  const reDay = new Uint8Array(N * 4), before = new Uint8Array(N * 4), dark = new Uint8Array(N * 4), glow = new Uint8Array(N * 4), cells = [];
  for (const c of cellsOf(b, W, H)) {
    if (o.only === 'show' && c.dir !== SHOW_DIR) continue; if (o.only === 'show' && cells.length) continue; if (o.only === 'cell' && c.cell !== o.cell) continue;
    const r = renderCell(b, c);
    if (b.route === 'plant') c.pivotPx = null;
    blit(reDay, W, H, c, r.day, r.w, r.h, r.ox, r.oy); blit(before, W, H, c, r.night, r.w, r.h, r.ox, r.oy); blit(dark, W, H, c, r.dark, r.w, r.h, r.ox, r.oy); blit(glow, W, H, c, r.glow.rgba, r.w, r.h, r.ox, r.oy);
    // what of the overlay landed inside the cell (a pane cut by the crop still counts)
    const seen = new Set(); for (let y = 0; y < c.ch; y++) for (let x = 0; x < c.cw; x++) { const sx = c.cropX + x - r.ox, sy = c.cropY + y - r.oy; if (sx < 0 || sy < 0 || sx >= r.w || sy >= r.h) continue; const l = r.glow.labels[sy * r.w + sx]; if (l >= 0) seen.add(l); }
    const panes = r.glow.panes.filter(p => seen.has(p.i)), wins = r.glow.windows.filter(v => v.panes.some(i => seen.has(i)));
    const off = [c.x - c.cropX + r.ox, c.y - c.cropY + r.oy], r1 = (v) => Math.round(v * 10) / 10;
    // the lamps of the cell's model (never painted): each one's centre projected into the picture, and whether it shows
    const lamps = (r.glow.lamps || []).map(L => ({ key: L.key, emitter: L.emitter, fitting: L.fitting, kind: L.kind, colour: L.colour, kindFrom: L.kindFrom, guessed: !!L.guessed, model: L.model, size: L.size, atPx: [r1(L.atPx[0] + off[0]), r1(L.atPx[1] + off[1])], visible: L.visible, px: L.px }));
    const strings = (r.glow.strings || []).map(S => ({ key: S.key, emitter: S.emitter, fitting: S.fitting, kind: S.kind, colours: S.colours, kindFrom: S.kindFrom, ends: S.ends, bulbs: S.bulbs, spacing: S.spacing, sag: S.sag, size: S.size,
      atPx: S.atPx.map(p => [r1(p[0] + off[0]), r1(p[1] + off[1])]), visible: S.visible, px: S.px }));
    cells.push(Object.assign({}, c, { nativeW: r.w, nativeH: r.h, panes, windows: wins, unframed: r.glow.unframed, lamps, strings, off, originPx: r.originPx ? [r1(r.originPx[0] + off[0]), r1(r.originPx[1] + off[1])] : null }));
  }
  // the registration check: the re-rendered day picture equals the committed one in every rendered cell
  let diff = 0; for (const c of cells) for (let y = 0; y < c.ch; y++) for (let x = 0; x < c.cw; x++) { const d = ((c.y + y) * W + c.x + x) * 4; for (let k = 0; k < 4; k++) if (reDay[d + k] !== dayPic.rgba[d + k]) { diff++; break; } }
  let lit = 0; for (let i = 3; i < glow.length; i += 4) if (glow[i]) lit++;
  return { b, w: W, h: H, day: dayPic.rgba, before, dark, glow, cells, dayMismatch: diff, litPixels: lit };
}
/* the scripts this kit loads, with their LF sha256 (for sources.json) */
function scriptPins() { const all = new Set(); for (const r of Object.keys(SCRIPTS)) for (const f of scriptsOf(r)) all.add(f);
  return [...all].sort().map(f => ({ path: 'docs/art/rigs/' + f, sha256Lf: shaLf(path.join(RIGS, f)) })); }
module.exports = { KIT, RIGS, ROOT, SPR, DAY_SKY, NIGHT_SKY, SHOW_DIR, list, cellsOf, make, dayFile, glowFile, lampsFile, glowName, glowSprite, scriptPins, shaLf, context, renderCell };
