/* CATCH STORAGE, THE LOBSTER CRATE IN TWO HANDS: the carry kit's empty crate, pixel for pixel, with what is in it seen through the slats.
   Behind a slat an animal is one long run of a single dark tone, five pixels or more; full fills more of the gaps, never a dot.  At the
   lid a claw or two comes up through a gap: a claw of the rig's own animal, pixel for pixel.
     StorageCrate.view(kind, state, dir)   72 x 72, the ground at (36,50); kind lobster or crab, state empty, part or full
   Loads after storageCarry.js.  Exposes globalThis.StorageCrate. */
(function (root) {
  'use strict';
  const S = root.DeckSolid, SC = root.StorageCarry, F = root.StorageFaces, A = root.StorageAnimals, N = SC.N, CC = root.CarryContainers.PIECES.lobsterCrate;
  const L = 0.9, W = 0.6, H = 0.35, LID = [-0.27, -0.09, 0.09, 0.27], SIDE = [0.12, 0.235];
  // the lines as the carry kit draws them, each in a mark of its own
  const memo = [];
  function gaps(dir) { if (memo[dir]) return memo[dir]; const box = { kind: 'box', min: [-L / 2, -W / 2, 0], max: [L / 2, W / 2, H] }, lines = []; let n = 0; const mark = () => { const c = '#ff' + (++n * 8).toString(16).padStart(2, '0') + '00'; return () => ({ c }); };
    for (const x of LID) lines.push({ shape: box, face: 'top', pts: [[x, -W / 2 + 0.06, H], [x, W / 2 - 0.06, H]], paint: mark() });
    for (const sy of [-1, 1]) for (const z of SIDE) lines.push({ shape: box, face: sy < 0 ? 'y-' : 'y+', pts: [[-L / 2 + 0.03, sy * W / 2, z], [L / 2 - 0.03, sy * W / 2, z]], paint: mark() });
    const m = SC.cell(S.render({ shapes: [box], lines, tone: () => '#000000', N: 96, ox: 48, oy: 66 }, dir)), out = Array.from({ length: n }, () => []);
    for (let i = 0; i < N * N; i++) if (m[i * 4] === 255 && m[i * 4 + 3]) out[m[i * 4 + 1] / 8 - 1].push(i);
    out.forEach((l, k) => { const wide = Math.max(...l.map((i) => i % N)) - Math.min(...l.map((i) => i % N)), tall = l.length ? Math.floor(l[l.length - 1] / N) - Math.floor(l[0] / N) : 0; l.sort((a, b) => (wide >= tall ? a % N - b % N || a - b : a - b)); });
    return (memo[dir] = out); }
  // where along each gap an animal lies, as parts of its length: lid 1 to 4, then low and high on each long side
  const RUNS = { part: [[0, 0.62], [0.36, 1], null, [0, 0.55], [0.06, 0.62], null, [0.4, 0.96], null], full: [[0, 1], [0, 1], [0.12, 1], [0, 1], [0, 1], [0.1, 0.72], [0, 1], [0.28, 0.95]] };
  const TONE = { lobster: ['#5a6430', '#454e24'], crab: ['#a45d3d', '#8a4a2f'] };
  // the claw of an animal lying at one heading, and nothing else of it
  function claw(kind, h, which) { const C = A.C, r = C.paintParts(kind, { pose: 'lay', ang: h * Math.PI / 4 }), im = C.render(kind, { pose: 'lay', ang: h * Math.PI / 4 }), o = []; r.parts.forEach((p, i) => { if (p === which) o.push([i % C.W, Math.floor(i / C.W), im.slice(i * 4, i * 4 + 4)]); }); const x = Math.round(o.reduce((s, q) => s + q[0], 0) / o.length), y = Math.max(...o.map((q) => q[1])); return o.map((q) => [q[0] - x, q[1] - y, q[2]]); }
  const CLAWS = { part: [[1, 0.42, 1, 'claw+']], full: [[1, 0.42, 1, 'claw+'], [3, 0.66, 7, 'claw-']] };
  function view(kind, state, dir) {
    const rgba = SC.cell(CC.render('empty', dir)), own = new Int16Array(N * N).fill(-1); if (state === 'empty') return { w: N, h: N, rgba, own };
    const g = gaps(dir);
    g.forEach((l, k) => { const r = RUNS[state][k]; if (!r || !l.length) return; let a = Math.round(r[0] * l.length), b = Math.round(r[1] * l.length); if (a < 4) a = 0; if (l.length - b < 4) b = l.length; if (b - a < 4) return; for (let i = a; i < b; i++) { F.put(rgba, l[i], TONE[kind][k < 4 ? 0 : 1]); own[l[i]] = k; } });
    // (an end shorter than four pixels is closed or opened whole)
    CLAWS[state].forEach(([line, t, h, which], n) => { const l = g[line]; if (!l.length) return; const at = l[Math.floor(t * (l.length - 1))]; for (const [x, y, c] of claw(kind, h, which)) { const i = at + y * N + x; if (rgba[i * 4 + 3]) { rgba.set(c, i * 4); own[i] = 20 + n; } } });
    return { w: N, h: N, rgba, own };
  }
  root.StorageCrate = { view, gaps, RUNS, TONE, claw, CLAWS };
})(typeof globalThis !== 'undefined' ? globalThis : this);
