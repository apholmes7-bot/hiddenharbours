/* THE DORY & LANTERN (ST PETERS TAVERN): THE KEEPER'S FLAT AND THE BAR, A FURNITURE KIT (globalThis.TavernFurniture), 1.1.0, 2026-12-05.
   The tavern and its keeper are new and not yet in the repository (no building record, no room, no Def). This kit draws the
   furniture as standalone pieces that drop into that interior when it is built: the keeper's flat upstairs (dining table and
   chair, wardrobe, bookshelf, writing desk, coat stand, a braided rag rug, a wood box for the stove, three framed pictures, a
   floor lamp and two table lamps) and the bar (dartboard, schoolhouse clock, back bar with its bottles, menu chalkboard, a
   round pub table with stools, a high-top with tall stools, and a booth).

   Drawn on the stores kit's builders (plaza-stores/nmcStores.js, main): plan metres, e east, n north, z up, the show face
   SOUTH (toward the camera at dir 4); 32 px = 1 m; the 40 degree camera and the shared light pass (CoastalPass.light), relit
   from any WeatherSky sky. No dither, no keyline, no texture: every face is one material and the light bands it.

   THE VIEW is the street buildings' own: NmcStores.render frames every piece with camBasis(dir) at ELEV 40, the function and
   constants that draw the Nine Mile Creek street buildings, so a top shows depth x sin 40 x 32 px and a front height x cos 40
   x 32 px, as a roof and a wall do. Every box-like piece shows its top and its near side in all eight facings.
   LAMPS are drawn unlit and lit by the game (the settled night rule): lamp() records each light point; nothing lit is painted.
   Tones are the interior prop rig's ramps (docs/art/rigs/interiorPropRig.js: WOODS oak/walnut/pine, BODY sage/blue/red/cream,
   BRASS, CERAMIC), added to NmcStores.RAMP under tv* keys at load, so the pieces sit beside the room furniture on one ladder.

   THE FRAME. Floor pieces: the origin is the floor centre of the footprint (the interior props' and rooms' pivot). Pieces that
   back onto a wall have their back on +n (the north wall at dir 4). Wall pieces: the wall plane is n = 0 and the piece comes out
   to -n; the origin is on the floor at the wall's foot under the piece, the geometry at its true height, and the anchor (the
   sprite's pivot) is the HANGING POINT, PIECES[k].hang = z of the hook on the wall above the origin. Table lamps stand on
   furniture: the origin is the base's contact point.
   The stores builders keep a plan point (e, n, z) as the model point (-e, -n, z) (NmcStores P()). That model frame IS the
   SetPieceDef piece frame (+x right, +y the show face, +z up), so the bake writes bounds, colliders and points as (-e, -n, z).

   PIXEL PAINTING. The small pictures that must read at scale 1 (the chalkboard's words, the paintings, the dart board, the clock
   face) are painted as runs of whole pixels: each run is a flat plate on the face's plane, sized so it covers exactly its pixels
   at dir 4 (paint()). They are real geometry, so the other seven facings foreshorten them like any face.

   Kinds are registered on NmcStores.B / KINDS as tv_<key>. Load after weatherSky.js, coastalPass.js, nmcSetPieces.js, nmcStores.js. */
