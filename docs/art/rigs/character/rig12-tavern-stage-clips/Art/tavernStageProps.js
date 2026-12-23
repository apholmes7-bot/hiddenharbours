/* STAGE AND KITCHEN HAND PROPS for character rig 12 (globalThis.TavernStageProps): a second prop file beside tavernProps.js.

   WHAT IT IS. The pieces the stage and kitchen clips need (Art/characterIsoRig12.tavernStage.js), and two of the tavern band's
   pieces drawn again in lighter tones:
     upright_bass   a three-quarter double bass, 1.80 m from the tip of its endpin to the top of its scroll, for playBass
     spoon          a long wooden cooking spoon, 0.34 m, for stirPot and tasteSpoon
     whistle        tavernProps.js's tin whistle, the same box and the same anchors, its tin ONE TONE LIGHTER (ts_tin is tp_tin
                    moved up one step of its ramp)
     bodhran        tavernProps.js's bodhran, the same drum and the same anchors, with a PALE SKIN: the face is a pale goatskin
                    held to the top three tones of its ramp (it never falls into shade), and the open back shows the inside of
                    the same skin instead of a varnished cap, so the drum reads pale from both sides
   tavernProps.js itself is not edited: the game bakes its held meshes from that file and pins the file's hash, so a changed
   tone there is a game-side re-bake. The two lighter pieces here have tavernProps.js's names, sizes and anchors, so the clips
   that hold them (playWhistle, playBodhran) need no change: only the file the two pieces are baked from.

   FRAME, ANCHORS, LOOK and the HELD-PROP CONTRACT are tavernProps.js's, member for member: every piece is built in its own frame
   in metres with its primary grip at the origin, flat stepped tones, no keyline (keyline(v) is false for every piece), and
   `held` has variants, faces(v), mats(v), grip(v), keyline(v), pose(v), lines(v), edge, anchors(v).
   The bass stands on the floor on its endpin, so its clip gives it as a resting piece (hand null) at its grip point: the left
   hand's place on the neck is the origin, +z runs up the neck to the scroll, +y is the front (the strings' side), +x its right. */
