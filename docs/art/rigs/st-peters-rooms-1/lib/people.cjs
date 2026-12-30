'use strict';
/* people.cjs: the villagers of character rig 13, for the review sheets only: standing (idle) or sitting (sitIdle), as sprites like the furniture's */
const L = require('../../character/rig13/tools/load.cjs'), C = L.C, DIR = { N: 0, E: 2, S: 4, W: 6 };
function person(key, clip, f) { const r = C.render({ build: L.dress(key), clip, frame: 0, dir: DIR[f] }), a = new Uint8Array(r.rgba); return { w: r.W, h: r.H, px: C.pivot.x, py: C.pivot.y, rgba: a }; }
/* at(key, e, n, facing, sit): a sitter is drawn just after his chair */
const at = (key, e, n, f, sit) => ({ e, n: sit ? n - 0.02 : n, sort: sit ? n - 0.3 : n, s: person(key, sit ? 'sitIdle' : 'idle', f || 'S') });
module.exports = { at };