(function (root) {
  'use strict';
  const NS = root.NmcStores;
  if (!NS || !NS.lib || !NS.RAMP) throw new Error('tavernFurniture.js: load plaza-stores/nmcStores.js first');
  const VERSION = '1.1.0', PRE = 'tv_';
  const { F, box, plate, stick, cyl, lamp } = NS.lib;
  const S = 32, DEG = Math.PI / 180, SE = Math.sin(40 * DEG), CE = Math.cos(40 * DEG);

  // ---- ramps, dark to light (interiorPropRig.js where it has one; new ones keyed to it) -------------------------------------------
  const RAMPS = {
    tvOak: ['#553d23', '#6b4e30', '#7f603b', '#957749', '#ab8d5f', '#c1a578'], tvWalnut: ['#2f2018', '#412c20', '#54402e', '#68533e', '#7d6851', '#947f66'],
    tvPine: ['#6b4e2b', '#7e5d34', '#8f6d40', '#a5824f', '#bb9a63', '#d0b47e'], tvSage: ['#3a4636', '#4a5843', '#5c6b52', '#718063', '#889777', '#a1ae90'],
    tvBlue: ['#33454a', '#43585d', '#556d72', '#6a848a', '#849ea3', '#a3b9bd'], tvRed: ['#4a130f', '#671b14', '#88271c', '#a33124', '#bd4230', '#d25a42'],
    tvCream: ['#8a6f3c', '#a6884b', '#c2a35f', '#d8bd7c', '#e9d59d', '#f5e7c1'], tvPlum: ['#2e2333', '#3f3047', '#523f5d', '#664f73', '#7d648b', '#9079a1'],
    tvGold: ['#5e4a12', '#7c6119', '#987a26', '#b39440', '#c8ab5e', '#dbc182'], tvBrass: ['#59410f', '#795819', '#977326', '#b28e3b', '#c8a757', '#dcc17d'],
    tvCeramic: ['#868b89', '#a3a8a4', '#c0c4be', '#d8dcd4', '#ebeee6', '#f7f9f2'], tvWhite: ['#8c928c', '#a6aaa2', '#bfc2b9', '#d5d8cf', '#e7e9e0', '#f3f4ec'],
    tvIron: ['#2a2622', '#34302b', '#3f3a34', '#4b453e', '#59524a', '#696158'], tvJar: ['#26394a', '#30475c', '#3b566f', '#4a6984', '#5e7f99', '#7896ad'],
    tvShade: ['#7d6d50', '#958566', '#ac9c7c', '#c2b393', '#d5c8aa', '#e5dbc2'], tvCloth: ['#8a8070', '#a19786', '#b8ae9c', '#ccc3b1', '#ddd6c5', '#ebe6d8'],
    tvRush: ['#5e4a22', '#77602e', '#8f753b', '#a68a4b', '#ba9e5d', '#cbb172'], tvLeather: ['#3a1512', '#4c1c17', '#60251d', '#742f24', '#89392c', '#9e4535'],
    tvBaize: ['#1c3326', '#244030', '#2d4e3b', '#385e47', '#456f55', '#548266'], tvPaper: ['#8c8a80', '#a5a397', '#bcbaae', '#d0cec2', '#e1dfd4', '#efeee6'],
    tvInk: ['#22272c', '#2a3036', '#333a41', '#3d454d', '#48515a', '#545e68'], tvOilskin: ['#6e5410', '#8f6e15', '#b08a1c', '#cda528', '#e0bd3e', '#eed35c'],
    tvNavy: ['#1e2636', '#273145', '#313d55', '#3c4a65', '#495876', '#586887'], tvBark: ['#2e2219', '#3b2c20', '#4a3828', '#5a4532', '#6b543d', '#7d6449'],
    tvLogEnd: ['#6f5232', '#86643e', '#9c774c', '#b08a5c', '#c29d6e', '#d2b183'], tvTan: ['#5a3d22', '#704c2b', '#875c35', '#9d6d40', '#b1804f', '#c39463'],
    tvGlassG: ['#123020', '#1a4029', '#235236', '#2e6644', '#3d7b54', '#4f9066'], tvGlassA: ['#4a2a08', '#64390c', '#7f4a12', '#9a5e1a', '#b37527', '#c98e3a'],
    tvGlassC: ['#4f605e', '#647774', '#7c8f8b', '#95a8a3', '#b0c1bc', '#cad8d3'], tvGlassB: ['#2c1a10', '#3b2416', '#4c2f1d', '#5e3b25', '#71492e', '#855a3a'],
    tvLabel: ['#857c64', '#9d9479', '#b4ab8f', '#c8c0a4', '#d9d2b8', '#e7e1cb'], tvMirror: ['#3c4a4f', '#4a5a60', '#5b6c72', '#6e8086', '#84959a', '#9cabb0'],
    tvSlate: ['#22302b', '#293832', '#31423b', '#3a4d45', '#455950', '#52675d'], tvChalk: ['#a5a89f', '#bec1b8', '#d8dad1', '#eceee6', '#f4f5ef', '#fafaf6'],
    tvChalkY: ['#9d8c48', '#b5a458', '#d0bf6e', '#e2d286', '#ece09a', '#f4eab2'], tvDartK: ['#232421', '#2b2c29', '#343532', '#3e3f3b', '#494a45', '#55564f'],
    tvDartC: ['#8a805f', '#a29877', '#c4ba98', '#d6cdae', '#e3dbc0', '#eee8d2'], tvDartR: ['#4e1210', '#691815', '#962520', '#ad3027', '#c1402f', '#d25544'],
    tvDartG: ['#0f2e1d', '#163d27', '#26603d', '#307149', '#3c8456', '#4c9866'], tvSky: ['#5f7f8f', '#7896a4', '#9cb8c3', '#b6d0d8', '#cbe0e6', '#ddedf0'],
    tvSea: ['#1b3647', '#234357', '#2f566c', '#3c687e', '#4a7a90', '#5b8da2'], tvLand: ['#2b3d23', '#364c2c', '#486339', '#567445', '#668650', '#78985e'],
    tvGilt: ['#4f3a12', '#6b5019', '#94732a', '#ae8e3c', '#c4a64f', '#d8bc66'], tvRock: ['#3b3833', '#4a4640', '#5e5951', '#6f6a61', '#827c72', '#958f85'],
    tvRoof: ['#3a1612', '#4f1d17', '#6e2a1f', '#843427', '#9a4131', '#ad4f3d'],
  };
  for (const k in RAMPS) NS.RAMP[k] = RAMPS[k];

  // ---- builders this kit adds (plan metres, the stores kit's F) -----------------------------------------------------------------
  const ring = (e, n, r, k, ph) => { const Q = []; for (let i = 0; i < k; i++) { const a = (i + (ph == null ? 0.5 : ph)) / k * 2 * Math.PI; Q.push([e + Math.cos(a) * r, n + Math.sin(a) * r]); } return Q; };
  /* a truncated cone, axis up: r0 at z0, r1 at z1; o.top / o.bot cap materials, o.em the sides' emitter, o.topEm the top's */
  function frustum(C, e, n, r0, r1, z0, z1, k, mat, o) { o = o || {}; const A = ring(e, n, r0, k), B = ring(e, n, r1, k);
    for (let i = 0; i < k; i++) { const j = (i + 1) % k; F(C, [[A[i][0], A[i][1], z0], [A[j][0], A[j][1], z0], [B[j][0], B[j][1], z1], [B[i][0], B[i][1], z1]], mat, { tag: o.tag, b: o.b || 0, em: o.em }); }
    if (o.top) F(C, B.map(p => [p[0], p[1], z1]), o.top, { tag: (o.tag || '') + '.top', b: o.topB || 0, em: o.topEm });
    if (o.bot) F(C, A.map(p => [p[0], p[1], z0]), o.bot, { tag: (o.tag || '') + '.bot', b: o.botB || 0 }); }
  /* a round log or rod lying along n, from n0 (its south end, o.end the cut face) to n1 */
  function cylN(C, e, z, r, n0, n1, k, mat, o) { o = o || {}; const Q = ring(e, z, r, k, o.ph);
    for (let i = 0; i < k; i++) { const j = (i + 1) % k; F(C, [[Q[i][0], n0, Q[i][1]], [Q[j][0], n0, Q[j][1]], [Q[j][0], n1, Q[j][1]], [Q[i][0], n1, Q[i][1]]], mat, { tag: o.tag, b: o.b || 0 }); }
    F(C, Q.map(q => [q[0], n0, q[1]]), o.end || mat, { tag: (o.tag || '') + '.end', b: o.endB || 0 }); F(C, Q.map(q => [q[0], n1, q[1]]), mat, { tag: o.tag, b: o.b || 0 }); }
  /* a round log lying along e, from e0 to e1 (both ends cut, o.end) */
  function cylE(C, n, z, r, e0, e1, k, mat, o) { o = o || {}; const Q = ring(n, z, r, k, o.ph);
    for (let i = 0; i < k; i++) { const j = (i + 1) % k; F(C, [[e0, Q[i][0], Q[i][1]], [e1, Q[i][0], Q[i][1]], [e1, Q[j][0], Q[j][1]], [e0, Q[j][0], Q[j][1]]], mat, { tag: o.tag, b: o.b || 0 }); }
    for (const e of [e0, e1]) F(C, Q.map(q => [e, q[0], q[1]]), o.end || mat, { tag: (o.tag || '') + '.end', b: o.endB || 0 }); }
  /* a flat n-gon (ellipse) on the plane z */
  const disc = (C, e, n, z, rx, ry, k, mat, o) => { o = o || {}; F(C, ring(0, 0, 1, k).map(([x, y]) => [e + x * rx, n + y * ry, z]), mat, { tag: o.tag, b: o.b || 0, em: o.em }); };
  const legs = (C, pts, z0, z1, w, mat, tag) => { for (const [x, y] of pts) box(C, x - w / 2, x + w / 2, y - w / 2, y + w / 2, z0, z1, mat, { tag }); };
  const gx = (e) => Math.round(e * S) / S;
  /* PAINT a little picture of whole pixels on the south-facing plane n: rows top to bottom, one character a pixel ('.' none);
     pal maps a character to [material, band]. Column i covers e from eLeft + i/32 (snapped to the pixel grid); the bottom row's
     foot is at height zBottom, snapped so that at dir 4 every row is exactly one screen row. Faces are tagged px.<tag>. */
  function paint(C, rows, pal, eLeft, n, zBottom, tag) {
    const e0 = gx(eLeft), j0 = Math.round((n * SE + zBottom * CE) * S), R = rows.length, zOf = (j) => (j / S - n * SE) / CE;
    for (let r = 0; r < R; r++) { const row = rows[r], j = j0 + (R - 1 - r); let c = 0;
      while (c < row.length) { const ch = row[c]; if (ch === '.') { c++; continue; } let c1 = c; while (c1 < row.length && row[c1] === ch) c1++;
        const p = pal[ch]; if (!p) throw new Error('paint ' + tag + ': no colour for "' + ch + '"');
        plate(C, e0 + c / S, e0 + c1 / S, n, zOf(j), zOf(j + 1), p[0], { tag: 'px.' + tag, b: p[1] || 0 }); c = c1; } }
    return { e0, e1: e0 + Math.max(...rows.map(x => x.length)) / S, z0: zOf(j0), z1: zOf(j0 + R) };
  }
  /* the pixel height of a wall-plane span at dir 4 (how many screen rows z0..z1 covers on the plane n) */
  const rowsFor = (z) => Math.round(z * CE * S);
  const EDGE = 1 / (SE * S);   // a wall piece this deep shows one pixel row of its top edge at dir 4 (settled rule 4: face plus a sliver of top)

  // ---- a 3 x 5 chalk font: every glyph 4-connected, so no stroke is a lone pixel ------------------------------------------------
  const FONT3 = {};
  [['A', '111 101 111 101 101'], ['B', '111 101 110 101 111'], ['C', '111 100 100 100 111'], ['D', '110 101 101 101 110'], ['E', '111 100 110 100 111'],
    ['F', '111 100 110 100 100'], ['H', '101 101 111 101 101'], ['I', '111 010 010 010 111'], ['L', '100 100 100 100 111'], ['O', '111 101 101 101 111'],
    ['P', '111 101 111 100 100'], ['R', '111 101 110 101 101'], ['S', '111 100 111 001 111'], ['T', '111 010 010 010 010'], ['W', '101 101 111 111 101'],
    ['Y', '101 101 111 010 010'], ['&', '110 101 011 101 111'], [' ', '000 000 000 000 000']].forEach(([c, r]) => { FONT3[c] = r.split(' '); });
  const textW3 = (s) => s.length * 4 - 1;
  /* a line of text as 5 rows of characters (ink ch on bg), centred in width w */
  function textRows(s, w, ink, bg) { const tw = textW3(s), left = Math.floor((w - tw) / 2), rows = [];
    for (let r = 0; r < 5; r++) { let line = bg.repeat(left); for (let k = 0; k < s.length; k++) { const g = FONT3[s[k]]; if (!g) throw new Error('FONT3 has no ' + s[k]);
        line += g[r].replace(/1/g, ink).replace(/0/g, bg); if (k < s.length - 1) line += bg; } rows.push(line + bg.repeat(w - line.length)); }
    return rows; }
  const MENU = ['TODAY', 'CHOWDER', 'FISH & CHIPS', 'LOBSTER ROLL'];
  /* the chalkboard as pixel rows: a 2 px oak frame ('o') round a slate ('s') with the menu in chalk ('k'), TODAY in yellow chalk
     ('y') and underlined. One character, one art pixel: at dir 4 every row is one screen row and every column one screen column. */
  /* the era its lamps and signs follow (Round 7 of the owner's answers: rustic, mid or contemporary): old flat and bar furniture
     under incandescent lamps reads rustic. It follows the tavern building's era, which another pull request decides. */
  const ERA = 'rustic';
  const CHALK = { wPx: 56, hPx: 36 };
  function chalkImage() { const { wPx, hPx } = CHALK, iw = wPx - 4, bg = 's', rows = [];
    const blank = () => rows.push(bg.repeat(iw));
    blank(); blank(); rows.push(...textRows(MENU[0], iw, 'y', bg)); blank();
    { const tw = textW3(MENU[0]), l = Math.floor((iw - tw) / 2); rows.push(bg.repeat(l) + 'y'.repeat(tw) + bg.repeat(iw - l - tw)); }
    blank(); blank();
    for (let k = 1; k < MENU.length; k++) { rows.push(...textRows(MENU[k], iw, 'k', bg)); if (k < MENU.length - 1) { blank(); blank(); } }
    while (rows.length < hPx - 4) blank();
    return Array(hPx).fill(0).map((_, r) => r < 2 || r >= hPx - 2 ? 'o'.repeat(wPx) : 'oo' + rows[r - 2] + 'oo'); }

  // ---- the pieces --------------------------------------------------------------------------------------------------------------
  const PIECES = {}, ORDER = [];
  /* meta: pts (named points for the game, plan metres [e, n, z]: where to sit, stand, set a lamp; the bake adds 'hang' for wall
     pieces and 'light' for lamps), name, group (flat|bar), mount (ground|wall|table), wall (the wall it backs onto at dir 4, or
     null), layer (raised|floor), walk (solid: its footprint blocks; on: walked over; behind: no footprint of its own, it hangs on
     a wall or stands on furniture), foot [e0, e1, n0, n1] plan metres, h (metres), hang (wall pieces: hook height), lamp (the game lights it at its light point), lightKind (the lamp's kind, Round 6 of the owner's answers: these are incandescent),
     notes */
  function def(key, meta, build) {
    const kind = PRE + key; PIECES[key] = Object.assign({ key, kind, id: 'prop.tavern_' + key.replace(/[A-Z]/g, (m) => '_' + m.toLowerCase()) }, meta); ORDER.push(key);
    NS.B[kind] = function (C) { build(C, C.s.o || {}); const f = meta.foot; C.dims = { w: +(f[1] - f[0]).toFixed(3), d: +(f[3] - f[2]).toFixed(3), h: meta.h, floor: 0 }; };
    NS.KINDS[kind] = { label: meta.name, foot: meta.foot.slice() };
  }

  /* ============================== THE KEEPER'S FLAT ============================== */

  def('diningTable', { pts: { tabletop: [0, 0, 0.76] }, name: 'Dining table for two', group: 'flat', mount: 'ground', wall: null, layer: 'raised', walk: 'solid', foot: [-0.6, 0.6, -0.4, 0.4], h: 0.76,
    notes: 'Oak, a linen runner down its middle. Its chairs go at the east and west ends, facing in (the chair at dir 2 and dir 6).' }, (C) => {
    const W = 0.6, D = 0.4, H = 0.76;
    box(C, -W, W, -D, D, H - 0.04, H, 'tvOak', { tag: 'table.top' });
    box(C, -W + 0.06, W - 0.06, -D + 0.06, D - 0.06, H - 0.14, H - 0.04, 'tvOak', { tag: 'table.apron', b: -1 });
    legs(C, [[-W + 0.08, -D + 0.08], [W - 0.08, -D + 0.08], [-W + 0.08, D - 0.08], [W - 0.08, D - 0.08]], 0, H - 0.04, 0.06, 'tvOak', 'table.leg');
    box(C, -0.44, 0.44, -0.14, 0.14, H, H + 0.006, 'tvCloth', { tag: 'table.runner' });
  });

  def('diningChair', { pts: { seat: [0, 0, 0.46] }, name: 'Ladder-back chair', group: 'flat', mount: 'ground', wall: null, layer: 'raised', walk: 'solid', foot: [-0.22, 0.22, -0.22, 0.22], h: 0.96,
    notes: 'Oak with a rush seat; its back on +n. Faces the camera at dir 4; at a table end use dir 6 (west end, facing east) and dir 2 (east end, facing west).' }, (C) => {
    const s = 0.21, zS = 0.46, w = 0.045;
    legs(C, [[-s + 0.03, -s + 0.03], [s - 0.03, -s + 0.03]], 0, zS - 0.04, w, 'tvOak', 'chair.leg');
    legs(C, [[-s + 0.03, s - 0.03], [s - 0.03, s - 0.03]], 0, 0.96, w, 'tvOak', 'chair.post');
    box(C, -s, s, -s, s, zS - 0.045, zS, 'tvOak', { tag: 'chair.seat', top: 'tvRush' });
    for (const z of [0.62, 0.75]) box(C, -s + 0.05, s - 0.05, s - 0.05, s - 0.02, z, z + 0.06, 'tvOak', { tag: 'chair.slat' });
    box(C, -s + 0.01, s - 0.01, s - 0.055, s - 0.01, 0.87, 0.95, 'tvOak', { tag: 'chair.rail', b: 1 });
    stick(C, [-s + 0.03, -s + 0.03, 0.16], [s - 0.03, -s + 0.03, 0.16], 0.03, 'tvOak', { tag: 'chair.stretcher' });
  });

  def('wardrobe', { pts: { interact: [0, -0.75, 0] }, name: 'Painted wardrobe', group: 'flat', mount: 'ground', wall: 'north', layer: 'raised', walk: 'solid', foot: [-0.5625, 0.5625, -0.3, 0.3], h: 2.0,
    notes: 'Sage-painted pine, two panelled doors and brass knobs, a cornice. Backs onto the north wall (its back at n +0.30).' }, (C) => {
    const W = 0.5625, nF = -0.28;
    box(C, -W, W, -0.3, 0.3, 0, 0.1, 'tvSage', { tag: 'ward.plinth', b: -1 });
    box(C, -W + 0.03, W - 0.03, -0.28, 0.28, 0.1, 1.86, 'tvSage', { tag: 'ward.body' });
    box(C, -W - 0.03, W + 0.03, -0.32, 0.3, 1.86, 1.93, 'tvSage', { tag: 'ward.cornice', b: 1 });
    box(C, -W, W, -0.3, 0.29, 1.93, 2.0, 'tvSage', { tag: 'ward.cap' });
    // the doors: two leaves proud of the body, a dark meeting seam, a sunk panel in each (a darker frame round a field)
    const nd = nF - 0.02;
    box(C, -0.5, 0.5, nd, nF, 0.14, 1.82, 'tvSage', { tag: 'ward.door' });
    paint(C, Array(rowsFor(1.66)).fill('d'), { d: ['tvSage', -2] }, -1 / S, nd - 0.002, 0.15, 'ward.seam');
    for (const sx of [-1, 1]) { const a = sx < 0 ? -0.44 : 0.07, b = sx < 0 ? -0.07 : 0.44;
      for (const [z0, z1] of [[0.3, 1.0], [1.12, 1.68]]) { box(C, a, b, nd - 0.012, nd, z0, z1, 'tvSage', { tag: 'ward.panel', b: -1 }); box(C, a + 0.04, b - 0.04, nd - 0.016, nd - 0.012, z0 + 0.05, z1 - 0.05, 'tvSage', { tag: 'ward.field' }); } }
    paint(C, ['kk', 'kk'], { k: ['tvBrass', 1] }, -3 / S, nd - 0.004, 1.04, 'ward.knobL');
    paint(C, ['kk', 'kk'], { k: ['tvBrass', 1] }, 1 / S, nd - 0.004, 1.04, 'ward.knobR');
  });

  def('bookshelf', { pts: { interact: [0, -0.61, 0] }, name: 'Bookshelf', group: 'flat', mount: 'ground', wall: 'north', layer: 'raised', walk: 'solid', foot: [-0.46875, 0.46875, -0.16, 0.16], h: 1.9,
    notes: 'Oak, four shelves of books (spines in six cloth colours, a few lying flat). Backs onto the north wall (its back at n +0.16).' }, (C) => {
    const W = 0.46875, Wi = 0.4375, d0 = -0.16, d1 = 0.16;
    box(C, -W, -Wi, d0, d1, 0, 1.86, 'tvOak', { tag: 'shelf.side' }); box(C, Wi, W, d0, d1, 0, 1.86, 'tvOak', { tag: 'shelf.side' });
    box(C, -W - 0.02, W + 0.02, d0 - 0.02, d1, 1.86, 1.9, 'tvOak', { tag: 'shelf.top', b: 1 });
    box(C, -Wi, Wi, d0, d1, 0, 0.08, 'tvOak', { tag: 'shelf.plinth', b: -1 });
    box(C, -Wi, Wi, d1 - 0.02, d1, 0.08, 1.86, 'tvOak', { tag: 'shelf.back', b: -2 });
    const shelves = [0.08, 0.52, 0.96, 1.4];
    for (const z of shelves.slice(1)) box(C, -Wi, Wi, d0, d1 - 0.02, z - 0.025, z, 'tvOak', { tag: 'shelf.board' });
    const cloth = ['tvRed', 'tvNavy', 'tvBaize', 'tvGold', 'tvCloth', 'tvPlum', 'tvTan'];
    shelves.forEach((z, si) => { let x = -14, k = 0;
      while (x < 14) { const hv = NS.lib.hsh(x + 31, si, 7), wv = NS.lib.hsh(x + 5, si, 11), wpx = wv < 0.35 ? 1 : wv < 0.85 ? 2 : 3;
        if (hv < 0.07 && x < 9) { x += 2; continue; }   // a gap
        if (si === 3 && x > 6) {   // books lying flat at the end of the top shelf
          for (let L = 0; L < 3; L++) box(C, gx(0.2 + L * 0.005), gx(0.42 - L * 0.01), -0.12, 0.1, z + L * 0.05, z + L * 0.05 + 0.05, cloth[(L * 3 + si) % cloth.length], { tag: 'book.flat' });
          break; }
        const w = Math.min(wpx, 14 - x), h = 0.2 + 0.08 * NS.lib.hsh(x, si, 13), m = cloth[Math.floor(NS.lib.hsh(x * 3 + 1, si, 17) * cloth.length)];
        box(C, x / S, (x + w) / S, -0.12, 0.1, z, z + h, m, { tag: 'book', b: k % 3 === 2 ? -1 : 0 }); x += w; k++; } });
  });

  def('writingDesk', { pts: { desktop: [0, 0, 0.82], chair: [0, -0.6, 0] }, name: 'Writing desk', group: 'flat', mount: 'ground', wall: 'north', layer: 'raised', walk: 'solid', foot: [-0.55, 0.55, -0.275, 0.275], h: 0.82,
    notes: 'Walnut, a pedestal of three drawers on the east, a green baize inset, papers, a ledger and an inkwell. Backs onto the north wall (back at n +0.275).' }, (C) => {
    const W = 0.55, D = 0.275, H = 0.76;
    box(C, -W, W, -D, D, H - 0.04, H, 'tvWalnut', { tag: 'desk.top', b: 1 });
    box(C, 0.14, W - 0.03, -D + 0.02, D - 0.02, 0, H - 0.04, 'tvWalnut', { tag: 'desk.pedestal' });
    legs(C, [[-W + 0.05, -D + 0.06], [-W + 0.05, D - 0.06]], 0, H - 0.04, 0.05, 'tvWalnut', 'desk.leg');
    box(C, -W + 0.05, 0.14, D - 0.05, D - 0.02, 0.3, H - 0.04, 'tvWalnut', { tag: 'desk.modesty', b: -1 });
    box(C, -W + 0.05, 0.14, -D + 0.02, D - 0.05, H - 0.13, H - 0.04, 'tvWalnut', { tag: 'desk.apron' });
    const nP = -D + 0.02 - 0.002;   // the pedestal front: two dark seams and a brass pull on each drawer
    for (const z of [0.24, 0.47]) paint(C, ['d'.repeat(Math.round((W - 0.03 - 0.14) * S) - 1)], { d: ['tvWalnut', -2] }, 0.14 + 1 / S, nP, z, 'desk.seam');
    for (const z of [0.12, 0.35, 0.58]) paint(C, ['kk'], { k: ['tvBrass', 1] }, 0.31, nP - 0.002, z, 'desk.pull');
    paint(C, ['kk'], { k: ['tvBrass', 1] }, -0.24, -D + 0.02 - 0.004, 0.66, 'desk.pull');
    box(C, -0.46, 0.46, -0.2, 0.2, H, H + 0.004, 'tvBaize', { tag: 'desk.baize' });
    box(C, -0.4, -0.16, -0.12, 0.08, H + 0.004, H + 0.03, 'tvPaper', { tag: 'desk.papers' });
    box(C, 0.26, 0.44, -0.1, 0.12, H + 0.004, H + 0.05, 'tvRed', { tag: 'desk.ledger' });
    box(C, 0.12, 0.18, 0.02, 0.08, H + 0.004, H + 0.07, 'tvInk', { tag: 'desk.ink' });
  });

  def('coatStand', { pts: { hooks: [0, 0, 1.74] }, name: 'Coat stand with an oilskin', group: 'flat', mount: 'ground', wall: null, layer: 'raised', walk: 'solid', foot: [-0.25, 0.25, -0.25, 0.25], h: 1.96,
    notes: 'A walnut stand on four feet; a yellow oilskin hangs on its south hook and a sou’wester sits on top.' }, (C) => {
    stick(C, [0, 0, 0.02], [0, 0, 1.8], 0.05, 'tvWalnut', { tag: 'stand.post' });
    for (let k = 0; k < 4; k++) { const a = (k + 0.5) * Math.PI / 2; stick(C, [0, 0, 0.14], [Math.cos(a) * 0.23, Math.sin(a) * 0.23, 0.015], 0.045, 'tvWalnut', { tag: 'stand.foot' });
      stick(C, [0, 0, 1.64], [Math.cos(a) * 0.13, Math.sin(a) * 0.13, 1.74], 0.03, 'tvWalnut', { tag: 'stand.hook' }); }
    // the oilskin on the south hook
    box(C, -0.15, 0.15, -0.2, -0.05, 1.42, 1.6, 'tvOilskin', { tag: 'coat.yoke', b: 1 });
    box(C, -0.18, 0.18, -0.22, -0.04, 0.82, 1.42, 'tvOilskin', { tag: 'coat.body' });
    for (const sx of [-1, 1]) box(C, sx < 0 ? -0.23 : 0.18, sx < 0 ? -0.18 : 0.23, -0.19, -0.07, 0.9, 1.5, 'tvOilskin', { tag: 'coat.sleeve', b: -1 });
    box(C, -0.07, 0.07, -0.19, -0.08, 1.6, 1.66, 'tvOilskin', { tag: 'coat.collar', b: -1 });
    paint(C, Array(rowsFor(0.5)).fill('d'), { d: ['tvOilskin', -2] }, -1 / S, -0.222, 0.9, 'coat.seam');
    // the sou'wester on top
    cyl(C, 0, 0, 0.16, 1.8, 1.82, 14, 'tvOilskin', { tag: 'hat.brim' }); cyl(C, 0, 0, 0.095, 1.82, 1.94, 12, 'tvOilskin', { tag: 'hat.crown', b: 1 });
  });

  def('braidedRug', { pts: {}, name: 'Braided rag rug', group: 'flat', mount: 'ground', wall: null, layer: 'floor', walk: 'on', foot: [-1.0, 1.0, -0.65, 0.65], h: 0.01,
    notes: 'An oval braided rag rug, 2.0 x 1.3 m, in rings of navy, cream, red and mustard. Lies under every figure (floor layer).' }, (C) => {
    const rings = [[1.0, 'tvNavy', -1], [0.88, 'tvCream', 0], [0.76, 'tvRed', -1], [0.64, 'tvNavy', -1], [0.52, 'tvGold', -1], [0.4, 'tvCream', 0], [0.28, 'tvRed', -1], [0.16, 'tvNavy', -1]];
    rings.forEach(([f, m, b], i) => disc(C, 0, 0, 0.004 + i * 0.0008, 1.0 * f, 0.65 * f, 48, m, { tag: 'rug.ring' + i, b }));
  });

  def('woodBox', { pts: { interact: [0, -0.65, 0] }, name: 'Wood box', group: 'flat', mount: 'ground', wall: null, layer: 'raised', walk: 'solid', foot: [-0.35, 0.35, -0.225, 0.225], h: 0.62,
    notes: 'A pine box of split birch and maple, cut ends to the front. Stands beside the stove.' }, (C) => {
    const W = 0.35, D = 0.225;
    box(C, -W, W, -D, -D + 0.025, 0, 0.36, 'tvPine', { tag: 'wbox.front' });
    box(C, -W, W, D - 0.025, D, 0, 0.46, 'tvPine', { tag: 'wbox.back', b: -1 });
    box(C, -W, -W + 0.025, -D, D, 0, 0.42, 'tvPine', { tag: 'wbox.side' }); box(C, W - 0.025, W, -D, D, 0, 0.42, 'tvPine', { tag: 'wbox.side' });
    paint(C, ['d'.repeat(22)], { d: ['tvPine', -2] }, -11 / S, -D - 0.002, 0.18, 'wbox.seam');
    // split logs lying east-west, stacked in the box: maple in its brown bark, birch in its white, the cut ends at the sides
    [[0.29, -0.13], [0.29, 0.0], [0.29, 0.13], [0.41, -0.065], [0.41, 0.065], [0.53, 0.0]].forEach(([z, n], i) => {
      const r = 0.064 + 0.01 * NS.lib.hsh(i, 3, 5), half = 0.27 - 0.03 * NS.lib.hsh(i, 7, 9), birch = i % 3 === 1;
      cylE(C, n, z, r, -half, half, 8, birch ? 'tvCloth' : 'tvBark', { tag: 'log', end: 'tvLogEnd', b: birch ? 0 : 0, ph: i * 0.11 }); });
  });

  /* framed pictures: a frame box on the wall, the canvas painted on its face. rows: the canvas, top to bottom */
  function picture(C, wPx, hPx, zc, frameMat, rows, pal, tag) {
    const w = wPx / S, hz = (hPx / (CE * S)), x0 = gx(-w / 2), zb = zc - hz / 2;
    box(C, x0, x0 + w, -0.004 - EDGE, -0.004, zb - 0.005, zb + hz + 0.005, frameMat, { tag: tag + '.frame', topB: 1 });
    const fr = Array(hPx).fill(0).map((_, r) => r === 0 || r === hPx - 1 ? 'f'.repeat(wPx) : 'f' + rows[r - 1] + 'f');
    paint(C, fr, Object.assign({ f: [frameMat, 0] }, pal), x0, -0.006 - EDGE, zb, tag);
  }
  const SKYSEA = { s: ['tvSky', 0], S: ['tvSky', 1], w: ['tvSea', 0], W: ['tvSea', -1], c: ['tvCloth', 1], h: ['tvNavy', -1], r: ['tvDartR', 0], g: ['tvLand', 0], G: ['tvLand', -1], k: ['tvRock', 0], t: ['tvWhite', 1], o: ['tvRoof', 0], y: ['tvChalkY', 0] };
  def('pictureSchooner', { pts: {}, name: 'Picture: a schooner', group: 'flat', mount: 'wall', wall: 'north', layer: 'raised', walk: 'behind', foot: [-0.25, 0.25, -0.06, 0], h: 1.75, hang: 1.75,
    notes: 'A gilt-framed painting of a two-masted schooner under sail, 0.50 x 0.41 m. Hangs from its top centre at 1.75 m.' }, (C) => {
    picture(C, 16, 10, 1.545, 'tvGilt', [
      'ssssSSSsssssss',
      'sssscsssscssss',
      'ssscccsscccsss',
      'sscccccscccccs',
      'wwwhhhhhhhhhww',
      'wwwwhhhhhhhwww',
      'WWwwwwwwWWwwww',
      'WWWWwwWWWWWWWW'], SKYSEA, 'pic.schooner');
  });
  def('pictureHarbour', { pts: {}, name: 'Picture: the harbour and its light', group: 'flat', mount: 'wall', wall: 'north', layer: 'raised', walk: 'behind', foot: [-0.3125, 0.3125, -0.06, 0], h: 1.76, hang: 1.76,
    notes: 'A walnut-framed harbour view: houses on the near shore, a white lighthouse on the point, a red dory on the water, 0.63 x 0.41 m. Hangs from its top centre at 1.76 m.' }, (C) => {
    picture(C, 20, 10, 1.555, 'tvWalnut', [
      'ssssssssssssssosss',
      'sSSSsssssssssstsss',
      'sssssssssssssstsss',
      'ssssssssssssggtggs',
      'wwwwwwwwwwwgggggGG',
      'oowoowwrrwwwwGGGGG',
      'ttwttwwwwwwwwwwkkk',
      'ggggggWWWWWWWWWWWW'], SKYSEA, 'pic.harbour');
  });
  def('pictureLighthouse', { pts: {}, name: 'Picture: a lighthouse on the rocks', group: 'flat', mount: 'wall', wall: 'north', layer: 'raised', walk: 'behind', foot: [-0.15625, 0.15625, -0.06, 0], h: 1.78, hang: 1.78,
    notes: 'A white-framed portrait of a red-capped lighthouse on its rock, 0.31 x 0.45 m. Hangs from its top centre at 1.78 m.' }, (C) => {
    picture(C, 10, 11, 1.555, 'tvWhite', [
      'sssoosss',
      'sssyysss',
      'sssttsss',
      'sssrrsss',
      'sssttsss',
      'wwwttwww',
      'wwkkkkww',
      'Wkkkkkkw',
      'WWWWWWWW'], SKYSEA, 'pic.lighthouse');
  });

  /* a lamp shade: a drum or empire shade of fabric, drawn unlit (no emitter). The game lights the lamp: lamp() records its
     light point, which the bake writes into the sidecar and the Def (the 'light' point), and nothing lit is painted. */
  function shade(C, r0, r1, z0, z1, k) { frustum(C, 0, 0, r0, r1, z0, z1, k, 'tvShade', { tag: 'lamp.shade', top: 'tvCloth', topB: 1 }); }
  def('floorLamp', { pts: {}, name: 'Floor lamp', group: 'flat', mount: 'ground', wall: null, layer: 'raised', walk: 'solid', foot: [-0.22, 0.22, -0.22, 0.22], h: 1.56, lamp: true, lightKind: 'incandescent',
    notes: 'A brass standard lamp with a linen drum shade, drawn unlit. The game lights it at its light point, inside the shade at 1.36 m.' }, (C) => {
    cyl(C, 0, 0, 0.15, 0, 0.035, 12, 'tvBrass', { tag: 'lamp.base' }); cyl(C, 0, 0, 0.06, 0.035, 0.07, 10, 'tvBrass', { tag: 'lamp.base', b: 1 });
    stick(C, [0, 0, 0.07], [0, 0, 1.3], 0.032, 'tvBrass', { tag: 'lamp.stem' });
    shade(C, 0.22, 0.175, 1.27, 1.53, 14);
    cyl(C, 0, 0, 0.022, 1.53, 1.56, 6, 'tvBrass', { tag: 'lamp.finial' });
    lamp(C, 0, 0, 1.36, '#ffd9a0', 0.9, 1.6);
  });
  def('tableLampBrass', { pts: {}, name: 'Table lamp, brass', group: 'flat', mount: 'table', wall: null, layer: 'raised', walk: 'behind', foot: [-0.14, 0.14, -0.14, 0.14], h: 0.5, lamp: true, lightKind: 'incandescent',
    notes: 'A brass column lamp with a linen drum shade, for a table or the desk, drawn unlit (the game lights it at its light point, 0.38 m above the base). Its anchor is the base: stand it on the furniture top.' }, (C) => {
    cyl(C, 0, 0, 0.08, 0, 0.035, 10, 'tvBrass', { tag: 'lamp.base' }); cyl(C, 0, 0, 0.035, 0.035, 0.07, 8, 'tvBrass', { tag: 'lamp.base', b: 1 });
    stick(C, [0, 0, 0.07], [0, 0, 0.34], 0.04, 'tvBrass', { tag: 'lamp.stem' });
    shade(C, 0.14, 0.11, 0.31, 0.47, 12); cyl(C, 0, 0, 0.018, 0.47, 0.5, 6, 'tvBrass', { tag: 'lamp.finial' });
    lamp(C, 0, 0, 0.38, '#ffd9a0', 0.6, 0.9);
  });
  def('tableLampJar', { pts: {}, name: 'Table lamp, blue ginger jar', group: 'flat', mount: 'table', wall: null, layer: 'raised', walk: 'behind', foot: [-0.17, 0.17, -0.17, 0.17], h: 0.46, lamp: true, lightKind: 'incandescent',
    notes: 'A blue glazed ginger-jar lamp with an empire shade, drawn unlit (the game lights it at its light point, 0.33 m above the base). Its anchor is the base: stand it on the furniture top.' }, (C) => {
    cyl(C, 0, 0, 0.06, 0, 0.03, 10, 'tvJar', { tag: 'jar.foot', b: -1 }); frustum(C, 0, 0, 0.065, 0.1, 0.03, 0.09, 10, 'tvJar', { tag: 'jar.body' });
    cyl(C, 0, 0, 0.1, 0.09, 0.18, 10, 'tvJar', { tag: 'jar.body', noTop: true }); frustum(C, 0, 0, 0.1, 0.055, 0.18, 0.235, 10, 'tvJar', { tag: 'jar.shoulder', top: 'tvJar' });
    cyl(C, 0, 0, 0.022, 0.235, 0.29, 6, 'tvBrass', { tag: 'jar.neck' });
    shade(C, 0.17, 0.095, 0.27, 0.44, 12); cyl(C, 0, 0, 0.016, 0.44, 0.46, 6, 'tvBrass', { tag: 'lamp.finial' });
    lamp(C, 0, 0, 0.33, '#ffd9a0', 0.6, 0.9);
  });

  /* ============================== THE BAR ============================== */

  def('dartboard', { pts: { bull: [0, -0.054, 1.73], oche: [0, -2.424, 0] }, name: 'Dartboard in its cabinet', group: 'bar', mount: 'wall', wall: 'north', layer: 'raised', walk: 'behind', foot: [-0.625, 0.625, -0.05, 0], h: 2.04, hang: 2.04,
    notes: 'A bristle board in a walnut cabinet with its doors open flat, a chalk score panel inside each. The bull at 1.73 m (regulation). Hangs from the cabinet top centre at 2.04 m. Leave 2.37 m clear in front for the oche.' }, (C) => {
    const z0 = 1.42, z1 = 2.04;
    box(C, -0.3125, 0.3125, -0.05, 0, z0, z1, 'tvWalnut', { tag: 'dart.cabinet' });
    for (const sx of [-1, 1]) box(C, sx < 0 ? -0.625 : 0.3125, sx < 0 ? -0.3125 : 0.625, -0.025, 0, z0, z1, 'tvWalnut', { tag: 'dart.door', b: -1 });
    // the board: a 15 x 12 pixel ellipse (a 0.46 m circle on the wall), wedges and rings
    const W = 15, H = 12, cx = 7.5, cy = 6, rows = [];
    for (let j = 0; j < H; j++) { let line = ''; for (let i = 0; i < W; i++) { const u = (i + 0.5 - cx) / 7.5, v = (j + 0.5 - cy) / 6, r = Math.hypot(u, v);
        if (r > 1.0) { line += 'b'; continue; } const a = Math.atan2(v, u) + Math.PI, sec = Math.floor(a / (2 * Math.PI / 10) + 0.5) % 2;
        line += r > 0.84 ? 'K' : r > 0.7 ? (sec ? 'R' : 'G') : r > 0.24 ? (sec ? 'k' : 'c') : r > 0.12 ? 'G' : 'R'; } rows.push(line); }
    const bh = rowsFor(z1 - z0) - 2, top = Math.floor((bh - H) / 2), board = [];
    for (let j = 0; j < bh; j++) board.push(j >= top && j < top + H ? 'b' + rows[j - top] + 'b' : 'b'.repeat(W + 2));
    paint(C, board, { b: ['tvWalnut', -2], K: ['tvDartK', 0], k: ['tvDartK', 0], c: ['tvDartC', 0], R: ['tvDartR', 0], G: ['tvDartG', 0] }, -8.5 / S, -0.052, z0 + 1 / (CE * S), 'dart.board');
    // the score panels inside the doors: slate, a chalk rule and one line of scores as short dashes. Upright one-pixel tally
    // strokes, or dash rows closer than three rows apart, shear into a checker at the diagonal facings.
    for (const sx of [-1, 1]) { const rows2 = ['ssssssss', 'kkkkkkks', 'ssssssss', 'ssssssss', 'ssssssss', 'skkskkks', 'ssssssss', 'ssssssss', 'ssssssss', 'ssssssss'];
      paint(C, rows2, { s: ['tvSlate', 0], k: ['tvChalk', 0] }, sx < 0 ? -0.5625 + 0 : 0.375, -0.027, 1.55, 'dart.score' + (sx < 0 ? 'L' : 'R')); }
  });

  def('wallClock', { pts: { dial: [0, -0.082, 2.0] }, name: 'Schoolhouse clock', group: 'bar', mount: 'wall', wall: 'north', layer: 'raised', walk: 'behind', foot: [-0.2, 0.2, -0.08, 0], h: 2.2, hang: 2.2,
    notes: 'A walnut schoolhouse regulator: an octagonal head with a brass bezel and a cream dial at a quarter past twelve, a drop case with its pendulum. Hangs from the head top at 2.20 m.' }, (C) => {
    // the drop case
    box(C, -0.11, 0.11, -0.06, 0, 1.56, 1.86, 'tvWalnut', { tag: 'clock.case' });
    paint(C, ['ggggg', 'ggggg', 'gbbgg', 'gbbgg', 'ggggg'].map(r => r), { g: ['tvMirror', -1], b: ['tvBrass', 1] }, -2 / S - 0.5 / S, -0.062, 1.63, 'clock.window');
    // the head: an octagonal prism, its face painted
    const Q = ring(0, 2.0, 0.2, 8, 0); for (let i = 0; i < 8; i++) { const j = (i + 1) % 8; F(C, [[Q[i][0], -0.08, Q[i][1]], [Q[j][0], -0.08, Q[j][1]], [Q[j][0], 0, Q[j][1]], [Q[i][0], 0, Q[i][1]]], 'tvWalnut', { tag: 'clock.head' }); }
    F(C, Q.map(q => [q[0], -0.08, q[1]]), 'tvWalnut', { tag: 'clock.face' });
    paint(C, [
      '...BBBBB...',
      '..BwwTwwB..',
      '.BwwwwwwwB.',
      'BwwwwHwwwwB',
      'BTwwwHHHwTB',
      'BwwwwwwwwwB',
      '.BwwwwwwwB.',
      '..BwwTwwB..',
      '...BBBBB...'], { B: ['tvBrass', 0], w: ['tvCloth', 1], T: ['tvInk', 0], H: ['tvInk', 0] }, -5.5 / S, -0.082, 2.0 - 4.5 / (CE * S), 'clock.dial');
  });

  def('chalkboard', { pts: { interact: [0, -0.9, 0] }, name: 'Menu chalkboard', group: 'bar', mount: 'wall', wall: 'north', layer: 'raised', walk: 'behind', foot: [-0.875, 0.875, -0.05, 0], h: 2.38, hang: 2.37,
    notes: 'An oak-framed slate, 1.75 x 1.46 m, chalked TODAY / CHOWDER / FISH & CHIPS / LOBSTER ROLL in a 3 x 5 pixel hand. Hangs from its top centre at 2.37 m. The words are painted; a later menu is a re-bake.' }, (C) => {
    const { wPx, hPx } = CHALK, z0 = 0.9, n = -EDGE, img = chalkImage();
    box(C, -wPx / 2 / S, wPx / 2 / S, n, 0, z0 - 0.01, z0 + hPx / (CE * S) + 0.01, 'tvOak', { tag: 'chalk.frame', topB: 1 });
    paint(C, img, { o: ['tvOak', 0], s: ['tvSlate', 0], k: ['tvChalk', 0], y: ['tvChalkY', 0] }, -wPx / 2 / S, n - 0.002, z0, 'chalk.board');
  });

  def('backBar', { pts: { worktop: [0, 0, 0.96], keeper: [0, -0.65, 0] }, name: 'Back bar with bottles', group: 'bar', mount: 'ground', wall: 'north', layer: 'raised', walk: 'solid', foot: [-1.2, 1.2, -0.25, 0.25], h: 2.22,
    notes: 'A walnut back bar, 2.4 m: a cupboard base with an oak worktop and a row of glasses, a mirror back and three shelves of bottles in green, amber, clear and brown glass. Backs onto the north wall (back at n +0.25).' }, (C) => {
    const W = 1.2, D = 0.25;
    box(C, -W, W, -D, D, 0, 0.08, 'tvWalnut', { tag: 'bar.plinth', b: -1 });
    box(C, -W + 0.02, W - 0.02, -D + 0.02, D, 0.08, 0.92, 'tvWalnut', { tag: 'bar.base' });
    box(C, -W - 0.02, W + 0.02, -D - 0.02, D - 0.02, 0.92, 0.96, 'tvOak', { tag: 'bar.worktop', b: 1 });
    const nF = -D + 0.02 - 0.002;
    for (const e of [-0.6, 0, 0.6]) paint(C, Array(rowsFor(0.8)).fill('d'), { d: ['tvWalnut', -2] }, gx(e) - 0.5 / S, nF, 0.1, 'bar.seam');
    for (const e of [-0.9, -0.3, 0.3, 0.9]) paint(C, ['kk'], { k: ['tvBrass', 1] }, gx(e) - 1 / S, nF - 0.002, 0.72, 'bar.pull');
    // the glasses on the worktop: upturned pints and tumblers
    for (let i = 0; i < 14; i++) { const e = gx(-1.05 + i * 0.16), tall = i % 3 !== 2; box(C, e, e + 2 / S, -0.15, -0.09, 0.96, 0.96 + (tall ? 0.15 : 0.09), 'tvGlassC', { tag: 'bar.glass', b: tall ? 0 : 1 }); }
    // the upper: posts, the mirror back, three shelves, the cornice
    box(C, -W + 0.02, W - 0.02, D - 0.04, D - 0.02, 0.96, 2.1, 'tvMirror', { tag: 'bar.mirror' });
    box(C, -W + 0.02, W - 0.02, D - 0.02, D, 0.08, 2.1, 'tvWalnut', { tag: 'bar.backboard' });   // one plain board down the whole back
    for (const e of [-W + 0.02, -0.04, W - 0.1]) box(C, e, e + 0.08, -0.02, D, 0.96, 2.12, 'tvWalnut', { tag: 'bar.post' });
    const shelves = [1.25, 1.56, 1.87];
    for (const z of shelves) box(C, -W + 0.1, W - 0.1, 0.0, D - 0.04, z - 0.03, z, 'tvOak', { tag: 'bar.shelf' });
    box(C, -W - 0.04, W + 0.04, -0.06, D, 2.1, 2.22, 'tvWalnut', { tag: 'bar.cornice', b: 1 });
    // the bottles: bodies 2 px, necks 1 px, caps; four glass colours, some labelled
    const GL = ['tvGlassG', 'tvGlassA', 'tvGlassC', 'tvGlassB'];
    [0.96].concat(shelves).forEach((z, si) => { if (si === 0) return;
      for (const [a, b] of [[-W + 0.1, -0.04], [0.04, W - 0.1]]) { let x = Math.ceil(a * S) + 1;
        while (x + 2 <= Math.floor(b * S) - 1) { const q = NS.lib.hsh(x, si, 23), g = GL[Math.floor(NS.lib.hsh(x + 7, si, 29) * 4)], kind = q < 0.45 ? 'wine' : q < 0.8 ? 'spirit' : 'squat';
          const hb = kind === 'wine' ? 0.17 : kind === 'spirit' ? 0.14 : 0.1, hn = kind === 'squat' ? 0.03 : 0.07, e0 = x / S;
          box(C, e0, e0 + 2 / S, 0.06, 0.12, z, z + hb, g, { tag: 'bottle' });
          box(C, e0, e0 + 1 / S, 0.075, 0.105, z + hb, z + hb + hn, g, { tag: 'bottle.neck', b: 1 });
          box(C, e0, e0 + 1 / S, 0.075, 0.105, z + hb + hn, z + hb + hn + 0.03, NS.lib.hsh(x, si, 31) < 0.5 ? 'tvDartR' : 'tvBrass', { tag: 'bottle.cap' });
          if (kind !== 'squat' && NS.lib.hsh(x, si, 37) < 0.55) box(C, e0, e0 + 2 / S, 0.058, 0.06, z + 0.03, z + 0.03 + 2 / (CE * S), 'tvLabel', { tag: 'bottle.label' });
          x += 3 + (NS.lib.hsh(x, si, 41) < 0.2 ? 1 : 0); } } });
  });

  def('pubTable', { pts: { tabletop: [0, 0, 0.75] }, name: 'Round pub table', group: 'bar', mount: 'ground', wall: null, layer: 'raised', walk: 'solid', foot: [-0.36, 0.36, -0.36, 0.36], h: 0.75,
    notes: 'An oak round top, 0.72 m across, on a cast-iron column and four feet. Two or three pub stools round it.' }, (C) => {
    cyl(C, 0, 0, 0.36, 0.72, 0.75, 18, 'tvOak', { tag: 'ptable.top', topB: 0 });
    cyl(C, 0, 0, 0.3, 0.68, 0.72, 14, 'tvOak', { tag: 'ptable.under', b: -1, noTop: true });
    cyl(C, 0, 0, 0.04, 0.06, 0.68, 8, 'tvIron', { tag: 'ptable.column' });
    for (let k = 0; k < 4; k++) { const a = (k + 0.5) * Math.PI / 2; stick(C, [0, 0, 0.08], [Math.cos(a) * 0.27, Math.sin(a) * 0.27, 0.02], 0.05, 'tvIron', { tag: 'ptable.foot' }); }
  });
  def('pubStool', { pts: { seat: [0, 0, 0.48] }, name: 'Pub stool', group: 'bar', mount: 'ground', wall: null, layer: 'raised', walk: 'solid', foot: [-0.18, 0.18, -0.18, 0.18], h: 0.48,
    notes: 'A low oak stool on four splayed legs with stretchers, for the pub table.' }, (C) => {
    cyl(C, 0, 0, 0.17, 0.445, 0.48, 14, 'tvOak', { tag: 'stool.seat' });
    const P = [[-1, -1], [1, -1], [1, 1], [-1, 1]];
    for (const [x, y] of P) stick(C, [x * 0.09, y * 0.09, 0.445], [x * 0.14, y * 0.14, 0], 0.04, 'tvOak', { tag: 'stool.leg' });
    for (let k = 0; k < 4; k++) { const [x0, y0] = P[k], [x1, y1] = P[(k + 1) % 4]; stick(C, [x0 * 0.125, y0 * 0.125, 0.16], [x1 * 0.125, y1 * 0.125, 0.16], 0.04, 'tvOak', { tag: 'stool.stretcher', b: -1 }); }
  });
  def('highTop', { pts: { tabletop: [0, 0, 1.06] }, name: 'High-top table', group: 'bar', mount: 'ground', wall: null, layer: 'raised', walk: 'solid', foot: [-0.33, 0.33, -0.33, 0.33], h: 1.06,
    notes: 'A square oak top at standing height on an iron column and cross foot, for two tall stools.' }, (C) => {
    box(C, -0.33, 0.33, -0.33, 0.33, 1.02, 1.06, 'tvOak', { tag: 'high.top' });
    box(C, -0.26, 0.26, -0.26, 0.26, 0.98, 1.02, 'tvOak', { tag: 'high.apron', b: -1 });
    cyl(C, 0, 0, 0.045, 0.05, 0.98, 8, 'tvIron', { tag: 'high.column' });
    cyl(C, 0, 0, 0.08, 0.3, 0.34, 10, 'tvBrass', { tag: 'high.footring' });
    for (let k = 0; k < 4; k++) { const a = k * Math.PI / 2 + Math.PI / 4; stick(C, [0, 0, 0.06], [Math.cos(a) * 0.3, Math.sin(a) * 0.3, 0.02], 0.05, 'tvIron', { tag: 'high.foot' }); }
  });
  def('highStool', { pts: { seat: [0, 0, 0.77] }, name: 'Tall bar stool', group: 'bar', mount: 'ground', wall: null, layer: 'raised', walk: 'solid', foot: [-0.19, 0.19, -0.19, 0.19], h: 0.77,
    notes: 'A walnut stool with an oxblood leather seat and a brass foot rail, for the high-top or the bar counter.' }, (C) => {
    cyl(C, 0, 0, 0.18, 0.72, 0.77, 14, 'tvLeather', { tag: 'hstool.seat' });
    cyl(C, 0, 0, 0.16, 0.7, 0.72, 12, 'tvWalnut', { tag: 'hstool.rim', noTop: true });
    const P = [[-1, -1], [1, -1], [1, 1], [-1, 1]];
    for (const [x, y] of P) stick(C, [x * 0.1, y * 0.1, 0.7], [x * 0.15, y * 0.15, 0], 0.04, 'tvWalnut', { tag: 'hstool.leg' });
    for (let k = 0; k < 4; k++) { const [x0, y0] = P[k], [x1, y1] = P[(k + 1) % 4]; stick(C, [x0 * 0.135, y0 * 0.135, 0.27], [x1 * 0.135, y1 * 0.135, 0.27], 0.04, 'tvBrass', { tag: 'hstool.rail' }); }
  });
  def('booth', { pts: { seatW: [-0.635, 0, 0.47], seatE: [0.635, 0, 0.47], tabletop: [0, 0.09, 0.76] }, name: 'Booth', group: 'bar', mount: 'ground', wall: 'north', layer: 'raised', walk: 'solid', foot: [-0.95, 0.95, -0.65, 0.65], h: 1.2,
    notes: 'A walnut booth for four: two high-backed benches with oxblood leather seats facing each other across a table. Its +n end (the table end) goes against the wall: the north wall at dir 4, the benches running north-south.' }, (C) => {
    for (const sx of [-1, 1]) { const o = sx * 0.95, i = sx * 0.42, back = sx * 0.85;
      const a = Math.min(o, i), b = Math.max(o, i);
      box(C, a, b, -0.65, 0.65, 0, 0.4, 'tvWalnut', { tag: 'booth.base' });
      box(C, Math.min(back, i), Math.max(back, i), -0.63, 0.63, 0.4, 0.47, 'tvLeather', { tag: 'booth.seat' });
      box(C, Math.min(o, back), Math.max(o, back), -0.65, 0.65, 0.4, 1.2, 'tvWalnut', { tag: 'booth.back' });
      box(C, Math.min(back, back - sx * 0.06), Math.max(back, back - sx * 0.06), -0.6, 0.6, 0.5, 1.1, 'tvLeather', { tag: 'booth.pad', b: -1 });
      box(C, Math.min(o, back) - 0.01, Math.max(o, back) + 0.01, -0.67, 0.67, 1.2, 1.24, 'tvWalnut', { tag: 'booth.cap', b: 1 }); }
    box(C, -0.36, 0.36, -0.46, 0.64, 0.72, 0.76, 'tvWalnut', { tag: 'booth.table', b: 1 });
    box(C, -0.05, 0.05, -0.01, 0.19, 0, 0.72, 'tvIron', { tag: 'booth.leg' }); box(C, -0.25, 0.25, -0.03, 0.21, 0, 0.04, 'tvIron', { tag: 'booth.foot' });
  });

  root.TavernFurniture = { VERSION, PRE, PIECES, ORDER, RAMPS, FONT3, MENU, ERA, CHALK, chalkImage, textRows, textW3, kind: (key) => PRE + key, list: () => ORDER.slice() };
})(typeof globalThis !== 'undefined' ? globalThis : this);
