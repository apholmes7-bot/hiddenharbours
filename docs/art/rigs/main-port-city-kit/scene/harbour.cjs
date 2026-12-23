'use strict';
/* harbour.cjs - harbour and boat cells for the Finnigan's Landing key scene. It reads the repository's rigs and
   changes none of them.   node harbour.cjs <outDir> [name[:state]...]      require('./harbour.cjs').make(name, {tide, state})
   Boats go through harbourHull.cjs, wharf and set pieces through the kits' own light. See `make` for what a cell carries. */
const fs = require('fs'), path = require('path'), cp = require('child_process');
const H = require('./harbourHull.cjs'), { ctx, png } = require('./harbourWharf.cjs'), { WG, h2r, CE, SE, S, RIGS } = H;
/* the deck barge's rig is still on its own branch (feat/barge-hull): use the file once it is merged, and until then that branch's copy */
const BARGE = (() => { const f = path.join(RIGS, 'deckBargeIsoRig.js'); if (fs.existsSync(f)) return f; const t = path.join(require('os').tmpdir(), 'deckBargeIsoRig.js');
  try { fs.writeFileSync(t, cp.execFileSync('git', ['-C', RIGS, 'show', 'origin/feat/barge-hull:docs/art/rigs/deckBargeIsoRig.js'], { maxBuffer: 1 << 26, stdio: ['ignore', 'pipe', 'ignore'] })); } catch (e) { return path.join(RIGS, 'deckBargeIsoRig.js'); } return t; })();
const CITY = path.join(__dirname, 'cityShips.js');
const BOW = ['N', 'NW', 'W', 'SW', 'S', 'SE', 'E', 'NE'];           // every hull rig here turns counter-clockwise: dir 2 = bow west
const UNDERWAY = ['port', 'starboard', 'stern', 'masthead'];
const TIDE = 3.1, RANGE = 4.4, DECK = 5.4;                             // metres above chart datum: 2.3 m of wall shows

// ============================ BOATS ========================================================================================
let _fc = null; const fleet = () => _fc || (_fc = require(path.join(RIGS, 'fleet-cargo-kit/compose.cjs')));
/* pallets on the barge's own cargo bay (walk().anchors.cargo: x +-1.8, y +-6, on the deck at z 1.68), the fleet cargo kit's meshes */
function bargeLoad() { const F = fleet(), out = [], put = (key, x, y, half, turn) => { for (const f of F.art.place(F.mesh(key, half), { x, y, z: 1.68 + 0.006 }, turn || 0)) out.push({ v: f.v, mat: 'cargo:' + f.mat, b: f.b || 0, db: f.db || 0, lv: 'main_deck', __M: { ramp: F.art.MATS[f.mat].ramp, off: -3, dith: 0 } }); };
  const T = 'palletload.fish_totes', G = 'palletload.groceries', W = 'palletload.wrapped_cartons', P = 'palletload.propane', E = 'pallet.gma';
  const plan = [[W, G, W], [G, W, G], [T, T, null], [T, T, T], [null, G, W], [P, P, null], [E, null, W]];
  plan.forEach((row, r) => row.forEach((k, c) => { if (k) put(k, (c - 1) * 1.17, 4.55 - r * 1.42, (r * 3 + c) % 5 === 4); }));
  for (let i = 1; i < 5; i++) for (const f of F.art.place(F.mesh('pallet.gma'), { x: -1.17, y: 4.55 - 6 * 1.42, z: 1.686 + 0.14 * i }, i % 2 ? 2 : -1)) out.push({ v: f.v, mat: 'cargo:' + f.mat, b: f.b || 0, db: f.db || 0, lv: 'main_deck', __M: { ramp: F.art.MATS[f.mat].ramp, off: -3, dith: 0 } });
  return out; }
