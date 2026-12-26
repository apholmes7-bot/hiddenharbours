/* THE DECK STATIONS: seven places to work on a pot boat, one person to a place.
     bait     the bait table and its tub           rail    the pot hauler and the pot's table at the rail (what the boat has; here: line, pot, coil)
     sort     the sorting table and the measure    band    the banding table and its bands
     keep     the live crates                      stack   the stack of pots                  wheel   the wheel (what the boat has; here: its becket)
   Each has three states: empty, worked (someone is at it), full.
   THE FRAME of a station: metres, 0 on the deck under the middle of its footprint, +y the way its worker faces, +x to the worker's right.
   The worker's feet are at STAND, facing +y.  Where a station goes on a boat is that boat's own data (data/boats/<hull>.json): place(spot) turns
   the frame into the boat's.
     DeckStations.LIST, .SPEC[id]                   sizes, stand, heights, what one does there
     DeckStations.faces(id, state, o)               flat faces.  o, for what stands between two states, or is in someone's hand:
         bait { bags: 0..4, level: metres }   rail { noWarp, drop: metres the pot still hangs below the davit's end of its way, noPot }
         sort { noGauge }   band { noTool }   keep { count: 0..8, below: shut crates under it }   stack { tiers: 0..5, wetTop: the top one still wet }
     DeckStations.slots(id, state, o)               where a caught or a banded animal lies: the game puts its own there
     DeckStations.mats(id, state, o)                the materials of those faces only, 11 at most (a mesh of the game takes 16; MATS has all of them)
     DeckStations.CELLS[id], .W .H .pivot .KEY .PX .GAIN .BIAS .LN .BAYER .origin() .footprint(id)     what the mesh baker reads
   Pots are deck-crate-kit's wooden pot and the crate is catch-storage-1's open one: loaded, never redrawn.  Only the lid of a shut one is drawn here.
   Loads after isoSolid.js, deckPotRig.js, stationSolid.js and crateOpen.js.   Exposes globalThis.DeckStations. */
