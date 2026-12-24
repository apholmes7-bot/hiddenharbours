/* CATCH STORAGE, THE PAIL LAID ON ITS SIDE: the same faces as the standing pail, tipped as handToolsFlatRig.js tips it, its catch
   lying in the mouth and spilled before it.  32 x 32, the middle of the body at (16,16).  Cell k: the mouth points k x 45 degrees
   clockwise from north.
     StorageLaid.view(what, k)    what: empty, clams, mussels, fish, crabs
   Loads after storagePail.js.  Exposes globalThis.StorageLaid. */
(function (root) {
  'use strict';
  const F = root.StorageFaces, P = root.StoragePail, A = root.StorageAnimals, C = root.CatchFill, W = 32, H = 32, CX = 16, CY = 16, h = 0.28, tilt = Math.atan(0.035 / h), ct = Math.cos(tilt), st = Math.sin(tilt);
  const XF = (p) => [p[0], p[2] * ct + p[1] * st - h / 2 * ct, p[2] * st - p[1] * ct + 0.115 * ct];
  const bodies = P.faces().filter((f) => f.part !== 'wire' && f.part !== 'grip').map((f) => { const v = f.v.map(XF); return Object.assign({}, f, { v, n: F.normal(v) }); });
  const memo = [];
  function pail(k) { if (memo[k]) return memo[k]; const dir = (8 - k) % 8, im = F.paint(bodies, P.MATS, { w: W, h: H, cx: CX, cy: CY, dir }), B = F.cam(dir), ear = XF([0, 0, h - 0.032]), pts = [];
    for (let i = 0; i <= 12; i++) { const t = Math.PI * i / 12; pts.push(F.project([0.158 * Math.cos(t), ear[1], ear[2] + 0.158 * Math.sin(t)], B, CX, CY)); }
    F.line(pts.map((p) => [Math.round(p[0] - 0.5), Math.round(p[1] - 0.5)]), (x, y) => { const i = y * W + x; if (x < 0 || y < 0 || x >= W || y >= H || im.part[i] === 'in') return; F.put(im.rgba, i, P.MATS.WIRE[im.part[i] ? 1 : 2]); im.part[i] = 'wire'; });
    const a = F.project([-0.045, ear[1], ear[2] + 0.165], B, CX, CY), b = F.project([0.045, ear[1], ear[2] + 0.165], B, CX, CY), r = (p, d) => [Math.round(p[0] - 0.5), Math.round(p[1] - 0.5) + d];
    for (const [d, c] of [[0, P.MATS.WOOD[3]], [1, P.MATS.WOOD[1]]]) F.line([r(a, d), r(b, d)], (x, y) => { const i = y * W + x; F.put(im.rgba, i, c); im.part[i] = 'grip'; });
    return (memo[k] = im); }
  // [kind, lay or state, heading from the mouth, size, x across, y out from the middle of the body]; `in` lies in the mouth
  const PUT = {
    clams: [['clam', 0, 0, 0, -0.06, 0.10, 1], ['clam', 1, 0, 0, 0.02, 0.10, 1], ['clam', 2, 0, 0, 0.08, 0.11, 1], ['clam', 3, 0, 0, -0.02, 0.04, 1], ['clam', 0, 0, 0, 0.05, 0.04, 1], ['clam', 3, 0, 0, -0.07, 0.24], ['clam', 0, 0, 0, 0.03, 0.22], ['clam', 1, 0, 0, 0.10, 0.27], ['clam', 2, 0, 0, -0.01, 0.31], ['clam', 0, 0, 0, -0.13, 0.31]],
    mussels: [['mussel', 0, 0, 0, -0.06, 0.10, 1], ['mussel', 1, 0, 0, 0.02, 0.10, 1], ['mussel', 2, 0, 0, 0.08, 0.11, 1], ['mussel', 3, 0, 0, -0.02, 0.04, 1], ['mussel', 0, 0, 0, 0.05, 0.04, 1], ['mussel', 1, 0, 0, -0.07, 0.24], ['mussel', 0, 0, 0, 0.0, 0.22], ['mussel', 2, 0, 0, 0.08, 0.24], ['mussel', 3, 0, 0, -0.01, 0.31], ['mussel', 0, 0, 0, 0.13, 0.32], ['mussel', 1, 0, 0, -0.13, 0.32]],
    fish: [['herring', 'deck', 0, 1, 0.05, 0.10, 1], ['herring', 'deck', 3, 1, 0.09, 0.28], ['tomcod', 'deck', 7, 1, -0.08, 0.27], ['herring', 'deck', 0, 0, 0.0, 0.33]],
    crabs: [['crab', 'lay', 0, 0, 0.0, 0.08, 1], ['crab', 'lay', 1, 0, 0.05, 0.31], ['greencrab', 'lay', 6, 0, -0.14, 0.24]],
  };
  function view(what, k) {
    const base = pail(k), rgba = new Uint8ClampedArray(base.rgba), own = new Int16Array(W * H).fill(-1), dir = (8 - k) % 8, B = F.cam(dir), away = Math.cos(k * Math.PI / 4) > 0.3; if (what === 'empty') return { w: W, h: H, rgba, own };
    const laid = PUT[what].map(([kind, s, hd, z, x, y, inn]) => { const pic = C.picture({ k: kind, s, z }, (hd + k) % 8), p = F.project([x, y, inn ? 0.02 : 0], B, CX, CY); return { k: kind, pic, inn, X: Math.max(0, Math.min(W - pic.im.w, Math.round(p[0] - pic.im.w / 2))), Y: Math.max(0, Math.min(H - pic.im.h, Math.round(p[1] - pic.im.h / 2))), near: p[1] }; });
    laid.map((a, i) => [a, i]).sort((a, b) => a[0].near - b[0].near).forEach(([a, i]) => { const m = a.pic.im; for (let y = 0; y < m.h; y++) for (let x = 0; x < m.w; x++) { const q = (y * m.w + x) * 4, j = (a.Y + y) * W + a.X + x; if (!m.rgba[q + 3]) continue; const p = base.part[j]; if (a.inn ? p !== 'in' : p && (away || p !== 'in' && p !== 'lip')) continue; own[j] = i; } });
    const bad = new Set(C.fragments(own, laid, W, H).flat()); for (const j of bad) own[j] = -1;
    for (let j = 0; j < W * H; j++) if (own[j] >= 0) { const a = laid[own[j]], m = a.pic.im, q = ((Math.floor(j / W) - a.Y) * m.w + j % W - a.X) * 4; rgba.set(m.rgba.subarray(q, q + 4), j * 4); }
    return { w: W, h: H, rgba, own, laid };
  }
  root.StorageLaid = { view, pail, WHAT: ['empty', 'clams', 'mussels', 'fish', 'crabs'], W, H, cx: CX, cy: CY };
})(typeof globalThis !== 'undefined' ? globalThis : this);
