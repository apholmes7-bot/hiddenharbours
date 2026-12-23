'use strict';
/* every building of both places, in the order the work was done */
const fs = require('fs'), path = require('path'), R = path.resolve(__dirname, '../..'), get = (d) => fs.readdirSync(path.join(R, d, 'plans')).filter(f => f.endsWith('.cjs')).sort().flatMap(f => { const m = require(path.join(R, d, 'plans', f)); return Array.isArray(m) ? m : [m]; });
const all = get('cumberland-rooms-1').concat(get('rice-point-rooms-1')).map((b, i) => [b, b.order || 99, i]).sort((p, q) => p[1] - q[1] || p[2] - q[2]).map(q => q[0]);
const FEST = path.join(R, 'cumberland-rooms-1/data/festive.json'); if (!process.env.NO_FESTIVE && fs.existsSync(FEST)) { const f = JSON.parse(fs.readFileSync(FEST, 'utf8')); for (const b of all) if (f[b.id] && !(b.levels.ground.festive || []).length) b.levels.ground.festive = f[b.id]; }
module.exports = { all, byId: (id) => { const b = all.find(q => q.id === id); if (!b) throw new Error('no building ' + id); return b; } };
