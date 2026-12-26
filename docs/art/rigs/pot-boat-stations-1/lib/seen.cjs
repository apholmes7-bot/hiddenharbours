'use strict';
/* How much of a worker one sees at each heading of the boat, 0 to 1: the person's pixels that are left with the boat and every station before them,
   against all of them.  opened: with her wheelhouse and roof lifted off (her own cut).      node lib/seen.cjs prints the table of the intake page */
const { scene } = require('./scene.cjs'), M = require('./measure.cjs'), { load, HEADINGS, dirOf } = require('./load.cjs'), G = load(), { ST } = G;
const CLIP = { bait: ['deckBait', 8, 'stand'], rail: ['deckPick', 13, 'stand2'], sort: ['deckMeasure', 9, 'stand'], band: ['deckBand', 12, 'stand'], keep: ['deckStow', 5, 'stand'], stack: ['deckStack2', 6, 'stand'] };
function seen(id, heading, opened) { const s = scene({ W: 420, H: 420 }), b = s.boat({ dir: dirOf(heading), x: 210, y: 230, cut: opened, plan: G.plan }); for (const q of ST.LIST) b.station(q, q === 'rail' ? 'empty' : 'worked', { bare: true }); const [clip, f, which] = CLIP[id]; b.worker({ build: M.PLAYER, station: id, which, clip, frame: f, id: 'me', things: false }); let n = 0; for (const w of s.who) if (w === 'me') n++;
  const r = G.C.render({ build: M.PLAYER, clip, frame: f, yaw: (((360 - 45 * dirOf(heading)) + G.plan.stations[id].facing) % 360) }); let all = 0; for (let i = 3; i < r.rgba.length; i += 4) if (r.rgba[i]) all++; return n / all; }
module.exports = { seen, CLIP };
if (require.main === module) for (const o of [false, true]) { console.log((o ? 'opened' : 'as she is').padEnd(10) + HEADINGS.map((h) => h.padStart(5)).join('')); for (const id in CLIP) console.log(id.padEnd(10) + HEADINGS.map((h) => String(Math.round(seen(id, h, o) * 100)).padStart(5)).join('')); }
