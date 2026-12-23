/* The checks that the tables for the game are those of the pieces, and that an id once given stays. */
'use strict';
const fs = require('fs'), path = require('path'), W = require('./table.cjs'), read = (L, n) => fs.readFileSync(path.join(L.KIT, 'data', n), 'utf8');
module.exports = [
  { id: 'ids for good', run(L) { const ids = JSON.parse(read(L, 'ids.json')).ids, now = W.tables(L).parts.map((p) => p.id).concat(Object.keys(L.P.STARTERS)), S = new Set(now), I = new Set(ids), bad = []; for (const i of ids) if (!S.has(i)) bad.push(i + ' is gone'); for (const i of now) if (!I.has(i)) bad.push(i + ' is not on the list'); if (S.size !== now.length || I.size !== ids.length) bad.push('an id is given twice'); for (const i of now) if (!/^(part\.[a-z_]+|look)\.[a-z0-9_]+$/.test(i)) bad.push(i + ' is not a plain id'); for (const p of W.tables(L).parts) if (!p.label || p.label.length > 26) bad.push(p.id + ' has no short label');
      return { ok: !bad.length, says: bad.length ? bad.slice(0, 8).join('; ') : now.length + ' ids, all on the list, none lost and none twice; every piece has a short label' }; },
    broken: [{ name: 'a hat taken away', spoil(L) { delete L.T.HATS.felt; } }, { name: 'a starter given a new id', spoil(L) { L.P.STARTERS['look.new'] = L.P.STARTERS['look.parka']; } }] },
  { id: 'tables current', run(L) { const f = W.files(L), bad = Object.keys(f).filter((n) => f[n] !== read(L, n)); return { ok: !bad.length, says: bad.length ? bad.join(', ') + ' not what the pieces say: run tools/table.cjs' : Object.keys(f).join(', ') + ' are what the pieces say' }; },
    broken: [{ name: 'a label changed and the table left', spoil(L) { L.T.TOPS.tee.label = 'Undershirt'; } }] },
  { id: 'labels plain', run(L) { const t = W.tables(L).parts, bad = [], by = {}; for (const p of t) { const k = p.field + ' ' + p.label; if (by[k]) bad.push(by[k] + ' and ' + p.key + ' are both ' + p.label); by[k] = p.key; for (const n of L.C.CAST) if (p.label.toLowerCase().split(/\W+/).includes(n) && !/^(hand|fisher|painter|diver|captain)$/.test(n)) bad.push(p.id + ' carries a name of the cast'); }
      return { ok: !bad.length, says: bad.length ? bad.slice(0, 8).join('; ') : t.length + ' labels, none twice in one list, none a name of the cast' }; },
    broken: [{ name: 'two coats called the same', spoil(L) { L.T.OUTERS.fleece.label = L.T.OUTERS.parka.label; } }] } ];
