/* CATCH STORAGE, IN TWO HANDS: the fish tray, the clam tote and the lobster crate as containers for CatchFill.
   The empty containers are the carry kit's own (carry-shellfish-kit/containers.js and solid.js, loaded and never edited), pixel for pixel;
   only what lies in them is new.  Fish lie on a bed of flat ice that rises with the fill; shells lie loose; the crate shows its
   lobsters through the slats as long runs of one dark olive, and a claw or two at the lid's gaps.
   Loads after containers.js, catchFill.js and catchLooks.js.  Exposes globalThis.StorageCarry. */
(function (root) {
  'use strict';
  const S = root.DeckSolid, CC = root.CarryContainers.PIECES, N = 72, CX = 36, CY = 50, ICE = ['#b9cbd1', '#d3e0e2', '#e9f0ef'];
  // one picture on a fixed 72 x 72 cell whose ground point is at (36,50)
  function cell(im) { const o = new Uint8ClampedArray(N * N * 4); for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) o.set(im.rgba.subarray((y * im.w + x) * 4, (y * im.w + x) * 4 + 4), ((y + CY - im.py) * N + x + CX - im.px) * 4); return o; }
  const D = { fishTray: { L: 0.80, Wd: 0.50, Ht: 0.20, wall: 0.03, fill: [0.09, 0.165] }, clamTote: { L: 0.56, Wd: 0.38, Ht: 0.28, wall: 0.025, fill: [0.15, 0.245] } };
  // which pixels are the inside, and which the surface at height z: the same tub, drawn once in marks
  function marks(k, z, dir, ice) {
    const p = D[k], tub = { kind: 'tub', min: [-p.L / 2, -p.Wd / 2, 0], max: [p.L / 2, p.Wd / 2, p.Ht], wall: p.wall, fillZ: z };
    return cell(S.render({ shapes: [tub], lines: [], N: 96, ox: 48, oy: 66, minPatch: ice ? 4 : 0, tone: (h) => (h.face === 'fill' ? (ice ? ice(h.P) : '#ff0000') : h.face.startsWith('in-') ? '#00ff00' : '#0000ff') }, dir));
  }
  // ice in flat patches, a hand's breadth or more each
  const hash = (i, j) => { let n = (i * 73856093) ^ (j * 19349663); n = (n ^ (n >>> 13)) * 1274126177; return ((n ^ (n >>> 16)) >>> 0) / 4294967296; };
  const ice = (P) => { const j = Math.floor((P[1] + 1) / 0.13), i = Math.floor((P[0] + 2 + (j % 2) * 0.09) / 0.19), h = hash(i + 3, j); return ICE[h < 0.3 ? 0 : h < 0.72 ? 1 : 2]; };
  function tub(k, id) {
    const p = D[k], memo = [], surf = [], beds = [];
    const view = (d) => { if (memo[d]) return memo[d]; const rgba = cell(CC[k].render('empty', d)), m = marks(k, 0.02, d), part = new Array(N * N).fill(null); for (let i = 0; i < N * N; i++) if (rgba[i * 4 + 3]) part[i] = m[i * 4] || m[i * 4 + 1] ? 'in' : 'wall'; return (memo[d] = { w: N, h: N, rgba, part }); };
    const top = (step, d) => { const q = step * 8 + d; return surf[q] || (surf[q] = marks(k, p.fill[step], d)); };
    const c = { id, W: N, H: N, cx: CX, cy: CY, steps: ['part', 'full'], brim: 9, apart: 0.25, turnCost: 5, half: [p.L / 2 - p.wall - 0.01, p.Wd / 2 - p.wall - 0.01], step: null, view, floor: 0.02, loose: 3, gap: 0.075, share: [0.9, 1], target: [0.45, 0.85],
      surface: (s) => p.fill[s], zone: (s, d) => { const t = top(s, d); return (x, y) => t[(y * N + x) * 4] === 255; } };
    c.step = null; c.stepOf = (d) => S.stepOf(d);
    c.iceBed = (rgba, d, n) => { const q = n * 8 + d, b = beds[q] || (beds[q] = marks(k, p.fill[n], d, ice)), v = view(d); for (let i = 0; i < N * N; i++) if (v.part[i] === 'in' && b[i * 4 + 3] && !(b[i * 4] === 0 && (b[i * 4 + 1] === 255 || b[i * 4 + 2] === 255))) rgba.set(b.subarray(i * 4, i * 4 + 4), i * 4); };
    return c;
  }
  const tray = tub('fishTray', 'tray'), tote = tub('clamTote', 'tote');
  tray.looks = ['fish', 'silver', 'ground', 'flat', 'shell', 'crust']; tote.looks = ['shell', 'clam', 'mussel', 'oyster'];
  tray.bed = (rgba, v, d, n, look) => tray.iceBed(rgba, d, n);
  /* how many of what go into the tray, part then full.  Heading 2 is along the tray; rows lie head to tail */
  const T = {
    ground: [[['cod', 1], ['cod', 0]], [['cod', 0], ['cod', 1]]],
    silver: [[['herring', 1], ['herring', 1], ['herring', 2], ['herring', 1]], [['herring', 1], ['herring', 2], ['herring', 1], ['herring', 1], ['herring', 2], ['herring', 1], ['herring', 1]]],
    flat: [[['flounder', 1], ['flounder', 0], ['flounder', 1]], [['flounder', 1], ['flounder', 1], ['flounder', 0], ['flounder', 1]]],
    fish: [[['cod', 0], ['herring', 1], ['herring', 1]], [['cod', 0], ['cod', 1], ['herring', 1], ['herring', 1]]],
    crust: [[['lobster', 0], ['lobster', 0], ['crab', 0]], [['lobster', 0], ['lobster', 0], ['crab', 0], ['crab', 0], ['lobster', 0]]],
  };
  tray.plan = (look, rnd) => { if (!T[look]) return null; const out = [], h = tray.half, crust = look === 'crust';
    T[look].forEach((list, step) => list.forEach(([k, z], i) => { const n = list.length, a = (i + rnd()) / n; out.push({ step, k, z, s: crust ? 'lay' : 'deck', h: crust ? Math.floor(rnd() * 8) : (rnd() < 0.5 ? 2 : 6), turn: crust ? [0] : [0, 1, -1], x: (rnd() * 2 - 1) * h[0] * (k === 'cod' ? 0.25 : 0.75), y: (1 - 2 * a) * h[1] * 0.85, up: 0, back: step === 1 && k === 'cod' && i === 0 }); }));
    return out; };
  root.CatchContainers.tray = tray; root.CatchContainers.tote = tote;
  root.StorageCarry = { N, CX, CY, tray, tote, ICE, ice, cell, D, marks };
})(typeof globalThis !== 'undefined' ? globalThis : this);
