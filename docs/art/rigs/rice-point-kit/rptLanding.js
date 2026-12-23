/* RICE POINT, GROUP B: THE FISH LANDING (globalThis.RptLanding).
   The pieces the Rice Point key scenes name with kit "RptLanding" (docs/design/rpt-key-scenes/rpt-key-scenes.json): the truck
   dock and the time clock booth. Drawn on RptHarbour's parts (rptHarbour.js: roof, pane, door, walls) through NmcStores' builder
   and CoastalPass, as group A. Load nmc-set-pieces-kit/lib/weatherSky.js, nmc-set-pieces-kit/lib/coastalPass.js,
   plaza-stores/nmcStores.js and rice-point-kit/rptHarbour.js first.

   Both stand square to the grid, their fronts to the south where the fixed camera sees them (the owner's ruling of 12-05).
   +e east, +n north, z up from the piece's ground point. The look is group A's: no keyline, no dither, flat stepped tones,
   single-pane marine windows lit by night in three warm steps, and the night picture is that glass and nothing else.
   The trucks are not drawn here: the owner's ruling of 12-05 reuses the existing ones (the dually is the game's own runtime
   vehicle, vehicle.dually_3500).

   Pieces:  truckDock . timeClockShed */
(function (root) {
  'use strict';
  const NS = root.NmcStores, RH = root.RptHarbour, RF = root.RptFinish; if (!NS || !RH) throw new Error('rptLanding.js: load plaza-stores/nmcStores.js and rice-point-kit/rptHarbour.js first');
  const { F, box, cyl, TEX, md, hsh } = NS.lib, B = NS.B, { turn, roof, pane, door, walls, hole, marine, PLK, ropeCoil, fishBox } = RH.lib;
  const begin = (C) => [C.out.length, C.lamps.length, C.st.length];
  const end = (C, mark) => { for (let i = mark[0]; i < C.out.length; i++) { const f = C.out[i]; if (typeof f.tex === 'string') { if (!TEX[f.tex]) throw new Error('rptLanding: no texture ' + f.tex); f.tex = TEX[f.tex]; } }
    turn(C, mark[0], mark[1], mark[2], C.s.o.rot != null ? +C.s.o.rot : 0); };
  Object.assign(TEX, {
    /* boards laid flat, 0.3 m a board, the seams two pixels high */
    rptBoardH: (u, v) => md(v, 0.3) < 0.09 ? -1 : 0,
  });

  /* truckDock: a timber loading platform at truck-bed height (1.2 m), 6 along e by 5; the truck backs to its north edge, where a
     timber rubbing strip runs along the top and two rubber bumpers hang on the face; creosoted posts at the corners and
     between, standing proud of the boards laid flat across the front; two steps up at its west end, on the south side; the deck planked across the
     loading edge, the planks told apart by tone (group A's deck texture) */
  const DK = { w: 6, d: 5, h: 1.2, post: 0.25, stepW: 1.0, rise: 0.4, tread: 0.45 };
  B.truckDock = function (C) { const mk = begin(C), hw = DK.w / 2, hd = DK.d / 2, h = DK.h, p = DK.post;
    box(C, -hw, hw, -hd, hd, 0, h, 'rptCreo', { tag: 'dock.body', tex: RF.WALL.clap({ seed: 5, age: 1, c: 0.28, foot: 0.4, patches: [{ u0: -0.9, u1: 0.9, v0: 0.28, v1: 0.56, mat: 'rfNew' }] }), noTop: true });
    F(C, [[-hw, -hd, h], [hw, -hd, h], [hw, hd, h], [-hw, hd, h]], 'rptDeck', { tag: 'dock.deck', tex: RF.planks({ seed: 21, w: 0.28, len: 2.9, share: 0.3, mat2: 'rdOld' }), uv: [[-hw, -hd], [hw, -hd], [hw, hd], [-hw, hd]] });
    // the truck's lane worn pale from its edge, a new plank, a steel plate where the hand truck crosses
    F(C, [[-0.95, 0.2, h + 0.004], [0.95, 0.2, h + 0.004], [0.95, hd - 0.2, h + 0.004], [-0.95, hd - 0.2, h + 0.004]], 'rdWorn', { tag: 'dock.worn', tex: RF.planks({ seed: 23, w: 0.28, len: 2.0, mat2: 'rptDeck', share: 0.3 }), uv: [[-0.95, 0], [0.95, 0], [0.95, 2.1], [-0.95, 2.1]] }); F(C, [[-0.6, hd - 1.05, h + 0.02], [0.6, hd - 1.05, h + 0.02], [0.6, hd - 0.2, h + 0.02], [-0.6, hd - 0.2, h + 0.02]], 'rfTinO', { tag: 'dock.plate', b: 0 });
    F(C, [[1.4, -hd + 0.05, h + 0.004], [1.68, -hd + 0.05, h + 0.004], [1.68, 0.6, h + 0.004], [1.4, 0.6, h + 0.004]], 'rdNew', { tag: 'dock.newPlank', b: 1 });
    for (const e of [-hw + p / 2, -hw / 3, hw / 3, hw - p / 2]) box(C, e - p / 2, e + p / 2, -hd - 0.12, -hd + p - 0.12, 0, h - 0.06, 'rptCreo', { tag: 'dock.post', top: 'rptCreo', b: e < 0 ? 0 : -1 });
    // old tyres hung on the south posts, one split bumper on the truck's edge
    for (const [e, z] of [[-hw + 0.62, 0.62], [1.62, 0.5]]) for (let i = 0; i < 10; i++) { const a = i * Math.PI / 5, b2 = a + Math.PI / 5, q = (t, r) => [e + Math.cos(t) * r, -hd - 0.16, z + Math.sin(t) * r * 1.15]; F(C, [q(a, 0.17), q(b2, 0.17), q(b2, 0.36), q(a, 0.36)], 'rubber', { tag: 'dock.tyre', b: i < 5 ? 1 : 0 }); }
    box(C, -hw, hw, hd - 0.2, hd, h, h + 0.15, 'rptCreo', { tag: 'dock.rubbing', top: 'rptCreo', topB: 1 });
    for (const e of [-1.6, 1.6]) box(C, e - 0.3, e + 0.3, hd, hd + 0.15, h - 0.5, h - 0.05, 'rptIron', { tag: 'dock.bumper' });
    fishBox(C, 2.1, 0.9, h, 'rgBox'); fishBox(C, 2.14, 0.92, h + 0.22, 'rgBoxB', { fill: 'rfIce' }); fishBox(C, 2.05, 1.5, h, 'rgBoxY'); ropeCoil(C, -2.4, 1.7, 0.3, 2, 'rfSack', h); box(C, -2.75, -2.15, -0.2, 0.2, h, h + 0.5, 'rfSack', { tag: 'dock.sacks', topB: 1 });
    const n0 = -hd + 0.2, n1 = n0 + DK.stepW;
    box(C, -hw - 2 * DK.tread, -hw, n0, n1, 0, DK.rise, 'rptCreo', { tag: 'dock.step', top: 'rptDeck', topB: 1 });
    box(C, -hw - DK.tread, -hw, n0, n1, DK.rise, 2 * DK.rise, 'rptCreo', { tag: 'dock.step', top: 'rptDeck', topB: 1 });
    C.st.push({ id: 'truckDock.steps', verb: 'climbSteps', at: [-hw - DK.tread / 2, (n0 + n1) / 2, 2 * DK.rise], stand: [-hw - 2 * DK.tread - 0.5, (n0 + n1) / 2, 0] });
    end(C, mk); };

  /* timeClockShed: the crew's punch-clock booth, 1.8 along e by 1.5, board and batten painted white, a galvanised gable along e;
     on its south front a plank door and one window; inside (not drawn) the clock and the card rack */
  B.timeClockShed = function (C) { const mk = begin(C), hw = 0.9, hd = 0.75, eave = 2.2, ridge = 2.6;
    const W = walls(C, -hw, hw, -hd, hd, 0, eave, { mat: 'rptWhite', tex: RF.WALL.vboard({ seed: 8, age: 1, foot: 0.4 }), gable: ['E', 'W'], ridge, cornerMat: 'rptGreen', t: 0.12,
      holes: { S: [hole(0.12, 0.88, 0.02, 1.98), hole(1.08, 1.62, 1.0, 1.65)] } });
    door(C, W.S, 0.12, 0.88, 0.02, 1.98, { mat: 'rptGreen', frame: 'rptGreen', tex: PLK(4) }); marine(C, W.S, 1.08, 1.62, 1.0, 1.65, { frame: 'rptGreen', dress: 'things', room: 'low', seed: 6 });
    roof(C, -hw, hw, -hd, hd, eave, ridge, 'e', 'rfAsph', RF.ROOF.asphalt({ seed: 6, c: 0.27, w: 0.7, moss: 0.4, mossTop: 0.7, patches: [{ u0: 0.1, u1: 0.62, v0: 0.1, v1: 0.5, mat: 'rfTar' }] }), 0.18, { fascia: 'rptGreen', cap: 'rfTinO' }); RF.pipe(C, 0.45, 0.3, 2.3, 3.0);
    box(C, -hw - 0.05, hw + 0.05, -hd - 0.35, -hd, 0, 0.12, 'rptConc', { tag: 'clock.pad', top: 'rptConc' });
    C.door = { e: -hw + 0.5, n: -hd, z: 0.02, facing: 'S' };
    end(C, mk); };

  // ---- sizes, feet and walk outlines (metres about the ground point, square to the grid) ----------------------------------------
  const KINDS = {
    truckDock: { label: 'The truck dock', size: [6.9, 5.15, 1.35], foot: [-3, 3, -2.5, 2.5], colliders: [[-3, 3, -2.5, 2.5]], anchors: { load: [0, 2.5, 1.2] } },
    timeClockShed: { label: 'The time clock booth', size: [1.8, 1.5, 2.6], foot: [-0.9, 0.9, -0.75, 0.75], building: true, era: 'rustic' },   // white board and batten (round 7)
  };
  for (const k in KINDS) NS.KINDS[k] = { label: KINDS[k].label, foot: KINDS[k].foot || [0, 0, 0, 0] };
  root.RptLanding = { revision: '1.1 (Rice Point group B, 12-05: rustic era)', kinds: Object.keys(KINDS), KINDS, DK };
})(typeof globalThis !== 'undefined' ? globalThis : this);