(function (root) {
  'use strict';
  const S = root.StationSolid, POT = root.DeckPot, CR = root.DeckCrateOpen, STATES = ['empty', 'worked', 'full'];
  const R = {
    TOP: ['#5b7873', '#74928b', '#8dada4', '#a6c4ba', '#bdd6cc'],      // pale sea-green table plastic: darker than her white washboards, lighter than any lobster
    FRAME: ['#3a4a50', '#4d5f65', '#64777c', '#7f9195', '#9dadae'],    // galvanised legs
    BOARD: ['#6b4e2f', '#86653f', '#a27e52', '#bb9767', '#cfae7e'],    // the cutting board
    TUB: ['#17375a', '#214a74', '#2f618f', '#447ba9', '#6598c0'],      // the blue bait tub
    INSIDE: ['#0f2338', '#152d47', '#1c3a5a', '#25496d', '#2f5a82'],
    BAIT: ['#4b5a63', '#677882', '#87989f', '#a9b8bc', '#cfdadb'],     // herring
    RED: ['#4a1512', '#6b1f19', '#8c2c22', '#ab3f30', '#c4594a'],      // a cut side of it
    BAG: ['#1c4331', '#285b43', '#377557', '#4c8f6d', '#69aa87'],      // knitted bait bags
    BAND: ['#7c1a15', '#a8241b', '#cf3626', '#e2573c', '#ee7a55'], BLUE: ['#1b3a66', '#26508a', '#3568ab', '#4f83c4', '#76a2d8'],
    BRASS: ['#6b4f16', '#8d6a20', '#b0892d', '#cfa841', '#e6c766'],    // the measure
    STEEL: ['#3b464b', '#59666b', '#7c8a8e', '#a2afb1', '#c9d2d2'],
    WET: ['#12150f', '#191c13', '#212418', '#2a2d1e', '#343825'],         // the dark lower layer of a filled crate
    SKID: ['#1d140d', '#2a1e14', '#392a1c', '#4a3826', '#5d4831'],
    LINE: ['#5e4f18', '#7d6a22', '#9c852c', '#b89f3a', '#d1b84f'], BECKET: ['#77705f', '#8f8874', '#a9a28b', '#c3bca5', '#dad4be'],
  };
  const MATS = {}; for (const k in R) MATS[k] = { ramp: R[k], off: 0 };
  for (const k in POT.RAMPS) { MATS['POT_' + k] = { ramp: POT.RAMPS[k], off: 0 }; MATS['WET_' + k] = POT.mats(true)[k]; }
  for (const k in CR.materials) MATS['CRATE_' + k] = { ramp: CR.materials[k], off: 0 };

  /* what each is, in metres.  foot: across the worker, and away from the worker; top: the height one works at; stand: the feet, from the middle */
  const SPEC = {
    bait: { name: 'Bait table and tub', jobs: ['bait'], foot: [1.10, 0.50], top: 0.84, stand: [-0.04, -0.47], tub: { at: [0.32, -0.02], r: 0.23, h: 0.70 }, holds: { empty: 'clean board, empty bags at hand, empty tub', worked: 'tub half down, herring on the board, one bag filled', full: 'tub brim full, four filled bags in a row' } },
    rail: { name: 'Rail and pot hauler', jobs: ['haul', 'land', 'pick'], foot: [1.10, 0.56], top: 0.72, stand: [-0.54, -0.51], stand2: [0.10, -0.51], stand3: [-0.14, -0.51], holds: { empty: 'bare table, warp coiled', worked: 'warp in the block, the pot under water or on its way up', full: 'the pot on the table' } },
    sort: { name: 'Sorting table and measure', jobs: ['measure', 'throw_back'], foot: [0.80, 0.46], top: 0.80, stand: [0, -0.48], holds: { empty: 'clean table, measure on its hook', worked: 'measure in use, a lobster and a crab to go through', full: 'five animals waiting' } },
    band: { name: 'Banding table', jobs: ['band'], foot: [0.70, 0.43], top: 0.84, stand: [0, -0.47], holds: { empty: 'bands in their tray, tool laid by', worked: 'one lobster, one claw banded', full: 'four banded and waiting for the crate' } },
    keep: { name: 'Live crates', jobs: ['stow'], foot: [0.72, 0.56], top: 0.80, stand: [0, -0.54], holds: { empty: 'an open crate with nothing in it, on a shut one', worked: 'the open crate part full', full: 'the open crate full to the brim' } },
    stack: { name: 'Stack of pots', jobs: ['stack'], foot: [1.20, 0.69], top: 0.44, stand: [0, -0.62], step: POT.STACK.step_m, pot: [1.128, 0.689, 0.51], tiers: { empty: 0, worked: 2, full: 4 }, holds: { empty: 'two stops on the deck', worked: 'two pots', full: 'four pots' } },
    wheel: { name: 'Wheel', jobs: ['steer'], foot: [0.40, 0.20], top: 0.79, stand: [0, 0], sit: [0, 0.687], holds: { empty: 'the wheel free', worked: 'someone steering, seated: rig 13 has the clip already (drive_helm_express_cruiser: this seat and wheel height)', full: 'the wheel held by its becket' } },
  };
  const LIST = Object.keys(SPEC);

  /* ---- the parts ---- */
  const table = (P, w, d, top, x) => { x = x || 0; P.part = 'legs'; for (const a of [-1, 1]) for (const b of [-1, 1]) P.box(x + a * (w / 2 - 0.05) - 0.03, x + a * (w / 2 - 0.05) + 0.03, b * (d / 2 - 0.05) - 0.03, b * (d / 2 - 0.05) + 0.03, 0, top - 0.05, 'FRAME', -0.4); P.box(x - w / 2 + 0.05, x + w / 2 - 0.05, -d / 2 + 0.05, d / 2 - 0.05, 0.20, 0.24, 'FRAME', -1); P.part = 'top'; P.box(x - w / 2, x + w / 2, -d / 2, d / 2, top - 0.07, top, 'TOP', -0.9, { bt: 0 }); };
  const lip = (P, x0, x1, y0, y1, z, h, sides) => { const t = 0.035; P.part = 'lip'; if (sides.includes('l')) P.box(x0, x0 + t, y0, y1, z, z + h, 'TOP', -0.7, { bt: 0.3 }); if (sides.includes('r')) P.box(x1 - t, x1, y0, y1, z, z + h, 'TOP', -0.7, { bt: 0.3 }); if (sides.includes('f')) P.box(x0, x1, y1 - t, y1, z, z + h, 'TOP', -0.7, { bt: 0.3 }); if (sides.includes('n')) P.box(x0, x1, y0, y0 + t, z, z + h, 'TOP', -0.7, { bt: 0.3 }); };
  /* one herring: a body with a pale belly and a tail, 0.24 m; cut: a red end */
  const herring = (P, x, y, z, deg, o) => { o = o || {}; const m = S.mover(deg, [x, y, z]), Q = S.pen(); Q.part = 'bait'; const L = o.cut ? 0.12 : 0.24; Q.box(-L / 2, L / 2, -0.032, 0.032, 0, 0.045, 'BAIT', -0.6, { bt: 0.2 }); if (o.cut) Q.box(L / 2, L / 2 + 0.03, -0.032, 0.032, 0, 0.045, 'RED', 0.4); else Q.box(-L / 2 - 0.05, -L / 2, -0.045, 0.045, 0.01, 0.03, 'BAIT', -1.2); P.put(Q.F, m, { part: 'bait' }); };
  const bag = (P, x, y, z, deg) => { const Q = S.pen(); Q.box(-0.055, 0.055, -0.075, 0.055, 0, 0.09, 'BAG', -0.3, { bt: 0.6 }); Q.box(-0.02, 0.02, 0.055, 0.10, 0.03, 0.07, 'BECKET', 0); P.put(Q.F, S.mover(deg || 0, [x, y, z]), { part: 'bag' }); };
  const knife = (P, x, y, z, deg) => { const Q = S.pen(); Q.box(-0.02, 0.02, 0, 0.17, 0, 0.012, 'STEEL', 1); Q.box(-0.022, 0.022, -0.11, 0, 0, 0.03, 'SKID', 0.4); P.put(Q.F, S.mover(deg, [x, y, z]), { part: 'knife', one: false }); };
  /* the measure: a brass bar with two jaws, 83 mm between them, laid flat; the bar is drawn as wide as two pixels so that it is seen */
  const GAUGE = { jaw: 0.083, long: 0.17 };
  const gauge = (P, m) => { const Q = S.pen(); Q.box(-GAUGE.long / 2, GAUGE.long / 2, -0.03, 0.03, 0, 0.014, 'BRASS', 0.4); for (const s of [-1, 1]) Q.box(s * 0.055 - 0.0135, s * 0.055 + 0.0135, 0.03, 0.085, 0, 0.014, 'BRASS', 0.8); P.put(Q.F, m, { part: 'gauge' }); };
  /* the banding tool: two long steel jaws and red grips, 0.24 m */
  const pliers = (P, x, y, z, deg) => { const Q = S.pen(); Q.box(-0.02, 0.02, 0.0, 0.12, 0, 0.02, 'STEEL', 0.6); Q.box(-0.05, -0.012, -0.13, 0.0, 0, 0.025, 'BAND', 0); Q.box(0.012, 0.05, -0.13, 0.0, 0, 0.025, 'BAND', 0.4); P.put(Q.F, S.mover(deg, [x, y, z]), { part: 'tool' }); };
  const coil = (P, x, y, z, r, turns) => { P.part = 'coil'; for (let t = 0; t < turns; t++) { const q = r - 0.045 * (t % 2), n = 12, zz = z + 0.03 + t * 0.035, p = Array.from({ length: n + 1 }, (_, i) => [x + q * Math.cos(2 * Math.PI * i / n), y + q * Math.sin(2 * Math.PI * i / n), zz]); P.line(p, 0.028, 'LINE', -0.2, { one: false }); } };
  const pot = (P, m, wet) => P.put(POT.faces(!!wet).map((f) => Object.assign({}, f, { mat: (wet ? 'WET_' : 'POT_') + f.mat })), m, { part: 'pot' });
  /* its faces are wound the way they look, so that nothing has to carry a normal of its own */
  const crate = (P, z) => P.put(CR.faces.map((q) => ({ v: S.facing(q.v[2].join() === q.v[3].join() ? q.v.slice(0, 3) : q.v, q.n), mat: 'CRATE_' + q.mat, b: q.tone, db: q.edge || 0 })), ([x, y, zz]) => [x, y, zz + z], { part: 'crate' });
  const lid = (P, z) => { P.part = 'lid'; P.box(-0.36, 0.36, -0.28, 0.28, z - 0.02, z + 0.012, 'CRATE_POST', -1, { top: 'CRATE_LID', bt: -1.6 }); for (const x of [-0.12, 0.12]) P.face([[x - 0.02, -0.23, z + 0.014], [x + 0.02, -0.23, z + 0.014], [x + 0.02, 0.23, z + 0.014], [x - 0.02, 0.23, z + 0.014]], 'CRATE_SEAM', -1.6, [0, 0, 1], { db: 0.02 }); };

  const inCrate = (st, o) => o && o.count != null ? o.count : { empty: 0, worked: 4, full: 8 }[st];

  /* how far out from under the davit the pot hangs: it comes up clear of her side and swings in when it is over the rail */
  const railOut = (drop, g) => (g || SPEC.rail.points).clear * Math.min(1, Math.max(0, drop) / 0.08);
  /* what of a pot is over the water, and where the water stands in it a flat dark face, or one would look through its laths at the sea */
  const afloat = (F, sea, foot) => { const cut = S.above(F, sea); if (foot > sea - 0.07) return cut; const e = [9, -9, 9, -9]; for (const f of cut) if (/^WET_(VOID|SIDE|MID|LIT)$/.test(f.mat)) for (const p of f.v) if (Math.abs(p[2] - sea) < 1e-6) { e[0] = Math.min(e[0], p[0]); e[1] = Math.max(e[1], p[0]); e[2] = Math.min(e[2], p[1]); e[3] = Math.max(e[3], p[1]); } if (e[1] > e[0]) cut.push({ v: [[e[0], e[2], sea], [e[1], e[2], sea], [e[1], e[3], sea], [e[0], e[3], sea]], mat: 'WET_VOID', b: 0, db: 0, part: 'pot' }); return cut; };

  /* ---- the seven ---- */
  const BUILD = {
    /* o.bags: how many filled bags lie in the row; o.level: how high the herring stand in the tub */
    bait(P, st, o) { const q = SPEC.bait, top = q.top, tx = -0.24, w = 0.62; table(P, w, 0.50, top, tx); lip(P, tx - w / 2, tx + w / 2, -0.25, 0.25, top, 0.05, 'fl'); P.part = 'board'; P.box(tx - 0.24, tx + 0.16, -0.20, 0.08, top, top + 0.03, 'BOARD', -0.6, { bt: 0 });
      const fill = o.level != null ? o.level : { empty: 0.05, worked: 0.56, full: 0.66 }[st], bags = o.bags != null ? o.bags : { empty: 0, worked: 1, full: 4 }[st]; P.part = 'tub'; P.drum(q.tub.at[0], q.tub.at[1], 0, q.tub.h, 0.205, q.tub.r, 'TUB', -0.2, 12, { wall: 0.035, br: 0.9, open: { mat: 'INSIDE', b: -0.8, z: fill, fill: st === 'empty' ? 'INSIDE' : 'BAIT', fb: st === 'empty' ? -1 : -1.6 } }); P.part = 'tub'; P.drum(q.tub.at[0], q.tub.at[1], 0.46, 0.50, 0.226, 0.228, 'TUB', 0.8, 12, { bt: 0.8, open: { mat: 'INSIDE', b: -0.8, z: 0.47 } });
      if (st !== 'empty') { const n = st === 'full' ? [[-0.07, 0.07, 20], [0.07, 0.06, 80], [0.0, -0.08, -25], [0.09, -0.05, 130]] : [[0.03, -0.01, 30], [0.0, -0.03, 100]]; for (const [x, y, a] of n) herring(P, q.tub.at[0] + x, y, fill, a); }
      const z = top + 0.03; if (st === 'empty') knife(P, tx - 0.04, -0.04, z, 90); if (st === 'worked') { herring(P, tx - 0.09, 0.02, z, 8); herring(P, tx - 0.13, -0.09, z, 8, { cut: true }); herring(P, tx + 0.05, -0.12, z, 60, { cut: true }); knife(P, tx + 0.10, -0.06, z, 15); }
      /* the empty ones lie flat by the board's near corner, where the left hand finds them */
      if (st !== 'full') { const Q = S.pen(); for (const [x, y, zz, a] of [[-0.18, -0.165, 0, 0], [-0.17, -0.155, 0.02, 14]]) bag(Q, tx + x, y, zz, a); P.put(Q.F.map((f) => Object.assign({}, f, { v: f.v.map((p) => [p[0], p[1], p[2] > 0.05 ? p[2] - 0.065 : p[2] > 0.035 ? p[2] - 0.03 : p[2]]) })), ([x, y, zz]) => [x, y, zz + z], { part: 'empties' }); }
      for (let i = 0; i < bags; i++) bag(P, tx - 0.22 + i * 0.145, 0.165, top, 0); if (st === 'full') knife(P, tx + 0.02, -0.06, z, 80); },
    /* o.rail: this boat's own points, in the station's frame: drum (where the line runs in), block (the davit's end), table [x0,x1,y0,y1,z], coil, sea (how high the water
       stands), clear (how far out from under the davit the pot comes up).
       worked: the pot hangs at the davit, on its way in.  o.drop: that many metres lower, on its way up, cut off where the water stands; o.noPot: still far
       down, only the line goes into the water; o.noWarp: the warp from the plates to the coil is in someone's hand */
    rail(P, st, o) { const g = o.rail || SPEC.rail.points, b = g.block, d = g.drum, drop = o.drop || 0;
      if (st === 'worked') { coil(P, g.coil[0], g.coil[1], 0, 0.17, 2); const Q = S.pen(), out = b[1] + 0.02 + (o.noPot ? g.clear : railOut(drop, g)), from = [b[0], b[1] + 0.02, b[2] - 0.06]; Q.part = 'line';
        if (o.noPot) Q.line([from, [b[0], out, g.sea]], 0.02, 'LINE', 0.4);
        else { const top = [b[0], out, b[2] - 0.20 - drop], foot = [b[0], out, b[2] - g.hang - drop]; Q.line([from, top], 0.02, 'LINE', 0.4); for (const s of [-1, 1]) Q.line([top, [b[0] + s * 0.34, out, foot[2] + 0.50]], 0.017, 'LINE', 0); pot(Q, S.mover(0, foot), true); }
        P.F.push(...(drop ? afloat(Q.F, g.sea, b[2] - g.hang - drop) : Q.F)); P.part = 'line'; P.line([[b[0], b[1] - 0.02, b[2] - 0.04], [d[0], d[1] + 0.04, d[2] + 0.17]], 0.02, 'LINE', 0.4); P.part = 'warp'; if (!o.noWarp) P.line([[d[0] - 0.02, d[1] - 0.10, d[2] - 0.10], [g.coil[0] - 0.55, g.table[2] - 0.05, 0.40], [g.coil[0] - 0.14, g.coil[1] - 0.10, 0.06]], 0.018, 'LINE', -0.2); }
      else { coil(P, g.coil[0], g.coil[1], 0, 0.17, 4); if (st === 'full') pot(P, S.mover(0, [g.potX, (g.table[2] + g.table[3]) / 2, g.table[4]]), true); } },
    /* o.noGauge: the measure is in someone's hand */
    sort(P, st, o) { const q = SPEC.sort, top = q.top, w = q.foot[0], d = q.foot[1]; table(P, w, d, top); lip(P, -w / 2, w / 2, -d / 2, d / 2, top, 0.06, 'lrn'); /* no lip on the far side: a short one slides straight over the rail */
      P.part = 'hook'; P.box(-w / 2 - 0.01, -w / 2 + 0.02, -0.12, -0.08, top - 0.02, top + 0.10, 'FRAME', 0.6); if (st === 'worked' && !o.noGauge) gauge(P, S.mover(35, [-0.24, -0.11, top])); else if (!o.noGauge) gauge(P, ([x, y, z]) => [-w / 2 - 0.02 - z, -0.10 + y, top - 0.10 + x]); },
    /* o.noTool: the banding tool is in someone's hand */
    band(P, st, o) { const q = SPEC.band, top = q.top, w = q.foot[0], d = q.foot[1]; table(P, w, d, top); lip(P, -w / 2, w / 2, -d / 2, d / 2, top, 0.05, 'lrf'); P.part = 'bands'; const y0 = d / 2 - 0.15; P.tray(-0.29, 0.29, y0, d / 2 - 0.035, top, top + 0.06, 0.02, 'FRAME', 'FRAME', 0.4, -1.4); const lots = st === 'full' ? [['BAND', 0.05, -0.27, 0.0], ['BLUE', 0.03, 0.02, 0.27]] : [['BAND', 0.055, -0.27, 0.0], ['BLUE', 0.055, 0.02, 0.27]]; for (const [m, h, a, b] of lots) P.box(a, b, y0 + 0.02, d / 2 - 0.055, top + 0.012, top + h, m, -0.2, { bt: 0.2 }); if (o.noTool) return; if (st === 'worked') pliers(P, 0.24, -0.08, top, 25); else pliers(P, 0.27, -0.03, top, 0); },
    /* o.below: how many shut crates it stands on (one, unless told); o.count: how many animals lie in it (slots() says where) */
    keep(P, st, o) { const n = o.below == null ? 1 : o.below, c = inCrate(st, o); for (let k = 0; k < n; k++) crate(P, k * 0.40); if (n) lid(P, n * 0.40); const z = n * 0.40 + (n ? 0.012 : 0), f = !c ? 0 : c <= 6 ? 0.24 : 0.32; crate(P, z); if (f) { P.part = 'wet'; P.face([[-0.33, -0.25, z + f], [0.33, -0.25, z + f], [0.33, 0.25, z + f], [-0.33, 0.25, z + f]], 'WET', 0, [0, 0, 1]); } },
    /* o.tiers: any number of pots, 0 to 5 */
    stack(P, st, o) { const n = o.tiers == null ? SPEC.stack.tiers[st] : o.tiers; P.part = 'stops'; for (const a of [-1, 1]) for (const b of [-1, 1]) P.box(a * 0.585 - 0.03, a * 0.585 + 0.03, b * 0.20 - 0.10, b * 0.20 + 0.10, 0, 0.07, 'SKID', 0.4); const slew = [0, 0.012, -0.014, 0.01, -0.008]; for (let k = 0; k < n; k++) pot(P, ([x, y, z]) => [x + slew[k], y, z + k * SPEC.stack.step], !!o.wetTop && k === n - 1); },
    /* the wheel itself is the boat's.  o.wheel: { hub, rim, cleat } in the station's frame */
    wheel(P, st, o) { const g = o.wheel || SPEC.wheel.points; if (st !== 'full') return; P.part = 'becket'; const [x, y, z] = g.hub; P.line([[x + 0.17, y - 0.04, z + 0.02], [x + 0.21, y - 0.05, z - 0.08], [x + 0.20, y + 0.03, z - 0.20], g.cleat], 0.02, 'LINE', 0.4); P.box(x + 0.13, x + 0.21, y - 0.07, y - 0.01, z - 0.02, z + 0.05, 'LINE', 0.6); },
  };
  /* what the boat of data/boats measures, kept here so that the two are drawn without a boat too */
  SPEC.rail.points = { drum: [-0.532, -0.127, 0.85], block: [-0.512, 0.553, 1.64], table: [-0.372, 0.379, -0.277, 0.279, 0.72], potX: 0.20, coil: [0.66, -0.13], hang: 0.80, sea: 0, clear: 0.42 };
  SPEC.wheel.points = { hub: [0, 1.087, 0.79], cleat: [0.24, 1.18, 0.42] };

  /* ---- the small things a hand holds, about the point it is held by (0), as the deck work clips place them (pins.life.props): faces of
     herring, bag { full }, gauge, tool { band }, pot { wet } (about the middle of its foot), a warp through points, and the hoist: the pot's
     bridle and the line from it up to the davit ---- */
  const THINGS = {
    herring: (P) => herring(P, 0, 0, -0.022, 0), bag: (P, o) => { bag(P, 0, 0, -0.045, 0); if (!o.full) for (const f of P.F) f.v = f.v.map(([x, y, z]) => [x, y, z * 0.55]); }, gauge: (P) => gauge(P, (p) => p),
    tool: (P, o) => { pliers(P, 0, 0.05, -0.012, 0); if (o.band) P.box(-0.035, 0.035, 0.16, 0.20, -0.02, 0.02, 'BAND', 0.6); }, pot: (P, o) => pot(P, (p) => p, o.wet !== false), warp: (P, o) => { P.part = 'line'; P.line(o.points, 0.02, 'LINE', 0.2); },
    hoist: (P, o) => { const [a, b] = o.points, top = a.map((v, k) => v + (b[k] - v) * 0.42); P.part = 'line'; P.line([b, top], 0.02, 'LINE', 0.4); for (const s of [-1, 1]) P.line([top, [a[0] + s * 0.34, a[1], a[2]]], 0.017, 'LINE', 0); },
  };
  const thing = (name, o) => { const P = S.pen(); if (!THINGS[name]) throw new Error('no thing ' + name); THINGS[name](P, o || {}); return P.F; };

  /* ---- where the catch lies: [x, y, z, heading (degrees from the way the worker faces), what] ---- */
  const L = (size, pose, bands) => ({ kind: 'lobster', size, pose, bands: bands || 0 }), K = (size) => ({ kind: 'crab', size, pose: 'out', bands: 0 }), T = SPEC.sort.top, B = SPEC.band.top;
  /* in the crate they lie side by side in two rows, claws banded, heads to the middle */
  const pair = (z, ys) => ys.flatMap((y, i) => [[-0.17, y, z + (i % 2) * 0.01, 90, L(83, 'tuck', 2)], [0.17, y - 0.02, z, 270, L(83, 'tuck', 2)]]), CZ = 0.412, SOME = pair(CZ + 0.25, [0.15, 0.02, -0.11]), MANY = pair(CZ + 0.33, [0.17, 0.06, -0.05, -0.16]);
  /* the fifth goes in on the right, where a right hand lets it go */
  SOME.push(SOME.splice(4, 1)[0]);
  const SLOTS = {
    sort: { empty: [], worked: [[-0.18, 0.02, T, 90, L(105, 'out')], [0.24, 0.10, T, 180, K(130)]], full: [[-0.08, 0.13, T, 90, L(140, 'out')], [-0.19, -0.03, T, 270, L(83, 'out')], [0.06, -0.05, T, 90, L(105, 'out')], [0.28, 0.00, T, 180, K(130)], [-0.17, -0.15, T, 90, L(62, 'out')]] },
    band: { empty: [], worked: [[-0.05, -0.03, B, 0, L(105, 'out', 1)]], full: [[-0.25, -0.06, B, 0, L(105, 'tuck', 2)], [-0.10, -0.06, B, 0, L(83, 'tuck', 2)], [0.05, -0.06, B, 0, L(105, 'tuck', 2)], [0.18, -0.07, B, 0, L(83, 'tuck', 2)]] },
  };
  const inKeep = (st, o) => { const n = inCrate(st, o); return (n <= 6 ? SOME : MANY).slice(0, n); };
  const slots = (id, st, o) => (id === 'keep' ? inKeep(st, o) : (SLOTS[id] || {})[st] || []).map(([x, y, z, h, a]) => Object.assign({ at: [x, y, z + (id === 'keep' && o && o.below != null ? (o.below - 1) * 0.40 : 0)], heading: h }, a));

  function faces(id, st, o) { if (!SPEC[id]) throw new Error('no station ' + id); if (!STATES.includes(st)) throw new Error('no state ' + st); const P = S.pen(); BUILD[id](P, st, o || {}); return P.F; }
  const matsOf = (F) => { const o = {}; for (const f of F) o[f.mat] = MATS[f.mat]; return o; };
  /* spot: { at: [x, y, deck], facing }: the station's place in the boat's metres, facing in degrees clockwise from the bow */
  const place = (F, spot) => S.move(F, spot.facing, spot.at);
  const standOf = (id, spot, which) => S.mover(spot.facing, spot.at)([...(SPEC[id][which || 'stand'] || SPEC[id].stand), 0]);
  const mats = (id, st, o) => matsOf(faces(id, st, o));
  /* a drawing's cell and the point in it that is the deck under the middle of the footprint; W, H, pivot: one that holds any of them */
  const cell = (W, H, x, y) => ({ W, H, pivot: { x, y } }), CELLS = { bait: cell(56, 64, 28, 42), rail: cell(112, 112, 56, 72), sort: cell(48, 60, 24, 42), band: cell(48, 60, 24, 42), keep: cell(48, 60, 24, 42), stack: cell(64, 112, 32, 84), wheel: cell(80, 80, 40, 56) }, ANY = cell(112, 128, 56, 88);
  root.DeckStations = { LIST, STATES, SPEC, RAMPS: R, MATS, GAUGE, CELLS, W: ANY.W, H: ANY.H, pivot: ANY.pivot, KEY: '#101a19', BAYER: POT.BAYER, faces, thing, mats, matsOf, slots, railOut, place, standOf, footprint: (id) => SPEC[id].foot.slice(), origin: () => [0, 0, 0], GAIN: S.GAIN, BIAS: S.BIAS, LN: S.LN, PX: S.S, defaultElev: S.ELEV };
})(typeof globalThis !== 'undefined' ? globalThis : this);
