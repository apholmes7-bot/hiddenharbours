'use strict'; // node tools/peekprops.cjs <scale> <out> [name...] : every piece, bare and in snow
const { L } = require('./load.cjs'), [, , k, out, ...n] = process.argv, P = globalThis.AnimalProps, N = n.length ? n : Object.keys(P.PIECES), a = N.map(x => P.draw(x, {})), b = N.map(x => P.draw(x, { snow: 1 }));
L.save(out, L.up(L.stack([L.row(a, [112, 130, 76], 8), L.row(b, [222, 229, 235], 8)]), +k));
