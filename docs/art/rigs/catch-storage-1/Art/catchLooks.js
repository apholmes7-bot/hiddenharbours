/* CATCH LOOKS: what each look is made of, and in what order it goes in.  A plan is laid out in the container's own metres; heading 0 is
   away from the viewer when the container stands at dir 0.  The pail's plans are set by hand, animal by animal: it holds so few that each
   one counts.  Trays, totes and crates are laid by rule (rows, or a loose fill), from the same mix.
   Exposes globalThis.CatchLooks. */
(function (root) {
  'use strict';
  const LOOKS = ['fish', 'shell', 'crust', 'silver', 'ground', 'flat', 'lobster', 'crab', 'greencrab', 'mussel', 'clam', 'oyster', 'scallop'];
  // [step, kind, state or lay, heading, x, y (parts of the mouth's radius), up (px), size, 1: slipped in behind what is there]
  const T = 'tail', D = 'deck', L = 'lay';
  const PAIL = {
    silver: [[0, 'herring', D, 2, 0.0, -0.1, 0, 1], [1, 'herring', D, 3, 0.1, 0.3, 1, 0], [1, 'herring', T, 6, -0.5, 0.45, 0, 1], [2, 'herring', D, 6, 0.0, 0.2, 1, 1], [2, 'herring', D, 1, 0.3, -0.4, 1, 0], [2, 'herring', T, 2, 0.45, 0.5, 1, 1], [3, 'herring', D, 2, 0.1, 0.6, 2, 0], [3, 'herring', D, 7, -0.1, 0.2, 2, 0], [3, 'herring', D, 5, 0.2, -0.3, 1, 0], [3, 'herring', T, 5, 0.1, 0.7, 3, 1]],
    flat: [[0, 'flounder', D, 1, 0.0, 0.0, 0, 0], [1, 'flounder', T, 0, -0.45, 0.35, -1, 0], [1, 'flounder', D, 6, 0.3, 0.1, 1, 0], [2, 'flounder', D, 3, 0.1, 0.35, 1, 0], [2, 'flounder', T, 3, 0.55, 0.5, 1, 0], [3, 'flounder', D, 2, 0.0, 0.5, 2, 0], [3, 'flounder', D, 7, 0.0, 0.0, 2, 0]],
    lobster: [[0, 'lobster', L, 0, -0.1, 0.0, 0], [1, 'lobster', L, 7, 0.35, 0.05, 1, 0, 1], [2, 'lobster', L, 2, 0.0, 0.0, 0], [2, 'lobster', L, 1, -0.3, 0.2, 1], [3, 'lobster', L, 5, 0.1, 0.45, 2], [3, 'lobster', L, 3, 0.0, 0.0, 2]],
    crab: [[0, 'crab', L, 1, -0.1, 0.1, 0], [1, 'crab', L, 7, 0.3, 0.2, 1, 0, 1], [2, 'crab', L, 3, -0.2, 0.1, 1], [2, 'crab', L, 0, 0.45, 0.35, 1], [3, 'crab', L, 6, -0.25, 0.6, 2], [3, 'crab', L, 1, 0.3, 0.35, 2]],
    crust: [[0, 'lobster', L, 0, -0.2, 0.0, 0], [1, 'crab', L, 7, 0.5, 0.4, 1, 0, 1], [2, 'lobster', L, 2, -0.1, 0.2, 1], [3, 'crab', L, 1, 0.45, 0.5, 4, 0, 1], [3, 'lobster', L, 5, -0.2, 0.4, 2]],
  };
  /* cod stand head down, and are told by the fork of the tail: so they are placed as the picture shows them, side on, each at a height of
     its own; the third turns its pale belly to us; the last hangs bent over the rim.  1, 2, 3, then 5.
     [step, kind, state, headings to choose from, x, y, up, size, over the rim] */
  const STAND = {
    ground: [[0, 'cod', T, [2, 6], -0.1, 0.25, 1, 0], [1, 'cod', T, [2, 6], 0.85, 0.0, -3, 0], [2, 'cod', T, [7, 1], -0.9, -0.1, -1, 0], [3, 'cod', T, [2, 6], 0.35, -0.5, -5, 0], [3, 'cod', D, [5], 1.35, 0.0, 1, 0, 1]],
    fish: [[0, 'cod', T, [2, 6], -0.35, 0.15, 0, 0], [1, 'herring', D, [1, 2, 3, 5, 6, 7], 0.3, -0.2, 0, 1], [1, 'herring', T, [0, 1, 7], 0.85, 0.3, 4, 1], [2, 'cod', T, [2, 6], 0.55, 0.4, -3, 0], [2, 'herring', D, [2, 6], -0.1, -0.4, 1, 0], [3, 'cod', T, [7, 1], -0.95, 0.2, -2, 0], [3, 'cod', D, [5], 1.35, 0.0, 1, 0, 1]],
  };
  const LOOSE = { mussel: [['mussel', 1]], clam: [['clam', 1]], oyster: [['oyster', 1]], scallop: [['scallop', 1]], greencrab: [['greencrab', 1]], shell: [['clam', 0.66], ['mussel', 0.34]] };
  const mod = (a, n) => ((a % n) + n) % n;
  /* a loose fill: each step covers the surface once, back to front, a shell every `gap` metres; the second kind keeps to patches of its own */
  function loose(c, look, rnd) {
    const mix = LOOSE[look], out = [], hx = c.half[0], hy = c.half[1];
    c.steps.forEach((s, step) => { const share = c.share ? c.share[step] : [0.5, 0.75, 1, 0.8][step], gap = c.gap || 0.075, side = c.patchSide || (step % 2 ? 1 : -1);
      for (let y = hy; y >= -hy; y -= gap) for (let x = -hx; x <= hx; x += gap) { const u = (x + (rnd() - 0.5) * gap * 0.5 + (step % 2) * gap * 0.4) / hx, v = (y + (rnd() - 0.5) * gap * 0.5) / hy, r = c.round ? Math.hypot(u, v) : Math.max(Math.abs(u), Math.abs(v)); if (r > 1 || (c.round && step === c.steps.length - 1 && r > 0.85) || rnd() > share + 0.25) continue;
        const second = mix.length > 1 && patch(u * side, v, step); out.push({ k: mix[second ? 1 : 0][0], s: Math.floor(rnd() * 4), h: Math.floor(rnd() * 8), x: u * hx, y: v * hy, up: 0, step }); } });
    return out;
  }
  const patch = (u, v, step) => (step % 2 ? Math.hypot(u - 0.45, v + 0.35) < 0.58 : Math.hypot(u - 0.5, v - 0.2) < (step ? 0.62 : 0.46));
  const memo = new Map();
  function plan(c, look, seed) {
    const key = c.id + '|' + look + '|' + (seed || 0); if (memo.has(key)) return memo.get(key);
    const rnd = root.CatchFill.random((seed || 0) * 7919 + LOOKS.indexOf(look) * 131 + 17); let out;
    if (c.plan) out = c.plan(look, rnd);
    if (!out && c.id === 'pail' && STAND[look]) { const side = rnd() < 0.5 ? -1 : 1, turn = (h) => (side > 0 ? h : mod(8 - h, 8)); out = STAND[look].map(([step, k, s, hs, x, y, up, z, over]) => ({ step, k, s, h: turn(hs[Math.floor(rnd() * hs.length)]), x: side * (x + (rnd() - 0.5) * 0.35) * c.half[0], y: (y + (rnd() - 0.5) * 0.3) * c.half[1], up: up + (over ? Math.round(rnd() * 4) - 2 : Math.round(rnd() * 2) - 1), z, screen: true, over: !!over, turn: [0], loose: over ? 3 : 2 })); }
    if (!out && c.id === 'pail' && PAIL[look]) out = PAIL[look].map(([step, k, s, h, x, y, up, z, back]) => ({ back: !!back, loose: back ? 3 : 2, step, k, s, h, x: x * c.half[0], y: y * c.half[1], up: up || 0, z: z || 0, turn: s === 'tail' ? [0, 1, -1, 2, -2] : [0, 1, -1] }));
    if (out && seed && c.id === 'pail' && !STAND[look]) out = out.map((a) => Object.assign({}, a, { h: mod(a.h + (a.s === 'tail' ? Math.floor(rnd() * 8) : Math.floor(rnd() * 8)), 8), x: a.x + (rnd() - 0.5) * c.half[0] * 0.7, y: a.y + (rnd() - 0.5) * c.half[1] * 0.7 }, a.back ? { back: true, x: c.half[0] * (rnd() - 0.5) * 1.4, screen: true, y: c.half[1] * (0.2 + rnd() * 0.5) } : {}));
    if (!out) out = loose(c, look, rnd);
    memo.set(key, out); return out;
  }
  root.CatchLooks = { LOOKS, PAIL, STAND, LOOSE, plan, loose };
})(typeof globalThis !== 'undefined' ? globalThis : this);
