'use strict';
/* writes day/README.md, her day as one page. node day/page.cjs */
const fs = require('fs'), path = require('path'), { ferryAt, from, TABLE } = require('./ferryDay.cjs'), L = require('../src/lines.cjs'), clock = s => { const m = Math.round(s / 75 * 60); return `${String(Math.floor(m / 60) % 24).padStart(2, '0')}:${String(m % 60).padStart(2, '0')}`; }, D = 5;
const st = []; let last = ''; for (let s = 0; s < 1800; s++) { const f = ferryAt(D, s, 0); if (f.phase !== last) { st.push([s, f]); last = f.phase; } }
const near = (x0, y0, x1, y1, f) => from(f, Math.max(x0, Math.min(x1, f.x)), Math.max(y0, Math.min(y1, f.y))), W = []; let least = 1e9; for (let s = 0; s < 1800; s += 12.5) { const f = ferryAt(D, s, 0); if (!f.here || !f.speed) continue; const a = from(f, -190, -219), b = near(-190, -219, 570, -219, f); least = Math.min(least, b.distance); if (Math.round(s / 12.5) % 2 === 0) W.push([s, f, a, b]); }
const T3 = v => { const t = 2 * 150 / v + (TABLE.LEN - 150) / v; return t; }, trips = v => { const cross = 2 * 500 / v, port = 246; return Math.floor((22 - 6) * 75 / (2 * T3(v) + cross + port * 2)); };
const row = (s, f) => `| ${clock(s)} | ${s} | ${f.phase} | ${f.ship ? (f.ship === 'a' ? 'first' : 'second') : ''} | ${f.here ? `${f.x.toFixed(0)}, ${f.y.toFixed(0)}` : 'beyond the edge'} | ${f.speed ? f.speed.toFixed(1) : ''} | ${f.leading || ''} |`;
fs.writeFileSync(path.join(__dirname, 'README.md'), `# The ferry's day

\`ferryDay.cjs\` gives \`ferryAt(day, secondsOfDay, tide)\`: her place, heading, speed, leading end, ramps, span, lights, and every car and walker, worked out from those three numbers. Nothing is kept or saved. A game day is 1800 real seconds, an hour by the clock 75.

**Proposed speed: ${TABLE.V} m a real second, and one sailing each way a day.** One ship goes out at seven in the morning; her sister comes in at eight in the evening and sleeps here. The ${TABLE.LEN.toFixed(0)} m from berth to east edge take ${(TABLE.TOUT / 60).toFixed(1)} minutes at the screen, ${(TABLE.TOUT / 75).toFixed(1)} hours by the clock.

| Speed | Berth to edge, real minutes | By the clock | Round trips in a day, 6 to 22 |
|---|---|---|---|
${[3.2, 4.5, 6, 8, 10].map(v => `| ${v} m/s${v === 3.2 ? ', the coastal packet’s most' : v === 6 ? ', proposed' : ''} | ${(T3(v) / 60).toFixed(1)} | ${(T3(v) / 75).toFixed(1)} h | ${trips(v)} |`).join('\n')}

The last column takes 1,000 m of strait beyond the edge there and back, and as long a call at each port as here (${TABLE.seq.leave[0] - TABLE.seq.arrive[1]} s).

## Two ships

Two sisters, the first (\`island_ferry\`) and the second (\`island_ferry_2\`). One leaves each shore every morning and sleeps at the far berth. So the ship that came in last evening leaves this morning, and tonight the other comes in. \`ferryAt\` gives \`ship\` (\`a\` or \`b\`) and \`hull\`. On odd days the first ship goes out from here and the second comes in; on even days the other way about.

| Day | Leaves here in the morning | Comes in in the evening |
|---|---|---|
| 1 | first | second |
| 2 | second | first |
| 3 | first | second |

The clock times below are the old ones: they wait for the checked length of the strait. The table of speeds above was worked out for one ship going there and back in a day.

## Step by step (day ${D}, the Saturday boat)

| Clock | Second | What | Ship | Where she is | m/s | Leading end |
|---|---|---|---|---|---|---|
${st.map(([s, f]) => row(s, f)).join('\n')}

Cars come off in a file, each a length and 3.5 m after the one before; then the walkers. In the morning walkers board first, then the lanes in order. Coming in she keeps y -88 on the straight, going out y -112: 12 m to starboard of the middle, so a 108 m ship can pass her port side to port side.

## Seen from the neighbours

From St Peters' corner (-190, -219) and from the nearest point of the East Water's north edge. She passes that edge ${least.toFixed(0)} m off. Bearings: 0 north, 90 east.

| Clock | What | From the corner: metres, bearing | From the East Water: metres, bearing |
|---|---|---|---|
${W.map(([s, f, a, b]) => `| ${clock(s)} | ${f.phase} | ${a.distance.toFixed(0)}, ${a.bearing.toFixed(0)} | ${b.distance.toFixed(0)}, ${b.bearing.toFixed(0)} |`).join('\n')}

## Things to know

- **At the berth she is drawn 2.6 m lower on the map than she lies** (\`picture_dy\`). The quay's ground at +3.4 is drawn flat, so all that floats beside it must sit lower in the picture. It eases in over her last 61 m.
- The far berth and the strait beyond the edge are not worked out here. She is simply away.
- \`load\` follows the day of the week and the call: Saturdays full, else empty, half or full.
`);
