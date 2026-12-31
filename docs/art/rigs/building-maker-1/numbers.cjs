'use strict';
/* numbers.cjs: time, memory and save size, for the twelve and for 100 random buildings.   node docs/art/rigs/building-maker-1/numbers.cjs */
const fs = require('fs'), path = require('path'), B = require('./buildingMaker.js'), random = require('./lib/random.cjs'), L = JSON.parse(fs.readFileSync(path.join(__dirname, 'data/twelve.json'), 'utf8'));
const now = () => Number(process.hrtime.bigint()) / 1e6, MB = 1048576, avg = (a) => a.reduce((s, q) => s + q, 0) / a.length;
/* one picture cut to what is drawn, in pixels */
const cut = (p, a) => { let x0 = p.w, x1 = -1, y0 = p.h, y1 = -1; for (let y = 0; y < p.h; y++) for (let x = 0; x < p.w; x++) if (a[(y * p.w + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } return x1 < 0 ? 0 : (x1 - x0 + 1) * (y1 - y0 + 1); };
function measure(list, dirs) { let t = now(); const m = B.make(list), make = now() - t; t = now(); const P = dirs.map(d => B.pictures(list, d)), pics = (now() - t) / dirs.length; const all = P.map(p => [p.near, p.roof, p.night, ...p.inside].reduce((s, a) => s + cut(p, a), 0)), out = P.map(p => cut(p, p.whole));
  const corners = m.faces.reduce((s, f) => s + (f.v ? f.v.length : 4), 0), tri = m.faces.reduce((s, f) => s + (f.v ? f.v.length - 2 : 2), 0), rooms = m.floors.reduce((s, _, f) => s + B.insideFaces(B.plan(list), f, 4).length, 0);
  return { make, pics, all: avg(all), out: avg(out), faces: m.faces.length, tri, mesh: corners * 24 + tri * 6, rooms, full: JSON.stringify(B.complete(list)).length, short: JSON.stringify(B.shorten(list)).length }; }
measure(L[0].list, [4]); measure(L[4].list, [4]);   // let the machine warm up
const row = (n, q) => console.log('| ' + [n, q.make.toFixed(0) + ' ms', q.pics.toFixed(0) + ' ms', (q.out * 4 / MB).toFixed(2) + ' MB', (q.all * 4 / MB).toFixed(2) + ' MB', (q.all / MB).toFixed(2) + ' MB', Math.round(q.faces), (q.mesh / 1024).toFixed(0) + ' KB', Math.round(q.short)].join(' | ') + ' |');
console.log('| Building | Description | Pictures, one heading | Outside only, RGBA | All layers, RGBA | All layers, one byte a pixel | Faces outside | As a mesh | Bytes to save |\n|---|---|---|---|---|---|---|---|---|');
const T = L.map(q => [q.name, measure(q.list, [4, 5])]); T.forEach(q => row(...q));
const R = Array.from({ length: 100 }, (_, i) => measure(random(i + 1), [4 + (i & 1)])), mean = (A) => Object.fromEntries(Object.keys(A[0]).map(k => [k, avg(A.map(q => q[k]))])), top = (A) => Object.fromEntries(Object.keys(A[0]).map(k => [k, Math.max(...A.map(q => q[k]))]));
row('100 random, middle', mean(R)); row('100 random, most', top(R));
