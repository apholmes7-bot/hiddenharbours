/* THE TAVERN'S STAGE AND KITCHEN: A SECOND FURNITURE KIT FOR THE SAME ROOMS (globalThis.TavernStageKitchen), 1.0.0, 2026-12-14.
   The barroom's band plays against the north wall and the back room has a stove but no kitchen. This kit draws what those two
   places lack, as standalone pieces in the furniture kit's own form (tavern-flat-and-bar-kit/tavernFurniture.js):
     the barroom   a low plank stage in two widths (5.3 m and 3.6 m), a loose half-height step, a plain chair for a seated player,
                   and a MUSIC TONIGHT chalkboard in the menu board's hand
     the back room a cast-iron range with its stove pipe, a pot and a kettle to stand on it (their own pieces, so they can be
                   taken off), a stores shelf of jars, tins, sacks and a crate, and a prep counter with a cutting board

   Drawn on the same builders and light pass as the furniture kit (plaza-stores/nmcStores.js, main): plan metres, e east, n north,
   z up, the show face SOUTH (toward the camera at dir 4); 32 px = 1 m; the 40 degree street camera. No dither, no keyline, no
   texture: every face is one material and the light bands it. The furniture kit's ramps (tv*) are used as they are; the ramps
   this kit adds are below, keyed to them. The kitchen's small pieces (pot, kettle, jars, tins, sacks, the cutting board) sit in
   the top half of their ramps on purpose: pale enamel, tin and linen, so they still read under the lamps at night.

   THE FRAME is the furniture kit's. Floor pieces: the origin is the floor centre of the footprint, and a piece that backs onto a
   wall has its back on +n. Wall pieces: the wall plane is n = 0, the anchor is the hanging point. Pieces that stand on another
   piece (the pot, the kettle): the origin is the base's contact point. The stores builders keep a plan point (e, n, z) as the
   model point (-e, -n, z), which is the SetPieceDef piece frame.

   Kinds are registered on NmcStores.B / KINDS as tv_<key>. Load after tavernFurniture.js. */
