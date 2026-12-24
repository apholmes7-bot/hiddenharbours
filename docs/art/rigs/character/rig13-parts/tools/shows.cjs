#!/usr/bin/env node
/* People from parts: what a choice shows at game size. node tools/shows.cjs [field ...]   For every piece of a field: the pixels of a 1x figure that change against the first piece, seen from
   S, SE, E, NE and N (the smallest over the bodies it is tried on), and the word that earns: yes (3 pixels or more from the front or the near diagonal), some (1 or 2 there, or only from other sides), close (none). */
'use strict';
const L = require('./load.cjs'), { P, T } = L, DIRS = [4, 3, 2, 1, 0];
const BODIES = [{}, { sex: 'f', frame: 'full', head: 'heart', skin: 'umber', hairCol: 'black' }, { frame: 'broad', head: 'square', skin: 'porcelain', hairCol: 'blond', age: 'elder', weight: 1 }];
/* what else is worn when a field is judged, so its pieces can be seen */
const WITH = { brows: { hairFront: 'bun' }, hairSecond: { hairFront: 'bob', hairSides: 'bob', hairBack: 'long', hairCol: 'brown', hairCol2: 'blond' } };
const shot = (l) => DIRS.map((d) => P.render(l, { clip: 'idle', frame: 0, dir: d }).rgba.slice());
const diff = (a, b) => { let n = 0; for (let i = 0; i < a.length; i += 4) if (a[i] !== b[i] || a[i + 1] !== b[i + 1] || a[i + 2] !== b[i + 2] || a[i + 3] !== b[i + 3]) n++; return n; };
function shows(field, keys) { const table = field === 'details' ? T.DETAILS : T.FIELD_TABLE[field], all = Object.keys(table), first = field === 'details' ? null : all[0], out = {}, w = WITH[field] || {}, set = (b, k) => Object.assign({}, b, w, field === 'details' ? { details: k ? [k] : [] } : { [field]: k });
  const base = BODIES.map((b) => shot(set(b, first))); for (const k of keys || all) { if (k === first) continue; const n = DIRS.map(() => 1e9); BODIES.forEach((b, i) => shot(set(b, k)).forEach((im, j) => { n[j] = Math.min(n[j], diff(im, base[i][j])); })); out[k] = { px: n, word: Math.max(n[0], n[1]) >= 3 ? 'yes' : Math.max(...n) > 0 ? 'some' : 'close' }; } return out; }
module.exports = { shows, BODIES };
if (require.main === module) for (const f of process.argv.length > 2 ? process.argv.slice(2) : [...Object.keys(T.FIELD_TABLE), 'details']) { const r = shows(f), t = f === 'details' ? T.DETAILS : T.FIELD_TABLE[f]; console.log(f); for (const [k, v] of Object.entries(r)) console.log('  ' + k.padEnd(14) + (t[k].label || '').padEnd(24) + ' S,SE,E,NE,N ' + v.px.join(',').padEnd(20) + v.word + (t[k].size && t[k].size !== v.word ? '   (the row says ' + t[k].size + ')' : '')); }
