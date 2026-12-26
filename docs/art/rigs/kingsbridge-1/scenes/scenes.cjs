'use strict';
/* node scenes/scenes.cjs [1 2 ...]    the ten key scenes and two more, each one the game's own window of 25 x 14 m, whole pixels. The boxes are the plan's (ground/places.cjs, scenes); the hour of each stands here.
   scenes/seen.json says how much of every figure is to be seen, so that nobody stands behind a wall by mistake */
const fs = require('fs'), path = require('path'), P = require('../ground/places.cjs'), St = require('../lib/stage.cjs'), png = require('../lib/png.cjs');
const DAY = { t: 10.4, hour: 'day', season: 'summer', wx: 'day', day: 'work' }, N = (o) => Object.assign({}, DAY, o);
const NOW = { 1: N({ season: 'autumn' }), 2: N({ t: 11.3 }), 3: N({ t: 22.6, hour: 'night' }), 4: N({ t: 20.6, hour: 'dusk' }), 5: N({ season: 'spring', part: 'logs' }), 6: N({ day: 'market' }), 7: N({}), 8: N({ hour: 'winter', season: 'winter' }), 9: N({ t: 6.4, hour: 'dawn', season: 'autumn', part: 'rush' }), 10: N({ t: 12.02 }), 11: N({ t: 12.1, day: 'train' }), 12: N({ t: 20.6, hour: 'dusk' }) };
const nameOf = (q) => `${String(q.n).padStart(2, '0')}-${q.id.replace(/^.*kbr_/, '')}.png`;
function draw(n) { const q = P.scenes.find(s => s.n === n), s = St.open(q.box, NOW[n].hour, { season: NOW[n].season }); require('./world.cjs').fill(s, NOW[n]); return s.finish(); }
module.exports = { NOW, nameOf, draw };
if (require.main === module) { const cp = require('child_process'), seenFile = path.join(__dirname, 'seen.json'), a = process.argv.slice(2);
  if (a[0] === '--one') { const n = +a[1], r = draw(n), q = P.scenes.find(s => s.n === n); St.save(path.join(__dirname, nameOf(q)), r); process.stdout.write(JSON.stringify([n, r.seen])); }
  else { const l = a.length ? a.map(Number) : P.scenes.map(q => q.n), seen = fs.existsSync(seenFile) ? JSON.parse(fs.readFileSync(seenFile)) : {}, go = async () => { while (l.length) { const n = l.shift(); await new Promise((ok, no) => cp.execFile(process.execPath, [__filename, '--one', String(n)], { maxBuffer: 1 << 24 }, (e, o, er) => { if (e) return no(e); const [k, v] = JSON.parse(o.slice(o.lastIndexOf('[' + n + ',{'))); seen[k] = v; console.log('scene', k, Object.keys(v).length, 'people'); ok(); })); } };
    Promise.all([go(), go(), go()]).then(() => fs.writeFileSync(seenFile, '{\n' + Object.keys(seen).sort((x, y) => x - y).map(k => ` "${k}": ${JSON.stringify(seen[k])}`).join(',\n') + '\n}\n'), (e) => { console.error(e); process.exit(1); }); } }
