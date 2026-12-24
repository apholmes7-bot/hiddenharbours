'use strict';
// page: writes page/data.js and page/hulls/*.png, so page/index.html opens from disk with no network.
const fs = require('fs'), path = require('path'), { disk, ROOT } = require('./build.cjs'), { beside, tag, touches } = require('./contact.cjs'), { encode } = require('../lib/px.cjs');
const b = disk(), H = path.join(ROOT, 'page/hulls'), trims = {}; fs.mkdirSync(H, { recursive: true }); for (const f of fs.readdirSync(H)) fs.unlinkSync(path.join(H, f));
const uri = (s) => { if (s) trims[s] = 'data:image/png;base64,' + fs.readFileSync(path.join(ROOT, s)).toString('base64'); };
for (const d of b.dashes) { d.picture = 'hulls/' + tag(d) + '.png'; const c = beside(d, 300, 146); if (c) fs.writeFileSync(path.join(H, tag(d) + '.png'), encode(c.w, c.h, c.rgba())); else d.picture = null; for (const q of [d.panel, d.card, d.stern].concat((d.variants || []).map((v) => v.panel))) if (q && q.trim) uri(q.trim.sheet); d.touches = d.kind === 'band' ? (d.variants || [0]).map((v, i) => touches(d, i)) : []; }
fs.writeFileSync(path.join(ROOT, 'page/data.js'), 'window.HELM = ' + JSON.stringify({ pieces: b.pieces, dashes: b.dashes, trims }) + ';\n'); console.log('page data written, ' + b.dashes.length + ' dashes');
