'use strict';
/* The habits kit: species, places and motion tables, as habits.js wants them. */
const fs = require('fs'), path = require('path'), { A, KIT } = require('./load.cjs'), Hb = require('../habits.js'), J = (f) => JSON.parse(fs.readFileSync(f, 'utf8'));
const species = {}, places = {}, motion = {}, rigOf = { 'wildlife.red_fox': 'fox', 'wildlife.snowshoe_hare': 'hare', 'wildlife.raccoon': 'raccoon', 'wildlife.beaver': 'beaver', 'wildlife.coyote': 'coyote' };
for (const f of fs.readdirSync(path.join(KIT, 'habits')).filter(f => /\.json$/.test(f)).sort()) { const j = J(path.join(KIT, 'habits', f)); if (j.beatSeconds) { species[j.id] = j; const R = A[rigOf[j.id]]; motion[j.id] = {}; for (const a of R.AORDER) motion[j.id][a] = Object.assign({ n: R.ANIMS[a].n, ms: R.ANIMS[a].ms }, R.MOTION[a]); } }
for (const f of fs.readdirSync(path.join(KIT, 'places')).filter(f => /\.json$/.test(f)).sort()) { const j = J(path.join(KIT, 'places', f)); if (j.nodes && j.lookouts && !Array.isArray(j)) places[j.id] = j; }
const kit = { species, places, motion }, timeAt = (total, flow) => { const day = Math.floor(total / 1800); return { totalSeconds: total, flowSeconds: flow == null ? total : flow, hour: (total - day * 1800) / 75, dayIndex: day, season: (1 + Math.floor(day / 28)) % 4 }; };
/* a plain stand-in tide, 12.42 hours, for runs without the game */
const tideAt = (total) => { const p = total / (12.42 * 75) - 0.25; return { level: 1.1 + 1.0 * Math.sin(2 * Math.PI * p), rising: Math.cos(2 * Math.PI * p) > 0, cycle: Math.floor(p - 0.25) }; }, FAIR = { sea01: 0.2, wind: 3, visibility: 1, rain: 0, snow: 0 };
module.exports = { kit, Hb, timeAt, tideAt, FAIR, rigOf, A, KIT };
