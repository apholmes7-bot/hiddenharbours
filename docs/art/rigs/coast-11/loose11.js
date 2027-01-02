/* A LIP THE WAY GRASS GROWS. The list (StPetersBanks.json) holds each lip as the height line it stands on, and on an even slope a height line
   is as straight as a ruler. Walking, the painted ground and the blocked runs go by that line. What the game DRAWS is this:

     loose(lips, {height, hold})  -> the same lips, each in one or more stretches: {at, strip, faces, thin, line, keep}

   the line wanders, up to a metre to either side, by a field laid over the island, so two strips that share a corner wander together;
   keep says how much of the lip stands at each point: the whole of it over a real drop, less where the bank is low;
   where the bank is low it breaks into tufts with open ground between them, and a free end runs out in tufts;
   where there is no drop there is no lip.

   height(x, y): the ground. hold: places where nothing may move (a path's steps, a brook's ledge), as [x, y, r]. */
'use strict';
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]), clamp = (v, a, b) => v < a ? a : v > b ? b : v, ease = (u) => u * u * (3 - 2 * u), FL = Math.floor;
const hash = (a, b, s) => { let h = Math.imul(a | 0, 374761393) ^ Math.imul(b | 0, 668265263) ^ Math.imul(s | 0, 2147483647 - 1274126177); h = Math.imul(h ^ h >>> 13, 1274126177); h = Math.imul(h ^ h >>> 16, 2246822519); return ((h ^ h >>> 15) >>> 0) / 4294967296; };
const field = (x, y, size, s) => { const X = x / size, Y = y / size, i = FL(X), j = FL(Y), u = ease(X - i), v = ease(Y - j), g = (a, b) => hash(i + a, j + b, s) * 2 - 1; return (g(0, 0) * (1 - u) + g(1, 0) * u) * (1 - v) + (g(0, 1) * (1 - u) + g(1, 1) * u) * v; };
/* metres aside: bends as long as a room, bends as long as a bed, and a hand's breadth of unrest */
const aside = (x, y) => clamp(field(x, y, 4.6, 11) * .98 + field(x, y, 1.9, 12) * .4 + field(x, y, .6, 13) * .09, -.95, .95);
const even = (h, x, y) => { let s = 0; for (const [a, b] of [[0, 0], [.6, 0], [-.6, 0], [0, .6], [0, -.6], [.45, .45], [-.45, .45], [.45, -.45], [-.45, -.45]]) s += h(x + a, y + b); return s / 9; };
const STEP = .2, OUT = { up: [0, 1], right: [1, 0], left: [-1, 0] };

