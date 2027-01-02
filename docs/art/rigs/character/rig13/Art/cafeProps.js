/* SMALL THINGS IN THE HAND for the cafe movements (globalThis.CafeProps), beside the tavern's hand props, whose jug, mug and cloth are used as
   they are. Same frame and same painter: the grip at the origin, x right, y ahead, z up, metres, a few flat faces, flat steps, no outline.
   From docs/art/rigs/shops-you-fit-out-1/people/cafeProps.js; new here: the soup bowl (empty, full, half, used, with suds, wet), the ladle, the soup that runs from it. */
(function (root) {
  'use strict';
  if (root.CafeProps) return;
  const M = (ramp) => ({ ramp, gain: 2.4, bias: 1.8, lo: 1, hi: 4, off: 0 });
  const MATS = { cf_steel: M(['#474d50', '#6b7579', '#929da1', '#b9c3c5', '#dde3e2']), cf_coin: M(['#6b4a16', '#94691f', '#c08f2c', '#dfb443', '#f3d677']), cf_blue: M(['#1b2f4d', '#27436a', '#365c8c', '#4d79ab', '#7aa0c8']), cf_white: M(['#8f8e84', '#b3b1a5', '#d0cdbf', '#e6e3d5', '#f4f1e6']), cf_deep: M(['#14233b', '#1b2f4d', '#213a5d', '#27436a', '#2c4b76']), cf_soup: M(['#a58a55', '#c5a768', '#dcc383', '#ebd9a2', '#f5eac4']), cf_carrot: M(['#8a3f16', '#ad561d', '#cf7028', '#e38b3c', '#f0a65c']), cf_leaf: M(['#2f4a24', '#41652f', '#56803b', '#6f9b4c', '#8cb566']), cf_wet: M(['#6c8b9c', '#8fb0be', '#b1ced8', '#d2e6ea', '#eef8f8']), cf_tea: M(['#4a2412', '#63341a', '#7c4524', '#96582f', '#ad6d3e']) };
  const DIMS = { spoon: { bowl: 0.15 }, jug: { spout: [0, 0.132, 0.10] }, coin: { r: 0.028 } };
  /* a box, its faces turned outward */
  const box = (mat, x0, x1, y0, y1, z0, z1) => { const p = (a, b, c) => [a ? x1 : x0, b ? y1 : y0, c ? z1 : z0], f = (...v) => ({ v, mat, b: 0, db: 0.02, part: 'prop', group: null }); return [f(p(0, 0, 0), p(1, 0, 0), p(1, 0, 1), p(0, 0, 1)), f(p(1, 1, 0), p(0, 1, 0), p(0, 1, 1), p(1, 1, 1)), f(p(0, 1, 0), p(0, 0, 0), p(0, 0, 1), p(0, 1, 1)), f(p(1, 0, 0), p(1, 1, 0), p(1, 1, 1), p(1, 0, 1)), f(p(0, 1, 0), p(1, 1, 0), p(1, 0, 0), p(0, 0, 0)), f(p(0, 0, 1), p(1, 0, 1), p(1, 1, 1), p(0, 1, 1))]; };
  /* rings of eight, from the foot up; cap: what closes the top one */
  const N = 8, ring = (r, z) => Array.from({ length: N }, (_, i) => { const a = (i + 0.5) * 2 * Math.PI / N; return [r * Math.cos(a), r * Math.sin(a), z]; }), fc = (v, mat, b) => ({ v, mat, b: b || 0, db: 0.02, part: 'prop', group: null });
  const loft = (mat, rs, inward, b) => { const F = []; for (let k = 0; k + 1 < rs.length; k++) { const A = ring(...rs[k]), B = ring(...rs[k + 1]); for (let i = 0; i < N; i++) { const j = (i + 1) % N; F.push(fc(inward ? [A[j], A[i], B[i], B[j]] : [A[i], A[j], B[j], B[i]], mat, b)); } } return F; };
  const chip = (mat, x, y, z, w, d) => fc([[x - w, y - d, z], [x + w, y - d, z], [x + w, y + d, z], [x - w, y + d, z]], mat);
  const BOWL = { r: 0.155, h: 0.14, foot: 0.075 };
  /* o: fill 0, 0.5, 1; used (streaks, the spoon is a piece by itself); suds; wet */
  const soupBowl = (o) => { const r = BOWL.r, h = BOWL.h, F = [fc(ring(BOWL.foot, 0).reverse(), 'cf_blue')].concat(loft('cf_blue', [[BOWL.foot, 0], [0.13, 0.065], [r, h]], false, 1), loft('cf_blue', [[r, h], [r - 0.022, h]], false, 2)), q = o.fill ? 0.04 + 0.075 * o.fill : o.suds ? 0.11 : 0.03, R = 0.075 + (r - 0.097) * q / h;
    F.push(...loft('cf_deep', [[R, q], [r - 0.022, h]], true)); F.push(fc(ring(R, q), o.fill ? 'cf_soup' : o.suds ? 'cf_wet' : 'cf_deep', o.fill || o.suds ? 1 : -1)); const z = q + 0.004;
    if (o.fill) F.push(chip('cf_carrot', -0.05, 0.03, z, 0.018, 0.02), chip('cf_carrot', 0.06, -0.02, z, 0.018, 0.02), chip('cf_leaf', 0.02, 0.06, z, 0.018, 0.02), chip('cf_leaf', -0.02, -0.05, z, 0.018, 0.02)); if (o.used) F.push(chip('cf_soup', 0.045, -0.02, z, 0.05, 0.022), chip('cf_soup', -0.055, 0.035, z, 0.035, 0.022), chip('cf_carrot', -0.02, -0.02, z, 0.016, 0.02));
    if (o.suds) F.push(...box('cf_white', -0.11, -0.03, -0.04, 0.05, q, h + 0.03), ...box('cf_white', 0.02, 0.10, 0.0, 0.07, q, h + 0.02)); if (o.wet) F.push(chip('cf_wet', -0.03, 0.02, z, 0.03, 0.02), ...box('cf_wet', -0.016, 0.016, -0.016, 0.016, -0.10, -0.05)); return F; };
  const leftSpoon = (z) => { const a = [0.03, 0.03, z], b = [0.20, 0.07, 0.25], w = 0.014; return [fc([[a[0], a[1], a[2] - w], [b[0], b[1], b[2] - w], [b[0], b[1], b[2] + w], [a[0], a[1], a[2] + w]], 'cf_steel', 1)].concat(box('cf_steel', 0.18, 0.215, 0.055, 0.085, 0.235, 0.265)); };
  const stack = (n) => { let F = []; for (let i = 0; i < n; i++) F = F.concat(soupBowl({}).map((f) => Object.assign(f, { v: f.v.map((p) => [p[0], p[1], p[2] + 0.075 * i]), b: f.b }))); return F; };
  const BUILD = {
    bowl: () => soupBowl({}), bowlFull: () => soupBowl({ fill: 1 }), bowlHalf: () => soupBowl({ fill: 0.45 }), bowlUsed: () => soupBowl({ used: 1 }), bowlSuds: () => soupBowl({ suds: 1 }), /* the soup running into it from the ladle */ bowlPour: () => soupBowl({ fill: 0.45 }).concat(box('cf_soup', -0.022, 0.022, 0.0, 0.044, 0.06, 0.20)), bowlWet: () => soupBowl({ wet: 1 }),
    /* the spoon left in the bowl, its handle over the rim at the right */
    bowlFullSpoon: () => BUILD.bowlFull().concat(leftSpoon(0.12)), bowlUsedSpoon: () => BUILD.bowlUsed().concat(leftSpoon(0.05)),
    bowls1: () => stack(1), bowls2: () => stack(2), bowls3: () => stack(3), bowls4: () => stack(4),
    /* the ladle: the palm at the origin, the handle along +y, the cup 0.40 on, open upwards (+z) */
    ladle: () => box('cf_steel', -0.014, 0.014, -0.06, 0.37, -0.014, 0.014).concat(box('cf_steel', -0.05, 0.05, 0.345, 0.45, -0.06, 0.012)),
    ladleFull: () => BUILD.ladle().concat(box('cf_soup', -0.036, 0.036, 0.36, 0.435, 0.0, 0.022)),
    soupStream: () => box('cf_soup', -0.022, 0.022, -0.022, 0.022, -1, 0),
    /* a spoon or a fork: at this size they are one shape, a handle and a wider end */
    tableSpoon: () => box('cf_steel', -0.016, 0.016, -0.03, 0.12, -0.012, 0.012).concat(box('cf_steel', -0.028, 0.028, 0.115, 0.175, -0.014, 0.014)),
    coin: () => box('cf_coin', -0.028, 0.028, -0.028, 0.028, -0.014, 0.014),
    /* the tavern's jug in blue enamel, and a white cup with tea in it, its foot at the origin */
    jugBlue: () => root.TavernProps.held.faces('jug').map((f) => Object.assign({}, f, { v: f.v.map((q) => q.slice()), mat: f.mat === 'tp_jug' ? 'cf_blue' : f.mat })),
    cup: () => { const F = box('cf_white', -0.045, 0.045, -0.045, 0.045, 0, 0.09); F[5].mat = 'cf_tea'; return F.concat(box('cf_white', 0.045, 0.075, -0.012, 0.012, 0.025, 0.07)); },
    cupEmpty: () => BUILD.cup().map((f) => f.mat === 'cf_tea' ? Object.assign(f, { mat: 'cf_white', b: -3 }) : f),
    coins: () => box('cf_coin', -0.1, -0.02, -0.03, 0.05, 0, 0.03).concat(box('cf_coin', 0.0, 0.08, -0.05, 0.03, 0, 0.055), box('cf_coin', -0.03, 0.04, 0.04, 0.1, 0, 0.03)),
    /* what runs from the spout: 1 m long, its top at the origin; the clip gives its length on the frame */
    stream: () => box('cf_tea', -0.017, 0.017, -0.017, 0.017, -1, 0),
  };
  const has = (k) => Object.prototype.hasOwnProperty.call(BUILD, k);
  const placed = (k, R, p, len) => { const F = BUILD[k](); for (const f of F) f.v = f.v.map((q) => { const z = q[2] * (len || 1); return [0, 1, 2].map((i) => R[3 * i] * q[0] + R[3 * i + 1] * q[1] + R[3 * i + 2] * z + p[i]); }); return F; };
  /* a prop of the clips' pins as a piece of this file */
  const named = (q) => q.piece === 'bowl' ? (q.suds ? 'bowlSuds' : q.wet ? 'bowlWet' : q.used ? 'bowlUsed' : q.pour ? 'bowlPour' : q.fill === 0.5 ? 'bowlHalf' : q.fill ? 'bowlFull' : 'bowl') : q.piece === 'ladle' && q.full ? 'ladleFull' : q.piece;
  root.CafeProps = { MATS, DIMS, BOWL, has, placed, named, box, build: (k) => BUILD[k]() };
})(typeof globalThis !== 'undefined' ? globalThis : this);
