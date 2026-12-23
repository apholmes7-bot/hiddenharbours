/* The checks that the rig is left alone and that a cut taken apart goes back together. */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm');
const strip = (f) => JSON.stringify([f.v.map((p) => p.map((x) => +x.toFixed(6))), f.mat, f.b, f.part, f.group]);
/* rig 13 by itself in a room of its own: as its files stand, or, with `change`, the hooked text changed by hand */
function alone(L, change) { const box = { console, Math, Object, Array, Map, Set, Float32Array, Float64Array, Uint8Array, Uint16Array, Int8Array, Int16Array, Int32Array, Uint8ClampedArray, JSON, Number, String, Error, RegExp, isFinite, parseInt, parseFloat, Infinity, NaN }; box.globalThis = box; vm.createContext(box);
  L.ORDER.forEach((n, i) => { const f = path.join(L.R13, 'Art', n); if (!fs.existsSync(f)) return; let t = L.read(f); if (!i && change) { const w = change(globalThis.CharacterPartsWiden.widen(t)); if (w === globalThis.CharacterPartsWiden.widen(t)) throw new Error('the spoiled hook was not found'); t = w; } vm.runInContext(t, box, { filename: f }); }); return box.CharacterIso13; }
module.exports = [
  { id: 'rig asleep', run(L) { const R = alone(L), bad = []; let n = 0;
      for (const k of L.C.CAST) { if (JSON.stringify(R.buildOf(k).mesh) !== JSON.stringify(L.C.buildOf(k).mesh) || JSON.stringify(R.buildOf(k).mats) !== JSON.stringify(L.C.buildOf(k).mats)) { bad.push(k); continue; }
        for (const [clip, frame, dir] of [['idle', 0, 4], ['walk', 2, 3], ['run', 5, 6], ['haul', 2, 1], ['sitIdle', 0, 5]]) { n++; const o = { build: k, clip, frame, dir }, a = R.render(o).rgba, b = L.C.render(o).rgba; if (a.length !== b.length || a.some((x, i) => x !== b[i])) bad.push(k + ' ' + clip + ' ' + dir); } }
      return { ok: !bad.length, says: bad.length ? 'the hooks changed ' + bad.join(', ') : L.C.CAST.length + ' of the rig\'s own people, every face and tone as without the hooks, and ' + n + ' pictures of them the same to the pixel' }; },
    broken: [{ name: 'a nose hook that works on everyone', spoil(L) { L.C = alone(L, (t) => t.replace('NZ=b.parts ? PH.nose(b) : null', 'NZ={ low: 1.226, high: 1.284, wide: 1.2, bridge: 1, tip: 1.236, out: 0.040 }')); } }] },
  { id: 'cuts whole', run(L) { const { C, P, T } = L, H = T.HAIR_FRONT, S = T.HAIR_SIDES, B = T.HAIR_BACK, bad = []; let n = 0;
      for (const cut of C.OPTIONS.hairStyle) for (const hat of ['none', 'ballcap', 'hood', 'kerchief']) { H._t = { cut, bare: /bald|thin|receding/.test(cut), temple: cut === 'receding' ? 0.05 : 0, scalp: /buzz|fade/.test(cut) ? 'buzz' : 'hair' }; S._t = { cut, withHood: true }; B._t = { cut, withHood: true }; P.clear();
        const a = P.make({ hairFront: '_t', hairSides: '_t', hairBack: '_t', hat }).mesh.faces.filter((f) => f.part === 'hair').map(strip), b = C.buildOf(Object.assign(C.normBuild('fisher'), { preset: null, hairStyle: cut, hat, garment: 'tee', beard: 'none', head: 'round' })).mesh.faces.filter((f) => f.part === 'hair').map(strip), A = new Set(a), Q = new Set(b); n += b.length; if (a.length !== b.length || b.some((x) => !A.has(x)) || a.some((x) => !Q.has(x))) bad.push(cut + '/' + hat); }
      delete H._t; delete S._t; delete B._t; P.clear(); return { ok: !bad.length, says: bad.length ? 'not the same: ' + bad.join(' ') : 'the rig\'s 18 cuts, taken into three pieces and put together again, bare and under 3 hats: ' + n + ' faces, the same' }; },
    broken: [{ name: 'a lock that falls between two pieces', spoil(L) { const z = L.T.HAIR_ZONE.mop; L.T.HAIR_ZONE.mop = (a, y, c, b) => c > 1.5 ? 'nowhere' : z(a, y, c, b); } }] } ];
