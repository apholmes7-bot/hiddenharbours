/* CUMBERLAND, THE MARINA KIT: THE MARINA'S BUILDINGS AND ITS NEW PROPS (globalThis.CmbMarinaPieces).
   Group A of Cumberland's art (docs/design/cmb-key-scenes/README.md): the pieces of keyscene.cmb_marina and keyscene.cmb_marina_ashore that no
   kit already draws. Everything the wharf rig and the marina kit already draw (floats, fingers, the gangway, the bulkhead, the pier, the
   breakwater, the ramp, pedestals, lamps, the gate, dock boxes, the pump-out, the waste station) is re-baked from them by bakeWater.cjs.
   Built on NmcStores' builder with Shore Lane's walls and doors, the way the Nine Mile Creek shore pieces are (nmc-shore-kit/nmcShorePieces.js):
   load plaza-stores/nmcStores.js and nmc-shore-kit/lib/shoreLaneLib.js first. Plan metres (e east, n north, z up), the origin on the ground
   under the piece's centre, the show face south, drawn through the fixed camera (orthographic, 40 degrees, looking north, 32 px = 1 m).
   No dither, no keyline. North Atlantic, the 1980s and 1990s: white clapboard, dark shingle, navy trim; tidier than the working harbours.

   Signs. Every board sits on its building (or on its posts) and every building's board has two gooseneck lamps over it, lit dusk to dawn
   by the game (their lights are published; the night picture does not paint them).
   A board with plain working words, or a name the owner has given, carries them as painted letters; a board waiting for a name is drawn
   blank, and its corners are published (C.boards) so the name can go on as a layer of its own once the owner gives it. No name is invented
   here.
   Windows. Marine windows: one pane in its frame, no cross frame, no muntins. Each pane glows warm after dark (the night picture).

   Kinds:
     cmbOffice      the marina office and chandlery, 14 x 9 m: a front gable over the chandlery door, the office door to its west, a deck
                    along the front, the name board (CUMBERLAND COVE / MARINA) in the gable, OFFICE and CHANDLERY boards over their doors, a cupola
     cmbWashrooms   the washroom and shower block, 6 x 5 m: two doors, high frosted lights, the WASHROOMS SHOWERS board
     cmbBoatShed    the boat shed and workshop, 24 x 14 m: a gable front on the apron, a sliding door 7 m wide, a clerestory, the BOAT SHED board
     cmbFuelLocker  the fuel attendant's locker on the T-head, 2.2 x 1.2 x 2.1 m: a door, a window, hose reels, the FUEL board
     cmbFuelPump    a marine fuel dispenser, 0.7 x 0.5 x 1.6 m { fuel: 'gas' | 'diesel' }: its display lit after dark, a hose on its holster
     cmbDockCart    a dock cart, 0.8 x 1.4 x 0.9 m: a deep tub on two wheels and a handle
     cmbPostSign    a sign on two posts { words }, 1.4 x 0.2 x 2.2 m: the NO WAKE board at the jetty's head
     cmbCradle      a steel boat cradle for a hull of 8 to 11 m, 2.6 x 7 x 1.6 m: runners, cross members, four screw pads, a keel bed
     cmbJackStands  four jack stands and three stacks of keel blocks, 2.2 x 5 x 1.2 m
     cmbTravelLift  a marine travel lift, 7 x 9 x 9 m: two blue side frames on four bogies, slings, the engine housing
     cmbFlagpole    a 9 m flagpole: a white tapered pole, a brass ball, a plain navy burgee (no badge, no name)

   Night (the owner's rule of 2026-12-05): the night picture carries the window and door glass only. Every lamp here, the goosenecks
   over the boards included, is a light the sidecar lists for the game to light; none is painted into a picture.               */
