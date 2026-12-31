'use strict';
/* scene.cjs: review scenes only; the game lays its own ground and light. Ground from ground-10 (its floor, its light), maples from tree pass 7,
   people from rig 12, small yard things from st-peters-village-1. Buildings and pieces are this kit's pictures.
     compose({ w, h, at, things, hour, lights }) -> { w, h, rgba }   things: { im | tree | person | yard, x, y } in scene pixels at their foot
   Dusk: every day picture takes the hour's grade, then the night pictures are laid on top. The pool of a lamp and the spill of a window on the
   ground are stand-ins, in four flat steps, for what the game's lights do. */
const H = require('./host.cjs'), L10 = require('../../ground-10/lib/load10.js'); L10.kit(['groundRig10.js']); const S10 = require('../../ground-10/lib/scene10.js');
let ready = false; const prep = () => { if (ready) return; S10.props(); L10.rig('treeIsoRig7.js'); ready = true; };
const VD = () => require('../../st-peters-village-1/lib/draw.cjs'), rgb = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16));
const HOUR = { day: 12.5, dusk: 20.55 };
const GRADE = { day: null, dusk: { m: [0.55, 0.60, 0.72], a: [9, 12, 22] } };
const grade = (a, g) => { if (!g) return a; const o = Uint8Array.from(a); for (let i = 0; i < a.length; i += 4) if (a[i + 3]) for (let k = 0; k < 3; k++) o[i + k] = Math.min(255, Math.round(a[i + k] * g.m[k] + g.a[k])); return o; };
const trees = new Map();
function maple(q) { const k = JSON.stringify([q.key, q.variant, q.stage, q.habit]); if (!trees.has(k)) { const T = globalThis.TreeRig7, fr = T.frame(q.key || 'RedMaple', { variant: q.variant || 0, stage: q.stage || 'mature', habit: q.habit, state: 'summer' }), px = T.light(fr, globalThis.WeatherSky.at({ time: 14, cloud: 0.1, wind: 0.3 }), { state: 'summer' }); trees.set(k, { w: fr.w, h: fr.h, px: fr.pivot[0], py: fr.pivot[1], rgba: new Uint8Array(px) }); } return trees.get(k); }
function person(q) { const C = globalThis.CharacterIso12, r = C.render({ build: q.build, clip: q.clip || 'idle', frame: q.frame || 0, dir: q.dir == null ? 4 : q.dir }); return { w: r.W || C.W, h: r.H || C.H, px: C.pivot.x, py: C.pivot.y, rgba: new Uint8Array(r.rgba) }; }
const GINNY = () => Object.assign({}, globalThis.CharacterIso12.BUILDS.ginny, { garment: 'pinafore', outfit: 'rust', shirt: 'moss', hat: 'hood', hatCol: 'navy' });
function art(q) { return q.im || (q.tree ? maple(q.tree) : q.person ? person(q.person) : VD().piece(q.yard, q.o || {}, q.cell == null ? 4 : q.cell)); }
function compose(v) { prep(); const { w, h } = v, hour = v.hour || 'day', g = GRADE[hour], base = S10.render(S10.floor(w, h, v.at, { set: 10, season: 'summer' }), S10.sky('noon'), []), day = Uint8Array.from(base), night = new Uint8Array(w * h * 4), own = new Uint8Array(w * h), foot = new Int32Array(w * h).fill(-1);
  const put = (im, X, Yy, dark) => { const x0 = Math.round(X) - im.px, y0 = Math.round(Yy) - im.py; for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const a = x0 + x, b = y0 + y, s = (y * im.w + x) * 4, t = (b * w + a) * 4; if (a < 0 || b < 0 || a >= w || b >= h || im.rgba[s + 3] < 128) continue; for (let k = 0; k < 3; k++) day[t + k] = im.rgba[s + k]; foot[b * w + a] = dark ? -2 : Math.round(Yy); const n = im.night && im.night[s + 3]; for (let k = 0; k < 4; k++) night[t + k] = n ? im.night[s + k] : 0; } };
  for (const q of v.things) if (q.shade) { const [rx, ry] = q.shade; for (let y = -ry; y <= ry; y++) for (let x = -rx; x <= rx; x++) { const a = Math.round(q.x + x), b = Math.round(q.y + y), e = (x / rx) ** 2 + (y / ry) ** 2 + (Math.sin((q.x + x) / 17 + q.y) + Math.sin((q.y + y) / 8 + x / 23) + Math.sin(x / 9 - y / 5)) * 0.14; if (e > 1 || a < 0 || b < 0 || a >= w || b >= h || own[b * w + a] === 2) continue; own[b * w + a] = 2; for (let k = 0; k < 3; k++) day[(b * w + a) * 4 + k] *= 0.86; } } own.fill(0);
  for (const q of v.things.slice().sort((a, b) => (a.sort != null ? a.sort : a.y) - (b.sort != null ? b.sort : b.y))) put(art(q), q.x, q.y, q.dark);
  const out = grade(day, g); if (hour !== 'day') { const lights = v.lights || []; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4; let a = 0; for (const l of lights) { const f = foot[y * w + x]; if (f === -2) continue; const d = ((x - l.x) / l.rx) ** 2 + (((f < 0 ? y : f) - l.y) / l.ry) ** 2; if (d < 1) a = Math.max(a, Math.ceil((1 - Math.sqrt(d)) * 4) / 4 * l.k); } if (a) for (let k = 0; k < 3; k++) out[i + k] = Math.min(255, Math.round(out[i + k] + (day[i + k] * [1.12, 0.92, 0.62][k] - out[i + k]) * a)); if (night[i + 3]) for (let k = 0; k < 3; k++) out[i + k] = night[i + k]; } }
  for (let i = 3; i < out.length; i += 4) out[i] = 255; return { w, h, rgba: out }; }
module.exports = { compose, art, GINNY, prep, S10, rgb, HOUR };