const R = {      // rig, global, asset stem (draft and lamp table), true metres
  tug: { file: 'harbourTugIsoRig.js', g: 'HarbourTugIso', asset: 'HarbourTugIso', m: [22, 8, 12], glass: true, back: ['hull'], patch: 90, patchMat: 'deck' },
  barge: { file: BARGE, g: 'DeckBargeIso', draft: 0.8, m: [18, 6, 2.5] },
  cape: { file: 'capeIslanderIsoRig.js', g: 'CapeIslanderIso', asset: 'CapeIslanderIso', m: [12.9, 4.4, 4.5], glass: true },
  lobster: { file: 'lobsterBoatVariantsIsoRig.js', g: 'LobsterBoatVariantsIso', asset: 'LobsterStandardHardtopFundyIso', m: [12, 4.44, 5.5], glass: true, o: { size: 'standard', style: 'hardtop', region: 'fundy' } },
  dragger: { file: 'sideDraggerIsoRig.js', g: 'SideDraggerIso', asset: 'SideDraggerIso', m: [25, 7, 11.5], glass: true },
  trawler: { file: 'sternTrawlerMk2IsoRig.js', g: 'SternTrawlerMk2Iso', asset: 'SternTrawlerMk2Iso', m: [38, 9, 13], glass: true },
  carrier: { file: 'lobsterCarrierIsoRig.js', g: 'LobsterCarrierIso', draft: 0.8, m: [14, 4.9, 6], glass: true },
  landing: { file: 'landingCraftIsoRig.js', g: 'LandingCraftIso', draft: 0.95, m: [18, 6, 8], glass: true, o: { load: 1 } },
  dory: { file: 'doryIsoRig.js', g: 'DoryIso', asset: 'DoryIso', m: [4.5, 1.5, 0.8] },
  punt: { file: 'puntIsoRig.js', g: 'PuntIso', asset: 'PuntIso', m: [5.2, 1.6, 1.5], over: { call: (c, d) => c.PuntIso.renderOars(d, { state: 'shipped', outline: false }) } },
  dinghy: { file: 'dinghyIsoRig.js', g: 'DinghyIso', draft: 0.14, m: [4.2, 1.4, 6] },
  tender: { file: 'yachtTenderIsoRig.js', g: 'YachtTenderIso', asset: 'YachtTenderIso', m: [5.2, 2.2, 2] },
  sloop: { file: 'sail-rig-kit/sloop-30/sloopIsoRig.js', g: 'SloopIso', asset: 'SloopIso', m: [9.4, 2.98, 13.2], glass: (f) => f.v.reduce((s, p) => s + p[1], 0) / f.v.length > -1, o: { hoist: 0, cover: 1, furl: 1, awa: 0, aws: 0 } },
  skiff: { file: 'sportSkiffIsoRig.js', g: 'SportSkiffIso', asset: 'SportSkiffIso', m: [7, 2.3, 2.5], over: { file: 'skiffMotorRig.js', call: (c, d) => c.SkiffMotor.renderMotor(d, { variant: 'sport', steer: 0, tilt: 0 }) } },
  cruiser: { file: 'cruiserIsoRig.js', g: 'CruiserIso', asset: 'ExpressCruiserIso', m: [9.45, 3.05, 4.5], glass: (f) => f.v.reduce((s, p) => s + p[1], 0) / f.v.length > 1.9 },
  /* the tanker's house is wider than her own quarter, so the foot of its side wall stands outside her shell: held a metre back it goes behind the plate */
  tanker: { file: 'tankerIsoRig.js', g: 'TankerIso', asset: 'TankerIso', m: [110, 17.4, 30], glass: true, nudge: (f) => f.mat === 'white' && f.v.every(p => Math.abs(p[0]) > 7.7 && p[1] < -26) ? Object.assign({}, f, { db: (f.db || 0) - 1.05 }) : f },
  packet: { file: 'coastalPacketIsoRig.js', g: 'CoastalPacketIso', asset: 'CoastalPacketIso', m: [60, 10.4, 18], glass: true },
  seiner: { file: 'purseSeinerIsoRig.js', g: 'PurseSeinerIso', asset: 'PurseSeinerIso', m: [27, 7.4, 12], glass: true },
  scalloper: { file: 'scallopDraggerIsoRig.js', g: 'ScallopDraggerIso', asset: 'ScallopDraggerIso', m: [23, 6.6, 11], glass: true },
  lifeboat: { file: 'lifeboatIsoRig.js', g: 'LifeboatIso', asset: 'CoastGuardLifeboatIso', m: [14.6, 4.5, 7], glass: true },
  exp120: { file: 'expeditionYacht120IsoRig.js', g: 'ExpeditionYacht120Iso', asset: 'ExpeditionYacht120Iso', m: [36.75, 8.4, 17], glass: true },
  my84: { file: 'motorYacht84IsoRig.js', g: 'MotorYacht84Iso', asset: 'MotorYacht84Iso', m: [25.5, 6.1, 7.5], glass: true },
  sloop88: { file: 'sail-rig-kit/sloop-88/sloop88IsoRig.js', g: 'Sloop88Iso', asset: 'Sloop88Iso', m: [27, 6.2, 38], glass: true, o: { hoist: 0, cover: 1, furl: 1, awa: 0, aws: 0 } },
  skybridge: { file: 'sportFisherIsoRig2.js', api: (c) => c.SportFisherIso2.byId('skybridge'), g: 'SportFisherIso2', asset: 'SportFisherSkybridgeIso', m: [27.4, 7, 16], glass: true },
  convertible: { file: 'sportFisherIsoRig2.js', api: (c) => c.SportFisherIso2.byId('convertible'), g: 'SportFisherIso2', asset: 'SportFisherConvertibleIso', m: [16.2, 5, 11], glass: true },
  // the ships the port needed and the fleet did not have: cityShips.js. A cabin whose lamp is out says so in its own face
  liner: { file: CITY, g: 'FLLiner', draft: 6.0, m: [140, 19.6, 38], glass: (f) => f.on !== 0 }, yacht245: { file: CITY, g: 'FLYacht245', draft: 3.5, m: [74.7, 12.8, 22], glass: (f) => f.on !== 0 }, yacht165: { file: CITY, g: 'FLYacht165', draft: 2.8, m: [50.3, 9.4, 16.5], glass: (f) => f.on !== 0 },
  schooner: { file: 'bankSchoonerIsoRig.js', g: 'BankSchoonerIso', draft: 4.5, m: [40, 8, 36.5], glass: true },
};
// name: [rig, dir, paint, default state, extra opts]
const B = {
  tug_e: ['tug', 6, 'harbour-red', 'underway'], tug_nw: ['tug', 1, 'coal-black', 'underway'], tug_w: ['tug', 2, 'moss-green', 'moored'],
  barge_e_loaded: ['barge', 6, 'wharf-green', 'moored', null, bargeLoad], barge_w: ['barge', 2, 'wharf-green', 'moored'],
  cape_w: ['cape', 2, 'sage-green', 'underway'], cape_e: ['cape', 6, 'banks-white', 'moored'], cape_nw: ['cape', 1, 'mackerel', 'underway'],
  lobster_e: ['lobster', 6, 'oxblood', 'moored'], lobster_se: ['lobster', 5, 'harbour', 'underway'], lobster_w: ['lobster', 2, 'ochre', 'moored'],
  dragger_e: ['dragger', 6, 'rust-red', 'moored'], dragger_w: ['dragger', 2, 'gulf-blue', 'moored'], trawler_w: ['trawler', 2, 'atlantic-blue', 'moored'],
  carrier_e: ['carrier', 6, 'buyer-red', 'moored'], carrier_sw: ['carrier', 3, 'buyer-white', 'underway'], landing_w: ['landing', 2, 'gulf-blue', 'moored'],
  dory_sw: ['dory', 3, 'dory-buff', 'dark'], dory_n: ['dory', 0, 'pine-tar', 'dark'], punt_e: ['punt', 6, 'harbour-white', 'dark'], punt_nw: ['punt', 1, 'cranberry', 'dark'],
  dinghy_n: ['dinghy', 0, 'atlantic-blue', 'dark'], dinghy_e: ['dinghy', 6, 'lobster-red', 'dark'], dinghy_sail_w: ['dinghy', 2, 'harbour-white', 'dark', { hoist: 1, main: 0.45, awa: 70, aws: 9, board: 1 }],
  tender_n: ['tender', 0, 'grey', 'dark'], tender_e: ['tender', 6, 'orange', 'dark'],
  sloop_n: ['sloop', 0, 'atlantic-navy', 'moored'], sloop_s: ['sloop', 4, 'gelcoat-white', 'dark'], sloop_w: ['sloop', 2, 'cranberry', 'dark'], sloop_sail_nw: ['sloop', 1, 'gelcoat-white', 'underway', { hoist: 1, cover: 0, furl: 0, awa: 60, aws: 10 }],
  skiff_n: ['skiff', 0, 'gelcoat-white', 'dark'], skiff_s: ['skiff', 4, 'atlantic-navy', 'dark'], cruiser_n: ['cruiser', 0, 'express-navy', 'dark'], cruiser_s: ['cruiser', 4, 'cranberry', 'moored'], cruiser_e: ['cruiser', 6, 'harbour-white', 'underway'],
  tanker_e: ['tanker', 6, undefined, 'moored'], tanker_w: ['tanker', 2, undefined, 'moored'], packet_e: ['packet', 6, undefined, 'moored'], packet_w: ['packet', 2, undefined, 'moored'],
  seiner_e: ['seiner', 6, 'spruce-green', 'moored'], seiner_w: ['seiner', 2, 'fundy-blue', 'moored'], seiner_n: ['seiner', 0, 'oxide-red', 'moored'], scalloper_e: ['scalloper', 6, 'black-buff', 'moored'], scalloper_w: ['scalloper', 2, 'oxide-red', 'moored'], scalloper_n: ['scalloper', 0, 'fundy-blue', 'moored'],
  lifeboat_e: ['lifeboat', 6, 'rescue-red', 'moored'], lifeboat_w: ['lifeboat', 2, 'rescue-red', 'moored'],
  exp120_n: ['exp120', 0, 'navy', 'moored'], exp120_s: ['exp120', 4, 'white', 'moored'], exp120_e: ['exp120', 6, 'navy', 'moored'], exp120_w: ['exp120', 2, 'expedition', 'moored'],
  my84_n: ['my84', 0, 'white', 'moored'], my84_s: ['my84', 4, 'navy', 'moored'], my84_e: ['my84', 6, 'champagne', 'moored'], my84_w: ['my84', 2, 'white', 'moored'],
  sloop88_n: ['sloop88', 0, 'atlantic-navy', 'moored'], sloop88_s: ['sloop88', 4, 'oyster-bone', 'moored'], sloop88_e: ['sloop88', 6, 'bottle-green', 'moored'], sloop88_w: ['sloop88', 2, 'gelcoat-white', 'moored'],
  skybridge_n: ['skybridge', 0, 'gelcoat', 'moored'], skybridge_s: ['skybridge', 4, 'navy', 'moored'], convertible_n: ['convertible', 0, 'gelcoat', 'moored'], convertible_s: ['convertible', 4, 'gunmetal', 'moored'],
  yacht165b_n: ['yacht165', 0, 'navy', 'moored'], exp120b_n: ['exp120', 0, 'white', 'moored'], exp120c_n: ['exp120', 0, 'expedition', 'moored'], my84b_n: ['my84', 0, 'navy', 'moored'], my84c_n: ['my84', 0, 'champagne', 'moored'], sloop88b_n: ['sloop88', 0, 'oyster-bone', 'moored'], sloop88c_n: ['sloop88', 0, 'bottle-green', 'moored'], skybridgeb_n: ['skybridge', 0, 'navy', 'moored'],
  seinerb_n: ['seiner', 0, 'spruce-green', 'moored'], scalloperb_n: ['scalloper', 0, 'black-buff', 'moored'], capeb_n: ['cape', 0, 'mackerel', 'moored'], lobsterb_n: ['lobster', 0, 'ochre', 'moored'],
  trawler_n: ['trawler', 0, 'atlantic-blue', 'moored'], trawler_e: ['trawler', 6, 'atlantic-blue', 'moored'], dragger_n: ['dragger', 0, 'gulf-blue', 'moored'], dragger_s: ['dragger', 4, 'rust-red', 'moored'], lobster_n: ['lobster', 0, 'oxblood', 'moored'], lobster_s: ['lobster', 4, 'harbour', 'moored'], cape_n: ['cape', 0, 'banks-white', 'moored'], cape_s: ['cape', 4, 'sage-green', 'moored'], carrier_n: ['carrier', 0, 'buyer-red', 'moored'], sloop_e: ['sloop', 6, 'atlantic-navy', 'moored'], tender_s: ['tender', 4, 'orange', 'dark'], tender_w: ['tender', 2, 'grey', 'dark'], cruiser_w: ['cruiser', 2, 'express-navy', 'moored'], skiff_e: ['skiff', 6, 'gelcoat-white', 'dark'],
  liner_e: ['liner', 6, 'navy', 'moored'], liner_w: ['liner', 2, 'navy', 'moored'],
  yacht245_n: ['yacht245', 0, 'midnight', 'moored'], yacht245_s: ['yacht245', 4, 'white', 'moored'], yacht245_e: ['yacht245', 6, 'midnight', 'moored'], yacht245_w: ['yacht245', 2, 'white', 'moored'],
  yacht165_n: ['yacht165', 0, 'pearl', 'moored'], yacht165_s: ['yacht165', 4, 'navy', 'moored'], yacht165_e: ['yacht165', 6, 'navy', 'moored'], yacht165_w: ['yacht165', 2, 'pearl', 'moored'],
  schooner_e: ['schooner', 6, 'banker-black', 'moored'], schooner_w: ['schooner', 2, 'white-stripe', 'moored'],
};
function crop(W, Hh, keep) { let x0 = W, y0 = Hh, x1 = -1, y1 = -1; for (let y = 0; y < Hh; y++) for (let x = 0; x < W; x++) if (keep(y * W + x)) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } return x1 < 0 ? null : { x0, y0, w: x1 - x0 + 1, h: y1 - y0 + 1 }; }
const cut4 = (s, W, c) => { if (!s) return null; const o = new Uint8ClampedArray(c.w * c.h * 4); for (let y = 0; y < c.h; y++) o.set(s.subarray(((y + c.y0) * W + c.x0) * 4, ((y + c.y0) * W + c.x0 + c.w) * 4), y * c.w * 4); return o; };
const cut1 = (s, W, c) => { const o = new Uint8Array(c.w * c.h); for (let y = 0; y < c.h; y++) o.set(s.subarray((y + c.y0) * W + c.x0, (y + c.y0) * W + c.x0 + c.w), y * c.w); return o; };
function shadowOf(sh, px, py, W0) { if (!sh) return null; const c = crop(sh.w, sh.h, i => sh.lv[i]); if (!c) return null; return { w: c.w, h: c.h, px: px - c.x0 - (sh.x0 || 0), py: py - c.y0 - (sh.y0 || 0), mask: cut1(sh.lv, sh.w, c), levels: '1 canopy, 2 partial, 3 full sun shadow' }; }