(function (root) {
  'use strict';
  const NS = root.NmcStores, SL = root.NmcShoreLane;
  if (!NS || !SL) throw new Error('cmbMarinaPieces.js: load nmcStores.js and shoreLaneLib.js first');
  const { TEX, F, box, flat, stick, cyl, fbox, lamp, letters, textW } = NS.lib, { wallX, roofQ, doorX, hcyl } = SL.lib;
  const B = NS.B, K = NS.KINDS, CE = Math.cos(40 * Math.PI / 180), S = 32;
  const SE = Math.sin(40 * Math.PI / 180);
  /* letters on the pixel grid. At facing 4 a south face is square to the camera: sx = ox + e S, sy = oy - (n sin40 + z cos40) S, with ox and oy
     whole pixels. A one-pixel stroke whose edges fall on pixel centres covers two pixels (a word with an odd count of font columns lands its
     edges on .5), so the text's left edge and its foot are moved, by under half a pixel, onto pixel boundaries. At other facings, as drawn. */
  /* the kind of the lamp just laid (lib/lampKinds.cjs): the marina's fittings are new, so its lamps are LED */
  const kindLast = (C, k) => { C.lamps[C.lamps.length - 1].kind = k; };
  function pxLetters(C, str, eC, n, z0, scale, mat, o) { o = o || {}; const d = o.d || 0.1;
    if (o.face === 'N') { northLetters(C, str, eC, n, z0, scale, mat, o); return; }
    if (C.dir === 4) { const tw = textW(str, scale); eC = Math.round((eC - tw / 2) * S) / S + tw / 2;
      const nf = n - d; z0 = (Math.round((nf * SE + z0 * CE) * S) / S - nf * SE) / CE; }
    letters(C, str, eC, n, z0, scale, mat, o); }
  /* the same on a north face at n, read from the north: the text runs toward -e, each run of lit font pixels one box from n out to n + d.
     At facing 0 that face is square to the camera (sx = ox - e S, sy = oy - (-n sin40 + z cos40) S) and the text is snapped the same way. */
  function northLetters(C, str, eC, n, z0, scale, mat, o) { const d = o.d || 0.1, nf = n + d, cw = scale / S, ch = scale / (S * CE); let eL = eC + textW(str, scale) / 2;
    if (C.dir === 0) { eL = Math.round(eL * S) / S; z0 = (Math.round((z0 * CE - nf * SE) * S) / S + nf * SE) / CE; }
    for (let k = 0; k < str.length; k++) { const g = NS.FONT[str[k]]; if (!g) continue;
      for (let r = 0; r < 7; r++) { let c = 0; while (c < 5) { if (!((g[r] >> (4 - c)) & 1)) { c++; continue; } let c1 = c; while (c1 < 5 && ((g[r] >> (4 - c1)) & 1)) c1++;
        box(C, eL - (k * 6 + c1) * cw, eL - (k * 6 + c) * cw, n, nf, z0 + (6 - r) * ch, z0 + (7 - r) * ch, mat, { tag: o.tag || 'sign.letter', noS: true }); c = c1; } } } }

  Object.assign(NS.RAMP, {
    frost: ['#6f7d80', '#8a989a', '#a4b1b2', '#bcc7c7', '#d0d9d8', '#e0e7e5'], hull: ['#7c8186', '#959a9e', '#aeb2b5', '#c5c8ca', '#d8dadb', '#e7e8e8'],
    galv: ['#5d6468', '#727a7e', '#889094', '#9ea6a9', '#b3babc', '#c7cdce'],
    rust: ['#3c2416', '#4f2f1c', '#643c23', '#7a4a2c', '#8f5a37', '#a36b45'], tub: ['#16304a', '#1d3d5c', '#264b6e', '#305b81', '#3d6c94', '#4d7ea6'],
  });
  if (!NS.RAMP.brass) NS.RAMP.brass = ['#5a4416', '#74581d', '#8f6d27', '#aa8434', '#c29c47', '#d6b363'];

  /* ---- shared parts --------------------------------------------------------------------------------------------------------------- */
  /* a marine window: one pane in a plain frame, no cross frame; it glows after dark */
  function marineWin(C, Wf, h, o) { o = o || {}; const M = Wf.M, em = 'win:' + (C.win++), fr = o.frame || 'trimW', g = o.glass || 'glass';
    F(C, [M(h.u0, h.z0, -0.06), M(h.u1, h.z0, -0.06), M(h.u1, h.z1, -0.06), M(h.u0, h.z1, -0.06)], g, { tag: 'win.glass', em });
    if (g === 'glass' && h.z1 - h.z0 > 0.5) F(C, [M(h.u0 + 0.08, h.z1 - 0.4, -0.055), M(h.u0 + 0.34, h.z1 - 0.4, -0.055), M(h.u0 + 0.12, h.z1 - 0.12, -0.055)], 'glassHi', { tag: 'win.glass', em });
    const T = (u0, u1, z0, z1, o0, o1, tag) => fbox(C, M, u0, u1, z0, z1, o0, o1, fr, { tag });
    T(h.u0 - 0.07, h.u0, h.z0, h.z1, -0.06, 0.03, 'win.frame'); T(h.u1, h.u1 + 0.07, h.z0, h.z1, -0.06, 0.03, 'win.frame');
    T(h.u0 - 0.09, h.u1 + 0.09, h.z1, h.z1 + 0.08, -0.06, 0.05, 'win.head'); T(h.u0 - 0.1, h.u1 + 0.1, h.z0 - 0.07, h.z0, -0.06, 0.08, 'win.sill'); }
  /* a glazed door of one or two leaves, one pane a leaf (no muntins, no cross bars), a kick panel, its trim and sill; panes glow after dark */
  function glassDoor(C, Wf, h, o) { o = o || {}; const M = Wf.M, m = o.mat || 'navy', tr = o.trim || 'trimW', n = o.leaves || 1, w = (h.u1 - h.u0) / n;
    for (let k = 0; k < n; k++) { const u0 = h.u0 + k * w + (k ? 0.01 : 0), u1 = h.u0 + (k + 1) * w - (k < n - 1 ? 0.01 : 0), em = 'win:' + (C.win++), a = u0 + 0.1, b = u1 - 0.1, z0 = h.z0 + 0.45, z1 = h.z1 - 0.12;
      fbox(C, M, u0, u1, h.z0 + 0.02, h.z1, -0.1, -0.05, m, { tag: 'door.leaf' });
      F(C, [M(a, z0, -0.045), M(b, z0, -0.045), M(b, z1, -0.045), M(a, z1, -0.045)], 'glass', { tag: 'door.glass', em });
      F(C, [M(a + 0.04, z1 - 0.34, -0.04), M(a + 0.24, z1 - 0.34, -0.04), M(a + 0.08, z1 - 0.08, -0.04)], 'glassHi', { tag: 'door.glass', em });
      const hu = n === 2 ? (k === 0 ? u1 - 0.12 : u0 + 0.06) : u1 - 0.16; fbox(C, M, hu, hu + 0.06, h.z0 + 0.98, h.z0 + 1.06, -0.05, 0, 'brass', { tag: 'door.handle' }); }
    fbox(C, M, h.u0 - 0.09, h.u0, h.z0, h.z1, -0.05, 0.04, tr, { tag: 'door.trim' }); fbox(C, M, h.u1, h.u1 + 0.09, h.z0, h.z1, -0.05, 0.04, tr, { tag: 'door.trim' });
    fbox(C, M, h.u0 - 0.12, h.u1 + 0.12, h.z1, h.z1 + 0.13, -0.05, 0.06, tr, { tag: 'door.trim' });
    // a lantern beside it, the Shore Lane door's (shoreLaneLib doorX)
    if (o.lantern != null) { const u = o.lantern, z = h.z0 + 1.72; fbox(C, M, u - 0.03, u + 0.03, z + 0.24, z + 0.3, 0, 0.14, 'iron', { tag: 'lantern.arm' });
      fbox(C, M, u - 0.075, u + 0.075, z, z + 0.24, 0.05, 0.2, 'iron', { tag: 'lantern', em: 'glow:cream' }); fbox(C, M, u - 0.095, u + 0.095, z + 0.24, z + 0.29, 0.03, 0.22, 'iron', { tag: 'lantern.cap' });
      const p = M(u, z + 0.1, 0.3); lamp(C, p[0], p[1], p[2], '#ffc774', 0.5, 4.2); kindLast(C, o.lampKind || 'LED'); }
    fbox(C, M, h.u0 - 0.05, h.u1 + 0.05, h.z0 - 0.04, h.z0 + 0.02, -0.1, 0.12, 'conc', { tag: 'door.sill' }); }
  /* a board on a south face at n (its face at n - d), e0..e1 by z0..z1; words painted on it, or blank and published as waiting;
     two gooseneck lamps over it, each with its bulb glowing after dark and its light published */
  function board(C, id, e0, e1, n, z0, z1, o) { o = o || {}; const d = o.d || 0.06, mat = o.mat || 'navy', ink = o.ink || 'trimW';
    box(C, e0, e1, n - d, n, z0, z1, mat, { tag: 'sign.board', noN: true });
    fbox(C, (u, z, off) => [u, n - d - off, z], e0 - 0.03, e1 + 0.03, z0 - 0.03, z0, 0, 0.02, 'trimW', { tag: 'sign.trim' });
    fbox(C, (u, z, off) => [u, n - d - off, z], e0 - 0.03, e1 + 0.03, z1, z1 + 0.03, 0, 0.02, 'trimW', { tag: 'sign.trim' });
    const lines = o.words ? String(o.words).split('|') : [], sc = o.scale || 1, lh = 7 * sc / (S * CE), gap = 0.07;
    lines.forEach((ln, i) => { const zc = (z0 + z1) / 2 + ((lines.length - 1) / 2 - i) * (lh + gap) - lh / 2; pxLetters(C, ln, (e0 + e1) / 2, n - d, zc, sc, ink, { d: 0.015, tag: 'sign.letter' }); });
    (C.boards = C.boards || []).push({ id, words: o.words ? lines.join(' ') : null, waiting: o.waiting || null, faceN: n - d, corners: [[e0, n - d, z0], [e1, n - d, z0], [e1, n - d, z1], [e0, n - d, z1]] });
    if (o.goose === false) return;
    // the shades stand high and close enough that, through the 40 degree camera, they clear the board's top edge
    for (const t of [0.22, 0.78]) { const e = e0 + (e1 - e0) * t, base = [e, n - 0.02, z1 + 0.2], up = [e, n - 0.2, z1 + 0.6], tip = [e, n - 0.34, z1 + 0.56];
      stick(C, base, up, 0.035, 'iron', { tag: 'sign.goose' }); stick(C, up, tip, 0.035, 'iron', { tag: 'sign.goose' });
      cyl(C, e, n - 0.34, 0.1, z1 + 0.44, z1 + 0.54, 8, 'iron', { tag: 'sign.goose', top: 'iron' });
      // the bulb hangs a hand below the shade's rim, so a pixel of it shows through the camera and reads as lit after dark
      box(C, e - 0.045, e + 0.045, n - 0.4, n - 0.29, z1 + 0.34, z1 + 0.44, 'cream', { tag: 'sign.bulb', em: 'glow:cream' });
      lamp(C, e, n - 0.34, z1 + 0.36, '#ffd9a0', 0.55, 3.2); kindLast(C, o.lampKind || 'LED'); } }
  /* a gable roof over e0..e1 x n0..n1, its ridge along e at nr, eaves at z, pitch p (rise per run), overhang oh */
  function gableE(C, e0, e1, n0, n1, z, p, oh, mat) { const nr = (n0 + n1) / 2, zr = z + (nr - n0) * p, zo = z - oh * p;
    roofQ(C, [e0 - oh, n0 - oh, zo], [e1 + oh, n0 - oh, zo], [e1 + oh, nr, zr], [e0 - oh, nr, zr], mat, { tex: TEX.roofSh });
    roofQ(C, [e1 + oh, n1 + oh, zo], [e0 - oh, n1 + oh, zo], [e0 - oh, nr, zr], [e1 + oh, nr, zr], mat, { tex: TEX.roofSh });
    box(C, e0 - oh, e1 + oh, nr - 0.08, nr + 0.08, zr - 0.02, zr + 0.06, 'roofA', { tag: 'roof.ridge' }); return zr; }
  /* a gable roof whose ridge runs along n at e = er */
  function gableN(C, e0, e1, n0, n1, z, p, oh, mat, tex) { const er = (e0 + e1) / 2, zr = z + (er - e0) * p, zo = z - oh * p;
    roofQ(C, [e0 - oh, n1 + oh, zo], [e0 - oh, n0 - oh, zo], [er, n0 - oh, zr], [er, n1 + oh, zr], mat, { tex: tex || TEX.roofSh });
    roofQ(C, [e1 + oh, n0 - oh, zo], [e1 + oh, n1 + oh, zo], [er, n1 + oh, zr], [er, n0 - oh, zr], mat, { tex: tex || TEX.roofSh }); return zr; }
  /* a wall along e at n facing south (out [0,-1]), from e0 to e1, optionally rising to a gable peak at its middle */
  const southWall = (C, e0, e1, n, top, o) => wallX(C, Object.assign({ a: [e0, n], b: [e1, n], out: [0, -1], top, mat: 'clapW', tex: TEX.clap, tag: 'wall' }, o || {}));
  const sideWall = (C, n0, n1, e, top, sign, o) => wallX(C, Object.assign(sign > 0 ? { a: [e, n0], b: [e, n1], out: [1, 0] } : { a: [e, n1], b: [e, n0], out: [-1, 0] }, { top, mat: 'clapW', tex: TEX.clap, tag: 'wall' }, o || {}));
  const northWall = (C, e0, e1, n, top, o) => wallX(C, Object.assign({ a: [e1, n], b: [e0, n], out: [0, 1], top, mat: 'clapW', tex: TEX.clap, tag: 'wall' }, o || {}));
  const gableOutline = (L, z0, top, peakU, peakZ) => [[0, z0], [L, z0], [L, top], [peakU, peakZ], [0, top]];

  /* ================================================================================================================================
     THE MARINA OFFICE AND CHANDLERY, 14 x 9 m (the plan's lot). A storey of white clapboard, 3.1 m to the eaves under a dark shingle gable
     (ridge east-west, 9/12), on a low concrete footing; a front gable 5 m wide over the chandlery's glazed double door, the name board in
     its face under two goosenecks (blank: the marina has no name yet); the office door to the west with OFFICE over it, CHANDLERY over the
     chandlery door; big marine windows either side; a timber deck 1.6 m deep along the front, two steps down at each end, a pipe rail;
     a louvred cupola on the ridge with a weathervane. Inside (not drawn): the office counter, the chandlery, a staff kitchen counter,
     washrooms and showers, as the record lists. =================================================================================== */
  B.cmbOffice = function (C) {
    const e0 = -7, e1 = 7, n0 = -2.9, n1 = 4.5, fz = 0.3, eave = fz + 3.3, p = 0.75, gw = 2.5, peak = eave + gw * p;
    box(C, e0 - 0.05, e1 + 0.05, n0 - 0.05, n1 + 0.05, 0, fz, 'conc', { tag: 'footing', noTop: true });
    // the deck along the front: boards, a pipe rail, steps at each end
    box(C, e0, e1, -4.5, n0, 0, fz, 'deck', { tag: 'deck', topTex: TEX.boardsN, s: { mat: 'deck', tex: TEX.boardsE } });
    for (const [a, b] of [[e0 + 1.4, -gw - 0.4], [gw + 0.4, e1 - 1.4]]) { for (let e = a; e <= b + 1e-6; e += (b - a) / Math.max(1, Math.round((b - a) / 1.6))) box(C, e - 0.04, e + 0.04, -4.44, -4.36, fz, fz + 0.95, 'trimW', { tag: 'deck.post' });
      box(C, a - 0.04, b + 0.04, -4.45, -4.35, fz + 0.9, fz + 0.97, 'trimW', { tag: 'deck.rail' }); box(C, a, b, -4.43, -4.37, fz + 0.45, fz + 0.5, 'trimW', { tag: 'deck.rail' }); }
    for (const e of [e0, e1 - 1.2]) for (let k = 0; k < 2; k++) box(C, e + 0.05, e + 1.15, -4.5 - 0.3 * (k + 1), -4.5 - 0.3 * k, 0, fz * (1 - k / 2) - 0.15 * (1 - k), 'deck', { tag: 'deck.step', topTex: TEX.boardsN });
    // the walls: the front's openings
    const front = southWall(C, e0, e1, n0, eave, { z0: fz, outline: [[0, fz], [14, fz], [14, eave], [7 + gw, eave], [7, peak], [7 - gw, eave], [0, eave]],
      holes: [{ u0: 0.9, u1: 2.9, z0: fz + 0.8, z1: fz + 2.3 }, { u0: 3.6, u1: 4.6, z0: fz, z1: fz + 2.15 }, { u0: 5.9, u1: 8.1, z0: fz, z1: fz + 2.2 }, { u0: 9.0, u1: 10.6, z0: fz + 0.7, z1: fz + 2.3 }, { u0: 11.1, u1: 13.1, z0: fz + 0.7, z1: fz + 2.3 }] });
    for (const h of [{ u0: 0.9, u1: 2.9, z0: fz + 0.8, z1: fz + 2.3 }, { u0: 9.0, u1: 10.6, z0: fz + 0.7, z1: fz + 2.3 }, { u0: 11.1, u1: 13.1, z0: fz + 0.7, z1: fz + 2.3 }]) marineWin(C, front, h);
    glassDoor(C, front, { u0: 3.6, u1: 4.6, z0: fz, z1: fz + 2.15 }); glassDoor(C, front, { u0: 5.9, u1: 8.1, z0: fz, z1: fz + 2.2 }, { leaves: 2 });
    sideWall(C, n0, n1, e1, eave, 1, { z0: fz, outline: gableOutline(n1 - n0, fz, eave, (n1 - n0) / 2, eave + (n1 - n0) / 2 * p), holes: [{ u0: 2.6, u1: 4.6, z0: fz + 0.8, z1: fz + 2.2 }] });
    sideWall(C, n0, n1, e0, eave, -1, { z0: fz, outline: gableOutline(n1 - n0, fz, eave, (n1 - n0) / 2, eave + (n1 - n0) / 2 * p) });
    northWall(C, e0, e1, n1, eave, { z0: fz });
    // corner boards and the frieze
    for (const e of [e0, e1]) box(C, e - 0.08, e + 0.08, n0 - 0.08, n0 + 0.08, fz, eave, 'trimW', { tag: 'trim.corner' });
    box(C, e0 - 0.06, e1 + 0.06, n0 - 0.09, n0 - 0.01, eave - 0.22, eave, 'trimW', { tag: 'trim.frieze' });
    // the roofs: the main gable, the front gable meeting it
    const zr = gableE(C, e0, e1, n0, n1, eave, p, 0.25, 'roofA'), nMeet = n0 + (peak - eave) / p;
    for (const sg of [-1, 1]) roofQ(C, [sg * (gw + 0.3), n0 - 0.4, eave - 0.3 * p], [0, n0 - 0.4, peak + 0.02], [0, nMeet + 0.2, peak + 0.02], [sg * (gw + 0.3), nMeet + 0.2, eave - 0.3 * p], 'roofA', { tex: TEX.roofSh });
    box(C, -gw - 0.32, gw + 0.32, n0 - 0.45, n0 - 0.38, eave - 0.3, eave - 0.22, 'trimW', { tag: 'trim.fascia' });
    // the boards: the marina's name in the gable, given by the owner 2026-12-05, on two lines (one line is 131 px, the gable's board 99 px).
    // Two lines need the board 0.1 m taller than the gable's wall shows between the rakes, so it stands proud on the gable's fascia, 0.42 m
    // out, in front of the rakes, which would otherwise hide the top line's ends. OFFICE and CHANDLERY over their doors.
    board(C, 'name', -1.55, 1.55, n0 - 0.42, eave - 0.08, eave + 0.72, { words: 'CUMBERLAND COVE|MARINA', goose: true });
    board(C, 'office', -3.85, -1.95, n0, fz + 2.3, fz + 2.72, { words: 'OFFICE', goose: false });
    board(C, 'chandlery', -1.3, 1.3, n0 - 0.02, fz + 2.34, fz + 2.76, { words: 'CHANDLERY', goose: false });
    // OFFICE and CHANDLERY sit under the eave: a gooseneck pair each, hung from the wall over them
    for (const [a, b] of [[-3.85, -1.95], [-1.3, 1.3]]) for (const t of [0.2, 0.8]) { const e = a + (b - a) * t, z = fz + 3.12;
      stick(C, [e, n0 - 0.02, z + 0.1], [e, n0 - 0.27, z + 0.08], 0.035, 'iron', { tag: 'sign.goose' }); cyl(C, e, n0 - 0.3, 0.09, z - 0.02, z + 0.08, 8, 'iron', { tag: 'sign.goose', top: 'iron' });
      box(C, e - 0.04, e + 0.04, n0 - 0.36, n0 - 0.25, z - 0.11, z - 0.02, 'cream', { tag: 'sign.bulb', em: 'glow:cream' }); lamp(C, e, n0 - 0.3, z - 0.08, '#ffd9a0', 0.45, 2.6); kindLast(C, 'LED'); }
    // the cupola and its vane
    const cz = zr; box(C, -0.55, 0.55, 0.25, 1.35, cz - 0.3, cz + 0.7, 'trimW', { tag: 'cupola', s: { mat: 'trimW', tex: TEX.slats } });
    gableN(C, -0.7, 0.7, 0.1, 1.5, cz + 0.7, 0.9, 0.05, 'roofA');
    stick(C, [0, 0.8, cz + 1.3], [0, 0.8, cz + 2.0], 0.03, 'iron', { tag: 'vane' }); box(C, -0.35, 0.3, 0.77, 0.83, cz + 1.75, cz + 1.9, 'iron', { tag: 'vane' });
    lamp(C, 0, n0 - 1.0, fz + 2.2, '#ffd39a', 0.4, 3.5); kindLast(C, 'LED');
    C.dims = { w: 14, d: 9, h: +(cz + 2.0).toFixed(2), floor: fz };
    C.door = { e: -2.9, n: n0, z: fz, facing: 'S' };
    C.st.push({ id: 'officeDoor', verb: 'enter', at: [-2.9, n0, fz], stand: [-2.9, -3.8] }, { id: 'chandleryDoor', verb: 'enter', at: [0, n0, fz], stand: [0, -3.8] }); };
  K.cmbOffice = { label: 'The marina office and chandlery', foot: [-7.05, 7.05, -4.5, 4.55] };

  /* ================================================================================================================================
     THE WASHROOMS AND SHOWERS, 6 x 5 m: white clapboard under a dark shingle gable (ridge east-west), two doors with MEN and WOMEN by them,
     a band of high frosted lights between, the WASHROOMS SHOWERS board over the lights under two goosenecks. =========================== */
  B.cmbWashrooms = function (C) {
    const e0 = -3, e1 = 3, n0 = -2.5, n1 = 2.5, fz = 0.15, eave = fz + 3.2, p = 0.75;
    box(C, e0 - 0.05, e1 + 0.05, n0 - 0.05, n1 + 0.05, 0, fz, 'conc', { tag: 'footing', noTop: true });
    box(C, e0 - 0.3, e1 + 0.3, n0 - 0.9, n0 - 0.05, 0, 0.12, 'conc', { tag: 'apron', topTex: TEX.walk });
    // the frosted light sits low enough that its head clears the board's foot (the board's two lines need 0.76 m)
    const H = [{ u0: 0.35, u1: 1.25, z0: fz, z1: fz + 2.05 }, { u0: 4.75, u1: 5.65, z0: fz, z1: fz + 2.05 }, { u0: 1.85, u1: 4.15, z0: fz + 1.45, z1: fz + 1.78 }];
    const front = southWall(C, e0, e1, n0, eave, { z0: fz, holes: H });
    // the Shore Lane door's lantern names no kind of its own
    doorX(C, front, H[0], { mat: 'navy', lantern: 1.6 }); kindLast(C, 'LED'); doorX(C, front, H[1], { mat: 'navy' }); marineWin(C, front, H[2], { glass: 'frost' });
    pxLetters(C, 'MEN', -3 + 0.8, n0 - 0.01, fz + 2.2, 1, 'navy', { d: 0.012, tag: 'wall.letter' }); pxLetters(C, 'WOMEN', -3 + 5.2, n0 - 0.01, fz + 2.2, 1, 'navy', { d: 0.012, tag: 'wall.letter' });
    for (const sg of [-1, 1]) sideWall(C, n0, n1, sg > 0 ? e1 : e0, eave, sg, { z0: fz, outline: gableOutline(5, fz, eave, 2.5, eave + 2.5 * p), holes: [{ u0: 1.6, u1: 3.4, z0: fz + 1.6, z1: fz + 1.95 }] });
    northWall(C, e0, e1, n1, eave, { z0: fz });
    for (const e of [e0, e1]) box(C, e - 0.08, e + 0.08, n0 - 0.08, n0 + 0.08, fz, eave, 'trimW', { tag: 'trim.corner' });
    box(C, e0 - 0.06, e1 + 0.06, n0 - 0.09, n0 - 0.01, eave - 0.2, eave, 'trimW', { tag: 'trim.frieze' });
    gableE(C, e0, e1, n0, n1, eave, p, 0.25, 'roofA');
    board(C, 'washrooms', -1.05, 1.05, n0, fz + 1.92, fz + 2.68, { words: 'WASHROOMS|SHOWERS' });
    box(C, 1.5, 1.8, 0.6, 0.9, eave + 1.0, eave + 1.9, 'roofA', { tag: 'vent.stack' });
    C.dims = { w: 6, d: 5, h: +(eave + 2.5 * p + 0.1).toFixed(2), floor: fz }; C.door = { e: -2.2, n: n0, z: fz, facing: 'S' };
    C.st.push({ id: 'mensDoor', verb: 'enter', at: [-2.2, n0, fz], stand: [-2.2, -3.2] }, { id: 'womensDoor', verb: 'enter', at: [2.2, n0, fz], stand: [2.2, -3.2] }); };
  K.cmbWashrooms = { label: 'The washrooms and showers', foot: [-3.05, 3.05, -2.55, 2.55] };

  /* ================================================================================================================================
     THE BOAT SHED AND WORKSHOP, 24 x 14 m: a gable front on the apron (ridge north-south, 5/12) of grey-blue ribbed steel over a concrete
     curb, white trim; a two-leaf sliding door 7 m wide and 5 m high on its track; a man door each side, a lantern by each; a clerestory of
     marine lights either side of the door; the BOAT SHED board in the gable under two goosenecks. ===================================== */
  B.cmbBoatShed = function (C) {
    const e0 = -12, e1 = 12, n0 = -7, n1 = 7, eave = 5.0, p = 5 / 12, peak = eave + 12 * p, dw = 3.5;
    box(C, e0, e1, n0, n1, 0, 0.35, 'conc', { tag: 'curb', noTop: true });
    const clere = [-11, -9.2, -7.4, 5.6, 7.4, 9.2].map(u0 => ({ u0: u0 + 12, u1: u0 + 12 + 1.3, z0: 3.4, z1: 4.25 }));
    const doors = [{ u0: 12 - dw, u1: 12 + dw, z0: 0, z1: 5.0 }, { u0: 2.6, u1: 3.6, z0: 0, z1: 2.15 }, { u0: 20.4, u1: 21.4, z0: 0, z1: 2.15 }];
    const front = southWall(C, e0, e1, n0, eave, { mat: 'slateB', tex: TEX.rib, z0: 0, outline: gableOutline(24, 0, eave, 12, peak), holes: clere.concat(doors) });
    for (const h of clere) marineWin(C, front, h);
    glassDoor(C, front, doors[1], { mat: 'trimW', trim: 'navy', lantern: 2.3 }); glassDoor(C, front, doors[2], { mat: 'trimW', trim: 'navy', lantern: 21.7 });
    // the big door: two ribbed leaves on a track, a little open; the dark of the shed behind the gap
    box(C, -dw, dw, n0 + 0.05, n0 + 0.15, 0, 5.0, 'dark', { tag: 'door.gap' });
    for (const [a, b] of [[-dw - 0.05, -0.35], [0.05, dw + 0.05]]) { box(C, a, b, n0 - 0.18, n0 - 0.08, 0.02, 5.0, 'slateB', { tag: 'door.leaf', s: { mat: 'slateB', tex: TEX.rib } });
      for (const z of [1.6, 3.3]) box(C, a, b, n0 - 0.2, n0 - 0.17, z, z + 0.08, 'trimW', { tag: 'door.rail' }); box(C, a, a + 0.08, n0 - 0.2, n0 - 0.17, 0.02, 5.0, 'trimW', { tag: 'door.stile' }); box(C, b - 0.08, b, n0 - 0.2, n0 - 0.17, 0.02, 5.0, 'trimW', { tag: 'door.stile' }); }
    box(C, -dw - 3.6, dw + 3.6, n0 - 0.22, n0 - 0.06, 5.05, 5.25, 'steel', { tag: 'door.track' });
    for (const sg of [-1, 1]) sideWall(C, n0, n1, sg > 0 ? e1 : e0, eave, sg, { mat: 'slateB', tex: TEX.rib, z0: 0, holes: [2, 6, 10].map(u => ({ u0: u, u1: u + 1.3, z0: 3.4, z1: 4.25 })) });
    northWall(C, e0, e1, n1, eave, { mat: 'slateB', tex: TEX.rib, z0: 0, outline: gableOutline(24, 0, eave, 12, peak) });
    for (const e of [e0, e1]) box(C, e - 0.1, e + 0.1, n0 - 0.1, n0 + 0.1, 0, eave, 'trimW', { tag: 'trim.corner' });
    for (const sg of [-1, 1]) { const a = [sg * 12.4, n0 - 0.4, eave - 0.4 * p], b = [0, n0 - 0.4, peak + 0.05]; stick(C, a, b, 0.16, 'trimW', { tag: 'trim.rake' }); }
    gableN(C, e0, e1, n0, n1, eave, p, 0.4, 'roofA', TEX.rib);
    board(C, 'boatShed', -1.6, 1.6, n0 - 0.02, 6.2, 6.68, { words: 'BOAT SHED' });   // one art pixel a pixel (the owner's rule): the word at its own size, the board fitted to it
    for (const sg of [-1, 1]) box(C, sg * 7 - 0.4, sg * 7 + 0.4, 1, 1.8, peak - 3 * p - 0.1, peak - 3 * p + 0.8, 'galv', { tag: 'roof.vent' });
    C.dims = { w: 24, d: 14, h: +(peak + 0.2).toFixed(2), floor: 0 }; C.door = { e: 0, n: n0, z: 0, facing: 'S' };
    C.st.push({ id: 'shedDoor', verb: 'enter', at: [0, n0, 0], stand: [0, -8.5] }, { id: 'workshopDoor', verb: 'enter', at: [-8.9, n0, 0], stand: [-8.9, -8] }); };
  K.cmbBoatShed = { label: 'The boat shed and workshop', foot: [-12.1, 12.1, -7.25, 7.05] };

  /* ================================================================================================================================
     THE FUEL LOCKER on the T-head, 2.2 x 1.2 x 2.1 m: a white painted cabinet hut on its skid, a shed roof falling north, a door with a
     small window, two hose reels on its west end, a spill kit bin; the FUEL board over the door under two goosenecks. ===================== */
  B.cmbFuelLocker = function (C) {
    const e0 = -1.1, e1 = 1.1, n0 = -0.6, n1 = 0.6, z0 = 0.08, zf = 2.2, zb = 1.9;
    box(C, e0 - 0.05, e1 + 0.05, n0 - 0.05, n1 + 0.05, 0, z0, 'dark', { tag: 'skid', noTop: true });
    const H = [{ u0: 0.25, u1: 1.05, z0, z1: z0 + 1.6 }, { u0: 1.35, u1: 1.95, z0: z0 + 0.95, z1: z0 + 1.4 }];
    const front = southWall(C, e0, e1, n0, zf, { mat: 'white', tex: TEX.band, z0, holes: H, t: 0.06 });
    doorX(C, front, H[0], { mat: 'navy', glass: false }); marineWin(C, front, H[1]);
    for (const sg of [-1, 1]) sideWall(C, n0, n1, sg > 0 ? e1 : e0, zf, sg, { mat: 'white', z0, t: 0.06, outline: [[0, z0], [1.2, z0], [1.2, zb], [0, zf]] });
    northWall(C, e0, e1, n1, zb, { mat: 'white', z0, t: 0.06 });
    roofQ(C, [e1 + 0.1, n0 - 0.08, zf + 0.03], [e0 - 0.1, n0 - 0.08, zf + 0.03], [e0 - 0.1, n1 + 0.12, zb + 0.02], [e1 + 0.1, n1 + 0.12, zb + 0.02], 'roofA', { tag: 'roof', tex: TEX.rib });
    for (const nc of [-0.3, 0.3]) { cyl(C, e0 - 0.2, nc, 0.06, 0.9, 1.3, 8, 'red', { tag: 'reel.hub' });
      for (const z of [0.95, 1.25]) { const q = []; for (let i = 0; i < 10; i++) { const a = i / 10 * 2 * Math.PI; q.push([e0 - 0.2 + Math.cos(a) * 0.28, nc + Math.sin(a) * 0.28]); } F(C, q.map(pp => [pp[0], pp[1], z]), 'rubber', { tag: 'reel.hose' }); }
      box(C, e0 - 0.08, e0 - 0.02, nc - 0.06, nc + 0.06, 0.6, 1.4, 'steel', { tag: 'reel.bracket' }); }
    box(C, e1 + 0.05, e1 + 0.55, n0 + 0.1, n0 + 0.6, 0, 0.55, 'yel', { tag: 'spill.bin', top: 'yel' });
    board(C, 'fuel', -0.95, 0.95, n0, z0 + 1.66, z0 + 2.04, { words: 'FUEL', scale: 1, mat: 'red' });
    C.dims = { w: 2.2, d: 1.2, h: 2.6, floor: z0 }; C.door = { e: -0.45, n: n0, z: z0, facing: 'S' };
    C.st.push({ id: 'locker', verb: 'open', at: [-0.45, n0, z0 + 0.9], stand: [-0.45, n0 - 0.6] }); };
  K.cmbFuelLocker = { label: 'The fuel attendant’s locker', foot: [-1.15, 1.6, -0.65, 0.65] };

  /* ================================================================================================================================
     A MARINE FUEL DISPENSER, 0.7 x 0.5 x 1.6 m: a white enamel cabinet on a steel plinth, the fuel's colour band and word on both faces, a
     display window on both faces lit after dark, a nozzle on its holster at the east side and the hose hanging in a loop. ================= */
  B.cmbFuelPump = function (C) { const o = C.s.o, gas = (o.fuel || 'gas') !== 'diesel', band = gas ? 'red' : 'yel', ink = gas ? 'trimW' : 'dark';
    // DIESEL is 35 px of 5 x 7 letters and the face 22 px: DSL, the dock's short word, with the colour (yellow diesel, red gas) saying it too
    const word = gas ? 'GAS' : 'DSL';
    box(C, -0.4, 0.4, -0.3, 0.3, 0, 0.12, 'steel', { tag: 'plinth' });
    box(C, -0.35, 0.35, -0.25, 0.25, 0.12, 1.5, 'enamel', { tag: 'cabinet' });
    box(C, -0.37, 0.37, -0.27, 0.27, 1.5, 1.6, band, { tag: 'cabinet.cap' });
    for (const [n, sg] of [[-0.25, -1], [0.25, 1]]) { const nf = n + sg * 0.012;
      box(C, -0.35, 0.35, sg < 0 ? nf - 0.012 : n, sg < 0 ? n : nf + 0.012, 0.86, 1.2, band, { tag: 'cabinet.band' });   // tall enough for the font
      box(C, -0.22, 0.22, sg < 0 ? nf - 0.02 : n, sg < 0 ? n : nf + 0.02, 1.24, 1.42, 'dark', { tag: 'display', s: sg < 0 ? { mat: 'glass', em: 'glow:amber' } : undefined, nf: sg > 0 ? { mat: 'glass', em: 'glow:amber' } : undefined });
      // the word on both faces: the pumps face the berth, so the camera often sees the back
      pxLetters(C, word, 0, sg < 0 ? nf - 0.012 : nf + 0.012, 1.03 - 3.5 / (S * CE), 1, ink, { d: 0.01, face: sg < 0 ? 'S' : 'N' }); }
    box(C, 0.35, 0.45, -0.08, 0.08, 0.7, 1.05, 'dark', { tag: 'holster' }); stick(C, [0.45, 0, 1.0], [0.52, 0, 0.85], 0.05, 'dark', { tag: 'nozzle' });
    const hose = [[0.36, 0.1, 1.35], [0.5, 0.12, 1.1], [0.55, 0.14, 0.6], [0.5, 0.12, 0.35], [0.42, 0.08, 0.55], [0.4, 0.04, 0.85]];
    for (let i = 0; i + 1 < hose.length; i++) stick(C, hose[i], hose[i + 1], 0.04, 'rubber', { tag: 'hose' });
    C.dims = { w: 0.7, d: 0.5, h: 1.6, floor: 0 }; C.st.push({ id: 'pump', verb: 'reach', at: [0.45, 0, 0.9], stand: [0.45, -0.75] }); };
  K.cmbFuelPump = { label: 'A marine fuel dispenser', foot: [-0.4, 0.45, -0.3, 0.3] };

  /* A DOCK CART, 0.8 x 1.4 x 0.9 m: a deep blue tub on a tube frame, two pneumatic wheels at its south end, a loop handle at its north */
  B.cmbDockCart = function (C) { const hw = 0.38, n0 = -0.55, n1 = 0.45;
    for (const sg of [-1, 1]) { const e = sg * (hw + 0.07);
      hcyl(C, e - 0.06, e + 0.06, n0 + 0.1, 0.22, 0.22, 12, 'rubber', { tag: 'wheel' }); hcyl(C, e - 0.07, e + 0.07, n0 + 0.1, 0.22, 0.08, 8, 'steel', { tag: 'wheel.hub' });
      stick(C, [sg * hw, n0 + 0.1, 0.22], [sg * hw, n1 - 0.05, 0.12], 0.04, 'galv', { tag: 'frame' }); stick(C, [sg * hw, n1 - 0.05, 0.12], [sg * hw, n1 - 0.05, 0.0], 0.04, 'galv', { tag: 'frame.leg' });
      stick(C, [sg * (hw - 0.05), n1, 0.55], [sg * (hw - 0.05), n1 + 0.35, 0.9], 0.035, 'galv', { tag: 'handle' }); }
    stick(C, [-(hw - 0.05), n1 + 0.35, 0.9], [hw - 0.05, n1 + 0.35, 0.9], 0.04, 'galv', { tag: 'handle' });
    box(C, -hw, hw, n0, n1, 0.28, 0.82, 'tub', { tag: 'tub', noTop: true });
    flat(C, -hw + 0.05, hw - 0.05, n0 + 0.05, n1 - 0.05, 0.42, 'tub', { tag: 'tub.inside', b: -1 });
    for (const [a, b, c, d] of [[-hw, hw, n0, n0 + 0.05], [-hw, hw, n1 - 0.05, n1], [-hw, -hw + 0.05, n0, n1], [hw - 0.05, hw, n0, n1]]) box(C, a, b, c, d, 0.78, 0.84, 'tub', { tag: 'tub.lip' });
    C.dims = { w: 0.8, d: 1.4, h: 0.9, floor: 0 }; };
  K.cmbDockCart = { label: 'A dock cart', foot: [-0.48, 0.48, -0.6, 0.85] };

  /* A SIGN ON TWO POSTS, 1.4 x 0.2 x 2.2 m: a white board with an orange border and its words in black (NO WAKE), two galvanised posts.
     A free-standing water sign, not on a building: no lamps (reflective), its posts its footing. */
  B.cmbPostSign = function (C) { const o = C.s.o, w = 0.7, z0 = 1.45, z1 = 2.15;
    for (const sg of [-1, 1]) box(C, sg * 0.5 - 0.04, sg * 0.5 + 0.04, 0.02, 0.1, 0, z1 + 0.05, 'galv', { tag: 'post' });
    box(C, -w, w, -0.02, 0.02, z0, z1, 'enamel', { tag: 'sign.board' });
    // the side borders are one pixel: NO WAKE fills the board's width
    for (const [a, b, c, d] of [[-w, w, z0, z0 + 0.06], [-w, w, z1 - 0.06, z1], [-w, -w + 0.03, z0, z1], [w - 0.03, w, z0, z1]]) box(C, a, b, -0.03, -0.02, c, d, 'flyO', { tag: 'sign.border' });
    pxLetters(C, o.words || 'NO WAKE', 0, -0.03, (z0 + z1) / 2 - 7 / (S * CE) / 2, 1, 'dark', { d: 0.008 });
    (C.boards = C.boards || []).push({ id: 'words', words: o.words || 'NO WAKE', waiting: null, faceN: -0.03, corners: [[-w, -0.03, z0], [w, -0.03, z0], [w, -0.03, z1], [-w, -0.03, z1]] });
    C.dims = { w: 1.4, d: 0.2, h: 2.2, floor: 0 }; };
  K.cmbPostSign = { label: 'A sign on two posts', foot: [-0.55, 0.55, 0.0, 0.12] };

  /* A STEEL BOAT CRADLE for a hull of 8 to 11 m, 2.6 x 7 x 1.6 m: two I-beam runners along north-south, three cross members, a timber
     keel bed between them, four screw posts leaning in with their timber pads, painted cradle blue gone a little rusty at the welds */
  B.cmbCradle = function (C) { const L = 3.5, hw = 0.95;
    for (const sg of [-1, 1]) { box(C, sg * hw - 0.1, sg * hw + 0.1, -L, L, 0, 0.22, 'blue', { tag: 'runner' }); box(C, sg * hw - 0.12, sg * hw + 0.12, -L, L, 0.2, 0.24, 'blue', { tag: 'runner.flange' }); }
    for (const n of [-2.8, 0, 2.8]) box(C, -hw, hw, n - 0.09, n + 0.09, 0.05, 0.22, 'blue', { tag: 'cross' });
    for (const n of [-2.4, -1.2, 0, 1.2, 2.4]) box(C, -0.22, 0.22, n - 0.25, n + 0.25, 0.22, 0.42, 'wood', { tag: 'keel.block', topTex: TEX.endgrain });
    box(C, -0.09, 0.09, -2.9, 2.9, 0.42, 0.52, 'wood', { tag: 'keel.bed' });
    for (const n of [-2.2, 2.2]) for (const sg of [-1, 1]) { const base = [sg * (hw + 0.05), n, 0.24], top = [sg * 1.15, n, 1.35];
      box(C, sg * (hw + 0.05) - 0.12, sg * (hw + 0.05) + 0.12, n - 0.12, n + 0.12, 0.22, 0.3, 'rust', { tag: 'post.foot' });
      stick(C, base, top, 0.1, 'blue', { tag: 'post' }); stick(C, [sg * 1.1, n, 1.05], [sg * 1.16, n, 1.42], 0.06, 'galv', { tag: 'post.screw' });
      box(C, sg * 1.16 - 0.06 * sg - 0.08, sg * 1.16 - 0.06 * sg + 0.08, n - 0.3, n + 0.3, 1.42, 1.56, 'wood', { tag: 'post.pad' }); }
    C.dims = { w: 2.6, d: 7, h: 1.6, floor: 0 }; };
  K.cmbCradle = { label: 'A steel boat cradle', foot: [-1.3, 1.3, -3.5, 3.5] };

  /* FOUR JACK STANDS AND THREE STACKS OF KEEL BLOCKS, 2.2 x 5 x 1.2 m */
  B.cmbJackStands = function (C) {
    for (const n of [-1.8, 0, 1.8]) for (let k = 0; k < 3; k++) { const z = k * 0.15, alt = k % 2; box(C, alt ? -0.3 : -0.2, alt ? 0.3 : 0.2, alt ? n - 0.2 : n - 0.3, alt ? n + 0.2 : n + 0.3, z, z + 0.15, 'wood', { tag: 'keel.block', topTex: TEX.endgrain }); }
    for (const n of [-1.6, 1.6]) for (const sg of [-1, 1]) { const c = [sg * 0.95, n], top = [c[0], c[1], 0.75];
      for (let i = 0; i < 3; i++) { const a = i / 3 * 2 * Math.PI + 0.5; stick(C, [c[0] + Math.cos(a) * 0.32, c[1] + Math.sin(a) * 0.32, 0], top, 0.05, 'blue', { tag: 'stand.leg' }); }
      stick(C, [c[0], c[1], 0.7], [c[0] - sg * 0.04, c[1], 1.12], 0.05, 'galv', { tag: 'stand.screw' });
      box(C, c[0] - sg * 0.04 - 0.09, c[0] - sg * 0.04 + 0.09, n - 0.14, n + 0.14, 1.1, 1.2, 'rubber', { tag: 'stand.pad' }); }
    C.dims = { w: 2.2, d: 5, h: 1.2, floor: 0 }; };
  K.cmbJackStands = { label: 'Jack stands and keel blocks', foot: [-1.3, 1.3, -2.1, 2.1] };

  /* A MARINE TRAVEL LIFT, 7 x 9 x 9 m (the records' later variant, drawn now at the owner's word of 2026-12-05; the yard's old picture
     was speckled): two side frames of blue box steel on four wheel bogies, a top beam along each side, one cross beam at the north end,
     the south end open to straddle a hull; two sling straps on their winches hanging empty across the gap; the engine housing on the east
     frame; yellow bumpers at each leg's foot. Flat tones only: no weathering pass, no rust spots. */
  B.cmbTravelLift = function (C) { const fe = 2.9, ln = 3.9, zt = 8.2, zb = 8.9;
    for (const sg of [-1, 1]) { const e = sg * fe;
      for (const n of [-ln, ln]) { box(C, e - 0.22, e + 0.22, n - 0.22, n + 0.22, 1.0, zt, 'blue', { tag: 'lift.leg' }); box(C, e - 0.26, e + 0.26, n - 0.26, n + 0.26, 1.0, 1.55, 'yel', { tag: 'lift.bumper' });
        box(C, e - 0.3, e + 0.3, n - 0.55, n + 0.55, 0.62, 1.0, 'blue', { tag: 'lift.bogie' }); hcyl(C, e - 0.22, e + 0.22, n, 0.5, 0.5, 12, 'rubber', { tag: 'lift.wheel' }); hcyl(C, e - 0.24, e + 0.24, n, 0.5, 0.2, 8, 'steel', { tag: 'lift.hub' }); }
      box(C, e - 0.25, e + 0.25, -ln - 0.45, ln + 0.45, zt, zb, 'blue', { tag: 'lift.topBeam' }); box(C, e - 0.17, e + 0.17, -ln, ln, 1.25, 1.55, 'blue', { tag: 'lift.lowBeam' });
      for (const n of [-1.9, 1.9]) { cyl(C, e - sg * 0.05, n, 0.22, zt - 0.5, zt, 8, 'steel', { tag: 'lift.winch' });
        stick(C, [e - sg * 0.1, n, zt - 0.5], [sg * 1.9, n, 2.1], 0.14, 'navy', { tag: 'lift.sling' }); } }
    for (const n of [-1.9, 1.9]) stick(C, [-1.9, n, 2.1], [1.9, n, 2.1], 0.14, 'navy', { tag: 'lift.sling' });
    box(C, -fe - 0.25, fe + 0.25, ln - 0.25, ln + 0.3, zt, zb, 'blue', { tag: 'lift.crossBeam' });
    box(C, fe + 0.05, fe + 0.6, -1.1, 1.3, 1.25, 2.6, 'enamel', { tag: 'lift.engine', s: { mat: 'enamel', tex: TEX.slats } }); box(C, fe + 0.02, fe + 0.63, -1.15, 1.35, 2.6, 2.7, 'blue', { tag: 'lift.engineLid' });
    C.dims = { w: 7, d: 9, h: zb, floor: 0 }; C.st.push({ id: 'liftControls', verb: 'use', at: [fe + 0.6, 1.4, 1.4], stand: [fe + 1.1, 1.4] }); };
  K.cmbTravelLift = { label: 'A marine travel lift', foot: [-3.25, 3.65, -4.5, 4.5] };

  /* A FLAGPOLE, 9 m (redrawn at the owner's word of 2026-12-05; the wharf's old picture was speckled): a white pole tapering in three
     lengths on a concrete pad, a brass ball, a cleat, and a plain navy burgee with a white stripe: no badge, no name. */
  B.cmbFlagpole = function (C) { box(C, -0.4, 0.4, -0.4, 0.4, 0, 0.15, 'conc', { tag: 'flag.pad' });
    [[0.15, 3.2, 0.075], [3.2, 6.2, 0.06], [6.2, 8.9, 0.045]].forEach(([z0, z1, r]) => cyl(C, 0, 0, r, z0, z1, 8, 'trimW', { tag: 'flag.pole', top: 'trimW' }));
    cyl(C, 0, 0, 0.1, 8.9, 9.08, 8, 'brass', { tag: 'flag.ball', top: 'brass' }); box(C, 0.06, 0.12, -0.05, 0.05, 1.1, 1.3, 'iron', { tag: 'flag.cleat' });
    const fz = 7.9, fh = 0.9, fl = 1.5, T = (pts, m) => { F(C, pts.map(p => [p[0], -0.01, p[1]]), m, { tag: 'flag.burgee' }); F(C, pts.slice().reverse().map(p => [p[0], 0.01, p[1]]), m, { tag: 'flag.burgee' }); };
    T([[0.05, fz], [0.05 + fl, fz + fh / 2], [0.05, fz + fh]], 'navy'); T([[0.05, fz + fh * 0.4], [0.05 + fl * 0.92, fz + fh / 2 - 0.01], [0.05, fz + fh * 0.6]], 'trimW');
    C.dims = { w: 0.8, d: 0.8, h: 9.08, floor: 0 }; };
  K.cmbFlagpole = { label: 'A flagpole', foot: [-0.4, 0.4, -0.4, 0.4] };

  /* ================================================================================================================================
     THE SECOND PASS (cmb-finish/): the marina is kept up, but it stands beside the sea. No wall, door or floor is moved. ================ */
  const FN = root.CmbFinish, D = root.CmbDetails;
  /* the frieze and the corner boards stop a hand under the eave (they came through the overhang in a broken line) */
  const under = (eave) => (C, from) => { for (let i = from; i < C.out.length; i++) if (/^trim\.(frieze|corner)$/.test(C.out[i].tag)) C.out[i].v = C.out[i].v.map(p => p[2] > eave - 0.05 ? [p[0], p[1], p[2] - 0.14] : p); };
  FN.dress('cmbOffice', () => ({ before: under(3.6), finish: { seed: 401, age: 'tired', wear: 0.35, roof: 'asphalt', roofMat: 'rfAsphB', patch: 2, patchMat: 'rfAsphW', win: { dark: 0.1 }, winMode: (q) => q.w < 1.4 ? { what: 'bare', room: q.c[0] < -1 ? 'C' : 'B' } : q.c[0] > 1 ? { what: 'shop', room: 'B' } : { what: 'blind', room: 'A', lamp: true } },
    extras: (C) => { D.aerial(C, -4.6, 0.8, 6.4); D.vent(C, 4.4, -0.8, 5.35); D.stove(C, 5.6, 1.9, 5.6, 7.4); D.ladder(C, [-6.2, -3.1, 3.55], [-6.2, 0.2, 6.0], 0.5, 'steel'); D.buoys(C, 'S', 5.0, -2.9, 3.05, [['buoyO', 'trimW'], ['red', 'trimW'], ['yel', 'navy'], ['trimW', 'red'], ['buoyO', 'trimW'], ['signG', 'trimW']].slice(0, 5)); D.barrel(C, 6.4, -3.5, 0.3, 'tarpB', 'lumber'); D.crate(C, 3.0, -3.4, 0.3, 0.7, 0.5, 0.42, 'lumber', 'rope'); D.bench(C, -5.2, -3.45, 0.3, 'S', 1.5, 'navy'); } }));
  FN.dress('cmbWashrooms', () => ({ before: under(3.35), finish: { seed: 402, age: 'tired', wear: 0.4, roof: 'asphalt', roofMat: 'rfAsphB', patch: 1, winMode: () => ({ what: 'bare', room: 'B' }) }, extras: (C) => { D.vent(C, -1.4, -0.9, 4.75); } }));
  FN.dress('cmbFuelLocker', () => ({ finish: { seed: 403, age: 'tired', wear: 0.3, roof: 'tin', patch: 1, rust: 0.6, winMode: () => ({ what: 'bare', room: 'C' }) } }));
  FN.dress('cmbBoatShed', () => { const n0 = -7, p = 5 / 12, peak = 10, zR = (e) => peak - Math.abs(e) * p; return { before: (C, from) => { // the doors run back, a hull in the light of them
      for (let i = C.out.length - 1; i >= from; i--) if (/^door\.(gap|leaf|rail|stile)$/.test(C.out[i].tag) && C.out[i].mat !== 'glass' && Math.abs(C.out[i].v[0][0]) < 3.7) C.out.splice(i, 1); for (let i = from; i < C.out.length; i++) if (C.out[i].tag === 'wall' && C.out[i].tex === TEX.rib) C.out[i].tex = TEX.vboard; },
    finish: { seed: 404, age: 'tired', wear: 0.42, bare: 'rfRust', roof: 'seam', roofMat: 'rfSeamS', patch: 5, patchMat: 'rfTin', rust: 1.1, win: { dark: 0.35 }, winMode: (q, k) => ({ what: 'bare', room: ['A', 'C', '-', 'B', 'C', 'A', '-', 'C'][k % 8] }) },
    extras: (C) => { F(C, [[-3.5, 1.5, 0.02], [3.5, 1.5, 0.02], [3.5, 1.5, 6], [-3.5, 1.5, 6]], 'void', { tag: 'shed.dark' }); for (const s of [-1, 1]) F(C, [[s * 3.5, n0, 0], [s * 3.5, 1.5, 0], [s * 3.5, 1.5, 6], [s * 3.5, n0, 6]], 'void', { tag: 'shed.dark', b: 1 }); F(C, [[-3.5, n0 + 0.1, 0.36], [3.5, n0 + 0.1, 0.36], [3.5, 1.5, 0.36], [-3.5, 1.5, 0.36]], 'dark', { tag: 'shed.floor', b: 1 }); D.hullBow(C, 0, -6.2, 7.4, 3.7, 0.36, { side: 'trimW', bottom: 'navy', deck: 'lumber' });
      for (const s of [-1, 1]) { const a = s < 0 ? -6.1 : 2.6, b = a + 3.5; box(C, a, b, n0 - 0.18, n0 - 0.08, 0.02, 5.0, 'slateB', { tag: 'door.leaf', s: { mat: 'slateB', tex: TEX.plankV } }); const T = (x0, z0, x1, z1) => stick(C, [x0, n0 - 0.2, z0], [x1, n0 - 0.2, z1], 0.13, 'trimW', { tag: 'door.brace' }); T(a + 0.07, 0.1, b - 0.07, 0.1); T(a + 0.07, 4.9, b - 0.07, 4.9); T(a + 0.07, 0.1, a + 0.07, 4.9); T(b - 0.07, 0.1, b - 0.07, 4.9); T(a + 0.07, 2.5, b - 0.07, 2.5); T(a + 0.07, 0.1, b - 0.07, 2.5); T(a + 0.07, 2.5, b - 0.07, 4.9); }
      for (const s of [-1, 1]) for (const n of [-5.0, -1.9, 3.8]) D.skylight(C, [[s * 9.4, n], [s * 9.4, n + 1.5], [s * 6.2, n + 1.5], [s * 6.2, n]], (e) => zR(e)); D.cowl(C, 0, -3.2, 10.1, 1.1); D.cowl(C, 0, 3.0, 10.1, 1.1); D.stove(C, -10.2, -2.6, 5.6, 8.0);
      const M = D.frame('S', 0, n0); for (const [x, m] of [[-10.6, 'red'], [10.4, 'buoyO']]) { const k = 12; for (let i = 0; i < k; i++) { const c = (j, r) => { const a = (j + 0.5) / k * 6.283; return M(x + Math.cos(a) * r, 0.09, 1.7 + Math.sin(a) * r); }; F(C, [c(i, 0.2), c(i + 1, 0.2), c(i + 1, 0.4), c(i, 0.4)], i % 3 ? m : 'trimW', { tag: 'shed.ring' }); } } } }; });

  root.CmbMarinaPieces = { revision: '1.1 (2026-12-05: Group A, the owner\u2019s rulings: window glass only at night, letters one pixel a pixel, the travel lift and the flagpole redrawn)',
    kinds: ['cmbOffice', 'cmbWashrooms', 'cmbBoatShed', 'cmbFuelLocker', 'cmbFuelPump', 'cmbDockCart', 'cmbPostSign', 'cmbCradle', 'cmbJackStands', 'cmbTravelLift', 'cmbFlagpole'],
    lib: { marineWin, board, gableE, gableN, glassDoor, kindLast, pxLetters } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
