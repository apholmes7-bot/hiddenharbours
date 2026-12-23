/* TAVERN HAND PROPS for character rig 12's tavern clips (globalThis.TavernProps).

   WHAT IT IS. The small things the tavern clips put in a hand: drinking vessels, the keeper's cloth, bottle and jug, the band's
   instruments and the card players' cards. Each is a separate piece, built as a handful of flat facets in metres, so the game
   can draw it on its own and pin it to a hand. Nothing here is drawn into the figure; the clips only say where each piece is.

   FRAME. Every piece is built in its own frame with its PRIMARY GRIP at the origin: the point the palm closes on. x is the
   piece's right, y its forward (for a vessel: from the handle to the body), z its up (for a vessel: base to rim). A clip gives
   the piece's attitude per frame (pins.props in the gameplay sidecar: the grip point and a 3 x 3 rotation, figure frame), and the
   piece is drawn by turning its faces by that rotation and moving its origin to that point.

   ANCHORS. anchors(v) names the other points a clip needs on the piece, in the same frame: the second hand's grip on a two-hand
   piece (the fiddle's chin rest, the bow's contact with the strings, the accordion's left strap, the guitar's fretting point, the
   whistle's mouthpiece, the bodhran's skin), a vessel's rim and base. The checker gates that the hands meet them.

   LOOK. Flat stepped tones: every material is a ramp the rig's own painter steps (no smooth ramp, no dither), at the rig's camera
   and scale (32 px per metre). No keyline: keyline(v) is false for every piece. Few facets on purpose: a mug is about three
   pixels wide and four tall, so an eight-sided body reads as a body and does not break into single pixels.

   THE GAME'S HELD-PROP CONTRACT. `held` has the members the game's held-prop bake reads from a held rig: variants, faces(v),
   mats(v), grip(v), keyline(v), pose(v), lines(v), edge. Every accessor throws on an unknown state. Nothing reads this file yet.
   One state per piece (a state is different geometry); the accordion has five, one per bellows opening (accordion_w05 to
   accordion_w21, the opening in centimetres), so the left hand meets the bass end exactly on every frame. */
