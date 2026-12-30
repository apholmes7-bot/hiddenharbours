'use strict';
/* people.cjs: figures of character rig 13 for the review sheets only; { e, n, s } as compose() takes them. A sitter is drawn just after the seat */
const L = require('../../character/rig13/tools/load.cjs'), C = L.C, DIR = { N: 0, E: 2, S: 4, W: 6 }, keys = L.PEOPLE.map(p => p.key);
const person = (k, clip, f) => { const r = C.render({ build: L.dress(typeof k === 'number' ? keys[k % keys.length] : k), clip, frame: 0, dir: DIR[f] }); return { w: r.W, h: r.H, px: C.pivot.x, py: C.pivot.y, rgba: new Uint8Array(r.rgba) }; };
const at = (k, e, n, f, sit) => ({ e, n: sit ? n - 0.02 : n, sort: sit ? n - 0.5 : n, s: person(k, sit ? 'sitIdle' : 'idle', f || 'S') });
module.exports = { at, keys };
