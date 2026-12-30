'use strict';
/* The gate sheet: seal and porpoise at 1x and 4x, beside today's seal, the dory, a gull and a figure. */
const T = require('./sheets.cjs'), { L } = T, S = T.rigOf('greySeal'), P = T.rigOf('harbourPorpoise'), M = globalThis.SeaMarks, A = L.REPO + '/Assets/_Project/Art/';
const SEAS = { fair: '#051442', calm: '#0e2537', storm: '#121a21', fog: '#33424a', 'shallow fair': '#2980b8', 'shallow calm': '#66a8ad' };
const old = L.read(A + 'Sprites/Creatures/Seal.png'), rock = L.read(A + 'Sprites/StPeters/Whelps/Whelp3.png'), wetRock = L.read(A + 'Sprites/StPeters/Whelps/Whelp3_wet.png'), dory = L.read(A + 'Boats/DoryIso.png'), gull = L.read(A + 'Sprites/Creatures/Seagull.png'), sheetA = L.read(L.ROOT + '/sheets/Seal.png');
const mark = (im, n, f, x, y, d) => { const m = M.render(n, f, d || 0); L.blit(im, m, x - m.px, y - m.py); };
/* 1: old beside new on one rock */
const one = L.canvas(1000, 230, SEAS.calm); L.blit(one, rock, -10, -10); L.blit(one, rock, 215, -10); L.blit(one, wetRock, 440, -10);
L.blit(one, old, 65, 60, { x: 0, y: 0, w: 80, h: 40 }); L.blit(one, sheetA, 290, 60, { x: 0, y: 0, w: 80, h: 40 });
{ const a = S.render(6, { anim: 'rest', frame: 2, coat: 'pale_wet' }); L.blit(one, a, 555 - a.px, 92 - a.py); const b = S.render(3, { anim: 'alert', frame: 3, coat: 'pale_dry' }); L.blit(one, b, 330 - b.px, 118 - b.py); const c = S.render(1, { anim: 'rest', frame: 0, coat: 'pale_wet' }); L.blit(one, c, 540 - c.px, 130 - c.py); }
L.blit(one, dory, 680, 20, { x: 320, y: 0, w: 160, h: 156 }); L.figure(one, 860, 105); L.blit(one, gull, 880, 50, { x: 19 * 64, y: 128, w: 64, h: 64 });
L.float(one, S, 6, { anim: 'swim', frame: 0, coat: 'pale_wet', before: () => mark(one, 'ring_small', 2, 716, 188) }, 720, 190); L.float(one, P, 6, { anim: 'roll', frame: 4 }, 820, 190); L.float(one, P, 1, { anim: 'roll', frame: 4 }, 900, 190); L.float(one, S, 4, { anim: 'swim', frame: 0, coat: 'pale_wet' }, 960, 190);
/* 2: the seal in eight headings, dry and wet */
const two = L.canvas(8 * 92, 6 * 66, '#6d5f54'); let y = 0; for (const [a, f, c] of [['rest', 0, 'pale_dry'], ['rest', 0, 'pale_wet'], ['rest', 2, 'pale_dry'], ['rest', 4, 'pale_dry'], ['alert', 3, 'pale_wet'], ['haulout', 4, 'pale_wet']]) { for (let d = 0; d < 8; d++) { const r = S.render(d, { anim: a, frame: f, coat: c }); L.blit(two, r, d * 92 + 46 - r.px, y + 42 - r.py); } y += 66; }
/* 3: the roll, frame by frame, on every sea */
const names = Object.keys(SEAS), three = L.canvas(8 * 76, names.length * 96, '#000000'); names.forEach((n, k) => { L.rect(three, 0, k * 96, three.w, 96, SEAS[n]); for (let f = 0; f < 8; f++) for (const [d, yy] of [[6, 26], [1, 72]]) { const x = f * 76 + 40, yb = k * 96 + yy; const wake = () => { if (f < 3 || f > 6) return; const a = P.anchor(d, { anim: 'roll', frame: f }, 'fin_foot'); mark(three, 'wake_small', f % 4, x + a.dx, yb + a.dy + Math.round(a.z * 24.5) + 1, d); }; L.float(three, P, d, { anim: 'roll', frame: f, before: wake }, x, yb); } });
const stack = (l) => { const w = Math.max(...l.map((i) => i.w)), h = l.reduce((s, i) => s + i.h + 6, 0), o = L.canvas(w, h, '#1c1f22'); let v = 0; for (const i of l) { L.blit(o, i, 0, v); v += i.h + 6; } return o; };
L.write(L.ROOT + '/previews/2-gate-1x.png', stack([one, two, three])); L.write(L.ROOT + '/previews/2-gate-seal-4x.png', stack([L.zoom(one, 4), L.zoom(two, 4)])); L.write(L.ROOT + '/previews/2-gate-porpoise-4x.png', L.zoom(three, 4)); console.log('gate');
