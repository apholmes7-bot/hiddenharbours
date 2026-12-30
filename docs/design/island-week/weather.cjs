// Writes weather.md from the game's own sums. Run: node weather.cjs
'use strict';
const fs = require('fs'), path = require('path'), w = require('./week.cjs');
const pad = n => String(n).padStart(2, '0');
const two = (p, t) => { const r = w.windRead(p, t); return r.speed.toFixed(1) + (r.speed < 0.5 ? ' still' : ' ' + r.from); };
const runs = (day, test) => { // whole hours of a day that pass, joined up
  const out = []; let from = -1;
  for (let h = 0; h <= 24; h++) { const ok = h < 24 && test((day - 1) * 24 + h); if (ok && from < 0) from = h; if (!ok && from >= 0) { out.push(pad(from) + ':00 to ' + pad(h) + ':00'); from = -1; } }
  return out.length ? out.join(', ') : 'none';
};
const home = (p, day) => runs(day, t => w.peak(p, t) >= w.DORY_LIMIT);
const care = (p, day) => runs(day, t => w.peak(p, t) >= 6 && w.peak(p, t) < w.DORY_LIMIT);
const top = (p, day) => { let m = 0, at = 0; for (let h = 0; h < 24; h++) { const v = w.peak(p, (day - 1) * 24 + h); if (v > m) { m = v; at = h; } } return m.toFixed(1) + ' after ' + pad(at) + ':00'; };
const turns = day => w.TURNS.filter(t => Math.floor(t.hour / 24) === day - 1).map(t => (t.high ? 'high ' : 'low ') + w.clock(t.hour % 24) + ' (' + t.level.toFixed(2) + ')').join(', ');
const bare = day => { const out = []; let from = null; // clams can be dug where the sand is at 0 m or lower
  for (let m = 0; m <= 1440; m++) { const ok = m < 1440 && w.tide((day - 1) * 24 + m / 60) <= 0; if (ok && from === null) from = m; if (!ok && from !== null) { out.push(w.clock(from / 60) + ' to ' + (m === 1440 ? '24:00' : w.clock(m / 60))); from = null; } } return out.join(', '); };
const fog = day => runs(day, t => w.visibility(t + 0.5) < 0.65);

