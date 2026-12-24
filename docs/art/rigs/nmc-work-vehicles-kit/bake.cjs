'use strict';
/* bake.cjs: NINE MILE CREEK, WORK VEHICLES (REFERENCE). Every picture and the data file this kit delivers, from its scripts.
   Node 18+, built-ins only. Byte for byte: the same scripts always write the same files.
     node docs/art/rigs/nmc-work-vehicles-kit/bake.cjs [outRoot]        (outRoot defaults to the repository)
   What it writes (paths from the repository root), and nothing under Assets/:
     docs/art/rigs/nmc-work-vehicles-kit/reference/vehicles/*.png      the vehicle pictures (four bodies, two paints, four facings)
     docs/art/rigs/nmc-work-vehicles-kit/reference/pallet/*.png        the pallet pictures (two woods, four facings)
     docs/art/rigs/nmc-work-vehicles-kit/vehicles.data.json            every body's numbers and the pallet's
     docs/art/rigs/nmc-work-vehicles-kit/sources.json                  sha256 of scripts and pixels
   These are reference only, in the same form, layout and field names as the street and shore kit's parked vehicles
   (docs/art/rigs/nmc-street-and-shore-pieces-kit/: reference/vehicles/ and vehicles.data.json), so the two files join when both land.
   Every picture renders through NmcStores (14:00, cloud 0.1, wind 0.3, weather 0), takes the look pass (lib/look.cjs) and is cropped
   to its pixels. Nothing is lit: no lamp, no lit pane, so no night or _glow picture. */
const fs = require('fs'), path = require('path');
const H = require('./lib/host.cjs'), LOOK = require('./lib/look.cjs');
const KITREL = 'docs/art/rigs/nmc-work-vehicles-kit', REF = KITREL + '/reference/vehicles', PREF = KITREL + '/reference/pallet', VDATA = KITREL + '/vehicles.data.json';
const SCHEMA = 'hidden-harbours/nmc-work-vehicles@1', JOINS = 'docs/art/rigs/nmc-street-and-shore-pieces-kit/vehicles.data.json';
const DAY = { time: 14, cloud: 0.1, wind: 0.3 }, PPU = 32, ELEV = 40, LOOK_TUNE = { minor: 0.4, cracks: true };
const SCRIPTS = ['parts.js', 'vehicles.js', 'work.js', 'bake.cjs', 'lib/host.cjs', 'lib/look.cjs'];
// a facing is the compass point the nose (the forks' end) points to; the rig dir turns counterclockwise from north (0 N, 2 W, 4 S, 6 E)
const FACE = { n: 0, w: 2, s: 4, e: 6 }, ALL4 = ['n', 'e', 's', 'w'], COMPASS = ['N', 'NW', 'W', 'SW', 'S', 'SE', 'E', 'NE'], FACING = { 0: 'n', 2: 'w', 4: 's', 6: 'e' };
const KEY = 3;   // the hex given for a ramp: its fourth step of six (dark to light), the colour the model is painted before the light pass
const r3 = (v) => Math.sign(v) * Math.round(Math.abs(v) * 1000 + 1e-6) / 1000 + 0;   // to the millimetre, the same both sides of zero

// ---- the plan ---------------------------------------------------------------------------------------------------------------------------
const PAINT = { wvMaroon: 'maroon', ssTeal: 'teal', ssForest: 'green', ssWhite: 'white', wvOrange: 'orange', ssRed: 'red', wvYellow: 'yellow', ssPine: 'pine', wvWeathered: 'weathered' };
// [kind, name, paints, trim ramp, glass ramp or null]
const VEH = [['wvMinivan', 'minivan', ['wvMaroon', 'ssTeal'], 'ssTrim', 'ssGlass'], ['wvSportUte', 'sport_utility', ['ssForest', 'ssWhite'], 'ssTrim', 'ssGlass'],
  ['wvTractor', 'tractor', ['wvOrange', 'ssRed'], 'ssTrim', null], ['wvForklift', 'forklift', ['wvYellow', 'ssRed'], 'ssTrim', null]];
const PALLET = ['wvPallet', 'pallet_48x40', ['ssPine', 'wvWeathered']];
/* where each body parks: a key scene row on main that already parks this kind of machine there (proposed: false), or a spot of its
   own (proposed: true). at: ground metres (x east, y north); z: metres above datum; dir: the kit's dir (0 N, then counterclockwise:
   1 NW, 2 W ... 4 S ... 7 NE). checks/check-kit.cjs reads each existing row back from its key scene. */
