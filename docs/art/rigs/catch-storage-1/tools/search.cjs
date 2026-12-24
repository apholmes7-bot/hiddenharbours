'use strict';
/* Finds the seed that lays a look best in a container, facing by facing; the winners are kept in Art/catchSeeds.js, which the bake reads.
     node tools/search.cjs <container> [look,look] [tries]      prints the table's rows; --write puts them in the file */
const fs = require('fs'), path = require('path'), { load } = require('../lib/load.cjs');
function score(g, c, look, seed, d) {
  const C = g.CatchFill; let total = 0, worst = 9, miss = 0; const small = !!g.CatchLooks.LOOSE[look];
  { const laid = C.settle(c, look, d, seed), ok = C.allowed(c, d); let mouth = 0; for (const k of ok) if (k === 1) mouth++;
    if (!small) { miss += laid.notes.length; if (laid.notes.length > 3) return { total: -1e9, worst: 0, miss }; }
    let last = 0; c.steps.forEach((s, k) => { const r = C.compose(c, laid, s, d); let inn = 0, all = 0; const seen = new Map(); for (let i = 0; i < r.own.length; i++) if (r.own[i] >= 0) { all++; if (ok[i] === 1) inn++; seen.set(r.own[i], (seen.get(r.own[i]) || 0) + 1); }
      if (last) { const gr = all / last; worst = Math.min(worst, gr); if (gr < 1.22) total -= 12 + 60 * (1.22 - gr); } last = all;
      total -= Math.abs(inn / mouth - (c.airy && look === 'clam' ? [0.3, 0.5, 0.72, 0.8] : c.target || [0.4, 0.66, 0.92, 0.97])[k]) * 4;
      let over = 0, claws = 0; for (let i = 0; i < r.own.length; i++) if (r.own[i] >= 0 && ok[i] === 2) { over++; const a = laid[r.own[i]], q = (Math.floor(i / c.W) - a.Y) * a.pic.im.w + i % c.W - a.X; if (g.CatchFill.CRUST[a.k] && r.view.part[i] !== 'x' && a.pic.claw && a.pic.claw(q)) claws++; }
      total += Math.min(claws, 8) * 0.25; if (k === (c.brim == null ? c.steps.length - 1 : c.brim)) total += Math.min(over, 24) * 0.25;
      if (look === 'shell' && k) { let m = 0; for (const [id, n] of seen) if (laid[id].k === 'mussel') m += n; total -= Math.abs(m / all - 0.36) * 14; }
      if (!small) { let clear = 0; for (const [id, n] of seen) if (laid[id].step === k) clear = Math.max(clear, n / laid[id].pic.im.n); total += clear * 1.5; } }); }
  { const laid = C.settle(c, look, d, seed), main = { crust: 'lobster', fish: 'cod', shell: 'clam' }[look]; let few = 0; c.steps.forEach((s, k) => { const r = C.compose(c, laid, s, d), W = c.W; let one = 0, all = 0, mine = 0;
    for (let i = 0; i < r.own.length; i++) if (r.own[i] >= 0) { all++; if (!laid[r.own[i]].step) one++; if (laid[r.own[i]].k === main) mine++; }
    if (!k) few = one; else total -= Math.max(0, (k === 1 ? 0.62 : 0.4) - one / few) * 60; if (main && mine < all * 0.55) total -= 8 + (0.55 - mine / all) * 60; if (main && k && mine > all * 0.88) total -= (mine / all - 0.88) * 80;
    // the fork of every standing tail: whole, and clear of its neighbours
    laid.forEach((a, n) => { if (!a.pic.stand || a.step > k || a.k !== 'cod') return; let see = 0, of = 0, near = 0; for (let y = 0; y < 4; y++) for (let x = 0; x < a.pic.im.w; x++) { if (!a.pic.im.rgba[(y * a.pic.im.w + x) * 4 + 3]) continue; of++; const i = (a.Y + y) * W + a.X + x; if (r.own[i] === n) { see++; for (const j of [i - 1, i + 1, i - W, i + W]) if (r.own[j] >= 0 && r.own[j] !== n) near++; } } total += 4 * see / of - near * 0.35; }); }); }
  return { total: total - miss * 6, worst, miss };
}
function best(cid, look, tries) { const { g } = load(), c = g.CatchContainers[cid]; const out = { seed: [], total: 0, worst: 9, miss: 0 }; for (let d = 0; d < 8; d++) { let b = null; for (let s = 1; s <= tries; s++) { const r = score(g, c, look, s, d); if (!b || r.total > b.total) b = Object.assign({ seed: s }, r); } out.seed.push(b.seed); out.total += b.total; out.worst = Math.min(out.worst, b.worst); out.miss += b.miss; } return out; }
module.exports = { score, best };
if (require.main === module) { const { g } = load(), a = process.argv.slice(2).filter((x) => x !== '--write'), c = a[0], looks = a[1] && a[1] !== 'all' ? a[1].split(',') : g.CatchContainers[c].looks || g.CatchLooks.LOOKS, tries = +(a[2] || 200);
  const f = path.join(__dirname, '../Art/catchSeeds.js');
  const cp = require('child_process');
  if (looks.length > 1) { const todo = looks.slice(), res = {}; let live = 0; const go = () => { if (!todo.length) { if (!live && process.argv.includes('--write')) { const T = JSON.parse(JSON.stringify(g.CatchSeeds || {})); T[c] = Object.assign(T[c] || {}, res); fs.writeFileSync(f, head(T)); } return; } const l = todo.shift(); live++; cp.execFile(process.execPath, [__filename, c, l, String(tries)], (e, so, se) => { if (e) throw new Error(se); process.stdout.write(so); res[l] = JSON.parse(so.split(' ')[2]); live--; go(); }); }; for (let i = 0; i < 4; i++) go(); }
  else { const b = best(c, looks[0], tries); console.log(c, looks[0], JSON.stringify(b.seed), 'score', b.total.toFixed(1), 'least growth', b.worst.toFixed(2), 'left out', b.miss); }
}
function head(T) { return '/* CATCH SEEDS: which seed lays each look best in each container, facing by facing.  Written by tools/search.cjs.  Exposes globalThis.CatchSeeds. */\n(function (root) { root.CatchSeeds = {\n' + Object.keys(T).map((c) => '  ' + c + ': ' + JSON.stringify(T[c]).replace(/"/g, '').replace(/:/g, ': ').replace(/\],/g, '],\n    ')).join(',\n') + '\n}; })(typeof globalThis !== \'undefined\' ? globalThis : this);\n'; }
