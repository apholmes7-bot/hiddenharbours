'use strict';
/* node ground/winter.cjs [--out dir]   EastPointTrodden_plan.png: where feet and wheels keep the ground bare in winter, four texels a metre, white for bare. The rule is lib/land.cjs's, the one the pictures use;
   they roughen its edge by a quarter of a metre. The same bytes every time. */
const { Worker, isMainThread, workerData, parentPort } = require('worker_threads'), PER = 4, W = 960 * PER, H = 520 * PER;
if (!isMainThread) { const { walked } = require('../lib/land.cjs'), { a, b } = workerData, o = new Uint8Array((b - a) * W); for (let j = a; j < b; j++) for (let i = 0; i < W; i++) o[(j - a) * W + i] = walked(-480 + (i + .5) / PER, 260 - (j + .5) / PER) ? 255 : 0; parentPort.postMessage(o); }
else (async () => { const fs = require('fs'), path = require('path'), png = require('../lib/png.cjs'), out = process.argv.includes('--out') ? process.argv[process.argv.indexOf('--out') + 1] : __dirname, all = new Uint8Array(W * H), parts = 26; let next = 0, bare = 0; const t = Date.now();
  await Promise.all([0, 1, 2, 3].map(async () => { while (next < parts) { const q = next++, a = Math.round(H * q / parts), b = Math.round(H * (q + 1) / parts); all.set(await new Promise((ok, no) => { const w = new Worker(__filename, { workerData: { a, b } }); w.on('message', ok); w.on('error', no); }), a * W); } }));
  for (const v of all) if (v) bare++; fs.writeFileSync(path.join(out, 'EastPointTrodden_plan.png'), png.grey8(W, H, all)); console.log('EastPointTrodden_plan.png', W, H, 'bare', (bare / PER / PER).toFixed(0) + ' m2', ((Date.now() - t) / 1000).toFixed(0) + ' s'); })();
