'use strict';
/* records.cjs: a Cumberland key-scene record as the kits that draw its buildings and docks know it: without the yard kit's own rows (prop.cmb_yard_*), which
   cmb-yard-kit draws and checks. read(file) is nmc-shore-kit/lib/keyScene.cjs read(), those rows left out. */
const KS = require('../nmc-shore-kit/lib/keyScene.cjs');
module.exports = Object.assign({}, KS, { read: (f) => { const r = KS.read(f); return Object.assign({}, r, { rows: r.rows.filter(q => !/^prop\.cmb_yard_/.test(q.id)) }); } });
