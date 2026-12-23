'use strict';
/* The behaviour over 28 days, every 10 seconds, for every slot; then the same at one-second steps round every change of state. */
const T = require('../lib/terrain.cjs'), { load } = require('../lib/load.cjs');
module.exports = function run(o) {
  o = o || {}; const g = o.g || load(), B = g.SeaLifeBehaviour, A = B.TABLE, bad = [], stats = {}, say = (m) => { if (bad.length < 12) bad.push(m); }, seed = o.seed || 1902;
  const ask = (sp, pl, sl, t, season = o.season) => { const l = B.levelAt(t); return B.schedule(seed, sp, pl, sl, { totalSeconds: t, flowSeconds: t, hour: (t / 75) % 24, dayIndex: Math.floor(t / 1800), season: season == null ? 1 : season }, { level: l, rising: B.levelAt(t + 1) > l, cycle: B.cycleAt(t) }); };
  for (const pl in A.places) { if (A.places[pl].length > 3) say(`${pl}: more than three animals`);
    for (const s of A.places[pl]) { const Sp = A.species[s.species], ground = s.species === 'fish.lobster' ? T.ROCK : T.SOFT, id = `${pl}/${s.slot} ${s.species}`; if (T.height(...s.home) > s.homeGround + 0.011) say(`${id}: home ground is ${T.height(...s.home).toFixed(2)}`);
      const top = Math.max(Sp.speedMetresPerSecond, 0.01), n = { shown: 0, out: 0, moment: 0, all: 0, trips: 0 }; let was = null, wasOut = false;
      const one = (t, dt, prev) => { const p = ask(s.species, pl, s.slot, t), lev = B.levelAt(t) + (o.lower || 0);
        if (p.present) { const z = T.height(p.x, p.y), pt = T.paint(p.x, p.y), home = Math.hypot(p.x - s.home[0], p.y - s.home[1]) < 0.4; if (lev - z < A.water.leastMetres) say(`${id} at ${t}: ${(lev - z).toFixed(2)} m of water`); if (!ground.has(pt)) say(`${id} at ${t}: on ${pt}`); if (z > s.high + 0.011 && !home) say(`${id} at ${t}: ground ${z.toFixed(2)} above ${s.high}`); }
        if (prev && prev.present && p.present && Math.hypot(p.x - prev.x, p.y - prev.y) > top * dt * 1.02 + 1e-6) say(`${id} at ${t}: jumped ${Math.hypot(p.x - prev.x, p.y - prev.y).toFixed(2)} m`);
        if (prev && prev.present !== p.present) { const q = prev.present ? prev : p, hid = Sp.shelter === 'stone' ? q.underStone && q.y - s.home[1] > Sp.drawInMetres - top * dt - 0.02 : q.state === 'burrow' && q.frame >= 2; if (dt <= 0.2 && !hid) say(`${id} at ${t.toFixed(1)}: ${prev.present ? 'vanished' : 'appeared'} in the open (${q.state} ${q.frame})`); }
        return p; };
      for (let t = 0; t < 28 * 1800; t += 10) { const p = one(t, 10, was); n.all++; if (p.present) n.shown++; const away = p.present && Math.hypot(p.x - s.home[0], p.y - s.home[1]) > 0.5; if (away) { n.out++; if (!wasOut) n.trips++; if (Sp.kind === 'lobster') { const h = (t / 75) % 24; if (h > 5.5 && h < 21.3) say(`${id} at ${t}: a lobster out by day`); } } wasOut = away; if (p.moment) n.moment++;
        if (was && (was.present !== p.present)) { let q = ask(s.species, pl, s.slot, t - 10); for (let u = t - 10 + 0.16; u <= t; u += 0.16) q = one(u, 0.16, q); }
        was = p; }
      stats[id] = `seen ${(100 * n.shown / n.all).toFixed(0)} %, out ${(100 * n.out / n.all).toFixed(0)} %, ${(n.trips / 28).toFixed(1)} trips a day, ${n.moment} display samples`; } }
  return { bad, stats };
};
if (require.main === module) { const r = module.exports({ seed: +process.argv[2] || 1902, season: process.argv[3] == null ? 1 : +process.argv[3] }); console.log(r.stats, r.bad); }