function loose(lips, { height, hold }) {
  const m3 = (v) => +v.toFixed(3), out = [];
  lips.forEach((e, index) => {
    if (/^Rock/.test(e.strip)) { out.push({ at: e.at, strip: e.strip, faces: e.faces, thin: e.thin, line: e.line }); return; }              /* a rim of bare rock has its own broken edge */
    const k = e.faces === 'up' ? 0 : 1, o = OUT[e.faces], L = e.line, s = [0]; for (let i = 1; i < L.length; i++) s.push(s[i - 1] + dist(L[i], L[i - 1])); const end = s[s.length - 1], n = Math.max(2, Math.round(end / STEP));
    const on = (v) => { let i = 1; while (i < L.length - 1 && s[i] < v) i++; const u = clamp((v - s[i - 1]) / (s[i] - s[i - 1] || 1), 0, 1); return [0, 1].map(c => L[i - 1][c] + (L[i][c] - L[i - 1][c]) * u); };
    let P = Array.from({ length: n + 1 }, (_, i) => { const v = end * i / n, p = on(v), a = on(Math.max(0, v - 1)), b = on(Math.min(end, v + 1)), d = dist(a, b) || 1; let w = [-(b[1] - a[1]) / d, (b[0] - a[0]) / d]; if (w[0] * o[0] + w[1] * o[1] < 0) w = w.map(c => -c);
      const top = even(height, ...p), drop = Math.max(top - even(height, p[0] + w[0] * 1.5, p[1] + w[1] * 1.5), (top - even(height, p[0] + w[0] * 3, p[1] + w[1] * 3)) * .6);
      const still = hold.reduce((q, h) => Math.min(q, ease(clamp((dist(p, h) - h[2]) / 1.6, 0, 1))), 1), f = aside(...p) * still; return { s: v, p: [p[0] + w[0] * f, p[1] + w[1] * f], drop, still }; });
    { const q = [P[0]]; for (const c of P.slice(1)) if (c.p[k] > q[q.length - 1].p[k] + .01) q.push(c); P = q; }                                /* a strip runs one way: a bend that turns back on itself is cut across */
    /* how much of it stands: .5 m of fall on the first metre and a half is a low bank, 1.3 m a whole one */
    for (const c of P) { const whole = clamp((c.drop - .35) / .95, 0, 1); c.keep = clamp(whole * (1.02 + .55 * field(...c.p, 2.3, 21) + .3 * field(...c.p, .8, 22)) + .12, 0, 1); c.low = 1 - whole; const q = c.p, past = Math.max(height(q[0] - o[0] * .4, q[1] - o[1] * .4), height(q[0] - o[0], q[1] - o[1])) - height(q[0] + o[0] * 1.5, q[1] + o[1] * 1.5); if (c.drop < .42 || past < .3) c.keep = 0; }
    /* stretches: cut where nothing stands, open a gap here and there along a low bank, and let a free end run out in tufts */
    const free = [e.thin[0] >= 2, e.thin[1] >= 2], cuts = [], rnd = (i, t) => hash(i, index, 300 + t), last = P[P.length - 1].s, first = P[0].s;
    const at = (v) => P.reduce((b, c) => Math.abs(c.s - v) < Math.abs(b.s - v) ? c : b);
    if (free[0]) for (let v = first + .5 + rnd(1, 1) * .5, i = 0; v < first + 4 && v < last - 2; i++) { const g = (.75 - i * .13) * (.7 + .6 * rnd(i, 2)); if (g < .2) break; cuts.push([v, v + g]); v += g + .45 + i * .3 + rnd(i, 3) * .6; }
    if (free[1]) for (let v = last - .5 - rnd(2, 1) * .5, i = 0; v > last - 4 && v > first + 2; i++) { const g = (.75 - i * .13) * (.7 + .6 * rnd(i, 4)); if (g < .2) break; cuts.push([v - g, v]); v -= g + .45 + i * .3 + rnd(i, 5) * .6; }
    for (let v = first + (free[0] ? 4 : 1.6), i = 0; v < last - (free[1] ? 4 : 1.6); i++) { const c = at(v), g = c.low * (.5 + rnd(i, 6) * 1.3); if (g > .2 && c.still > .9) { cuts.push([v, v + g]); v += g; } v += 1 + (1 - c.low) * 3 + rnd(i, 7) * 2.6; }
    let run = null; const runs = []; for (const c of P) { const gone = c.keep <= 0 || cuts.some(q => c.s >= q[0] && c.s < q[1]); const was = run && run[run.length - 1]; if (gone) { run = null; continue; } if (was && Math.abs(c.p[1 - k] - was.p[1 - k]) > 6 * (c.p[k] - was.p[k])) run = null; /* a corner too sharp for one strip */ if (!run) runs.push(run = []); run.push(c); }
    for (const r of runs) { const len = dist(r[0].p, r[r.length - 1].p); if (r.length < 3 || len < .3) continue;
      const a = r[0] === P[0] && !free[0], b = r[r.length - 1] === P[P.length - 1] && !free[1], t = Math.min(len * .45, .7);
      out.push({ at: e.at, strip: e.strip, faces: e.faces, thin: [a ? Math.min(e.thin[0], len * .5) : t, b ? Math.min(e.thin[1], len * .5) : t].map(m3), line: r.map(c => c.p.map(m3)), keep: r.map(c => +c.keep.toFixed(2)) }); }
  });
  return out;
}
module.exports = { loose, aside };