(function (root) {
  'use strict';
  if (root.TavernStageProps) return;
  const VERSION = '1.0.0', EDGE = 0.12;

  /* ---- ramps: dark to light, flat tones; gain, bias, lo, hi and off as the rig's own materials take them ---- */
  const M = (ramp, o) => Object.assign({ ramp, gain: 2.4, bias: 1.8, lo: 1, hi: 4, off: 0 }, o || {});
  const MATS = {
    /* the bass: an amber varnish a step lighter than the fiddle's and guitar's (tp_varnish), so the big body does not read as a dark slab
       under the lamps; its front (the spruce top) lighter again; ebony fingerboard and tailpiece */
    ts_bass:    M(['#5a2e12', '#7c4319', '#9f5b23', '#bf7833', '#d89a4c']),
    ts_basstop: M(['#8a5a22', '#a97530', '#c59142', '#dbad5c', '#ebc77c']),
    ts_ebony:   M(['#101011', '#1b1b1d', '#28282b', '#37373b', '#47474c']),
    ts_spoon:   M(['#8a6a40', '#a8854f', '#c29f63', '#d6b67c', '#e6cc98']),
    /* tp_tin, one tone lighter: each step is tp_tin's next step up, and a new lightest tone on top */
    ts_tin:     M(['#63696d', '#82898c', '#a4abad', '#c6cbcc', '#e2e6e6']),
    /* the bodhran: the rim is tp_varnish as it was; the skin is pale and kept to its top three tones; its inside, seen through the open back, a step under */
    ts_rim:     M(['#3a190b', '#572811', '#773a17', '#985021', '#b8692d']),
    ts_skin:    M(['#b9a67c', '#cfbd94', '#e0d0ab', '#ece0c2', '#f5ecd8'], { lo: 2 }),
    ts_skinin:  M(['#a28b62', '#bca479', '#d2bd92', '#e2d2ac', '#ecdfc0'], { lo: 2 }),
  };

  /* ---- geometry: convex parts, each face wound CCW seen from outside (fixed per part against the part's centre) ---- */
  const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
  const newell = (v) => { let x = 0, y = 0, z = 0; for (let i = 0; i < v.length; i++) { const a = v[i], c = v[(i + 1) % v.length];
    x += (a[1] - c[1]) * (a[2] + c[2]); y += (a[2] - c[2]) * (a[0] + c[0]); z += (a[0] - c[0]) * (a[1] + c[1]); } return [x, y, z]; };
  const mean = (v) => v.reduce((s, p) => [s[0] + p[0] / v.length, s[1] + p[1] / v.length, s[2] + p[2] / v.length], [0, 0, 0]);
  function part(faces, centre) { const c = centre || mean([].concat.apply([], faces.map((f) => f.v)));
    for (const f of faces) { const n = newell(f.v), d = sub(mean(f.v), c); if (n[0] * d[0] + n[1] * d[1] + n[2] * d[2] < 0) f.v.reverse(); }
    return faces; }
  const face = (mat, v, b) => ({ v, mat, b: b || 0, db: 0, part: 'prop', group: null });
  function box(mat, x0, x1, y0, y1, z0, z1, capMat) { const P = (x, y, z) => [x, y, z];
    return part([
      face(mat, [P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), P(x0, y0, z1)]), face(mat, [P(x0, y1, z0), P(x1, y1, z0), P(x1, y1, z1), P(x0, y1, z1)]),
      face(mat, [P(x0, y0, z0), P(x0, y1, z0), P(x0, y1, z1), P(x0, y0, z1)]), face(mat, [P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y0, z1)]),
      face(mat, [P(x0, y0, z0), P(x1, y0, z0), P(x1, y1, z0), P(x0, y1, z0)]), face(capMat || mat, [P(x0, y0, z1), P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1)])]); }
  function cyl(mat, cx, cy, z0, z1, r0, r1, n, topMat, botMat) { const ring = (r, z) => { const o = []; for (let i = 0; i < n; i++) { const a = (i + 0.5) * 2 * Math.PI / n; o.push([cx + r * Math.sin(a), cy + r * Math.cos(a), z]); } return o; };
    const A = ring(r0, z0), B = ring(r1, z1), F = [];
    for (let i = 0; i < n; i++) { const j = (i + 1) % n; F.push(face(mat, [A[i], A[j], B[j], B[i]])); }
    if (botMat !== null) F.push(face(botMat || mat, A.slice()));
    if (topMat !== null) F.push(face(topMat || mat, B.slice()));
    return part(F, [cx, cy, (z0 + z1) / 2]); }
  /* a convex outline in the piece's x-z plane ([x, z] points), drawn out along y from y0 (the back) to y1 (the front, frontMat) */
  function slab(mat, outline, y0, y1, frontMat) { const A = outline.map(([x, z]) => [x, y0, z]), B = outline.map(([x, z]) => [x, y1, z]), F = [];
    for (let i = 0; i < A.length; i++) { const j = (i + 1) % A.length; F.push(face(mat, [A[i], A[j], B[j], B[i]])); }
    F.push(face(mat, A.slice())); F.push(face(frontMat || mat, B.slice())); return part(F); }
  const turn = (faces, R, t) => { for (const f of faces) f.v = f.v.map((p) => [R[0] * p[0] + R[1] * p[1] + R[2] * p[2] + (t ? t[0] : 0), R[3] * p[0] + R[4] * p[1] + R[5] * p[2] + (t ? t[1] : 0), R[6] * p[0] + R[7] * p[1] + R[8] * p[2] + (t ? t[2] : 0)]); return faces; };
  const zToY = [1, 0, 0, 0, 0, 1, 0, -1, 0];

  /* ---- the pieces: every size in metres ---- */
  const DIMS = {
    /* the bass, along its own +z from the left hand's place on the neck (0): the endpin's tip, the body's foot and shoulders, the nut, the
       scroll's top; the body's depth (y, back to front) and half widths; the string plane's height over the neck's centre */
    bass:    { tip: -1.40, foot: -1.20, shoulder: -0.10, nut: 0.22, top: 0.40, back: -0.14, front: 0.06, lower: 0.33, waist: 0.20, upper: 0.26, neckW: 0.05, board: [-0.56, 0.22], strings: 0.095, pluck: -0.32, pinY: -0.04 },
    spoon:   { len: 0.34, grip: 0.04, w: 0.022, bowl: 0.30, bowlW: 0.052 },
    whistle: { len: 0.30, w: 0.026, mouth: -0.195 },        // tavernProps.js DIMS.whistle
    bodhran: { r: 0.22, deep: 0.085, skin: 0.045 },         // tavernProps.js DIMS.bodhran
  };
  const BUILD = {
    upright_bass: () => { const D = DIMS.bass, f = D.foot, s = D.shoulder, lo = D.lower, wa = D.waist, up = D.upper, nw = D.neckW / 2;
      const lower = slab('ts_bass', [[-0.21, f], [0.21, f], [lo, f + 0.14], [lo, f + 0.34], [wa, f + 0.54], [-wa, f + 0.54], [-lo, f + 0.34], [-lo, f + 0.14]], D.back, D.front, 'ts_basstop');
      const waist = slab('ts_bass', [[-wa, f + 0.54], [wa, f + 0.54], [wa, f + 0.66], [-wa, f + 0.66]], D.back, D.front, 'ts_basstop');
      const upper = slab('ts_bass', [[-wa, f + 0.66], [wa, f + 0.66], [up, f + 0.78], [up - 0.01, f + 0.92], [0.07, s], [-0.07, s], [-up + 0.01, f + 0.92], [-up, f + 0.78]], D.back, D.front, 'ts_basstop');
      const neck = box('ts_bass', -nw, nw, -0.03, D.front, s, D.nut);
      const board = box('ts_ebony', -nw - 0.005, nw + 0.005, D.front, D.front + 0.025, D.board[0], D.board[1]);
      const tail = box('ts_ebony', -0.04, 0.04, D.front, D.front + 0.02, f + 0.06, f + 0.34);
      const scroll = box('ts_bass', -0.045, 0.045, -0.06, D.front + 0.01, D.nut, D.top);
      const pin = box('ts_ebony', -0.015, 0.015, D.pinY - 0.015, D.pinY + 0.015, D.tip, f);
      return { faces: lower.concat(waist, upper, neck, board, tail, scroll, pin),
        anchors: { gripL: [0, 0, 0], pluck: [0, D.strings, D.pluck], pin: [0, D.pinY, D.tip], top: [0, 0, D.top] } }; },
    /* the spoon: the right hand near the handle's end at the origin, the bowl out along +y */
    spoon: () => { const D = DIMS.spoon;
      return { faces: box('ts_spoon', -D.w / 2, D.w / 2, -D.grip, D.bowl - 0.03, -0.008, 0.008).concat(box('ts_spoon', -D.bowlW / 2, D.bowlW / 2, D.bowl - 0.03, D.len - D.grip, -0.012, 0.008)),
        anchors: { gripR: [0, 0, 0], bowl: [0, D.bowl, 0] } }; },
    /* tavernProps.js's whistle: the right hand at the origin, the mouthpiece up -y, the foot down +y */
    whistle: () => { const D = DIMS.whistle; return { faces: box('ts_tin', -D.w / 2, D.w / 2, D.mouth, D.mouth + D.len, -D.w / 2, D.w / 2), anchors: { gripR: [0, 0, 0], gripL: [0, -0.085, 0], mouth: [0, D.mouth, 0] } }; },
    /* tavernProps.js's bodhran: the left hand behind the skin at the origin, the skin facing +y; the back is open onto the skin's inside */
    bodhran: () => { const D = DIMS.bodhran, F = turn(cyl('ts_rim', 0, 0, -D.deep / 2, D.deep / 2, D.r, D.r, 12, 'ts_skin', 'ts_skinin'), zToY, [0, D.skin - D.deep / 2, 0]);
      return { faces: F, anchors: { gripL: [0, 0, 0], skin: [0, D.skin, 0] } }; },
  };

  const ORDER = Object.keys(BUILD);
  const has = (v) => Object.prototype.hasOwnProperty.call(BUILD, v);
  const need = (v) => { if (!has(v)) throw new Error('TavernStageProps: unknown piece ' + v); return BUILD[v](); };
  const matsOf = (v) => { const used = {}; for (const f of need(v).faces) used[f.mat] = MATS[f.mat]; return used; };
  const placed = (v, R, p) => turn(need(v).faces, R, p);
  const anchorAt = (v, name, R, p) => { const a = need(v).anchors[name]; if (!a || !Array.isArray(a)) throw new Error('TavernStageProps: ' + v + ' has no anchor ' + name);
    return [R[0] * a[0] + R[1] * a[1] + R[2] * a[2] + p[0], R[3] * a[0] + R[4] * a[1] + R[5] * a[2] + p[1], R[6] * a[0] + R[7] * a[1] + R[8] * a[2] + p[2]]; };

  const held = {
    edge: EDGE, variants: ORDER.slice(),
    faces: (v) => need(v).faces, mats: (v) => matsOf(v), grip: (v) => { need(v); return [0, 0, 0]; },
    keyline: (v) => { need(v); return false; }, pose: (v) => { need(v); return v === 'upright_bass' ? 'resting: the piece\'s own frame, the left hand\'s place on the neck at the origin; it stands on its endpin and the clip gives its place and attitude per frame' : 'held: the piece\'s own frame, grip at the origin; the clip gives the attitude per frame'; },
    lines: (v) => { need(v); return { ramps: [], lines: [] }; },
    anchors: (v) => need(v).anchors,
  };
  /* the two pieces that stand in for tavernProps.js pieces of the same name, and the tone each changes */
  const RETONED = { whistle: { of: 'tavernProps.js whistle', was: 'tp_tin', now: 'ts_tin' }, bodhran: { of: 'tavernProps.js bodhran', was: 'tp_skin (face), tp_varnish (back cap)', now: 'ts_skin (face), ts_skinin (open back)' } };
  root.TavernStageProps = { VERSION, MATS, DIMS, ORDER, RETONED, held, placed, anchorAt, matsOf, has };
})(typeof globalThis !== 'undefined' ? globalThis : window);