function boat(name, o) {
  const [rk, dir, paint, st0, more, cargo] = B[name], r = R[rk], state = o.state || st0;
  const opts = Object.assign({ scheme: paint, paint: rk === 'lobster' ? paint : undefined }, r.o, more); if (opts.paint === undefined) delete opts.paint;
  const lit = state === 'dark' ? {} : { glass: r.glass, lamps: state === 'underway' ? UNDERWAY : [] };
  const q = H.render({ name, file: r.file, api: r.api || ((c) => c[r.g]), nudge: r.nudge, asset: r.asset, draft: r.draft, dir, opts, lit, cargo, back: r.back, patch: r.patch, patchMat: r.patchMat, overlay: r.over ? { file: r.over.file, call: (c) => r.over.call(c, dir) } : null });
  const c = crop(q.W, q.H, i => q.day[i * 4 + 3]), wy = q.cy - Math.round(q.draft * CE * S), px = q.cx - c.x0, py = wy - c.y0;
  // the true extents, measured on the faces the rig drew (rig frame, metres): overall, with bowsprit, booms, outboard and fittings
  const e = [1e9, -1e9, 1e9, -1e9, -1e9]; for (const f of q.faces) for (const v of f.v) { if (v[0] < e[0]) e[0] = v[0]; if (v[0] > e[1]) e[1] = v[0]; if (v[1] < e[2]) e[2] = v[1]; if (v[1] > e[3]) e[3] = v[1]; if (v[2] > e[4]) e[4] = v[2]; }
  const ext = { L: +(e[3] - e[2]).toFixed(2), W: +(e[1] - e[0]).toFixed(2), H: +e[4].toFixed(2), aboveWater: +(e[4] - q.draft).toFixed(2) };
  let shadow = null; if (o.shadow !== false) { const L = H.kit().CoastalPass.light, ex = Math.ceil(ext.H * 0.66 * S) + 8, ey = Math.ceil(ext.H * 0.24 * S) + 8;   // room for the masts' shadows, east and south
    shadow = shadowOf(L.castShadow({ mdl: q.mdl, C: q.C, W: q.W + ex, H: q.H + ey }, q.sk.day, { z: q.draft }), q.cx, wy); }
  let rows = [1e9, -1]; for (let i = 0; i < q.below.length; i++) if (q.below[i]) { const y = (i / q.W | 0) - c.y0; if (y < rows[0]) rows[0] = y; if (y > rows[1]) rows[1] = y; }
  const [L, W] = r.m, ca = Math.abs(q.C.ct), sa = Math.abs(q.C.st);
  return { name, w: c.w, h: c.h, px, py, day: cut4(q.day, q.W, c), dusk: cut4(q.dusk, q.W, c), glow: cut4(q.glow, q.W, c), below: cut1(q.below, q.W, c), shadow,
    waterline: { kind: 'mask', draftM: q.draft, rows, belowPx: q.stats.nb, source: r.asset ? r.asset + 'HullMesh.asset RestingDraftMeters' : 'rig DWL' },
    rig: path.basename(r.file), global: r.g, dir, bow: BOW[dir], scheme: paint, state, metres: { L, W, H: ext.H }, extentM: ext, footprintPx: { w: Math.round((L * sa + W * ca) * S), d: Math.round((L * ca + W * sa) * SE * S) },
    lamps: q.lamps.filter(l => l.px).map(l => ({ x: l.x - c.x0, y: l.y - c.y0, kind: l.kind, lit: l.lit, colour: l.colour })), stats: q.stats };
}

