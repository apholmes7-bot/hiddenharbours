/* CATCH STORAGE, SEAWATER IN THE PAIL: one flat surface between the animals, two tones, no sparkle.  It stands a little over the catch at
   few and half, and fills every gap at full and brim, where it also wets the lip at the front in one short run.
     StorageWater.wet(composed, step, dir)   the same picture with its water   Exposes globalThis.StorageWater. */
(function (root) {
  'use strict';
  const F = root.StorageFaces, DEEP = '#3f6f79', LIT = '#6f9fa3', TOP = { few: 35, half: 34, full: 33, brim: 33 };
  function wet(r, step, dir) {
    const v = root.StoragePail.view(dir), W = r.w, rgba = new Uint8ClampedArray(r.rgba), on = new Uint8Array(W * r.h); let n = 0;
    for (let i = 0; i < on.length; i++) if (v.part[i] === 'in' && r.own[i] < 0 && Math.floor(i / W) >= TOP[step]) { on[i] = 1; n++; }
    // the far edge of the water is the lit one, in one run
    for (let i = 0; i < on.length; i++) if (on[i]) F.put(rgba, i, Math.floor(i / W) === TOP[step] ? LIT : DEEP);
    // packed so full that no water shows: it stands along the front lip instead, five pixels of it
    if (n < 5) { let y = -1; for (let i = 0; i < on.length; i++) if (v.part[i] === 'in') y = Math.max(y, Math.floor(i / W)); for (let x = 22; x < 27; x++) { const i = (y + 1) * W + x; if (r.own[i] < 0) { F.put(rgba, i, LIT); on[i] = 2; } } }
    return { w: W, h: r.h, rgba, own: r.own, water: on };
  }
  root.StorageWater = { wet, DEEP, LIT };
})(typeof globalThis !== 'undefined' ? globalThis : this);
