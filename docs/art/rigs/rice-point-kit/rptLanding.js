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
  const NS = root.NmcStores, RH = root.RptHarbour; if (!NS || !RH) throw new Error('rptLanding.js: load plaza-stores/nmcStores.js and rice-point-kit/rptHarbour.js first');
  const { F, box, TEX, md } = NS.lib, B = NS.B, { turn, roof, pane, door, walls, hole } = RH.lib;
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
    box(C, -hw, hw, -hd, hd, 0, h, 'rptCreo', { tag: 'dock.body', tex: 'rptBoardH', noTop: true });
    F(C, [[-hw, -hd, h], [hw, -hd, h], [hw, hd, h], [-hw, hd, h]], 'rptDeck', { tag: 'dock.deck', tex: 'rptDeckT', uv: [[-hw / 0.28, -hd], [hw / 0.28, -hd], [hw / 0.28, hd], [-hw / 0.28, hd]] });
    for (const e of [-hw + p / 2, -hw / 3, hw / 3, hw - p / 2]) box(C, e - p / 2, e + p / 2, -hd - 0.12, -hd + p - 0.12, 0, h - 0.06, 'rptCreo', { tag: 'dock.post', top: 'rptCreo' });
    box(C, -hw, hw, hd - 0.2, hd, h, h + 0.15, 'rptCreo', { tag: 'dock.rubbing', top: 'rptCreo', topB: 1 });
    for (const e of [-1.6, 1.6]) box(C, e - 0.3, e + 0.3, hd, hd + 0.15, h - 0.5, h - 0.05, 'rptIron', { tag: 'dock.bumper' });
    const n0 = -hd + 0.2, n1 = n0 + DK.stepW;
    box(C, -hw - 2 * DK.tread, -hw, n0, n1, 0, DK.rise, 'rptCreo', { tag: 'dock.step', top: 'rptDeck', topB: 1 });
    box(C, -hw - DK.tread, -hw, n0, n1, DK.rise, 2 * DK.rise, 'rptCreo', { tag: 'dock.step', top: 'rptDeck', topB: 1 });
    C.st.push({ id: 'truckDock.steps', verb: 'climbSteps', at: [-hw - DK.tread / 2, (n0 + n1) / 2, 2 * DK.rise], stand: [-hw - 2 * DK.tread - 0.5, (n0 + n1) / 2, 0] });
    end(C, mk); };

  /* timeClockShed: the crew's punch-clock booth, 1.8 along e by 1.5, board and batten painted white, a galvanised gable along e;
     on its south front a plank door and one window; inside (not drawn) the clock and the card rack */
  B.timeClockShed = function (C) { const mk = begin(C), hw = 0.9, hd = 0.75, eave = 2.2, ridge = 2.6;
    const W = walls(C, -hw, hw, -hd, hd, 0, eave, { mat: 'rptWhite', tex: 'rptVBoard', gable: ['E', 'W'], ridge, cornerMat: 'rptGreen', t: 0.12,
      holes: { S: [hole(0.12, 0.88, 0.02, 1.98), hole(1.08, 1.62, 1.0, 1.65)] } });
    door(C, W.S, 0.12, 0.88, 0.02, 1.98, { mat: 'rptGreen', frame: 'rptGreen' }); pane(C, W.S, 1.08, 1.62, 1.0, 1.65, { frame: 'rptGreen' });
    roof(C, -hw, hw, -hd, hd, eave, ridge, 'e', 'rptGalv', 'rptCorr', 0.18, { fascia: 'rptGreen' });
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