// ============================ WHARF RIG PASS 2 =============================================================================
const J = { nx: 'join', px: 'join' }, BASE = { tideRange: RANGE, ppu: 32, flat: true, bed: -1.6 };
const NONE = { ladder: 0, fender: 0, cleat: 0, bollard: 0, ring: 0 };
const lampPost = (x, y) => ({ kind: 'lampPost', x, y, rot: 0 }), dockLight = (x, y) => ({ kind: 'dockLight', x, y, rot: 0 });
/* one fitting on its own: the rig's own builder, drawn by the rig's own frame and light. The catwalk family has no fittings
   pass, so its builder is borrowed for the length of the call when the options carry `cityPiece`. */
function installPieces() { const c = ctx(); if (c.__city) return c; c.__city = 1; const G = c.WharfGeo2, M = c.MarinaGeo, old = G.FAMILIES.catwalk.build, V = c.WharfVerbs2 || c.WharfVerbs || null;
  G.FAMILIES.catwalk.build = function (out, s, T) { const p = s.cityPiece; if (!p) return old.call(this, out, s, T); G.CTX.grp = 0; const z = s.deckZ;
    if (p.k === 'ladder') G.ladderAt(out, 0, 0, 1, z, T, s); else if (p.k === 'tyre') G.tyreAt(out, 0, 0, 1, z, z - 0.75, T, s); else if (p.k === 'foam') G.foamAt(out, 0, 0, 1, z - 0.6, T, s);
    else if (p.k === 'bollard') G.bollardAt(out, 0, 0, 0); else if (p.k === 'cleat') G.cleatAt(out, 0, 0, 0, 0); else if (p.k === 'ring') G.ringAt(out, 0, 0, 0);
    else if (p.k === 'fix') M.place(out, s, 0, 0, { kind: p.kind, x: 0, y: 0, rot: p.rot || 0 });
    else if (p.k === 'line') { const n = Math.max(6, Math.round(Math.hypot(p.b[0] - p.a[0], p.b[1] - p.a[1], p.b[2] - p.a[2]) * 2)); G.at('line', 0, 0); M.sagLine(out, p.a, p.b, p.sag || 0, n, 'rope', p.r || 0.024); }
    for (const f of out) if (!f.part) f.part = 'piece'; };
  return c; }
