'use strict';
const fs = require('fs'), path = require('path'), ROOT = path.resolve(__dirname, '..'), BED = require('./beds.cjs'), H = require('../habits/seaMammalHabits.js'), J = (f) => JSON.parse(fs.readFileSync(path.join(ROOT, f), 'utf8'));
const st = J('places/st-peters.json'), sw = J('places/south-water.json'), places = { [st.id]: st, [sw.id]: sw }, species = J('habits/species.json');
const engine = H.create({ species, places, bedAt: (p, x, y) => BED[places[p].region](x, y) });
// the island's tide, for tests: mean 0, 2.2 m up and down, 12.42 hours, high water an hour after midnight
const tideAt = (sec) => { const h = sec / 1800 * 24, a = 2 * Math.PI * (h - 1) / 12.42; return { level: 2.2 * Math.cos(a), rising: -Math.sin(a) > 0 }; };
const timeAt = (sec) => { const c = engine.clock(sec); return { totalSeconds: sec, hour: c.hour, dayIndex: c.day, season: c.season }; };
const CALM = { sea01: 0.1, wind: 2, visibility: 1 };
const rows = (g, p, sec, sea, seed) => engine.schedule(seed == null ? 1887 : seed, g.species, p.id, g.id, timeAt(sec), tideAt(sec), sea == null ? CALM : { sea01: sea, wind: 2, visibility: 1 });
// where the counted point of a row is, in the world
const pointOf = (r, S) => { const q = S.states[r.state].point; if (!q) return [r.x, r.y]; const a = q.ahead[r.frame]; return [r.x + Math.sin(r.heading) * a, r.y + Math.cos(r.heading) * a]; };
module.exports = { H, engine, places, species, tideAt, timeAt, rows, pointOf, CALM, BED, J, ROOT };
