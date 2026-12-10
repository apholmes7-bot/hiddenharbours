'use strict';
/* bake.cjs: the Nine Mile Creek wholesalers, the three houses for sale, and the shop goods and props that go with them.
     node docs/art/rigs/nmc-wholesale-homes-kit/bake.cjs            -> the source sprites, in sprites/ beside this file
     node docs/art/rigs/nmc-wholesale-homes-kit/bake.cjs <outDir>   -> the same, into a scratch folder
     node docs/art/rigs/nmc-wholesale-homes-kit/bake.cjs --assets   -> the import: into the Assets folders IMPORT-LIST.md
                                                                      names, a .meta beside each (written once, GUIDs kept)
   Node 18+, built-ins only. No Unity, no browser. Everything is drawn through the fish plant kit's own rasteriser and
   light, exactly as nmc-buildings-bake does the fish plant and the community hall, under the bake sky every Nine Mile
   Creek sheet uses (WeatherSky.at({ time: 14, cloud: 0.1, wind: 0.3 })). Colour comes only from the kits' six-step
   ramps: flat stepped tones, no dither, no keyline, one pixel size.

   Per building:
     <Name>_exterior.png    the building, roof on, its wall sign lettered (the shell's sprite)
     <Name>_night.png       the night overlay: same size and pivot as the exterior, holding only the pixels the lamps
                            and the lit windows change, as they look lit (StoreFrontPiece.NightSprite's convention:
                            drawn over the building above the night's darkness)
     <Name>_nightLamps.png  (the wholesalers only) the same with the windows dark: the sign and its lamps, shop shut
     <Name>_cutaway.png     roof lifted, walls cut at 1.1 m, rooms furnished (the walk-in sprite)
     <Name>.json            the sidecar (schema nmc-building-art@1, as the hall's and the plant's, plus rooms and words)
   Per prop: <Name>.png and a line in props.json. Shop goods are lit as they stand, indoors (CoastalPass's o.indoor:
   the sky's fill, no sun through a roof), which keeps small things free of ragged sun-shadow specks. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const HERE = __dirname, RIGS = path.resolve(HERE, '..'), ROOT = path.resolve(RIGS, '../../..');
const { png, spriteMeta, textMeta, readOr } = require(path.join(RIGS, 'nmc-buildings-bake/bake.cjs'));
const ARGS = process.argv.slice(2), ASSETS = ARGS.includes('--assets'), OUTARG = ARGS.find(a => !a.startsWith('--'));
const SRC = path.join(HERE, 'sprites');
const DEST = {   // where --assets writes each group (IMPORT-LIST.md)
  building: path.join(ROOT, 'Assets/_Project/Art/Sprites/Buildings/NineMileCreek'),
  goods: path.join(ROOT, 'Assets/_Project/Art/Sprites/Buildings/Shops/ShelfGoods'),
  fixture: path.join(ROOT, 'Assets/_Project/Art/Sprites/Buildings/Shops/Fixtures'),
  prop: path.join(ROOT, 'Assets/_Project/Art/Sprites/Buildings/NineMileCreek'),
};

function load() {
  const ctx = vm.createContext({ console });
  for (const f of ['nmc-set-pieces-kit/lib/weatherSky.js', 'nmc-set-pieces-kit/lib/coastalPass.js', 'nmc-set-pieces-kit/nmcSetPieces.js',
    'nmc-fish-plant-kit/nmcFishPlant.js', 'nmc-wholesale-homes-kit/lib/kitBase.js', 'nmc-wholesale-homes-kit/nmcWholesalers.js',
    'nmc-wholesale-homes-kit/nmcShopGoods.js', 'nmc-wholesale-homes-kit/nmcSaleHouses.js'])
    vm.runInContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), ctx, { filename: path.basename(f) });
  const NF = ctx.NmcFishPlant; ctx.NmcWholesalers.install(NF); ctx.NmcShopGoods.install(NF); ctx.NmcSaleHouses.install(NF);
  return ctx;
}

// ---- the 5 x 7 capitals the town's other signs use (plaza-stores/nmcStores.js FONT, the same rows)
const FONT = {}; [['A', '01110 10001 10001 11111 10001 10001 10001'], ['B', '11110 10001 10001 11110 10001 10001 11110'], ['C', '01110 10001 10000 10000 10000 10001 01110'],
  ['D', '11110 10001 10001 10001 10001 10001 11110'], ['E', '11111 10000 10000 11110 10000 10000 11111'], ['F', '11111 10000 10000 11110 10000 10000 10000'],
  ['G', '01110 10001 10000 10111 10001 10001 01111'], ['H', '10001 10001 10001 11111 10001 10001 10001'], ['I', '01110 00100 00100 00100 00100 00100 01110'],
  ['J', '00111 00010 00010 00010 00010 10010 01100'], ['K', '10001 10010 10100 11000 10100 10010 10001'], ['L', '10000 10000 10000 10000 10000 10000 11111'],
  ['M', '10001 11011 10101 10101 10001 10001 10001'], ['N', '10001 11001 10101 10011 10001 10001 10001'], ['O', '01110 10001 10001 10001 10001 10001 01110'],
  ['P', '11110 10001 10001 11110 10000 10000 10000'], ['Q', '01110 10001 10001 10001 10101 10010 01101'], ['R', '11110 10001 10001 11110 10100 10010 10001'],
  ['S', '01111 10000 10000 01110 00001 00001 11110'], ['T', '11111 00100 00100 00100 00100 00100 00100'], ['U', '10001 10001 10001 10001 10001 10001 01110'],
  ['V', '10001 10001 10001 10001 10001 01010 00100'], ['W', '10001 10001 10001 10101 10101 10101 01010'], ['X', '10001 10001 01010 00100 01010 10001 10001'],
  ['Y', '10001 10001 01010 00100 00100 00100 00100'], ['Z', '11111 00001 00010 00100 01000 10000 11111'], ['&', '01100 10010 10100 01000 10101 10010 01101'],
  ["'", '01100 00100 01000 00000 00000 00000 00000'], ['.', '00000 00000 00000 00000 00000 01100 01100'], ['-', '00000 00000 00000 11111 00000 00000 00000'],
  [' ', '00000 00000 00000 00000 00000 00000 00000']].forEach(([c, r]) => { FONT[c] = r.split(' ').map(x => parseInt(x, 2)); });

// the commonest colour among the pixels whose tag starts with one of the prefixes (a colour the render already made)
function inkOf(fr, rgba, prefixes) {
  const T = fr.mdl.TAGS, gb = fr.gb, n = new Map();
  for (let i = 0; i < fr.W * fr.H; i++) { if (!gb.a[i]) continue; const t = T[gb.tg[i]] || ''; if (!prefixes.some(p => t.startsWith(p))) continue;
    const k = (rgba[i * 4] << 16) | (rgba[i * 4 + 1] << 8) | rgba[i * 4 + 2]; n.set(k, (n.get(k) || 0) + 1); }
  let best = 0, bk = 0; for (const [k, c] of n) if (c > best) { best = c; bk = k; } return [(bk >> 16) & 255, (bk >> 8) & 255, bk & 255];
}
// letter a board: 1-px capitals, centred on the pixels tagged with the word's id, painted only on those pixels
function letter(fr, rgba, word, ink) {
  const T = fr.mdl.TAGS, gb = fr.gb, W = fr.W; let x0 = 1e9, x1 = -1, y0 = 1e9, y1 = -1; const on = new Uint8Array(W * fr.H);
  for (let i = 0; i < W * fr.H; i++) if (gb.a[i] && T[gb.tg[i]] === word.id) { on[i] = 1; const x = i % W, y = (i / W) | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  if (x1 < 0) throw new Error('no board pixels for ' + word.id);
  const text = String(word.text || '').toUpperCase(), bw = x1 - x0 + 1, bh = y1 - y0 + 1;
  let lines = [text]; if (word.lines === 2 || text.length * 6 - 1 > bw - 4) { const sp = text.split(' '), half = Math.ceil(sp.length / 2); lines = [sp.slice(0, half).join(' '), sp.slice(half).join(' ')]; }
  const th = lines.length * 7 + (lines.length - 1) * 2; if (th > bh) throw new Error(word.id + ': the board is ' + bh + ' px tall, the words need ' + th);
  let painted = 0;
  lines.forEach((ln, li) => { const tw = ln.length * 6 - 1, sx = x0 + Math.floor((bw - tw) / 2), sy = y0 + Math.floor((bh - th) / 2) + li * 9;
    if (tw > bw) throw new Error(word.id + ': "' + ln + '" is ' + tw + ' px, the board ' + bw);
    for (let k = 0; k < ln.length; k++) { const g = FONT[ln[k]]; if (!g) throw new Error('no glyph ' + ln[k]);
      for (let r = 0; r < 7; r++) for (let c = 0; c < 5; c++) if ((g[r] >> (4 - c)) & 1) { const x = sx + k * 6 + c, y = sy + r, i = y * W + x; if (!on[i]) continue;
        rgba[i * 4] = ink[0]; rgba[i * 4 + 1] = ink[1]; rgba[i * 4 + 2] = ink[2]; rgba[i * 4 + 3] = 255; painted++; } } });
  return { id: word.id, text, lines, boardPx: [x0, y0, x1, y1], painted, ink: '#' + ink.map(v => v.toString(16).padStart(2, '0')).join('') };
}

// ---- the frame at a finer occlusion and sun map than the kit's default (aoRes 12, sunRes 24 cells a metre): the
// model is the kit's own, only its shadow lookups are sampled finer, which takes the ragged specks off eaves, small
// props and cast shadows (at 12 and 24 a gutter's occlusion breaks the roof above it into a dotted band)
const RES = { ao: 32, sun: 64 };
function frameHi(NF, LT, key, o) {
  const f0 = NF.frame(key, 4, o), m = f0.built.mdl;
  if (m.aoRes !== RES.ao || m.sunRes !== RES.sun) { m.aoRes = RES.ao; m.sunRes = RES.sun; m.ao = null; m.sun = new Map(); }
  const fr = LT.frame(m, f0.cell.C, f0.cell.w, f0.cell.h); fr.cell = f0.cell; fr.piece = key; fr.dir = 4; fr.built = f0.built; if (!fr.C) fr.C = f0.cell.C; return fr;
}

// a lone pixel inside one face whose four neighbours, all of that face, agree on another colour takes theirs: an
// occlusion or shadow speck, never a drawn line (a line pixel always has a neighbour of its own colour)
function despeckle(fr, rgba) {
  const W = fr.W, H = fr.H, fid = fr.gb.fid, a = fr.gb.a, src = new Uint8ClampedArray(rgba); let n = 0;
  const c = (i) => (src[i * 4] << 16) | (src[i * 4 + 1] << 8) | src[i * 4 + 2];
  for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) { const i = y * W + x; if (!a[i]) continue; const f = fid[i], k = [i - 1, i + 1, i - W, i + W];
    if (!k.every(j => a[j] && fid[j] === f)) continue; const v = c(k[0]); if (v === c(i) || !k.every(j => c(j) === v)) continue;
    rgba[i * 4] = src[k[0] * 4]; rgba[i * 4 + 1] = src[k[0] * 4 + 1]; rgba[i * 4 + 2] = src[k[0] * 4 + 2]; n++; }
  return n;
}

// ---- what is baked
const SE = Math.sin(40 * Math.PI / 180);
const BUILDINGS = [
  { name: 'NmcBoatGearWholesaler', key: 'boatGearWholesaler', seller: 'seller.nmc_boat_gear_wholesaler', shell: 'NmcBuildingShells.BoatGearWholesaler (step 22)', centre: [-148.4, 235.9], widthEW: 12, depthNS: 9,
    ink: ['sign.frame'], lampsOnly: true, door: { wall: 'S', world: [-148.4, 235.9 - 4.5] } },
  { name: 'NmcFishingGearWholesaler', key: 'fishingGearWholesaler', seller: 'seller.nmc_fishing_gear_wholesaler', shell: 'NmcBuildingShells.FishingGearWholesaler (step 23)', centre: [-301, 125], widthEW: 18, depthNS: 14,
    ink: ['sign.frame'], lampsOnly: true, door: { wall: 'S', world: [-301 + 2, 125 - 7] } },
  { name: 'NmcHouse_ShoreLaneSaltbox', key: 'saleHouseSaltbox', home: 'home.nmc_shore_lane_saltbox', structure: 'structure.nmc_shore_lane_6', centre: null, widthEW: 7.2, depthNS: 10, door: { wall: 'S (deck); N (lane)' } },
  { name: 'NmcHouse_CentreGable', key: 'saleHouseGable', home: null, structure: 'structure.nmc_sale_house_centre_gable', centre: null, widthEW: 9, depthNS: 7, door: { wall: 'S' } },
  { name: 'NmcHouse_HipBungalow', key: 'saleHouseBungalow', home: null, structure: 'structure.nmc_sale_house_bungalow', centre: null, widthEW: 11.5, depthNS: 7.5, door: { wall: 'S' } },
];
// [sprite name, piece, options, group, light ('indoor' | 'day'), lettering ink tags]
const PROPS = [
  ['NmcShop_TradeCounterBoatGear', 'shop_tradeCounter', { len: 2.6 }, 'fixture', 'indoor'],
  ['NmcShop_TradeCounterFishingGear', 'shop_tradeCounter', { len: 4.5, scale: true }, 'fixture', 'indoor'],
  ['NmcShop_DemoCaseLoranSounder', 'shop_demoCase', {}, 'fixture', 'indoor'],
  ['NmcShelf_Electronics', 'shop_electronicsShelf', { stocked: true }, 'goods', 'indoor'],
  ['NmcShelf_ElectronicsEmpty', 'shop_electronicsShelf', { stocked: false }, 'goods', 'indoor'],
  ['NmcShop_AntennaCableReels', 'shop_antennaReels', {}, 'fixture', 'indoor'],
  ['NmcShop_RopeCoils', 'shop_ropeCoils', {}, 'goods', 'indoor'],
  ['NmcShelf_Twine', 'shop_twineShelf', { stocked: true }, 'goods', 'indoor'],
  ['NmcShelf_TwineEmpty', 'shop_twineShelf', { stocked: false }, 'goods', 'indoor'],
  ['NmcShop_PotStack', 'shop_potStack', {}, 'goods', 'indoor'],
  ['NmcShop_FloatBins', 'shop_floatBins', {}, 'goods', 'indoor'],
  ['NmcShop_NetBales', 'shop_netBales', {}, 'goods', 'indoor'],
  ['NmcShop_OilskinRack', 'shop_oilskinRack', {}, 'goods', 'indoor'],
  ['NmcProp_ForSaleSign', 'forSaleSign', {}, 'prop', 'day', ['sign.band']],
  ['NmcProp_MovingBoxes', 'movingBoxes', {}, 'prop', 'day'],
];

function bakeAll(outFor, metas) {
  const ctx = load(), NF = ctx.NmcFishPlant, LT = typeof ctx.CoastalPass.light === 'function' ? ctx.CoastalPass.light() : ctx.CoastalPass.light;
  const DAY = { time: 14, cloud: 0.1, wind: 0.3 }, NIGHT = { time: 22.5, cloud: 0.1, wind: 0.3 };
  const sky = ctx.WeatherSky.at(DAY), night = ctx.WeatherSky.at(NIGHT), r3 = (v) => +v.toFixed(3);
  const INDOOR = [-99, 99, -99, 99, 0, 1];   // CoastalPass o.indoor: [x0, x1, y0, y1, sun factor, sky factor]
  const kitV = 'nmc-wholesale-homes-kit (base ' + ctx.NmcWHBase.VERSION + ', wholesalers ' + ctx.NmcWholesalers.VERSION + ', shop goods ' + ctx.NmcShopGoods.VERSION + ', houses ' + ctx.NmcSaleHouses.VERSION + ') through nmc-fish-plant-kit ' + NF.VERSION;
  const write = (dir, name, w, h, rgba, pvx, pvy) => { fs.mkdirSync(dir, { recursive: true }); const f = path.join(dir, name + '.png'); fs.writeFileSync(f, png(w, h, rgba));
    if (metas) fs.writeFileSync(f + '.meta', spriteMeta(readOr(f + '.meta'), name, w, h, pvx, pvy)); return f; };
  const report = [];

  for (const b of BUILDINGS) {
    const dir = outFor('building'), opts = {}, A = NF.anchors(b.key, 4, opts);
    const side = { schema: 'nmc-building-art@1', building: b.name, kit: kitV, piece: b.key, id: NF.PIECES[b.key].id, bakeSky: DAY, nightSky: NIGHT, shadowMaps: { aoRes: RES.ao, sunRes: RES.sun }, ppu: NF.PPU, dir: 4,
      centreWorld: b.centre, footprintMetres: { eastWest: b.widthEW, northSouth: b.depthNS }, seller: b.seller || null, home: b.home || null, structure: b.structure || null, shell: b.shell || null,
      frame: 'local x = -(world east offset), local y = -(world north offset); 1 m north draws sin 40 = ' + r3(SE) + ' units up the screen',
      sortPivotYOffsetUnits: r3(-b.depthNS / 2 * SE), sortNote: 'YSortSprite.SortPivotYOffset on the Shell: the front (south) wall’s foot, as the greybox shell sorts', sprites: {}, lettering: [] };
    // DAY: the exterior, its board lettered in the frame's own colour
    const fr = frameHi(NF, LT, b.key, Object.assign({ sky }, opts)), day = LT.relight(fr, sky, { lights: [], emit: () => 0 }); side.specksCleaned = { exterior: despeckle(fr, day) };
    for (const w of A.words || []) side.lettering.push(Object.assign({ sprite: 'exterior' }, letter(fr, day, w, inkOf(fr, day, b.ink))));
    const pvx = fr.cell.px / fr.W, pvy = (fr.H - fr.cell.py) / fr.H, spr = (kind, w, h, extra) => Object.assign({ file: b.name + '_' + kind + '.png', sprite: b.name + '_' + kind, w, h }, extra || {});
    const pivot = { pivotPx: [fr.cell.px, fr.cell.py], pivotUnity: [r3(pvx), r3(pvy)], worldUnits: [r3(fr.W / NF.PPU), r3(fr.H / NF.PPU)] };
    write(dir, b.name + '_exterior', fr.W, fr.H, day, pvx, pvy);
    side.sprites.exterior = spr('exterior', fr.W, fr.H, Object.assign({}, pivot, { doorPx: A.px.door || null, words: (A.words || []).map(w => ({ id: w.id, cornersPx: w.cornersPx })), lightsPx: (A.lights || []).map(l => ({ id: l.id, atPx: l.atPx })) }));
    // NIGHT: lit (windows on, lamps on) against unlit under the night sky; keep the pixels that differ, as lit
    const nightOverlay = (emit, kind) => {
      const n1 = LT.relight(fr, night, { lights: A.lamps || [], emit }), n0 = LT.relight(fr, night, { lights: [], emit: () => 0 }); despeckle(fr, n1); despeckle(fr, n0);
      for (const w of A.words || []) { const ink = inkOf(fr, n0, b.ink); letter(fr, n1, w, ink); letter(fr, n0, w, ink); }   // painted letters stay dark under the lamp: the same in both, so the day sprite's letters show through
      const ov = new Uint8ClampedArray(fr.W * fr.H * 4); let lit = 0;
      for (let i = 0; i < fr.W * fr.H; i++) { if (n1[i * 4 + 3] && (n1[i * 4] !== n0[i * 4] || n1[i * 4 + 1] !== n0[i * 4 + 1] || n1[i * 4 + 2] !== n0[i * 4 + 2])) { ov[i * 4] = n1[i * 4]; ov[i * 4 + 1] = n1[i * 4 + 1]; ov[i * 4 + 2] = n1[i * 4 + 2]; ov[i * 4 + 3] = 255; lit++; } }
      write(dir, b.name + '_' + kind, fr.W, fr.H, ov, pvx, pvy); side.sprites[kind] = spr(kind, fr.W, fr.H, Object.assign({}, pivot, { litPixels: lit })); return { ov, n1 };
    };
    const nAll = nightOverlay(() => 1, 'night'); side.sprites.night.note = 'windows lit and lamps on: over the exterior from sunset to sunrise while the place is open or lived in';
    if (b.lampsOnly) { nightOverlay((name) => name === 'lamp' ? 1 : 0, 'nightLamps'); side.sprites.nightLamps.note = 'the sign and its lamps only, windows dark: the shop shut for the night'; }
    // CUTAWAY: the walk-in, lit as a room (the sky's fill through the windows, no sun through a roof that is not there)
    if (b.key.startsWith('saleHouse')) {   // the bare walk-in: floors, cut walls, the stair; no furniture (for the project's own fixture sprites)
      const fb = frameHi(NF, LT, b.key, { sky, cutaway: true, furnished: false }), bare = LT.relight(fb, sky, { lights: [], emit: () => 0, indoor: INDOOR }); despeckle(fb, bare);
      const bpx = fb.cell.px / fb.W, bpy = (fb.H - fb.cell.py) / fb.H; write(dir, b.name + '_cutawayBare', fb.W, fb.H, bare, bpx, bpy);
      side.sprites.cutawayBare = spr('cutawayBare', fb.W, fb.H, { pivotPx: [fb.cell.px, fb.cell.py], pivotUnity: [r3(bpx), r3(bpy)], note: 'floors and cut walls only: use it instead of the cutaway when the rooms are furnished with fixture sprites (RoomFixturePlan)' });
    }
    const fc = frameHi(NF, LT, b.key, { sky, cutaway: true }), cut = LT.relight(fc, sky, { lights: [], emit: () => 0, indoor: INDOOR }); side.specksCleaned.cutaway = despeckle(fc, cut);
    const cpx = fc.cell.px / fc.W, cpy = (fc.H - fc.cell.py) / fc.H, Ac = NF.anchors(b.key, 4, { cutaway: true });
    write(dir, b.name + '_cutaway', fc.W, fc.H, cut, cpx, cpy);
    side.sprites.cutaway = spr('cutaway', fc.W, fc.H, { pivotPx: [fc.cell.px, fc.cell.py], pivotUnity: [r3(cpx), r3(cpy)], worldUnits: [r3(fc.W / NF.PPU), r3(fc.H / NF.PPU)], doorPx: Ac.px.door || null });
    if (A.rooms) side.rooms = A.rooms;
    side.door = Object.assign({}, b.door, b.door.world ? { world: b.door.world.map(r3), note: 'the shell’s DoorWorld (NmcBuildingShells): the threshold; the art’s door lands on it' } : { note: 'placed by the key scene: the door anchor is local, see anchors' });
    side.anchors = { door: A.door || null, threshold: A.threshold || null, laneDoor: A.laneDoor || null, backDoor: A.backDoor || null, loading: A.loading || null, note: A.note || '' };
    const sf = path.join(dir, b.name + '.json'); fs.writeFileSync(sf, JSON.stringify(side, null, 1) + '\n'); if (metas) fs.writeFileSync(sf + '.meta', textMeta(readOr(sf + '.meta')));
    report.push(b.name + ': exterior ' + fr.W + 'x' + fr.H + ', night ' + side.sprites.night.litPixels + ' px lit' + (b.lampsOnly ? ' (lamps only ' + side.sprites.nightLamps.litPixels + ')' : '') + ', cutaway ' + fc.W + 'x' + fc.H);
    void nAll;
  }

  const props = { schema: 'nmc-prop-art@1', kit: kitV, bakeSky: DAY, shadowMaps: { aoRes: RES.ao, sunRes: RES.sun }, ppu: NF.PPU, dir: 4, pivot: 'the ground centre of the piece (shopFixtures.contract.json: a bottom-centre pivot sinks a piece under the 3/4 camera)', light: { indoor: 'CoastalPass o.indoor [x0,x1,y0,y1,0,1]: sky fill, no sun', day: 'the bake sky as the buildings' }, sprites: [] };
  for (const [name, key, o, group, light, inkTags] of PROPS) {
    const fr = frameHi(NF, LT, key, Object.assign({ sky }, o)), rgba = LT.relight(fr, sky, { lights: [], emit: () => 0, indoor: light === 'indoor' ? INDOOR : null }), A = NF.anchors(key, 4, o), specks = despeckle(fr, rgba);
    const lettering = []; if (inkTags) for (const w of A.words || []) lettering.push(letter(fr, rgba, w, inkOf(fr, rgba, inkTags)));
    const pvx = fr.cell.px / fr.W, pvy = (fr.H - fr.cell.py) / fr.H; write(outFor(group), name, fr.W, fr.H, rgba, pvx, pvy);
    const P = NF.PIECES[key], fp = NF.footprint(key, o)[0];
    props.sprites.push({ file: name + '.png', sprite: name, group, piece: key, id: P.id, options: o, light, w: fr.W, h: fr.H, pivotPx: [fr.cell.px, fr.cell.py], pivotUnity: [r3(pvx), r3(pvy)],
      footprintMetres: [r3(fp[1][0] - fp[0][0]), r3(fp[2][1] - fp[1][1])], specksCleaned: specks, lettering, note: P.notes });
    report.push(name + ': ' + fr.W + 'x' + fr.H + (lettering.length ? ' lettered "' + lettering.map(l => l.lines.join(' / ')).join(';') + '"' : ''));
  }
  const pf = path.join(outFor('prop'), 'NmcWholesaleHomesProps.json'); fs.writeFileSync(pf, JSON.stringify(props, null, 1) + '\n'); if (metas) fs.writeFileSync(pf + '.meta', textMeta(readOr(pf + '.meta')));
  return report;
}

if (require.main === module) {
  const t0 = Date.now(), outFor = ASSETS ? (g) => DEST[g] : (() => { const d = path.resolve(OUTARG || SRC); return () => d; })();
  for (const line of bakeAll(outFor, ASSETS)) console.log(line);
  console.log('DONE in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s' + (ASSETS ? ' (into Assets, with metas)' : ' (source sprites, no metas)'));
}
module.exports = { load, bakeAll, BUILDINGS, PROPS, FONT, letter, inkOf };