const PC = (k, extra) => Object.assign({ fam: 'catwalk', dir: 4, tide: 0, piece: Object.assign({ k }, extra || {}) });
const Q = (key, o, more) => Object.assign({ fam: key, dir: 4, o: Object.assign({ ends: J, width: 4 }, o), tile: true, face: true }, more || {});
const W = {
  // the quay wall, seen from the water. 18 m (576 px) or 15 m (480 px) a module; ends joined, so modules butt.
  quay_concrete: Q('concreteQuay', { stage: 'seasoned' }), quay_concrete_plain: Q('concreteQuay', { stage: 'seasoned', fittings: NONE, fixtures: [], variant: 2 }),
  quay_concrete_lamps: Q('concreteQuay', { stage: 'seasoned', variant: 1, marina: { items: [lampPost(-6, -1.0), lampPost(3, -1.0)] } }),
  quay_block: Q('blockQuay', { stage: 'seasoned' }), quay_block_plain: Q('blockQuay', { stage: 'seasoned', fittings: NONE, fixtures: [], variant: 2 }),
  quay_steel: Q('torbayQuay', { stage: 'weathered' }), quay_timber: Q('timberQuay', { stage: 'weathered' }),
  // a jetty running south out of the quay (its long axis turned to the camera) and a concrete-decked one for bigger hulls
  jetty_timber: { fam: 'tallPier', dir: 2, o: { bays: 6, bayLen: 2.8, width: 4.2, ends: { px: 'join' }, stage: 'seasoned', marina: { items: [dockLight(-7.9, 1.7), dockLight(-7.9, -1.7)] } }, root: 'px' },
  jetty_short: { fam: 'tallPier', dir: 2, o: { bays: 3, bayLen: 2.8, width: 3.0, ends: { px: 'join' }, stage: 'seasoned' }, root: 'px' },
  jetty_steel: { fam: 'steelPier', dir: 2, o: { bays: 6, bayLen: 3.0, width: 6.0, ends: { px: 'join' }, stage: 'seasoned' }, root: 'px' },
  dolphin_timber: { fam: 'timberDolphin', dir: 4, o: {} }, dolphin_breasting: { fam: 'breastingDolphin', dir: 4, o: {} }, dolphin_mooring: { fam: 'mooringDolphin', dir: 4, o: {} },
  marina_float: { park: { gang: true }, dir: 4 }, marina_float_nogang: { park: { gang: false }, dir: 4 },
  piece_ladder: Object.assign(PC('ladder'), { tide: TIDE, face: true }), piece_tyre: Object.assign(PC('tyre'), { tide: TIDE, face: true }), piece_foam_fender: Object.assign(PC('foam'), { tide: TIDE, face: true }),
  piece_bollard: PC('bollard'), piece_cleat: PC('cleat'), piece_ring: PC('ring'), piece_ringpost: PC('fix', { kind: 'ringPost' }), piece_docklight: PC('fix', { kind: 'dockLight' }), piece_lamppost: PC('fix', { kind: 'lampPost' }),
  piece_dockbox: PC('fix', { kind: 'dockBox' }), piece_pedestal: PC('fix', { kind: 'pedestal2' }),
};
/* the Park basin landing: the marina kit's composite walkway along the quay, four fingers toward the camera, a 9 m gangway.
   Harbour frame: the quay face is y = 0, water +y (toward the camera at dir 4). */
function parkHarbour(c, gang) { const K = c.WharfRig2Kit, id = 'cityPark' + (gang ? 'G' : ''); if (K.HARBOURS[id]) return id; const fb = 0.48, bays = 8, bl = 3.0, hx = bays * bl / 2, wide = 2.5, L = 9, span = Math.sqrt(L * L - Math.pow(DECK - TIDE - fb, 2)), y0 = gang ? +(span - 0.5).toFixed(2) : 0, X = [-11.4, -5.7, 0, 5.7, 11.4];
  const walk = { id: 'walk', key: 'float', at: [0, y0 + wide / 2], rot: 0, grp: 1, o: { hull: 'composite', bays, bayLen: bl, width: wide, freeboard: fb, faces: [], fixtures: [], guideFace: 'shore', swimLadder: true, chain: false, curb: 'wood', tideRange: RANGE,
    marina: { conduits: ['water'], items: [dockLight(-8.6, -1.05), dockLight(-2.8, -1.05), dockLight(2.8, -1.05), dockLight(8.6, -1.05), { kind: 'ringPost', id: 'ring', x: 8.0, y: -0.7, rot: Math.PI }, { kind: 'dockBox', id: 'box', x: -5.2, y: -0.65, rot: Math.PI }], cleats: [] } } };
  const mods = [walk]; X.forEach((x, k) => { const i = Math.max(0, Math.min(bays, Math.round((x + hx) / bl))), len = 7.2, mid = k > 0 && k < X.length - 1;
    mods.push(K.snap(walk, 'water' + i, { id: 'finger' + k, key: 'finger', o: { hull: 'composite', bays: 3, bayLen: 2.4, width: 1.2, faces: [], fixtures: [], guideFace: 'end', tideRange: RANGE,
      marina: { items: [{ kind: 'pedestal2', id: 'ped' + k, x: -len / 2 + 1.6, y: 0, rot: Math.PI / 2 }], cleats: [[-2.9, 1], [0, 1], [3.1, 1], [-2.9, -1], [0, -1], [3.1, -1]].map(([cx, s]) => ({ x: cx, y: s * 0.30, side: s })) } } }, 'nx', { slide: +(x - (-hx + i * bl)).toFixed(3) })); });
  const gangs = gang ? [{ id: 'gangway', hinge: [0, 0, DECK], u: [0, 1], L, W: 1.24, floatGrp: 1, land: [0, +(span + 0.1).toFixed(2)] }] : [];
  K.define(id, { label: 'Park basin landing', tideRange: RANGE, bed: () => -1.6, layout: () => ({ mods, gangs, lines: [] }), city: { y0, wide, X, len: 7.2, slips: [-8.55, -2.85, 2.85, 8.55] } }); return id; }
