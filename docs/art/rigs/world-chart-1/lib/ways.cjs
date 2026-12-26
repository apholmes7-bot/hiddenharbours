'use strict';
/* ways.cjs: the arithmetic of a way: its length, its minutes for every boat, where each beat falls, the least water on it at low tide. */
const F = require('./frame.cjs'), { MARKS, WAYS } = require('../marks.cjs'), { BOATS, TIDE } = require('../world.cjs');
const SEEN = 80, HEARD = 460;                      // metres off the line: half the tanker's own view; a horn, a bell
function way(w) { const m = F.long(w.pts), beats = w.beats.map(b => { if (typeof b[0] === 'number') return { d: b[0], how: b[1], text: b[2], off: 0, at: F.along(w.pts, b[0]) }; const k = MARKS[b[0]]; if (!k) throw new Error('no mark ' + b[0]); const q = F.project(w.pts, [k[1], k[2]]); return { d: q.at, how: b[1], text: b[2] || k[3], off: q.off, at: [k[1], k[2]], mark: b[0] }; });
  return { id: w.id, name: w.name, from: w.from, to: w.to, pts: w.pts, m, beats, minutes: Object.fromEntries(BOATS.map(b => [b.id, F.minutes(m, b.v)])) }; }
/** least water along a way at low tide, and where */
function least(w, world) { let best = { depth: 1e9 }; for (let d = 0; d <= w.m; d += 6) { const [x, y] = F.along(w.pts, d), depth = TIDE.low - world(x, y); if (depth < best.depth) best = { depth, at: [Math.round(x), Math.round(y)] }; } return best; }
module.exports = { way, all: () => WAYS.map(way), least, SEEN, HEARD };