(function (root) {
  'use strict';
  const NS = root.NmcStores, TF = root.TavernFurniture;
  if (!NS || !NS.lib || !NS.RAMP) throw new Error('tavernStageKitchen.js: load plaza-stores/nmcStores.js first');
  if (!TF) throw new Error('tavernStageKitchen.js: load tavern-flat-and-bar-kit/tavernFurniture.js first (its ramps and chalk hand are used here)');
  const VERSION = '1.0.0', PRE = 'tv_';
  const { F, box, plate, stick, cyl } = NS.lib;
  const S = 32, DEG = Math.PI / 180, SE = Math.sin(40 * DEG), CE = Math.cos(40 * DEG), PXN = 1 / (SE * S);   // PXN: the depth one screen row of a level top covers

  // ---- ramps this kit adds, dark to light ------------------------------------------------------------------------------------------
  const RAMPS = {
    /* the stage's boards: one step lighter than the barroom floor's own boards (#7e593b, with #95704b and #66472f), so the top reads as raised */
    tvStage: ['#583d26', '#6b4c30', '#7f5c3b', '#916c47', '#a37c54', '#b48e66'], tvRiser: ['#3a281a', '#463121', '#523a28', '#5f4530', '#6c5038', '#7a5c42'],
    tvEnamel: ['#9a9c90', '#b4b6aa', '#cccdc2', '#dfe0d6', '#edeee6', '#f7f8f2'], tvEnamelBlue: ['#5f8494', '#789cab', '#93b4c0', '#adc9d2', '#c6dbe1', '#dcebee'],
    tvChowder: ['#b39a62', '#c8b07a', '#dac694', '#e8d8ae', '#f1e6c6', '#f8f1dc'], tvNickel: ['#7f8a8c', '#98a3a4', '#b1bbbb', '#c9d1d0', '#dde3e1', '#edf1ef'],
    tvSack: ['#93805a', '#aa976f', '#c0ad86', '#d3c29e', '#e2d4b6', '#eee4cd'], tvJam: ['#7a2420', '#983028', '#b64234', '#cc5a48', '#dc7763', '#e89684'],
    tvPickle: ['#4f6a2c', '#64823a', '#7b9a4b', '#94b162', '#adc67e', '#c4d89c'], tvHoney: ['#946614', '#b3801f', '#cf9b30', '#e2b54a', '#edca6c', '#f4dc92'],
    tvBoard: ['#a8875a', '#bd9d70', '#cfb287', '#dec59f', '#ead6b6', '#f2e4cc'], tvLoaf: ['#7a4c22', '#96602c', '#b07638', '#c68d4b', '#d8a563', '#e6bd80'],
    tvTinRed: ['#8a2a20', '#a8382a', '#c44c38', '#d6654e', '#e3836c', '#eda291'], tvTinBlue: ['#3f6478', '#527c91', '#6995a9', '#83adbf', '#a0c3d1', '#bdd7e1'],
    tvSpud: ['#7d6540', '#957b50', '#ab9163', '#bfa678', '#d0ba90', '#dfcdaa'],
  };
  for (const k in RAMPS) NS.RAMP[k] = RAMPS[k];

  // ---- builders (the furniture kit's own, which it keeps private) -------------------------------------------------------------------
  const ring = (e, n, r, k, ph) => { const Q = []; for (let i = 0; i < k; i++) { const a = (i + (ph == null ? 0.5 : ph)) / k * 2 * Math.PI; Q.push([e + Math.cos(a) * r, n + Math.sin(a) * r]); } return Q; };
  function frustum(C, e, n, r0, r1, z0, z1, k, mat, o) { o = o || {}; const A = ring(e, n, r0, k), B = ring(e, n, r1, k);
    for (let i = 0; i < k; i++) { const j = (i + 1) % k; F(C, [[A[i][0], A[i][1], z0], [A[j][0], A[j][1], z0], [B[j][0], B[j][1], z1], [B[i][0], B[i][1], z1]], mat, { tag: o.tag, b: o.b || 0 }); }
    if (o.top) F(C, B.map(p => [p[0], p[1], z1]), o.top, { tag: (o.tag || '') + '.top', b: o.topB || 0 }); }
  const disc = (C, e, n, z, r, k, mat, o) => { o = o || {}; F(C, ring(e, n, r, k).map(([x, y]) => [x, y, z]), mat, { tag: o.tag, b: o.b || 0 }); };
  const legs = (C, pts, z0, z1, w, mat, tag, b) => { for (const [x, y] of pts) box(C, x - w / 2, x + w / 2, y - w / 2, y + w / 2, z0, z1, mat, { tag, b: b || 0 }); };
  const gx = (e) => Math.round(e * S) / S;
  /* PAINT whole pixels on the south-facing plane n (the furniture kit's paint(), unchanged): rows top to bottom, one character a pixel */
  function paint(C, rows, pal, eLeft, n, zBottom, tag) {
    const e0 = gx(eLeft), j0 = Math.round((n * SE + zBottom * CE) * S), R = rows.length, zOf = (j) => (j / S - n * SE) / CE;
    for (let r = 0; r < R; r++) { const row = rows[r], j = j0 + (R - 1 - r); let c = 0;
      while (c < row.length) { const ch = row[c]; if (ch === '.') { c++; continue; } let c1 = c; while (c1 < row.length && row[c1] === ch) c1++;
        const p = pal[ch]; if (!p) throw new Error('paint ' + tag + ': no colour for "' + ch + '"');
        plate(C, e0 + c / S, e0 + c1 / S, n, zOf(j), zOf(j + 1), p[0], { tag: 'px.' + tag, b: p[1] || 0 }); c = c1; } }
    return { e0, e1: e0 + Math.max(...rows.map(x => x.length)) / S, z0: zOf(j0), z1: zOf(j0 + R) };
  }
  const rowsFor = (z) => Math.round(z * CE * S);
  const EDGE = 1 / (SE * S);

  // ---- the chalk hand: the menu board's 3 x 5 font, with the four letters MUSIC TONIGHT needs and it lacks ----------------------------
  const FONT3 = Object.assign({}, TF.FONT3);
  [['M', '101 111 111 101 101'], ['U', '101 101 101 101 111'], ['G', '111 100 101 101 111'], ['N', '110 101 101 101 101']].forEach(([c, r]) => { FONT3[c] = r.split(' '); });
  const textW3 = (s) => s.length * 4 - 1;
  function textRows(s, w, ink, bg) { const tw = textW3(s), left = Math.floor((w - tw) / 2), rows = [];
    for (let r = 0; r < 5; r++) { let line = bg.repeat(left); for (let k = 0; k < s.length; k++) { const g = FONT3[s[k]]; if (!g) throw new Error('FONT3 has no ' + s[k]);
        line += g[r].replace(/1/g, ink).replace(/0/g, bg); if (k < s.length - 1) line += bg; } rows.push(line + bg.repeat(w - line.length)); }
    return rows; }
  const WORDS = ['MUSIC', 'TONIGHT'], MUSIC = { wPx: 35, hPx: 22 };
  /* the board as pixel rows: a 2 px oak frame round a slate, MUSIC in yellow chalk and underlined (as TODAY is), TONIGHT in white */
  function musicImage() { const { wPx, hPx } = MUSIC, iw = wPx - 4, bg = 's', rows = [], blank = () => rows.push(bg.repeat(iw));
    blank(); blank(); rows.push(...textRows(WORDS[0], iw, 'y', bg)); blank();
    { const tw = textW3(WORDS[0]), l = Math.floor((iw - tw) / 2); rows.push(bg.repeat(l) + 'y'.repeat(tw) + bg.repeat(iw - l - tw)); }
    blank(); blank(); rows.push(...textRows(WORDS[1], iw, 'k', bg));
    while (rows.length < hPx - 4) blank();
    return Array(hPx).fill(0).map((_, r) => r < 2 || r >= hPx - 2 ? 'o'.repeat(wPx) : 'oo' + rows[r - 2] + 'oo'); }

  // ---- the pieces ------------------------------------------------------------------------------------------------------------------
  const PIECES = {}, ORDER = [];
  /* meta as the furniture kit's: pts (named points, plan metres [e, n, z]), name, group (stage|kitchen), mount (ground|wall|table),
     wall, layer, walk (solid | on: walked over, the stage and its step | behind), foot [e0, e1, n0, n1], h, hang, notes */
  function def(key, meta, build) {
    const kind = PRE + key; if (TF.PIECES[key]) throw new Error('tavernStageKitchen.js: the furniture kit already has ' + key);
    PIECES[key] = Object.assign({ key, kind, id: 'prop.tavern_' + key.replace(/[A-Z]/g, (m) => '_' + m.toLowerCase()) }, meta); ORDER.push(key);
    NS.B[kind] = function (C) { build(C, C.s.o || {}); const f = meta.foot; C.dims = { w: +(f[1] - f[0]).toFixed(3), d: +(f[3] - f[2]).toFixed(3), h: meta.h, floor: 0 }; };
    NS.KINDS[kind] = { label: meta.name, foot: meta.foot.slice() };
  }

  /* ============================== THE STAGE ============================== */
  const STAGE = { depth: 2.0, h: 0.30, boardPx: 5, lip: 0.05 };   // boardPx: a board and its seam are this many screen rows deep at dir 4
  /* a plank deck on the box [e0, e1] x [n0, n1] with its top at z = H: boards running east-west, one dark seam row between boards,
     butt joints one pixel wide and staggered, each length of board one of three near tones (worn, plain, scrubbed). seed varies the lay. */
  function deck(C, e0, e1, n0, n1, H, tag, seed) {
    const pitch = STAGE.boardPx * PXN, lip = STAGE.lip;
    box(C, e0 + 0.02, e1 - 0.02, n0 + 0.02, n1, 0, H - lip, 'tvRiser', { tag: tag + '.riser', noTop: true });
    box(C, e0, e1, n0, n1, H - lip, H - 0.003, 'tvStage', { tag: tag + '.nosing', b: -2, topB: -3 });   // its top shows between the boards: the seams
    let r = 0;
    for (let n = n0; n < n1 - 1e-6; n += pitch, r++) { const nB = Math.min(n + pitch - PXN, n1);
      let e = e0, i = 0; const first = 0.5 + 1.9 * NS.lib.hsh(r + seed, 3, 7);
      while (e < e1 - 1e-6) { const len = i === 0 ? first : 1.5 + 1.5 * NS.lib.hsh(r + seed, i, 11); let eN = gx(e + len); if (eN > e1 - 0.4) eN = e1;
        const q = NS.lib.hsh(r * 7 + i + seed, 5, 13), b = q < 0.16 ? -1 : q < 0.78 ? 0 : 1, eB = eN >= e1 ? e1 : eN - 1 / S;
        F(C, [[e, n, H], [eB, n, H], [eB, nB, H], [e, nB, H]], 'tvStage', { tag: tag + '.board', b }); e = eN; i++; } }
  }
  const stageNotes = (w) => 'A plank platform for the band, ' + w + ' m wide, 2.0 m deep and 0.30 m high: one step up along its whole front edge, no rail. Worn boards running east-west, a dark riser. Its back goes on the north wall\'s foot. Nothing stands on it: chairs and players are their own pieces. Walked on: a figure on it is lifted 0.30 m (the standOn height).';
  def('stage', { pts: { standOn: [0, 0, STAGE.h], frontEdge: [0, -1.0, 0] }, name: 'Band stage, 5.3 m', group: 'stage', mount: 'ground', wall: 'north', layer: 'raised', walk: 'on', foot: [-2.65, 2.65, -1.0, 1.0], h: STAGE.h, notes: stageNotes('5.3') },
    (C) => deck(C, -2.65, 2.65, -1.0, 1.0, STAGE.h, 'stage', 0));
  def('stageSmall', { pts: { standOn: [0, 0, STAGE.h], frontEdge: [0, -1.0, 0] }, name: 'Band stage, 3.6 m', group: 'stage', mount: 'ground', wall: 'north', layer: 'raised', walk: 'on', foot: [-1.8, 1.8, -1.0, 1.0], h: STAGE.h, notes: stageNotes('3.6') },
    (C) => deck(C, -1.8, 1.8, -1.0, 1.0, STAGE.h, 'stage', 40));
  def('stageStep', { pts: { standOn: [0, 0, 0.15] }, name: 'Stage step (loose, half height)', group: 'stage', mount: 'ground', wall: null, layer: 'raised', walk: 'on', foot: [-0.6, 0.6, -0.15, 0.15], h: 0.15,
    notes: 'Optional. A loose plank step, 1.2 x 0.30 m and 0.15 m high (half the stage), to set against the stage front where a 0.30 m step up is too tall. Same boards and riser as the stage.' },
    (C) => deck(C, -0.6, 0.6, -0.15, 0.15, 0.15, 'step', 80));

  def('stageChair', { pts: { seat: [0, 0, 0.46] }, name: 'Plain wooden chair', group: 'stage', mount: 'ground', wall: null, layer: 'raised', walk: 'solid', foot: [-0.21, 0.21, -0.21, 0.21], h: 0.88,
    notes: 'A plain oak kitchen chair for a seated player: a plank seat at 0.46 m (the tavern\'s seat height), a low back of one broad rail, its back on +n. No arms, so an accordion, a guitar or a drum clears it. Faces the camera at dir 4.' }, (C) => {
    const s = 0.2, zS = 0.46, w = 0.045;
    legs(C, [[-s + 0.03, -s + 0.03], [s - 0.03, -s + 0.03]], 0, zS - 0.04, w, 'tvOak', 'chair.leg');
    legs(C, [[-s + 0.03, s - 0.03], [s - 0.03, s - 0.03]], 0, 0.86, w, 'tvOak', 'chair.post');
    box(C, -s, s, -s, s, zS - 0.04, zS, 'tvOak', { tag: 'chair.seat', topB: 1 });
    box(C, -s + 0.01, s - 0.01, s - 0.055, s - 0.01, 0.7, 0.88, 'tvOak', { tag: 'chair.rail', b: 1 });
    for (const y of [-s + 0.03, s - 0.03]) stick(C, [-s + 0.03, y, 0.18], [s - 0.03, y, 0.18], 0.03, 'tvOak', { tag: 'chair.stretcher', b: -1 });
  });

  def('musicBoard', { pts: { interact: [0, -0.7, 0] }, name: 'MUSIC TONIGHT chalkboard', group: 'stage', mount: 'wall', wall: 'north', layer: 'raised', walk: 'behind', foot: [-0.546875, 0.546875, -0.05, 0], h: 2.1, hang: 2.1,
    notes: 'An oak-framed slate, 1.09 x 0.90 m (35 x 22 px), chalked MUSIC TONIGHT in the menu board\'s 3 x 5 pixel hand, MUSIC in yellow and underlined as TODAY is. Hangs from its top centre at 2.10 m. The words are painted, as the menu board\'s are.' }, (C) => {
    const { wPx, hPx } = MUSIC, z1 = 2.1 - 0.01, z0 = z1 - hPx / (CE * S), n = -EDGE, img = musicImage(), eL = -Math.floor(wPx / 2) / S;
    box(C, eL, eL + wPx / S, n, 0, z0 - 0.01, z0 + hPx / (CE * S) + 0.01, 'tvOak', { tag: 'chalk.frame', topB: 1 });
    paint(C, img, { o: ['tvOak', 0], s: ['tvSlate', 0], k: ['tvChalk', 0], y: ['tvChalkY', 0] }, eL, n - 0.002, z0, 'chalk.board');
  });

  /* ============================== THE KITCHEN (the back room) ============================== */
  const RANGE = { topZ: 0.82, potAt: [0.27, -0.04], kettleAt: [-0.27, 0.02], pipeAt: [-0.38, 0.19], pipeR: 0.075, pipeTop: 2.4 };
  def('kitchenRange', { pts: { pot: [RANGE.potAt[0], RANGE.potAt[1], RANGE.topZ], kettle: [RANGE.kettleAt[0], RANGE.kettleAt[1], RANGE.topZ], cook: [RANGE.potAt[0] - 0.10, RANGE.potAt[1] - 0.47, 0], interact: [0, -0.75, 0] },
    name: 'Cast-iron kitchen range', group: 'kitchen', mount: 'ground', wall: 'north', layer: 'raised', walk: 'solid', foot: [-0.6, 0.6, -0.3, 0.3], h: RANGE.pipeTop,
    notes: 'A black cast-iron range, 1.2 m wide and 0.6 m deep, the cooking top at 0.82 m (the height the tavern clips take for the stove). A cream enamel oven door and a firebox door, nickel handles and a nickel towel rail, a low back guard, and a stove pipe on the west going up the wall to 2.4 m. The pot stands on the east half of the top and the kettle on the west (points pot, kettle). The keeper cooks at the point cook, facing north. Backs onto the north wall (its back at n +0.30). Drawn cold: no fire is painted.' }, (C) => {
    const W = 0.6, D = 0.3, T = RANGE.topZ;
    legs(C, [[-W + 0.07, -D + 0.07], [W - 0.07, -D + 0.07], [-W + 0.07, D - 0.07], [W - 0.07, D - 0.07]], 0, 0.14, 0.08, 'tvIron', 'range.leg', -1);
    box(C, -W + 0.02, W - 0.02, -D + 0.03, D, 0.14, T - 0.05, 'tvIron', { tag: 'range.body', b: 1 });
    box(C, -W, W, -D, D, T - 0.05, T, 'tvIron', { tag: 'range.top', b: 2, topB: 3 });
    // the back guard and the pipe
    box(C, -W, W, D - 0.05, D, T, T + 0.24, 'tvIron', { tag: 'range.guard', b: 2 });
    box(C, -W, W, D - 0.07, D, T + 0.24, T + 0.27, 'tvNickel', { tag: 'range.guardrail' });
    cyl(C, RANGE.pipeAt[0], RANGE.pipeAt[1], RANGE.pipeR + 0.02, T, T + 0.06, 8, 'tvIron', { tag: 'range.collar', b: 1 });
    cyl(C, RANGE.pipeAt[0], RANGE.pipeAt[1], RANGE.pipeR, T + 0.06, RANGE.pipeTop, 8, 'tvIron', { tag: 'range.pipe', b: 3 });
    // the front: the firebox door (west) and the oven door (east), proud of the body; nickel handles; the towel rail
    const nF = -D + 0.03, nd = nF - 0.02;
    box(C, -0.53, -0.16, nd, nF, 0.5, 0.72, 'tvIron', { tag: 'range.firedoor', b: 3 });
    box(C, -0.53, -0.16, nd, nF, 0.2, 0.44, 'tvIron', { tag: 'range.ashdoor', b: 3 });
    box(C, -0.09, 0.53, nd, nF, 0.2, 0.72, 'tvCream', { tag: 'range.ovendoor', b: 1 });
    paint(C, ['kkkk'], { k: ['tvNickel', 1] }, -0.41, nd - 0.002, 0.6, 'range.pull');
    paint(C, ['kkkk'], { k: ['tvNickel', 1] }, -0.41, nd - 0.002, 0.31, 'range.pull');
    paint(C, ['kkkkkkkk'], { k: ['tvNickel', 1] }, 0.09, nd - 0.002, 0.62, 'range.pull');
    stick(C, [-W + 0.04, -D - 0.03, T - 0.025], [W - 0.04, -D - 0.03, T - 0.025], 0.03, 'tvNickel', { tag: 'range.rail' });
  });

  const POT = { r: 0.15, h: 0.20 };
  def('cookPot', { pts: { rim: [0, 0, POT.h], stir: [0, 0, POT.h - 0.04] }, name: 'Cooking pot (chowder)', group: 'kitchen', mount: 'table', wall: null, layer: 'raised', walk: 'behind', foot: [-0.19, 0.19, -0.15, 0.15], h: POT.h,
    notes: 'A white enamel stock pot, 0.30 m across and 0.20 m tall, two side handles, open, full of chowder. Its anchor is its base: stand it on the range\'s pot point. Its own piece, so it can be taken off.' }, (C) => {
    cyl(C, 0, 0, POT.r, 0, POT.h, 12, 'tvEnamel', { tag: 'pot.body', noTop: true });
    disc(C, 0, 0, POT.h, POT.r, 12, 'tvEnamel', { tag: 'pot.rim', b: -1 });
    disc(C, 0, 0, POT.h + 0.001, POT.r - 0.035, 12, 'tvChowder', { tag: 'pot.chowder', b: 1 });
    for (const sx of [-1, 1]) box(C, sx < 0 ? -0.19 : 0.15, sx < 0 ? -0.15 : 0.19, -0.035, 0.035, 0.13, 0.165, 'tvEnamel', { tag: 'pot.handle', b: -1 });
  });
  def('kettle', { pts: { handle: [0, 0, 0.27] }, name: 'Kettle', group: 'kitchen', mount: 'table', wall: null, layer: 'raised', walk: 'behind', foot: [-0.12, 0.2, -0.12, 0.12], h: 0.27,
    notes: 'A pale blue enamel kettle, 0.24 m across, a spout to the east and a hoop handle over the lid. Its anchor is its base: stand it on the range\'s kettle point. Its own piece, so it can be taken off.' }, (C) => {
    frustum(C, 0, 0, 0.12, 0.095, 0, 0.15, 10, 'tvEnamelBlue', { tag: 'kettle.body', b: 1, top: 'tvEnamelBlue', topB: 2 });
    cyl(C, 0, 0, 0.05, 0.15, 0.175, 8, 'tvEnamelBlue', { tag: 'kettle.lid' });
    stick(C, [0.09, 0, 0.06], [0.19, 0, 0.16], 0.04, 'tvEnamelBlue', { tag: 'kettle.spout' });
    for (const sx of [-1, 1]) stick(C, [sx * 0.085, 0, 0.15], [sx * 0.085, 0, 0.255], 0.03, 'tvIron', { tag: 'kettle.handle', b: 3 });
    stick(C, [-0.1, 0, 0.255], [0.1, 0, 0.255], 0.03, 'tvIron', { tag: 'kettle.handle', b: 3 });
  });

  def('storesShelf', { pts: { interact: [0, -0.65, 0] }, name: 'Stores shelf', group: 'kitchen', mount: 'ground', wall: 'north', layer: 'raised', walk: 'solid', foot: [-0.75, 0.75, -0.2, 0.2], h: 1.9,
    notes: 'An open pine shelf unit, 1.5 m wide and 1.9 m tall. Top shelf: preserve jars (jam, pickles, honey) with white lids. Second: tins in red, cream and blue with paper labels. Third: two flour sacks and a stoneware crock. Bottom: a slatted crate of potatoes and a sack. Backs onto the north wall (its back at n +0.20).' }, (C) => {
    const W = 0.75, Wi = 0.71, d0 = -0.2, d1 = 0.2, top = 1.9;
    box(C, -W, -Wi, d0, d1, 0, top - 0.04, 'tvPine', { tag: 'stores.side' }); box(C, Wi, W, d0, d1, 0, top - 0.04, 'tvPine', { tag: 'stores.side' });
    box(C, -W - 0.02, W + 0.02, d0 - 0.02, d1, top - 0.04, top, 'tvPine', { tag: 'stores.top', b: 1 });
    box(C, -Wi, Wi, d1 - 0.02, d1, 0.06, top - 0.04, 'tvPine', { tag: 'stores.back', b: -2 });
    const shelves = [0.1, 0.6, 1.02, 1.42];
    for (const z of shelves) box(C, -Wi, Wi, d0, d1 - 0.02, z - 0.04, z, 'tvPine', { tag: 'stores.board', b: 1 });
    // top shelf: preserve jars, 3 px wide, a white lid on each
    { const z = shelves[3], fill = ['tvJam', 'tvPickle', 'tvHoney', 'tvJam', 'tvHoney', 'tvPickle', 'tvJam', 'tvPickle', 'tvHoney', 'tvJam'];
      fill.forEach((m, i) => { const e0 = gx(-0.66 + i * 0.135), tall = i % 3 !== 1, h = tall ? 0.2 : 0.14;
        box(C, e0, e0 + 3 / S, -0.12, -0.03, z, z + h, m, { tag: 'jar', b: 1 }); box(C, e0, e0 + 3 / S, -0.12, -0.03, z + h, z + h + 0.035, 'tvEnamel', { tag: 'jar.lid' }); }); }
    // second shelf: tins with a paper label, 4 px wide, a few stacked two high
    { const z = shelves[2], tins = [['tvTinRed', 0.2], ['tvCream', 0.16], ['tvTinBlue', 0.22], ['tvTinRed', 0.16], ['tvCream', 0.2], ['tvTinBlue', 0.16], ['tvCream', 0.22], ['tvTinRed', 0.2]];
      tins.forEach(([m, h], i) => { const e0 = gx(-0.66 + i * 0.17);
        box(C, e0, e0 + 4 / S, -0.14, -0.02, z, z + h, m, { tag: 'tin', b: 1 });
        box(C, e0, e0 + 4 / S, -0.142, -0.14, z + 0.05, z + 0.05 + 2 / (CE * S), 'tvLabel', { tag: 'tin.label', b: 1 }); }); }
    // third shelf: two flour sacks (a tied neck on each) and a crock
    { const z = shelves[1];
      for (const e of [-0.62, -0.26]) { box(C, e, e + 0.3, -0.15, 0.08, z, z + 0.26, 'tvSack', { tag: 'sack', b: 1 }); box(C, e + 0.09, e + 0.21, -0.1, 0.03, z + 0.26, z + 0.32, 'tvSack', { tag: 'sack.neck' }); }
      cyl(C, 0.36, -0.03, 0.14, z, z + 0.24, 10, 'tvCeramic', { tag: 'crock' }); cyl(C, 0.36, -0.03, 0.1, z + 0.24, z + 0.27, 10, 'tvTan', { tag: 'crock.lid', b: 2 }); }
    // bottom shelf: a slatted crate of potatoes, and a sack beside it
    { const z = shelves[0], a = -0.64, b = -0.02;
      box(C, a, b, -0.17, 0.12, z, z + 0.3, 'tvPine', { tag: 'crate', b: 2, top: 'tvSpud', topB: 1 });
      for (const zz of [0.1, 0.2]) paint(C, ['d'.repeat(Math.round((b - a) * S))], { d: ['tvPine', -1] }, a, -0.172, z + zz, 'crate.gap');
      box(C, 0.14, 0.56, -0.15, 0.1, z, z + 0.34, 'tvSack', { tag: 'sack', b: 0 }); box(C, 0.26, 0.44, -0.1, 0.05, z + 0.34, z + 0.4, 'tvSack', { tag: 'sack.neck', b: -1 }); }
  });

  def('prepCounter', { pts: { worktop: [0, 0, 0.9], board: [-0.18, -0.05, 0.925], stand: [0, -0.75, 0] }, name: 'Prep counter', group: 'kitchen', mount: 'ground', wall: 'north', layer: 'raised', walk: 'solid', foot: [-0.6, 0.6, -0.3, 0.3], h: 0.9,
    notes: 'A sage-painted cupboard base, 1.2 m wide, under a scrubbed pine worktop at 0.90 m, two doors with brass knobs. On it a pale maple cutting board with a cut loaf, and a white enamel bowl. Backs onto the north wall (its back at n +0.30).' }, (C) => {
    const W = 0.6, D = 0.3, H = 0.9;
    box(C, -W + 0.02, W - 0.02, -D + 0.04, D, 0, 0.08, 'tvSage', { tag: 'prep.plinth', b: -1 });
    box(C, -W + 0.02, W - 0.02, -D + 0.02, D, 0.08, H - 0.04, 'tvSage', { tag: 'prep.base', b: 1 });
    box(C, -W, W, -D, D, H - 0.04, H, 'tvPine', { tag: 'prep.top', b: 1, topB: 2 });
    const nF = -D + 0.02 - 0.002;
    paint(C, Array(rowsFor(0.72)).fill('d'), { d: ['tvSage', -1] }, -0.5 / S, nF, 0.1, 'prep.seam');
    for (const e of [-3 / S, 1 / S]) paint(C, ['kk', 'kk'], { k: ['tvBrass', 1] }, e, nF - 0.002, 0.6, 'prep.knob');
    // the cutting board, a loaf with a cut end, a bowl
    box(C, -0.42, 0.06, -0.2, 0.1, H, H + 0.025, 'tvBoard', { tag: 'prep.board', b: 1, topB: 2 });
    box(C, -0.34, -0.1, -0.12, 0.03, H + 0.025, H + 0.12, 'tvLoaf', { tag: 'prep.loaf', b: 1 });
    box(C, -0.1, -0.07, -0.12, 0.03, H + 0.025, H + 0.12, 'tvChowder', { tag: 'prep.crumb', b: 1 });
    frustum(C, 0.34, -0.04, 0.08, 0.13, H, H + 0.09, 10, 'tvEnamel', { tag: 'prep.bowl', top: 'tvEnamel', topB: -1 });
  });

  root.TavernStageKitchen = { VERSION, PRE, PIECES, ORDER, RAMPS, FONT3, WORDS, MUSIC, STAGE, RANGE, POT, musicImage, textRows, textW3, kind: (key) => PRE + key, list: () => ORDER.slice() };
})(typeof globalThis !== 'undefined' ? globalThis : this);