(function (root) {
  'use strict';
  if (root.TavernProps) return;
  const VERSION = '1.2.0', EDGE = 0.12;

  /* ---- ramps: dark to light, flat tones; gain, bias, lo, hi and off as the rig's own materials take them ---- */
  const M = (ramp, o) => Object.assign({ ramp, gain: 2.4, bias: 1.8, lo: 1, hi: 4, off: 0 }, o || {});
  const MATS = {
    tp_pewter:  M(['#3a4044', '#545c61', '#717a7f', '#929b9f', '#b3bbbd']),
    tp_stone:   M(['#5a4934', '#786247', '#977e5d', '#b59c79', '#cdb794']),
    tp_jug:     M(['#462c1a', '#5f3c23', '#7a4e2e', '#95643b', '#ae7c4b']),
    tp_ale:     M(['#55300f', '#774515', '#9a5e1d', '#bb7c2b', '#d3a043']),
    tp_foam:    M(['#b9ae95', '#cdc3a9', '#ded5bd', '#ebe4cf', '#f3eedf']),
    /* glass a step darker and cooler than a white or cream shirt, so a glass held at the chest still reads at 1x; the pint's mouth, seen from
       above, is darker again and reads as its rim */
    tp_glass:   M(['#3f6470', '#527d89', '#6797a1', '#80b0b8', '#9cc6cc']),
    tp_glassrim: M(['#1f3238', '#283f46', '#324d55', '#3d5c65', '#4a6c75']),
    tp_whisky:  M(['#5a3311', '#7c4817', '#a0631f', '#bf812d', '#d6a246']),
    tp_cloth:   M(['#8b8778', '#a8a491', '#c2bea9', '#d7d3bf', '#e7e4d2']),
    tp_bottle:  M(['#0e271a', '#163a27', '#1f5035', '#2b6846', '#3c8259']),
    tp_cork:    M(['#5c4127', '#775535', '#926b45', '#ab8356', '#c19a6a']),
    tp_varnish: M(['#3a190b', '#572811', '#773a17', '#985021', '#b8692d']),
    tp_ebony:   M(['#101011', '#1b1b1d', '#28282b', '#37373b', '#47474c']),
    tp_spruce:  M(['#6f5229', '#8e6e3a', '#ad8b4d', '#c7a565', '#dbbe80']),
    tp_celluloid: M(['#460e12', '#66181b', '#882426', '#a93332', '#c24b44']),
    tp_bellows: M(['#121214', '#1d1d21', '#2a2a30', '#3a3a42', '#4b4b55']),
    tp_pearl:   M(['#a9a79c', '#c2c0b5', '#d6d4ca', '#e5e3da', '#f0eee7']),
    tp_tin:     M(['#474d50', '#63696d', '#82898c', '#a4abad', '#c6cbcc']),
    tp_skin:    M(['#86724e', '#a28b62', '#bca479', '#d2bd92', '#e2d2ac']),
    tp_card:    M(['#b9b6ac', '#d0cdc3', '#e1ded5', '#ecebe4', '#f5f4ef']),
    tp_cardback: M(['#4f1416', '#6e1d1f', '#8f2a29', '#ab3a36', '#c35049']),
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
  /* a box from its two corners */
  function box(mat, x0, x1, y0, y1, z0, z1, capMat) { const P = (x, y, z) => [x, y, z];
    return part([
      face(mat, [P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), P(x0, y0, z1)]), face(mat, [P(x0, y1, z0), P(x1, y1, z0), P(x1, y1, z1), P(x0, y1, z1)]),
      face(mat, [P(x0, y0, z0), P(x0, y1, z0), P(x0, y1, z1), P(x0, y0, z1)]), face(mat, [P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y0, z1)]),
      face(mat, [P(x0, y0, z0), P(x1, y0, z0), P(x1, y1, z0), P(x0, y1, z0)]), face(capMat || mat, [P(x0, y0, z1), P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1)])]); }
  /* an n-sided prism (or frustum) about the z axis through (cx, cy), radius r0 at z0 and r1 at z1; topMat paints the top cap, null leaves it open */
  function cyl(mat, cx, cy, z0, z1, r0, r1, n, topMat, botMat) { const ring = (r, z) => { const o = []; for (let i = 0; i < n; i++) { const a = (i + 0.5) * 2 * Math.PI / n; o.push([cx + r * Math.sin(a), cy + r * Math.cos(a), z]); } return o; };
    const A = ring(r0, z0), B = ring(r1, z1), F = [];
    for (let i = 0; i < n; i++) { const j = (i + 1) % n; F.push(face(mat, [A[i], A[j], B[j], B[i]])); }
    if (botMat !== null) F.push(face(botMat || mat, A.slice()));
    if (topMat !== null) F.push(face(topMat || mat, B.slice()));
    return part(F, [cx, cy, (z0 + z1) / 2]); }
  /* turn a part's points: rows of a 3 x 3 matrix (row-major), then move */
  const turn = (faces, R, t) => { for (const f of faces) f.v = f.v.map((p) => [R[0] * p[0] + R[1] * p[1] + R[2] * p[2] + (t ? t[0] : 0), R[3] * p[0] + R[4] * p[1] + R[5] * p[2] + (t ? t[1] : 0), R[6] * p[0] + R[7] * p[1] + R[8] * p[2] + (t ? t[2] : 0)]); return faces; };
  const zToY = [1, 0, 0, 0, 0, 1, 0, -1, 0];      // the z axis laid along +y (x kept)
  const zToX = [0, 0, 1, 0, 1, 0, -1, 0, 0];      // the z axis laid along +x

  /* ---- the pieces: every size in metres; each builder returns its faces and its anchors ---- */
  const DIMS = {
    mug:     { r: 0.040, rTop: 0.043, h: 0.120, gripUp: 0.060, out: 0.062 },   // grip at half height on the handle, the body centre `out` ahead
    glass:   { r: 0.028, rTop: 0.031, h: 0.080, gripUp: 0.035, out: 0.030 },
    pint:    { r: 0.034, rTop: 0.042, h: 0.150, gripUp: 0.070, out: 0.040, head: 0.016 },   // head: the full pint's foam, from the rim down (thin: at 1x the amber must show below it)
    cloth:   { w: 0.15, d: 0.11, t: 0.014 },
    bottle:  { r: 0.036, h: 0.30, body: 0.19, neckR: 0.013, gripUp: 0.10, out: 0.040 },
    jug:     { r: 0.066, h: 0.21, neckR: 0.046, gripUp: 0.11, out: 0.086 },
    fiddle:  { len: 0.60, body: [0.21, 0.57], w: 0.20, neckW: 0.032, top: 0.040, back: -0.020, chin: 0.53, bridge: 0.40 },
    bow:     { len: 0.74, w: 0.030, t: 0.012 },
    accordion: { endW: 0.075, tall: 0.27, deep: 0.16, open: { w05: 0.05, w09: 0.09, w13: 0.13, w17: 0.17, w21: 0.21 } },   // the bellows' opening, one state each (cm)
    guitar:  { lower: [-0.33, 0.00], upper: [0.00, 0.13], wLow: 0.36, wUp: 0.27, deep: [-0.05, 0.045], neck: [0.13, 0.55], head: [0.55, 0.68], neckW: 0.05, fret: 0.42 },
    whistle: { len: 0.30, w: 0.026, mouth: -0.195 },
    bodhran: { r: 0.22, deep: 0.085, skin: 0.045 },
    tipper:  { len: 0.19, w: 0.026 },
    cards:   { w: 0.064, h: 0.089, n: 5, fan: 14 },
  };
  function vessel(D, mat, cap, n) { const z0 = -D.gripUp, z1 = D.h - D.gripUp;
    const body = cyl(mat, 0, D.out, z0, z1, D.r, D.rTop, n || 8, cap);
    const handle = box(mat, -0.006, 0.006, -0.004, D.out - D.r + 0.002, -0.035, 0.040);
    return { faces: body.concat(handle), anchors: { base: [0, D.out, z0], rim: [0, D.out, z1], mouth: [0, D.out - D.rTop, z1] } }; }
  const BUILD = {
    mug_pewter: () => vessel(DIMS.mug, 'tp_pewter', 'tp_foam'),
    mug_stoneware: () => vessel(DIMS.mug, 'tp_stone', 'tp_ale'),
    glass_small: () => { const D = DIMS.glass, z0 = -D.gripUp, z1 = D.h - D.gripUp;
      return { faces: cyl('tp_glass', 0, D.out, z0, z1, D.r, D.rTop, 6, 'tp_whisky'), anchors: { base: [0, D.out, z0], rim: [0, D.out, z1], mouth: [0, D.out - D.rTop, z1] } }; },
    glass_pint: () => { const D = DIMS.pint, z0 = -D.gripUp, z1 = D.h - D.gripUp;
      return { faces: cyl('tp_glass', 0, D.out, z0, z1, D.r, D.rTop, 8, 'tp_glassrim'), anchors: { base: [0, D.out, z0], rim: [0, D.out, z1], mouth: [0, D.out - D.rTop, z1], cloth: [0, D.out, z1 - 0.03] } }; },
    /* the same glass pulled full: amber to the head, and the pale head on top, so it reads by colour as the stoneware mug and the jug do */
    glass_pint_full: () => { const D = DIMS.pint, z0 = -D.gripUp, z1 = D.h - D.gripUp, zh = z1 - D.head, rh = D.r + (D.rTop - D.r) * (zh - z0) / (z1 - z0);
      return { faces: cyl('tp_ale', 0, D.out, z0, zh, D.r, rh, 8, null).concat(cyl('tp_foam', 0, D.out, zh, z1, rh, D.rTop, 8, 'tp_foam', null)), anchors: { base: [0, D.out, z0], rim: [0, D.out, z1], mouth: [0, D.out - D.rTop, z1] } }; },
    cloth: () => { const D = DIMS.cloth; return { faces: box('tp_cloth', -D.w / 2, D.w / 2, -D.d / 2, D.d / 2, -D.t, 0), anchors: { under: [0, 0, -D.t] } }; },
    bottle: () => { const D = DIMS.bottle, z0 = -D.gripUp, zb = z0 + D.body, z1 = z0 + D.h;
      const F = cyl('tp_bottle', 0, D.out, z0, zb, D.r, D.r, 8, null)
        .concat(cyl('tp_bottle', 0, D.out, zb, zb + 0.05, D.r, D.neckR, 8, null, null))
        .concat(cyl('tp_bottle', 0, D.out, zb + 0.05, z1 - 0.012, D.neckR, D.neckR, 6, null, null))
        .concat(cyl('tp_cork', 0, D.out, z1 - 0.012, z1, D.neckR, D.neckR, 6));
      return { faces: F, anchors: { base: [0, D.out, z0], mouth: [0, D.out, z1] } }; },
    jug: () => { const D = DIMS.jug, z0 = -D.gripUp, z1 = D.h - D.gripUp, zn = z1 - 0.05;
      const F = cyl('tp_jug', 0, D.out, z0, zn, D.r * 0.86, D.r, 8, null).concat(cyl('tp_jug', 0, D.out, zn, z1, D.r, D.neckR, 8, 'tp_ale', null))
        .concat(box('tp_jug', -0.007, 0.007, -0.004, D.out - D.r + 0.004, -0.06, 0.07));
      return { faces: F, anchors: { base: [0, D.out, z0], spout: [0, D.out + D.neckR + 0.01, z1] } }; },
    /* the fiddle: the left hand on the neck at the origin, the body down +y to the chin rest; the top faces +z */
    fiddle: () => { const D = DIMS.fiddle, y0 = D.body[0], y1 = D.body[1], w = D.w / 2, wa = w * 0.70;
      const pts = (z) => [[-wa, y0, z], [wa, y0, z], [w, y0 + 0.07, z], [w * 0.78, (y0 + y1) / 2, z], [w, y1 - 0.07, z], [wa * 1.05, y1, z], [-wa * 1.05, y1, z], [-w, y1 - 0.07, z], [-w * 0.78, (y0 + y1) / 2, z], [-w, y0 + 0.07, z]];
      const top = pts(D.top), bot = pts(D.back), body = [face('tp_varnish', top.slice()), face('tp_varnish', bot.slice().reverse())];
      for (let i = 0; i < top.length; i++) { const j = (i + 1) % top.length; body.push(face('tp_varnish', [bot[i], bot[j], top[j], top[i]])); }
      part(body, [0, (y0 + y1) / 2, (D.top + D.back) / 2]);
      const neck = box('tp_ebony', -D.neckW / 2, D.neckW / 2, -0.07, y0 + 0.10, 0.012, D.top + 0.014);
      const scroll = box('tp_varnish', -0.016, 0.016, -0.11, -0.07, 0.0, 0.034);
      return { faces: body.concat(neck, scroll), anchors: { gripL: [0, 0, 0], chin: [0, D.chin, D.top], bridge: [0, D.bridge, D.top + 0.012] } }; },
    /* the bow: the right hand at the frog (origin), the stick down +y; one pixel wide */
    bow: () => { const D = DIMS.bow; return { faces: box('tp_varnish', -D.w / 2, D.w / 2, -0.02, D.len, -D.t / 2, D.t / 2), anchors: { gripR: [0, 0, 0], tip: [0, D.len, 0], frog: [0, 0.04, 0] } }; },
    /* the whistle: the right hand at the origin, the mouthpiece up -y, the foot down +y */
    whistle: () => { const D = DIMS.whistle; return { faces: box('tp_tin', -D.w / 2, D.w / 2, D.mouth, D.mouth + D.len, -D.w / 2, D.w / 2), anchors: { gripR: [0, 0, 0], gripL: [0, -0.085, 0], mouth: [0, D.mouth, 0] } }; },
    /* the bodhran: the left hand behind the skin at the origin, the skin facing +y; the tipper is its own piece */
    bodhran: () => { const D = DIMS.bodhran, F = turn(cyl('tp_varnish', 0, 0, -D.deep / 2, D.deep / 2, D.r, D.r, 12, 'tp_skin', 'tp_varnish'), zToY, [0, D.skin - D.deep / 2, 0]);
      return { faces: F, anchors: { gripL: [0, 0, 0], skin: [0, D.skin, 0] } }; },
    tipper: () => { const D = DIMS.tipper; return { faces: box('tp_varnish', -D.w / 2, D.w / 2, -D.len / 2, D.len / 2, -D.w / 2, D.w / 2), anchors: { gripR: [0, 0, 0], head: [0, D.len / 2, 0] } }; },
    /* the guitar: the right hand's strum point over the soundhole at the origin, the neck up +y, the top facing +z */
    guitar: () => { const D = DIMS.guitar, z0 = D.deep[0], z1 = D.deep[1];
      const lower = turn(cyl('tp_varnish', 0, 0, z0, z1, D.wLow / 2, D.wLow / 2, 10, 'tp_spruce', 'tp_varnish'), [1, 0, 0, 0, (D.lower[1] - D.lower[0]) / D.wLow, 0, 0, 0, 1], [0, (D.lower[0] + D.lower[1]) / 2 - 0.02, 0]);
      const upper = turn(cyl('tp_varnish', 0, 0, z0, z1, D.wUp / 2, D.wUp / 2, 10, 'tp_spruce', 'tp_varnish'), [1, 0, 0, 0, (D.upper[1] - D.upper[0] + 0.06) / D.wUp, 0, 0, 0, 1], [0, (D.upper[0] + D.upper[1]) / 2, 0]);
      const neck = box('tp_ebony', -D.neckW / 2, D.neckW / 2, D.neck[0], D.neck[1], z1 - 0.03, z1 - 0.005), head = box('tp_varnish', -0.04, 0.04, D.head[0], D.head[1], z1 - 0.03, z1 - 0.01);
      return { faces: lower.concat(upper, neck, head), anchors: { strum: [0, 0, z1], gripL: [0, D.fret, z1 - 0.02], gripR: [0, 0, z1] } }; },
    /* five cards fanned in the left hand (the faces toward him, the backs away), and one card played */
    cards_hand: () => { const D = DIMS.cards, F = [];
      for (let i = 0; i < D.n; i++) { const a = (i - (D.n - 1) / 2) * D.fan * Math.PI / 180, c = Math.cos(a), s = Math.sin(a), y = 0.002 * i;
        const P = (x, z) => [x * c + z * s, y, -x * s + z * c];
        const q = [P(-D.w / 2, 0), P(D.w / 2, 0), P(D.w / 2, D.h), P(-D.w / 2, D.h)];
        F.push(face('tp_cardback', q.map((p) => [p[0], p[1] + 0.001, p[2]])), face('tp_card', q.map((p) => [p[0], p[1] - 0.001, p[2]]).reverse())); }
      for (const f of F) { const n = newell(f.v); if (f.mat === 'tp_cardback' ? n[1] < 0 : n[1] > 0) f.v.reverse(); }
      return { faces: F, anchors: { gripL: [0, 0, 0] } }; },
    card: () => { const D = DIMS.cards; return { faces: box('tp_card', -D.w / 2, D.w / 2, -D.h / 2, D.h / 2, -0.001, 0.001), anchors: { gripR: [0, -D.h / 2 + 0.01, 0] } }; },
  };
  for (const k of Object.keys(DIMS.accordion.open)) BUILD['accordion_' + k] = () => { const D = DIMS.accordion, w = D.open[k], e = D.endW, h = D.tall / 2, d = D.deep / 2;
    /* the bellows open along x: the right (treble) end with its buttons at the origin's side, the left (bass) end w further left */
    const right = box('tp_celluloid', -e, 0, -d, d, -h, h), left = box('tp_celluloid', -e - w - e, -e - w, -d, d, -h, h);
    const bellows = box('tp_bellows', -e - w, -e, -d * 0.92, d * 0.92, -h * 0.94, h * 0.94);
    const buttons = box('tp_pearl', -e * 0.55, -e * 0.15, d, d + 0.006, -h * 0.6, h * 0.7);
    return { faces: right.concat(left, bellows, buttons), anchors: { gripR: [0, 0, 0], gripL: [-(2 * e + w), 0, 0], open_m: w } }; };

  const ORDER = Object.keys(BUILD);
  const has = (v) => Object.prototype.hasOwnProperty.call(BUILD, v);
  const need = (v) => { if (!has(v)) throw new Error('TavernProps: unknown piece ' + v); return BUILD[v](); };
  const matsOf = (v) => { const used = {}; for (const f of need(v).faces) used[f.mat] = MATS[f.mat]; return used; };
  /* the piece's faces turned by R (row-major 3 x 3) and moved to p: what a clip frame draws */
  const placed = (v, R, p) => turn(need(v).faces, R, p);
  const anchorAt = (v, name, R, p) => { const a = need(v).anchors[name]; if (!a || !Array.isArray(a)) throw new Error('TavernProps: ' + v + ' has no anchor ' + name);
    return [R[0] * a[0] + R[1] * a[1] + R[2] * a[2] + p[0], R[3] * a[0] + R[4] * a[1] + R[5] * a[2] + p[1], R[6] * a[0] + R[7] * a[1] + R[8] * a[2] + p[2]]; };

  const held = {
    edge: EDGE, variants: ORDER.slice(),
    faces: (v) => need(v).faces, mats: (v) => matsOf(v), grip: (v) => { need(v); return [0, 0, 0]; },
    keyline: (v) => { need(v); return false; }, pose: (v) => { need(v); return 'held: the piece\'s own frame, grip at the origin; the clip gives the attitude per frame'; },
    lines: (v) => { need(v); return { ramps: [], lines: [] }; },
    anchors: (v) => need(v).anchors,
  };
  root.TavernProps = { VERSION, MATS, DIMS, ORDER, held, placed, anchorAt, matsOf, has };
})(typeof globalThis !== 'undefined' ? globalThis : window);
