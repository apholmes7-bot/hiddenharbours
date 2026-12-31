/* SMALL THINGS IN THE HAND for the cafe movements (globalThis.CafeProps), beside the tavern's hand props, whose jug, mug and cloth are used as
   they are. Same frame and same painter: the grip at the origin, x right, y ahead, z up, metres, a few flat faces, flat steps, no outline. */
(function (root) {
  'use strict';
  if (root.CafeProps) return;
  const M = (ramp) => ({ ramp, gain: 2.4, bias: 1.8, lo: 1, hi: 4, off: 0 });
  const MATS = { cf_steel: M(['#474d50', '#6b7579', '#929da1', '#b9c3c5', '#dde3e2']), cf_coin: M(['#6b4a16', '#94691f', '#c08f2c', '#dfb443', '#f3d677']), cf_blue: M(['#1b2f4d', '#27436a', '#365c8c', '#4d79ab', '#7aa0c8']), cf_white: M(['#8f8e84', '#b3b1a5', '#d0cdbf', '#e6e3d5', '#f4f1e6']), cf_tea: M(['#4a2412', '#63341a', '#7c4524', '#96582f', '#ad6d3e']) };
  const DIMS = { spoon: { bowl: 0.15 }, jug: { spout: [0, 0.132, 0.10] }, coin: { r: 0.028 } };
  /* a box, its faces turned outward */
  const box = (mat, x0, x1, y0, y1, z0, z1) => { const p = (a, b, c) => [a ? x1 : x0, b ? y1 : y0, c ? z1 : z0], f = (...v) => ({ v, mat, b: 0, db: 0.02, part: 'prop', group: null }); return [f(p(0, 0, 0), p(1, 0, 0), p(1, 0, 1), p(0, 0, 1)), f(p(1, 1, 0), p(0, 1, 0), p(0, 1, 1), p(1, 1, 1)), f(p(0, 1, 0), p(0, 0, 0), p(0, 0, 1), p(0, 1, 1)), f(p(1, 0, 0), p(1, 1, 0), p(1, 1, 1), p(1, 0, 1)), f(p(0, 1, 0), p(1, 1, 0), p(1, 0, 0), p(0, 0, 0)), f(p(0, 0, 1), p(1, 0, 1), p(1, 1, 1), p(0, 1, 1))]; };
  const BUILD = {
    /* a spoon or a fork: at this size they are one shape, a handle and a wider end */
    tableSpoon: () => box('cf_steel', -0.016, 0.016, -0.03, 0.12, -0.012, 0.012).concat(box('cf_steel', -0.028, 0.028, 0.115, 0.175, -0.014, 0.014)),
    coin: () => box('cf_coin', -0.028, 0.028, -0.028, 0.028, -0.014, 0.014),
    /* the tavern's jug in blue enamel, and a white cup with tea in it, its foot at the origin */
    jugBlue: () => root.TavernProps.held.faces('jug').map((f) => Object.assign({}, f, { v: f.v.map((q) => q.slice()), mat: f.mat === 'tp_jug' ? 'cf_blue' : f.mat })),
    cup: () => { const F = box('cf_white', -0.045, 0.045, -0.045, 0.045, 0, 0.09); F[5].mat = 'cf_tea'; return F.concat(box('cf_white', 0.045, 0.075, -0.012, 0.012, 0.025, 0.07)); },
    /* what runs from the spout: 1 m long, its top at the origin; the clip gives its length on the frame */
    stream: () => box('cf_tea', -0.017, 0.017, -0.017, 0.017, -1, 0),
  };
  const has = (k) => Object.prototype.hasOwnProperty.call(BUILD, k);
  const placed = (k, R, p, len) => { const F = BUILD[k](); for (const f of F) f.v = f.v.map((q) => { const z = q[2] * (len || 1); return [0, 1, 2].map((i) => R[3 * i] * q[0] + R[3 * i + 1] * q[1] + R[3 * i + 2] * z + p[i]); }); return F; };
  root.CafeProps = { MATS, DIMS, has, placed };
})(typeof globalThis !== 'undefined' ? globalThis : this);
