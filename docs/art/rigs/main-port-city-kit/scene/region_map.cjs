'use strict';
/* The region's ground as a map, one byte to the metre, west to east and north to south, written to standard output: what plan-region.cjs paints and what
   regionLand.cjs says is water, for the chart (../chart.py). The order of KINDS is the byte's meaning; chart.py holds the same list. */
const L = require('./regionLand.cjs'), P = require('./plan.cjs').region, [X0, Y0] = P.box, KINDS = ['channel', 'flats', 'grass', 'lawn', 'pasture', 'hay', 'tilled', 'wood', 'marsh', 'fairway', 'green', 'sand', 'bank'];
const o = Buffer.alloc(P.w * P.h), k = (n) => KINDS.indexOf(n);
for (let y = 0; y < P.h; y++) for (let x = 0; x < P.w; x++) { const X = X0 + x + .5, Y = Y0 + y + .5, d = L.sd(X, Y), f = L.fall(X, Y), land = d + L.wave(X, Y, f) > 0 || P.lands.some(([a, b, c, e]) => X >= a && Y >= b && X < c && Y < e); let n;
  if (!land) n = L.bars(X, Y) > -1.2 ? 'flats' : 'channel'; else { const g = P.kind(X, Y)[0], F = P.plot.at(X, Y); n = L.marsh(X, Y) * (1 - f) > .3 && d < 12 ? 'marsh' : d < 2.4 ? 'bank' : g === 'woodsfloor' ? 'wood' : F && F[0] === 'wood' ? 'wood' : k(g) > 2 ? g : F && F[0] === 'hay' ? 'hay' : F && (F[0] === 'pasture' || F[0] === 'orchard') ? 'pasture' : 'grass'; }
  o[y * P.w + x] = k(n); }
process.stdout.write(o);
