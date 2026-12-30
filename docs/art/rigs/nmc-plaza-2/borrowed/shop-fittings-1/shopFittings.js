/* SHOP FITTINGS, PASS 1 (globalThis.ShopFittings): the bones a shop is made of and the goods that fill them.
   Built on the stores kit's builders (plaza-stores/nmcStores.js) and the tavern furniture's ramps (tavernFurniture.js); both are loaded,
   neither is edited. Plan metres: e east, n north, z up; a piece's origin is the floor centre of its footprint and its show face is
   south, so a piece against the back wall has its back on +n. lib/draw.cjs turns a piece to face E, W or N.
   A piece is BONES + GOODS: make(key, { goods, w, seed ... }) builds the bones and asks the goods set for what stands on each board.
   No outline, no speckle: a face is one tone and every painted shape is two pixels or more.
   Load after the tavern kit (lib/host.cjs), then parts/*.js. */
(function (root) {
  'use strict';
  const NS = root.NmcStores; if (!NS || !root.TavernFurniture) throw new Error('shopFittings.js: load the tavern kit first');
  const L = NS.lib, S = 32, RAD = Math.PI / 180, SE = Math.sin(40 * RAD), CE = Math.cos(40 * RAD);
  const PZ = 1 / (CE * S), PN = 1 / (SE * S), PE = 1 / S;   // one screen pixel, as metres of height, of depth and of width
  const RAMPS = {
    sfCrust: ['#5f3413', '#7f4a1c', '#a0652a', '#bf8440', '#d8a45f', '#ecc78c'], sfCream: ['#a08a64', '#bda77f', '#d6c39b', '#e8dab7', '#f3e9cd', '#faf4e1'],
    sfRed: ['#4c1414', '#6d1d1b', '#912a24', '#b53d30', '#cf5a45', '#e27c62'], sfPink: ['#7a3b4c', '#9a5166', '#ba6c82', '#d58c9d', '#e8adb8', '#f4cdd2'],
    sfMint: ['#3c6655', '#4f806c', '#679a84', '#83b39d', '#a2cab7', '#c2dfd0'], sfChoc: ['#24130c', '#361e13', '#4b2c1c', '#623c28', '#7c5038', '#96684c'],
    sfYel: ['#76520f', '#987015', '#ba8f22', '#d6ad3a', '#e8c65c', '#f3dc88'], sfGreen: ['#1a3a22', '#26502e', '#35683c', '#48824d', '#629c63', '#82b67e'],
    sfLeaf: ['#24421f', '#34592a', '#467138', '#5c8a48', '#76a35c', '#94ba76'], sfBlue: ['#1b3652', '#264a6c', '#356188', '#4a7ba3', '#6796ba', '#8bb2cf'],
    sfTeal: ['#15403f', '#1f5654', '#2d6e6a', '#418783', '#5da09a', '#80b9b2'], sfPlum: ['#33203a', '#472d50', '#5d3e67', '#75527f', '#8f6b97', '#ab8bb1'],
    sfOrange: ['#6e2f0d', '#914214', '#b55a20', '#d17635', '#e39556', '#f0b581'], sfNavy: ['#141e30', '#1d2b43', '#283a58', '#364c6e', '#486286', '#5f7a9d'],
    sfSteel: ['#42494e', '#596166', '#737b80', '#8f979b', '#acb3b6', '#cacfd0'], sfDark: ['#1c1d1f', '#26282b', '#323538', '#404447', '#505558', '#636869'],
    sfTile: ['#8b9390', '#a4aca8', '#bcc3be', '#d1d7d1', '#e2e7e0', '#f0f3ec'], sfBrick: ['#4d2519', '#653323', '#7d4430', '#94573f', '#aa6d53', '#c08569'],
    sfCopper: ['#5a2a14', '#7a3d1f', '#9b542d', '#b96f42', '#d18d5e', '#e6af83'], sfKraft: ['#5e4a2e', '#765e3a', '#8e7348', '#a58858', '#ba9d6b', '#cdb281'],
    sfStone: ['#4b4c49', '#60625d', '#767872', '#8c8f88', '#a3a69e', '#babdb5'], sfIce: ['#6d8c9a', '#86a5b1', '#a2bec8', '#bdd4da', '#d6e6e8', '#edf5f4'],
    sfFish: ['#33454f', '#475c67', '#5f7680', '#7c929a', '#9eb1b6', '#c4d1d2'], sfFlesh: ['#8c3d33', '#a95446', '#c4705e', '#d98f7c', '#e9b09d', '#f4cfc0'],
    sfInk: ['#1d2836', '#273446', '#334357', '#42546a', '#55687e', '#6c7f94'], sfRope: ['#6a5a3c', '#82704c', '#9a865d', '#b19c70', '#c6b185', '#d8c59c'],
    sfFloorT: ['#8f5640', '#a56850', '#b87b61', '#c88f74', '#d6a48a', '#e2b9a1'], sfGlow: ['#8a3d10', '#b3561a', '#d9782a', '#f0a044', '#f8c56c', '#fde39c'],
    sfGlass: ['#33525a', '#466870', '#5e8189', '#7b9ca2', '#9ab8bc', '#bdd4d5'], sfTaupe: ['#4c433c', '#61564d', '#776a5f', '#8d7f73', '#a39588', '#b9ac9f'],
    sfSkyW: ['#7fa0ae', '#93b2be', '#a8c3cc', '#bdd3d9', '#d1e1e4', '#e4eeee'], sfSlate: ['#2b3439', '#3a454b', '#4b575d', '#5e6b71', '#738087', '#8a969c'],
  };
  Object.assign(NS.RAMP, RAMPS);
  const hsh = L.hsh;
  /* the builder's bag. rnd(k) is a fixed number for this seed and k: the same seed always builds the same piece */
  function bag(seed) { const C = { out: [], lamps: [], stamps: [], stations: [], hangs: [], s: { o: {} }, seed: seed || 1, win: 0, k: 0 }; C.rnd = (a, b) => hsh((a | 0) * 7 + 3, (b | 0) + 11, C.seed * 131 + 5); C.pick = (l, a, b) => l[Math.floor(C.rnd(a, b) * l.length) % l.length]; return C; }
  // ---- stamps: pictures of whole pixels. Digits 0-5 are steps of the first ramp, a-f of the second, A-F of the third ----------------
  const STAMPS = {};
  function stampDef(name, mats, rows) { rows = rows.split('/'); const w = Math.max(...rows.map((r) => r.length)); STAMPS[name] = { mats: mats.split(' '), rows: rows.map((r) => r.padEnd(w, '.')), w, h: rows.length }; }
  function stampPx(name, mats) { const T = STAMPS[name]; if (!T) throw new Error('no stamp ' + name); const M = T.mats.map((m, i) => (mats && mats[i]) || m), px = [];
    for (const r of T.rows) for (const ch of r) { const c = ch.charCodeAt(0); px.push(ch === '.' ? null : c >= 48 && c <= 53 ? [M[0], c - 48] : c >= 97 && c <= 102 ? [M[1], c - 97] : c >= 65 && c <= 70 ? [M[2], c - 65] : (() => { throw new Error('stamp ' + name + ': ' + ch); })()); }
    return { w: T.w, h: T.h, px }; }
  /* stand a stamp on (e, n, z): its foot's middle. mats overrides its ramps in order */
  const stamp = (C, name, e, n, z, mats) => { C.stamps.push(Object.assign({ e, n, z, name }, stampPx(name, mats))); };
  /* a stamp from rows made on the spot (books, paintings): cells are [ramp, step] or null */
  const stampRaw = (C, e, n, z, w, h, px, name) => { C.stamps.push({ e, n, z, w, h, px, name: name || 'raw' }); };
  const stampW = (name) => STAMPS[name].w;
  /* painted face helper: a face whose pixels come from fn(e, n, z) in the piece's own turned place */
  const painted = (f, fn) => { f.paint = fn; return f; };
  // ---- pieces ------------------------------------------------------------------------------------------------------------------------
  const PIECES = {}, ORDER = [];
  /* meta: name, group (bones | goods | making | work | seat | closing), foot(o) -> [w, d] metres, h, mount ground | wall | hang | table,
     walk solid | on | behind, faces: the ways it is drawn, places(o): { stand | serve | sit | browse: [[e, n, face]] }, big: true for a
     shop's one big thing */
  function def(key, meta, build) { PIECES[key] = Object.assign({ key, mount: 'ground', walk: 'solid' }, meta, { build }); ORDER.push(key); }
  /* the tavern kit's own pieces answer to 'tavern:<key>': built by that kit, drawn here by the same camera. Their pictures exist already */
  function borrowed(key) { if (PIECES[key] || !/^(tavern|home):/.test(key)) return; const [kit, k] = key.split(':'), T = (kit === 'home' ? root.HomeFurniture : root.TavernFurniture).PIECES[k]; if (!T) throw new Error('no piece ' + key); PIECES[key] = { key, name: T.name, group: kit, mount: T.mount, walk: T.walk, h: T.h, foot: [T.foot[1] - T.foot[0], T.foot[3] - T.foot[2]], borrowed: true, build: (C, o) => { C.s.o = Object.assign({}, o); NS.B[kit === 'home' ? 'hf_' + k : T.kind](C); } }; }
  function make(key, o) { borrowed(key); const P = PIECES[key]; if (!P) throw new Error('no piece ' + key); o = Object.assign({}, P.defaults, o); const C = bag(o.seed || 1); C.o = o; P.build(C, o); C.foot = foot(key, o); return C; }
  function foot(key, o) { borrowed(key); const P = PIECES[key]; if (!P) throw new Error('no piece ' + key); o = Object.assign({}, P.defaults, o); return (typeof P.foot === 'function' ? P.foot(o) : P.foot).slice(); }
  function height(key, o) { const P = PIECES[key]; return typeof P.h === 'function' ? P.h(Object.assign({}, P.defaults, o)) : P.h; }
  function places(key, o) { const P = PIECES[key]; o = Object.assign({}, P.defaults, o); return P.places ? (typeof P.places === 'function' ? P.places(o) : P.places) : {}; }
  root.ShopFittings = { VERSION: '1.0.0', L, RAMPS, S, SE, CE, PZ, PN, PE, bag, STAMPS, stampDef, stampPx, stamp, stampRaw, stampW, painted, PIECES, ORDER, def, make, foot, height, places, GOODS: {}, hsh };
})(typeof globalThis !== 'undefined' ? globalThis : this);