let o = `# The first week's weather, hour by hour

Worked out by \`weather.cjs\` from the game's own sums (wind, fog, tide), the clock, and the world number saved in the St Peters
scene (${w.SEED}). **Nothing on this page changes the game.** Run \`node weather.cjs\` again if any of those numbers change.

- Day 1 is a Monday. The player steps ashore at 07:30; the hours before that are given only so the sums are whole.
- One hour here is ${w.PER_HOUR} seconds of play. Tide is in metres above or below the middle; the higher the number, the less beach.
- **Wind today** is what the St Peters scene holds now: never more than ${w.TODAY.max} m/s. **Wind meant** is \`Wind_StPeters.asset\`: up to ${w.MEANT.max},
  with ${w.MEANT.system} set aside for passing weather. That file is not joined to the scene.
- Each wind is a two hour look around the half hour, the way Basil reads it, and is named by where it comes FROM.
- **Stay home** means some puff in that hour reaches ${w.DORY_LIMIT} m/s. Basil calls that too much for a dory, and the dory's own sheet stops at the sea that
  goes with it. **Take care** means a puff between 6 and ${w.DORY_LIMIT}.
- The sky is the same in both columns: the game's fog does not listen to the wind.

## The week at a glance

| Day | Tide turns (metres) | Sand bare enough for clams | Fog hours | Strongest puff, today | Strongest puff, meant |
|---|---|---|---|---|---|
`;
for (let d = 1; d <= 7; d++) o += `| ${d} ${w.DAYS[d - 1]} | ${turns(d)} | ${bare(d)} | ${fog(d)} | ${top(w.TODAY, d)} | ${top(w.MEANT, d)} |\n`;
o += `
## Hours a dory should stay home

| Day | Wind today: stay home | Wind today: take care | Wind meant: stay home | Wind meant: take care |
|---|---|---|---|---|
`;
for (let d = 1; d <= 7; d++) o += `| ${d} ${w.DAYS[d - 1]} | ${home(w.TODAY, d)} | ${care(w.TODAY, d)} | ${home(w.MEANT, d)} | ${care(w.MEANT, d)} |\n`;
const wet = [], inBoth = [w.TODAY, w.MEANT];
for (let h = 0; h < 168; h++) { const r = Math.max(...inBoth.map(p => w.rain(p, h + 0.5))); if (r > 0.001) wet.push([r, w.DAYS[Math.floor(h / 24)] + ' ' + pad(h % 24) + ':00', w.rain(w.TODAY, h + 0.5) > 0.001 ? 'either wind' : 'meant wind only']); }
const fast = []; for (let h = 0; h < 168; h++) fast.push(w.peak(w.MEANT, h));
const blowFrom = fast.findIndex((v, i) => i > 24 && v >= 8), blowTo = blowFrom + fast.slice(blowFrom).findIndex(v => v < 8);
o += `
## What the week says

1. **With today's wind there is no bad hour at all.** A player who asks Basil every morning hears seven fair answers.
2. **With the wind meant for the island there is one real blow, and it lands on Saturday night.** It passes 8 m/s in the hour after ${w.clock(blowFrom % 24)} on ${w.DAYS[Math.floor(blowFrom / 24)]},
   peaks at ${Math.max(...fast).toFixed(1)}, and is under 8 again from ${w.clock(blowTo % 24)} on ${w.DAYS[Math.floor(blowTo / 24)]}. The proposed supper is on while it gets up. Nobody has to arrange that; it is in the sums.
   There is also the tail of an older blow before sunrise on Monday, over before he lands.
3. **It is a dry week.** Rain needs short sight and a rough sea together, and here they hardly touch: ${wet.length} hours with any rain in them at all,
   the wettest ${wet.length ? Math.floor(Math.max(...wet.map(r => r[0])) * 100 + 0.5) : 0} parts in a hundred (${wet.map(r => r[1] + ', ' + r[2]).join('; ')}). The Saturday blow comes under a clear sky.
   No line on these pages speaks of rain.
4. **The tides take off all week.** Monday's low is the lowest and Sunday's the highest low, ${Math.abs(w.TURNS.find(t => !t.high).level).toFixed(2)} below against ${Math.abs(w.TURNS.filter(t => !t.high).pop().level).toFixed(2)}. The talk that plays on the flats
   today says the opposite ("further out than it was yesterday", "further still by the weekend, springs"): it is wrong every evening of the first week.
   A true one is offered in \`overheard.md\`.
5. **Low water walks from breakfast to dinner time**, about fifty minutes later each day, so the digging and the bare slip move across the morning by themselves.
6. **Fog has its own days:** Tuesday around noon, Wednesday early and again at supper time, Thursday late morning, Friday before breakfast, Saturday early.

If the meant wind is ever joined to the scene, note that one of the two sea readings looks at the scene's own numbers and not at the file:
\`EnvironmentService.SeaState01At\` reads the saved profile, \`WaveWindAt\` reads the file. Fix that in the same change or the sea will not match the wind.

`;
for (let d = 1; d <= 7; d++) {
  o += `## Day ${d}, ${w.DAYS[d - 1]}\n\nTide: ${turns(d)}.\n\n| Hour | Tide at half past | Sky | Wind today | Wind meant | Dory, today | Dory, meant |\n|---|---|---|---|---|---|---|\n`;
  for (let h = 0; h < 24; h++) {
    const t = (d - 1) * 24 + h, m = t + 0.5, word = p => { const v = w.peak(p, t); return v >= w.DORY_LIMIT ? '**stay home**' : v >= 6 ? 'take care' : 'fair'; };
    const lv = w.tide(m);
    o += `| ${pad(h)}:00 | ${(lv >= 0 ? '+' : '') + lv.toFixed(2)} ${w.tideWord(m)} | ${w.skyWord(w.MEANT, m)} | ${two(w.TODAY, m)} | ${two(w.MEANT, m)} | ${word(w.TODAY)} | ${word(w.MEANT)} |\n`;
  }
  o += '\n';
}
fs.writeFileSync(path.join(__dirname, 'weather.md'), o.trimEnd() + '\n');
console.log('weather.md written');