/* the kits rim the up-facing silhouette edges of a backlit piece at dusk (1 px of the sky's key colour). A module that butts
   against the next, or against the plaza behind it, has no silhouette there, so the rim is off unless opts.rim asks for it. */
const noRim = (sky, on) => on ? sky : Object.assign({}, sky, { sunV: [sky.sunV[0], sky.sunV[1], 0] });
const EMIT = { lamp: '#ffe7ad', bulb: '#ffd185', win: '#ffc36a' };
function wharfCell(name, o) { const spec = W[name], c = installPieces(), WR = c.WharfRig2, sk = H.skies(), tide = spec.tide === 0 ? 0 : (o.tide != null ? +o.tide : TIDE); let key = spec.fam, opt;
  if (spec.park) { key = 'harbour:' + parkHarbour(c, spec.park.gang); opt = Object.assign({}, BASE, { dir: spec.dir, tide }); }
  else if (spec.piece) opt = Object.assign({}, BASE, { dir: spec.dir, tide, deckZ: DECK, cityPiece: Object.assign({}, spec.piece, o.piece) }); else opt = Object.assign({}, BASE, { dir: spec.dir, tide, deckZ: DECK }, spec.o);
  const fr = WR.frame(key, opt), gb = fr.gb, N = fr.w * fr.h, lo = { flat: true, outline: false }, day = WR.relight(fr, sk.day, lo), dusk = WR.relight(fr, noRim(sk.dusk, o.rim), lo), mats = fr.mdl.matKeys, C = fr.C;
  const P = (p) => { const xr = p[0] * C.ct - p[1] * C.st, yr = p[0] * C.st + p[1] * C.ct; return [Math.round(fr.px + xr * S), Math.round(fr.py - (yr * SE + p[2] * CE) * S)]; };
  const below = new Uint8Array(N), glow = new Uint8ClampedArray(N * 4), water = !(spec.piece && spec.tide === 0); let any = false; const lamps = new Map();
  for (let i = 0; i < N; i++) { if (!day[i * 4 + 3]) continue; if (water && gb.Z[i] < tide - 1.2) { day[i * 4 + 3] = dusk[i * 4 + 3] = 0; continue; } if (water && gb.Z[i] < tide) below[i] = 1; const e = EMIT[mats[gb.mi[i]]]; if (e) { const k = h2r(e); glow.set([k[0], k[1], k[2], 255], i * 4); any = true; } }
  if (any) blobs(glow, fr.w, fr.h).forEach((b, k) => lamps.set(k, b));
  const kindAt = (b) => { let best = null; for (const l of lampPoints(fr, tide)) { const q = P(l.p), d = Math.hypot(q[0] - b.x, q[1] - b.y); if (!best || d < best.d) best = { d, kind: l.kind }; } return best ? best.kind : (spec.piece && spec.piece.kind) || 'lamp'; };
  let cr = crop(fr.w, fr.h, i => day[i * 4 + 3]); const s = fr.s, T = !spec.park && !spec.piece;
  if (spec.tile) cr = { x0: fr.px - Math.round(s.L * 16), y0: cr.y0, w: Math.round(s.L * 32), h: cr.h };
  // the pivot on the water plane: the module centre; for a wall (spec.face) the foot of the water face; for a jetty its root
  const facePt = spec.piece ? [0, 0, tide] : spec.park ? [0, 0, tide] : spec.face ? [0, s.W / 2, tide] : spec.root ? [s.L / 2, 0, tide] : [0, 0, tide], pv = P(facePt), rel = (p) => { const q = P(p); return [q[0] - cr.x0, q[1] - cr.y0]; };
  const anchors = {}; if (T && spec.tile) Object.assign(anchors, { copingLeft: rel([s.L / 2, s.W / 2, s.deckZ]), copingRight: rel([-s.L / 2, s.W / 2, s.deckZ]), deckBack: rel([0, -s.W / 2, s.deckZ]), waterAtFace: rel([0, s.W / 2, tide]) });
  if (T && spec.root) Object.assign(anchors, { rootDeck: rel([s.L / 2, 0, s.deckZ]), tipDeck: rel([-s.L / 2, 0, s.deckZ]), rootWater: rel([s.L / 2, 0, tide]), tipWater: rel([-s.L / 2, 0, tide]) });
  if (T && !spec.tile && !spec.root) Object.assign(anchors, { top: rel([0, 0, s.deckZ]) });
  if (spec.park) { const D = c.WharfRig2Kit.HARBOURS[key.slice(8)].city; if (spec.park.gang) anchors.gangwayHinge = rel([0, 0, DECK]); D.slips.forEach((x, k) => { anchors['slip' + (4 - k)] = rel([x, D.y0 + D.wide + 0.6 + 4.7, tide]); }); D.X.forEach((x, k) => { anchors['fingerTip' + (5 - k)] = rel([x, D.y0 + D.wide + D.len, tide + 0.48]); }); }
  const P2 = fr.mdl.P; if (T && spec.tile && P2) { anchors.bollards = P2.bollards.map(b => rel([b.x, b.y, s.deckZ + 0.7])); anchors.cleats = P2.cleats.map(b => rel([b.x, b.y, s.deckZ + 0.2])); anchors.ladders = P2.ladders.map(b => rel([b.x, s.W / 2, s.deckZ])); anchors.tyres = P2.tyres.map(b => rel([b.x, s.W / 2, s.deckZ - 1])); }
  let shadow = null; if (o.shadow !== false && !(spec.piece && spec.piece.k === 'line')) { const sh = WR.castShadow(fr, sk.day, water ? {} : { z: 0 }); shadow = shadowOf(spec.tile ? wrap(sh, cr.x0, cr.w) : sh, pv[0], pv[1]); }
  const dims = spec.park ? { L: 24.0 + 0, W: spec.park.gang ? 18.3 : 9.7, H: DECK } : spec.piece ? null : { L: +s.L.toFixed(2), W: s.W, H: s.deckZ };
  return { name, w: cr.w, h: cr.h, px: pv[0] - cr.x0, py: pv[1] - cr.y0, day: cut4(day, fr.w, cr), dusk: cut4(dusk, fr.w, cr), glow: any ? cut4(glow, fr.w, cr) : null, below: cut1(below, fr.w, cr), shadow,
    waterline: water ? { kind: 'mask', tideM: tide, deckM: DECK, tideRangeM: RANGE, showingM: +(DECK - tide).toFixed(2), drawnBelowM: 1.2 } : null, rig: spec.park ? 'nmc-marina-kit + wharfRig2 kit' : 'wharf-rig-kit-v2/wharfRig2 ' + key + (spec.piece ? ' part ' + (spec.piece.kind || spec.piece.k) : ''),
    dir: spec.dir, metres: dims, tilePx: spec.tile ? Math.round(s.L * 32) : null, pivotIs: spec.face ? 'foot of the water face at the waterline' : spec.root ? 'the jetty root (its joined, north end) on the water plane' : spec.park ? (spec.park.gang ? 'the foot of the quay wall under the gangway hinge, on the water plane' : 'the middle of the walkway\u2019s north edge, on the water plane') : water ? 'centre, on the water plane' : 'centre, on the deck it stands on',
    anchors, lamps: [...lamps.values()].map(b => ({ x: Math.round(b.x) - cr.x0, y: Math.round(b.y) - cr.y0, kind: kindAt(b), lit: true, colour: EMIT.lamp })) };
}
/* a tile's shadow: what falls past its east end is what its west neighbour throws onto it, so it is folded back in */
function wrap(sh, x0, w) { const lv = new Uint8Array(w * sh.h); for (let y = 0; y < sh.h; y++) for (let x = 0; x < sh.w; x++) { const v = sh.lv[y * sh.w + x]; if (!v) continue; const k = (((x + (sh.x0 || 0) - x0) % w) + w) % w, i = y * w + k; if (v > lv[i]) lv[i] = v; } return { w, h: sh.h, x0, y0: sh.y0 || 0, lv }; }
/* the marina kit records every lamp it places (module frame); put them in the drawing's frame */
function lampPoints(fr, tide) { const out = []; for (const m of (fr.mdl.modules || [])) { const s = m.s || {}, c0 = Math.cos(m.rot || 0), s0 = Math.sin(m.rot || 0), at = m.at || [0, 0]; for (const l of (s._lamps || [])) { const q = l.p || [l.x, l.y, l.z]; out.push({ p: [at[0] + q[0] * c0 - q[1] * s0, at[1] + q[0] * s0 + q[1] * c0, q[2] + (m.grp ? tide : 0)], kind: l.kind || (l.meta && l.meta.kind) || 'lamp' }); } } return out; }
function blobs(g, w, h) { const seen = new Uint8Array(w * h), out = []; for (let i = 0; i < w * h; i++) { if (!g[i * 4 + 3] || seen[i]) continue; const st = [i]; seen[i] = 1; let n = 0, sx = 0, sy = 0; while (st.length) { const k = st.pop(), x = k % w, y = k / w | 0; n++; sx += x; sy += y; for (let dy = -2; dy <= 2; dy++) for (let dx = -2; dx <= 2; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const j = Y * w + X; if (g[j * 4 + 3] && !seen[j]) { seen[j] = 1; st.push(j); } } } out.push({ x: sx / n, y: sy / n, n }); } return out; }

