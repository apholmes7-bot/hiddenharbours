'use strict';
/* writes day/README.md, her day as one page. node day/page.cjs */
const fs = require('fs'), path = require('path'), { ferryAt, from, TABLE } = require('./ferryDay.cjs'), L = require('../src/lines.cjs'), clock = s => { const m = Math.round(s / 75 * 60); return `${String(Math.floor(m / 60) % 24).padStart(2, '0')}:${String(m % 60).padStart(2, '0')}`; }, D = 5, TM = TABLE.timesOf(TABLE.HOURS), LATE = TABLE.timesOf({ ...TABLE.HOURS, leaves_far_shore: 9.8 }), hr = h => clock(h * 75);
const st = []; let last = ''; for (let s = 0; s < 1800; s++) { const f = ferryAt(D, s, 0); if (f.phase !== last) { st.push([s, f]); last = f.phase; } }
const near = (x0, y0, x1, y1, f) => from(f, Math.max(x0, Math.min(x1, f.x)), Math.max(y0, Math.min(y1, f.y))), W = []; let least = 1e9; for (let s = 0; s < 1800; s += 12.5) { const f = ferryAt(D, s, 0); if (!f.here || !f.speed) continue; const a = from(f, -190, -219), b = near(-190, -219, 570, -219, f); least = Math.min(least, b.distance); if (Math.round(s / 12.5) % 2 === 0) W.push([s, f, a, b]); }
const T3 = v => { const t = 2 * 150 / v + (TABLE.LEN - 150) / v; return t; }, home = v => hr(TABLE.HOURS.leaves_far_shore + (TABLE.HOURS.far_leg_s * TABLE.V / v + TABLE.HOURS.strait_m / v + T3(v)) / 75);
const row = (s, f) => `| ${clock(s)} | ${s} | ${f.phase} | ${f.ship ? (f.ship === 'a' ? 'first' : 'second') : ''} | ${f.here ? `${f.x.toFixed(0)}, ${f.y.toFixed(0)}` : 'beyond the edge'} | ${f.speed ? f.speed.toFixed(1) : ''} | ${f.leading || ''} |`;
fs.writeFileSync(path.join(__dirname, 'README.md'), `# The ferry's day

\`ferryDay.cjs\` gives \`ferryAt(day, secondsOfDay, tide)\`: her place, heading, speed, leading end, ramps, span, lights, and every car and walker, worked out from those three numbers. Nothing is kept or saved. A game day is 1800 real seconds, an hour by the clock 75.

**Proposed speed: ${TABLE.V} m a real second, and one sailing each way a day.** One ship goes out at ${hr(TM.out.leaves)}; her sister crosses the east edge at ${hr(TM.in.edge)}, is berthed at ${hr(TM.in.berthed)} and sleeps here. The ${TABLE.LEN.toFixed(0)} m from berth to east edge take ${(TABLE.TOUT / 60).toFixed(1)} minutes at the screen, ${(TABLE.TOUT / 75).toFixed(1)} hours by the clock.

| Speed | Berth to edge, real minutes | By the clock | Her sister berthed here |
|---|---|---|---|
${[3.2, 4.5, 6, 8, 10].map(v => `| ${v} m/s${v === 3.2 ? ', the coastal packet’s most' : v === 6 ? ', proposed' : ''} | ${(T3(v) / 60).toFixed(1)} | ${(T3(v) / 75).toFixed(1)} h | ${home(v)} |`).join('\n')}

The last column has her leave the far shore at ${hr(TABLE.HOURS.leaves_far_shore)}, with ${TABLE.HOURS.strait_m} m of open strait between.

## The hours

**All of them come from one small table, \`hours.json\`.** Change a number there and \`ferryAt\` and this page follow. They are approved: away at 07:00, her sister in at 17:14. Worked out, never sailed.

| | Leaves her berth | Enters the strait | Leaves the strait | Berthed |
|---|---|---|---|---|
| The ship from here | ${hr(TM.out.leaves)} | ${hr(TM.out.edge)}, our east edge | ${hr(TM.out.leaves_strait)} | ${hr(TM.out.berthed)}, far shore |
| Her sister, from the far shore | ${hr(TM.in.leaves)} | ${hr(TM.in.enters_strait)} | ${hr(TM.in.edge)}, our east edge | ${hr(TM.in.berthed)}, here |

They pass at ${hr(TM.pass.at)}, ${(Math.round(TM.pass.outside_m / 10) * 10)} m outside our east edge, so nobody here sees them meet. Emptying a ship takes ${TABLE.seq.offFoot[1] - TABLE.seq.lines[0]} real seconds.

**The other choice:** with \`leaves_far_shore\` at 9.8 (${hr(LATE.in.leaves)}) she crosses our edge at ${hr(LATE.in.edge)} and is berthed at ${hr(LATE.in.berthed)}; they pass at ${hr(LATE.pass.at)}.

## Two ships

Two sisters, the first (\`island_ferry\`) and the second (\`island_ferry_2\`). One leaves each shore every morning and sleeps at the far berth. So the ship that came in yesterday leaves this morning, and later today the other comes in. \`ferryAt\` gives \`ship\` (\`a\` or \`b\`) and \`hull\`. On odd days the first ship goes out from here and the second comes in; on even days the other way about.

| Day | Leaves here in the morning | Comes in later |
|---|---|---|
| 1 | first | second |
| 2 | second | first |
| 3 | first | second |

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
- The far berth and the strait beyond the edge are only hours here, not places. In that time \`ferryAt\` says she is away.
- \`load\` follows the day of the week and the call: Saturdays full, else empty, half or full.
`);