const PARKED = {
  wvMinivan: { scene: 'keyscene.nmc_main_street', row: null, at: [-252.87, 259.25], z: 6, dir: 4, proposed: true,
    there: 'the empty stall between vehicle.nmc_lot_car_s4 and vehicle.nmc_lot_car_s6 in the lot’s south row (stall pitch 2.75 m), nose south like its neighbours' },
  wvSportUte: { scene: 'keyscene.nmc_main_street', row: 'vehicle.nmc_lot_car_s8', at: [-244.62, 259.25], z: 6, dir: 4, proposed: false,
    there: 'NmcMainStreet msCar: a small SUV, parked in the lot' },
  wvTractor: { scene: 'keyscene.nmc_plaza', row: null, at: [-279.5, 92], z: 6, dir: 2, proposed: true,
    there: 'the building supply yard, between the gatehouse and the lumber shed, nose west so its forks face the patio stones on pallets (prop.nmc_yard_pavers)' },
  wvForklift: { scene: 'keyscene.nmc_plaza', row: 'prop.nmc_yard_forklift', at: [-269.6, 106.5], z: 6, dir: 4, proposed: false,
    there: 'The yard forklift: its row names NmcStores’ forklift, a piece that kit does not draw' },
};
function plan(ctx) { const WV = ctx.NmcWorkVehicles, P = [];
  for (const [kind, base, paints] of VEH) for (const paint of paints) { const name = 'nmc_parked_' + base + '_' + PAINT[paint];
    const label = (WV.VEHICLES[kind] || WV.WORK[kind]).label;
    P.push({ group: 'vehicle', name, kind, o: { paint }, facings: ALL4, label: label + ' (' + PAINT[paint] + ')', dir: REF }); }
  for (const paint of PALLET[2]) P.push({ group: 'pallet', name: 'nmc_' + PALLET[1] + '_' + PAINT[paint], kind: PALLET[0], o: { paint }, facings: ALL4, label: WV.PALLET.label + ' (' + PAINT[paint] + ')', dir: PREF });
  return P; }
const spriteName = (p, f) => p.name + '_' + f;