// ============================ NINE MILE CREEK SET PIECES ====================================================================
const MSL = RANGE / 2, WL = +(TIDE - MSL).toFixed(2);                 // the set pieces' heights are above mean sea level: the water stands at +0.9
const N = {
  wall_granite: { key: 'riverWall', dir: 0, o: { len: 8, foot: -0.6, top: 3.0, cap: 0.2, rail: true, weep: 3.2 }, water: WL, tile: 256, metres: { L: 8, W: 0.9, H: 3.2 } },
  wall_granite_norail: { key: 'riverWall', dir: 0, o: { len: 8, foot: -0.6, top: 3.0, cap: 0.2, rail: false, weep: 3.2 }, water: WL, tile: 256, metres: { L: 8, W: 0.9, H: 3.2 } },
  landing_steps: { key: 'wallStairs', dir: 0, o: { rise: 3.2, width: 2.4, going: 0.28 }, water: WL, metres: { L: 3.0, W: 4.8, H: 3.2 } },
  harbour_light_red: { key: 'harbourLight', dir: 4, o: { colour: 'red' }, metres: { L: 1.8, W: 1.8, H: 5.9 }, lamp: WG.MARKER.red }, harbour_light_green: { key: 'harbourLight', dir: 4, o: { colour: 'green' }, metres: { L: 1.8, W: 1.8, H: 5.9 }, lamp: WG.MARKER.green },
  life_ring_post: { key: 'lifeRingPost', dir: 4, o: {}, metres: null }, promenade_lamp: { key: 'boardwalkLamp', dir: 4, o: {}, metres: null, lamp: '#ffe7ad' }, promenade_bench: { key: 'bench', dir: 4, o: {}, metres: null },
};
function setPiece(name, o) { const spec = N[name], c = ctx(), A = c.NmcSetPieces, sk = H.skies(), wl = spec.water == null ? null : (o.tide != null ? +o.tide - MSL : spec.water), op = Object.assign({}, spec.o, { flat: true, flatPass: true, lit: 0, outline: false });
  const r = A.render(spec.key, spec.dir, Object.assign({ sky: sk.day }, op)), fr = r.frame, day = A.relight(fr, sk.day, { lit: 0, flatPass: true }), dusk = A.relight(fr, noRim(sk.dusk, o.rim), { lit: 0, flatPass: true }), gb = fr.gb, w = r.w, h = r.h, n = w * h, below = new Uint8Array(n), glow = new Uint8ClampedArray(n * 4); let any = false;
  for (let i = 0; i < n; i++) { if (!day[i * 4 + 3]) continue; if (wl != null && gb.Z[i] < wl) below[i] = 1; const em = fr.mdl.EM[gb.em[i]]; if (em && spec.lamp) { const k = h2r(spec.lamp); glow.set([k[0], k[1], k[2], 255], i * 4); any = true; } }
  let cr = crop(w, h, i => day[i * 4 + 3]); if (spec.tile) cr = { x0: r.px - spec.tile / 2, y0: cr.y0, w: spec.tile, h: cr.h }; const wy = r.py - Math.round((wl || 0) * CE * S), sh = o.shadow === false ? null : A.castShadow(fr, sk.day, wl != null ? { z: wl } : {}), z = wl || 0;
  return { name, w: cr.w, h: cr.h, px: r.px - cr.x0, py: wy - cr.y0, day: cut4(day, w, cr), dusk: cut4(dusk, w, cr), glow: any ? cut4(glow, w, cr) : null, below: cut1(below, w, cr), shadow: sh ? shadowOf(spec.tile ? wrap(sh, cr.x0, cr.w) : sh, r.px, wy) : null,
    waterline: wl == null ? null : { kind: 'mask', aboveMeanSeaM: +wl.toFixed(2), showingM: +(3.2 - wl).toFixed(2) }, rig: 'NmcSetPieces.' + spec.key, version: A.VERSION, dir: spec.dir, metres: spec.metres, tilePx: spec.tile || null, pivotIs: wl == null ? 'centre on the ground' : 'centre of the wall face at the waterline',
    anchors: {}, lamps: any ? blobs(glow, w, h).map(b => ({ x: Math.round(b.x) - cr.x0, y: Math.round(b.y) - cr.y0, kind: spec.key, lit: true, colour: spec.lamp })) : [] };
}

