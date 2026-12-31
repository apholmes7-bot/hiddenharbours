'use strict';
/* node lib/window.cjs <scene.json> <x0> <y0> <x1> <y1>   the names of the cells that can show in a window of picture metres (m for minus), one a line. A tall thing shows from 40 m south of it, a wide one from 55 m beside */
const fs = require('fs'), [, , f, ...w] = process.argv, [x0, y0, x1, y1] = w.map(v => Number(v.replace('m', '-'))), big = (c) => /^(n2_|ns|cargo|container|liner|quay|tug|packet|nt_)/.test(c);
console.log([...new Set(JSON.parse(fs.readFileSync(f)).items.filter(i => { const m = big(i.c) ? [55, 42, 16] : [9, 14, 4]; return i.X > x0 - m[0] && i.X < x1 + m[0] && i.Y > y0 - m[2] && i.Y < y1 + m[1]; }).map(i => i.c))].sort().join('\n'));