// ---- one light-pass picture -------------------------------------------------------------------------------------------------------------
function shot(ctx, p, dir) {
  const sky = ctx.WeatherSky.at(DAY), r = ctx.NmcStores.render(p.kind, dir, Object.assign({ sky, weather: 0 }, p.o));
  const look = LOOK.flatten(r, LOOK_TUNE);
  let x0 = r.w, y0 = r.h, x1 = -1, y1 = -1;
  for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) if (r.rgba[(y * r.w + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  if (x1 < 0) throw new Error(p.name + ' dir ' + dir + ': empty render');
  const w = x1 - x0 + 1, h = y1 - y0 + 1, rgba = new Uint8Array(w * h * 4), fid = new Int32Array(w * h), sid = LOOK.surfaces(r.fr);
  for (let y = 0; y < h; y++) { rgba.set(r.rgba.subarray(((y + y0) * r.w + x0) * 4, ((y + y0) * r.w + x0 + w) * 4), y * w * 4);
    for (let x = 0; x < w; x++) { const i = (y + y0) * r.w + x + x0; fid[y * w + x] = rgba[(y * w + x) * 4 + 3] ? sid[i] : -1; } }
  return { w, h, px: r.px - x0, py: r.py - y0, rgba, surf: fid, look }; }

// ---- the data ---------------------------------------------------------------------------------------------------------------------------
const pt = (forward, right, up) => ({ forwardM: r3(forward), rightM: r3(right), upM: r3(up) });
function paintsOf(RA, base, paints, trim, glass, pics) {
  return paints.map(paint => Object.assign({ paint: PAINT[paint], body: RA[paint][KEY], trim: trim ? RA[trim][KEY] : null, glass: glass ? RA[glass][KEY] : null,
    ramps: { body: paint, trim, glass }, rampHex: { body: RA[paint], trim: trim ? RA[trim] : null, glass: glass ? RA[glass] : null } }, { pictures: pics[base + '_' + PAINT[paint]] })); }
function vehicleData(ctx, pics) { const RA = ctx.NmcStores.RAMP, WV = ctx.NmcWorkVehicles;
  const vehicles = VEH.map(([kind, base, paints, trim, glass]) => { const P = PARKED[kind], S = WV.VEHICLES[kind], T = WV.WORK[kind];
    const parked = { scene: P.scene, row: P.row, atM: { x: P.at[0], y: P.at[1] }, zM: P.z, dir: P.dir, compass: COMPASS[P.dir], facing: FACING[P.dir],
      source: P.proposed ? 'proposed here' : 'the key scene row on main', proposed: P.proposed, standsThere: P.there };
    const pp = paintsOf(RA, 'nmc_parked_' + base, paints, trim, glass, pics);
    if (S) { const d = ctx.NmcStores.dims(kind, { paint: paints[0] });
      return { kind, name: base, label: S.label, style: S.style, era: S.era, lengthM: S.L, widthM: S.W, heightM: r3(d.h), roofM: Math.max(...S.prof.map(q => q[1])),
        wheelbaseM: r3(S.axles[1] - S.axles[0]), axlesM: { front: S.axles[0], rear: S.axles[1] }, wheelDiameterM: r3(2 * S.R), paints: pp, parked }; }
    const [fa, ra] = T.axles, mid = (fa.n + ra.n) / 2, f = T.forks;
    return { kind, name: base, label: T.label, style: T.style, era: T.era, lengthM: T.L, widthM: T.W, heightM: T.H, roofM: T.roof,
      wheelbaseM: r3(ra.n - fa.n), axlesM: { front: r3(fa.n - mid), rear: r3(ra.n - mid) }, wheelDiameterM: { front: r3(2 * fa.R), rear: r3(2 * ra.R) },
      axles: T.axles.map(a => ({ axle: a.axle, forwardM: r3(-a.n), wheelRadiusM: a.R, tyreWidthM: a.tw, trackM: r3(2 * a.half - a.tw), steers: a.steers, drives: a.drives })),
      mast: Object.assign({ kind: T.mast.kind, forkLoweredM: T.mast.lowered, forkRaisedM: T.mast.raised, travelM: r3(T.mast.raised - T.mast.lowered) },
        T.mast.mastLowered ? { mastLoweredM: T.mast.mastLowered, mastExtendedM: T.mast.mastExtended } : {}),
      forks: { heelM: pt(-f.heelN, 0, f.thick), bladeLengthM: f.blade, bladeWidthM: f.width, bladeThicknessM: f.thick, shankHeightM: f.shankH, centresM: f.centres,
        tipM: pt(-(f.heelN - f.blade), 0, f.thick), note: 'heel: where the blade’s top meets the shank’s front face, on the centreline between the two forks, forks down' },
      seatM: Object.assign(pt(-T.seat.n, 0, T.seat.z), { faces: 'forward', note: 'the seat reference point: where the cushion meets the backrest, on the centreline' }),
      capacityKg: T.capacityKg, loadCentreM: T.loadCentreM, paints: pp, parked }; });
  const PL = WV.PALLET, hw = PL.W / 2, sw = PL.stringer.w, t = PL.board, sh = PL.stringer.h, gapW = r3((PL.W - 3 * sw) / 2);
  const pallet = { kind: PALLET[0], name: PALLET[1], label: PL.label, style: PL.style, era: PL.era, lengthM: PL.L, widthM: PL.W, heightM: r3(PL.H),
    inches: { length: 48, width: 40, height: 5 }, weightKg: PL.weightKg, ratedKg: PL.ratedKg, carrier: 'carrier.pallet_gma (Assets/_Project/Data/Resources/IslandSupply/Carriers/PalletGma.asset): the same 1219 x 1016 mm, about 20 kg',
    stringers: { count: 3, widthM: sw, heightM: sh, run: 'along the 48 in length', centresAcrossM: PL.stringer.e.map(r3) },
    deckBoards: { thicknessM: t, run: 'across the 40 in width, 1.016 m long', top: { count: PL.top.length, spansAlongM: PL.top.map(b => b.map(r3)) }, bottom: { count: PL.bottom.length, spansAlongM: PL.bottom.map(b => b.map(r3)) } },
    forkPockets: {
      entry: 'partial four-way: full openings from the two 40 in ends; through notches from the two 48 in sides (forks only: a pallet jack’s wheels cannot pass the notches)',
      ends: { faces: 'the two 40 in ends (facing n and s as drawn)', count: 2, widthM: gapW, heightM: sh, bottomZM: t, centresAcrossM: [-r3(sw / 2 + gapW / 2), r3(sw / 2 + gapW / 2)], centresApartM: r3(sw + gapW) },
      sides: { faces: 'the two 48 in sides (facing e and w as drawn)', count: 2, lengthM: PL.notch.len, heightM: PL.notch.depth, bottomZM: t, centresAlongM: PL.notch.centres, centresApartM: r3(PL.notch.centres[1] - PL.notch.centres[0]),
        note: 'a notch 229 mm long and 38 mm deep cut up from the foot of all three stringers; at 32 px to the metre 38 mm is about one pixel, so the side pictures (facing e, w) show each notch as a dent one pixel high along the foot' } },
    paints: paintsOf(RA, 'nmc_' + PALLET[1], PALLET[2], null, null, pics) };
  return { schema: SCHEMA + '/vehicles', kit: KITREL, joinsWith: JOINS + ': the same layout and field names; the two vehicle lists join into one',
    status: 'reference only: these bodies and the pallet are not game sprites (no sprite, SetPieceDef row or identity under Assets/); the pictures and these numbers are for whoever builds them in the game',
    units: 'metres; colours sRGB hex',
    frame: 'lengthM nose to tail (the tractor and forklift: fork tips to the rearmost part), widthM over the body (mirrors left out; the tractor over its rear fenders), heightM ground to the highest point, roofM ground to the roof (the tractor: its roll bar; the forklift: its overhead guard); axlesM from the pivot, + toward the tail (the pivot: the body\u2019s middle on the ground for the cars, half way between the axles for the tractor and forklift); wheelDiameterM over the tyre, an object { front, rear } where the axles differ. The tractor and forklift add axles (forwardM from the pivot, + toward the forks), mast, forks and seatM, with points as { forwardM, rightM, upM } from the pivot (the ground centre half way between the axles)',
    period: 'a mixed working-coast fleet, mostly 1980s to 2000s: era says what each drawing reads as',
    paints: 'body, trim and glass: the fourth of each ramp’s six steps (dark to light), the colour the model is painted; rampHex gives all six. trim is the bumpers (the tractor and forklift: the chassis, guard, mast and fork frame); glass is null where there is none. The pictures carry the 14:00 light pass on top, so a sunlit roof reads about two steps lighter',
    pictures: 'files in ' + REF + ' (the pallet: ' + PREF + '), named <name>_<facing>.png: ' + PPU + ' px to the metre, ' + ELEV + ' degree camera, 14:00; facing n e s w is the compass point the nose (the forks; the pallet: a 40 in end) points to; pivotPx is the ground centre',
    parked: 'scene: the key scene id; row: its row id (null for a proposed spot); atM: ground metres, x east, y north; zM: metres above datum; dir: the kit’s, counterclockwise from N; proposed: false when the row is on main, true for a spot proposed here',
    vehicles, pallet }; }
// JSON with every array of plain values on one line, and every small flat object too (no string in an array holds a comma, and no
// string holds a bracket or a brace, so neither join can split one)
const tidy = (o) => JSON.stringify(o, null, 1).replace(/\[\s*([^\[\]{}]*?)\s*\]/g, (m, body) => '[' + body.split(/,\s*/).join(', ') + ']')
  .replace(/\{\n([^{}]*?)\n\s*\}/g, (m, body) => { const one = '{ ' + body.split(/,\n\s*/).map(x => x.trim()).join(', ') + ' }'; return one.length <= 150 ? one : m; });

// ---- the bake ---------------------------------------------------------------------------------------------------------------------------
function bake(outRoot, log) {
  outRoot = path.resolve(outRoot || H.ROOT); const ctx = H.load(), P = plan(ctx), files = new Map(), put = (rel, data) => files.set(rel, Buffer.isBuffer(data) ? data : Buffer.from(data, 'utf8'));
  const sources = { schema: SCHEMA + '/sources', scripts: [], delivered: H.FILES.slice(0, 4).map(f => ({ path: 'docs/art/rigs/' + f, sha256Lf: H.shaText(path.join(H.RIGS, f)) })), outputs: [] };
  for (const f of SCRIPTS) sources.scripts.push({ path: KITREL + '/' + f, sha256Lf: H.shaText(path.join(H.KIT, f)) });
  const pics = {};
  for (const p of P) for (const f of p.facings) { const s = shot(ctx, p, FACE[f]), rel = p.dir + '/' + spriteName(p, f) + '.png', pngBuf = H.png(s.w, s.h, s.rgba);
    put(rel, pngBuf); (pics[p.name] = pics[p.name] || []).push({ facing: f, file: spriteName(p, f) + '.png', w: s.w, h: s.h, pivotPx: [s.px, s.py] });
    sources.outputs.push({ path: rel, rgbaSha256: H.sha(Buffer.from(s.rgba)), fileSha256: H.sha(pngBuf), lookPixels: s.look });
    if (log) log(rel + '  ' + s.w + 'x' + s.h + '  pivot ' + s.px + ',' + s.py + '  look ' + s.look); }
  put(VDATA, tidy(vehicleData(ctx, pics)) + '\n');
  put(KITREL + '/sources.json', JSON.stringify(sources, null, 1) + '\n');
  return { files, plan: P, ctx }; }

function write(outRoot, files) { for (const [rel, buf] of files) { const f = path.join(outRoot, rel); fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, buf); } }
if (require.main === module) { const outRoot = path.resolve(process.argv[2] || H.ROOT), t0 = Date.now(), B = bake(outRoot, console.log); write(outRoot, B.files);
  console.log('WROTE ' + B.files.size + ' files (' + B.plan.length + ' bodies and paints) in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s'); }
module.exports = { KITREL, REF, PREF, VDATA, DAY, PPU, ELEV, FACE, SCRIPTS, VEH, PALLET, PARKED, PAINT, plan, shot, vehicleData, bake, write, spriteName };