/* a mooring line between two points, in the frame of a deck or wharf cell: metres, +x EAST, +y SOUTH (toward the camera),
   z above chart datum. Returns a cell whose pivot is point `from`. */
function line(from, to, sag, o) { const f = (p) => [-p[0], p[1], p[2]], c0 = wharfCellLine(f(from), f(to), sag == null ? 0.25 : sag, o || {}); return c0; }
function wharfCellLine(a, b, sag, o) { W.__line = PC('line', { a, b, sag, r: o.r }); const c = wharfCell('__line', { shadow: false }); delete W.__line; const C = { x: 0 }; c.name = 'line'; const dx = -a[0] * S, dy = a[1] * SE * S - a[2] * CE * S; c.px += Math.round(dx); c.py += Math.round(dy); c.pivotIs = 'the `from` end'; return c; }

const VERS = {}; function version(rel) { if (VERS[rel] === undefined) { try { VERS[rel] = cp.execFileSync('git', ['-C', RIGS, 'log', '-1', '--format=%h %as', '--', rel], { encoding: 'utf8' }).trim(); } catch (e) { VERS[rel] = null; } } return VERS[rel]; }
const list = () => Object.keys(B).concat(Object.keys(W), Object.keys(N));
/* {name,w,h,px,py, day,dusk,glow RGBA, below Uint8 (1 = under the water at the stated tide or draft), waterline, shadow{w,h,px,py,mask}, metres, lamps, anchors, rig, version}
   (px,py) = the pivot on the water plane (boats: amidships on the centreline). opts: tide (m above datum, wharf cells), state 'underway'|'moored'|'dark' (boats), shadow false */
function make(name, o) { o = o || {}; const c = B[name] ? boat(name, o) : W[name] ? wharfCell(name, o) : N[name] ? setPiece(name, o) : null; if (!c) throw new Error('no cell ' + name + ' (see list())');
  const rel = B[name] ? (R[B[name][0]].file === BARGE ? null : R[B[name][0]].file) : W[name] ? 'wharf-rig-kit-v2/wharfRig2.js' : 'nmc-set-pieces-kit/nmcSetPieces.js'; const v = rel && path.isAbsolute(rel) ? '1.0.0' : rel ? version(rel) : 'origin/feat/barge-hull (unmerged)'; c.version = (c.version ? c.version + ', ' : '') + v; return c; }
module.exports = { list, make, line, BOATS: B, WHARF: W, SETPIECES: N, TIDE, RANGE, DECK, H };

if (require.main === module) { const out = path.resolve(process.argv[2] || 'out'), names = process.argv.slice(3); fs.mkdirSync(out, { recursive: true });
  for (const q of (names.length ? names : list())) { const [n, state] = q.split(':'), t = Date.now(), c = make(n, state ? { state } : {});
    fs.writeFileSync(path.join(out, n + '.png'), png(c.w, c.h, c.day)); fs.writeFileSync(path.join(out, n + '-dusk.png'), png(c.w, c.h, c.dusk)); if (c.glow) fs.writeFileSync(path.join(out, n + '-glow.png'), png(c.w, c.h, c.glow)); else fs.rmSync(path.join(out, n + '-glow.png'), { force: true });
    const g = (m, k) => { const r = new Uint8ClampedArray(m.length * 4); for (let i = 0; i < m.length; i++) if (m[i]) r.set([m[i] * k, m[i] * k, m[i] * k, 255], i * 4); return r; };
    fs.writeFileSync(path.join(out, n + '-below.png'), png(c.w, c.h, g(c.below, 255))); if (c.shadow) fs.writeFileSync(path.join(out, n + '-shadow.png'), png(c.shadow.w, c.shadow.h, g(c.shadow.mask, 80)));
    const facts = Object.assign({}, c); for (const k of ['day', 'dusk', 'glow', 'below']) delete facts[k]; facts.hasGlow = !!c.glow; if (c.shadow) facts.shadow = { w: c.shadow.w, h: c.shadow.h, px: c.shadow.px, py: c.shadow.py, levels: c.shadow.levels };
    fs.writeFileSync(path.join(out, n + '.json'), JSON.stringify(facts, null, 1)); console.log(n, c.w + 'x' + c.h, 'pivot', c.px + ',' + c.py, c.bow || '', Date.now() - t + 'ms'); } }
