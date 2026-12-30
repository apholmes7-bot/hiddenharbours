'use strict'; // how far apart the animals' black shapes stand, worst heading of side and diagonals
const { A } = require('./load.cjs'), { shape, apart } = require('./shapes.cjs'), K = Object.keys(A);
for (let i = 0; i < K.length; i++) for (let j = i + 1; j < K.length; j++) { const r = [1, 2, 3, 5, 6, 7].map(d => { const f = (k) => shape(A[k].render(d, { anim: 'stand', frame: 0 }), A[k].W, A[k].H, A[k].pivot); return apart(f(K[i]), f(K[j])); }); console.log(K[i].padEnd(8), K[j].padEnd(8), r.map(v => (v * 100).toFixed(0)).join(' ')); }
for (const k of K) console.log(k, [0, 1, 2, 3, 4, 5, 6, 7].map(d => { const s = shape(A[k].render(d, { anim: 'stand', frame: 0 }), A[k].W, A[k].H, A[k].pivot); return s.w + 'x' + s.h; }).join(' '));
