'use strict';
/* trees.cjs: any tree of rig 7 or land plant of rig 6 as our cell, for a named season (spring summer autumn winter), with normal and height.
     tree('RedSpruce', { habit: 'mature', variant: 0, season: 'winter', size: 1, u: .3, snow: .75, map: true })
     tree('RedSpruce', { variant: 2, beard: 5 })                                     old man's beard in the dead twigs, 5 is the seed (only on a few trees by the cove)
     tree('BrokenTrunk', { habit: 'dead', variant: 0..4, kit: burnt() })             struck and burnt long ago: 5.3 3.9 2.8 6.4 2.0 m
     plant('Fireweed.drift', { variant: 0, season: 'summer', stage: 'mature' })
   The cell is cut to its own picture, so the pivot differs from season to season: always place by px,py, or pad with same() below. tree() and plant() keep what they drew. */
const fs = require('fs'), path = require('path'), vm = require('vm'), RIGS = path.join(__dirname, '..', '..');
const load = (files) => { const c = vm.createContext({ console }); for (const f of files) vm.runInContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), c, { filename: f }); return c; };
const K = load(['weatherSky.js', 'treeIsoRig7.js', 'plants-land-6/landPlantRig6.js']), T = K.TreeRig7, L = K.LandPlantRig6, WS = K.WeatherSky;
const DAYSKY = WS.at({ time: 14, cloud: .1, wind: .3 }), SNOWSKY = WS.at({ time: 13, cloud: .25, wind: .3 });       // the two skies East Point draws with
const DAYOF = { spring: 19, summer: 45, autumn: 70, winter: 100 }, CE = T.CE, SE = T.SE, SEASONS = ['spring', 'summer', 'autumn', 'winter'], KEEP = new Map();
const rng = a => () => { a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
const hard = p => { const o = new Uint8ClampedArray(p); for (let i = 3; i < o.length; i += 4) { if (o[i] < 128) o[i - 3] = o[i - 2] = o[i - 1] = o[i] = 0; else o[i] = 255; } return o; };
/* the state a species is in on that day; bare trees and evergreens answer for themselves */
const stateOf = (key, season, u) => T.seasonAt(key, DAYOF[season], u == null ? .5 : u);
const cut = (src, W, box) => { const w = box[2] - box[0] + 1, h = box[3] - box[1] + 1, o = new Uint8ClampedArray(w * h * 4); for (let y = 0; y < h; y++) o.set(src.subarray(((y + box[1]) * W + box[0]) * 4, ((y + box[1]) * W + box[0] + w) * 4), y * w * 4); return o; };

/* BURNT TRUNKS: the kit loaded a second time in its own sandbox, where the broken trunk's row gets a charcoal ramp, more moss and five drawings BEFORE the first call. The kit file is not touched and the silver ones stay silver */
let BT = null; function burnt() { if (BT) return BT; BT = load(['weatherSky.js', 'treeIsoRig7.js']).TreeRig7; const b = BT.byKey.BrokenTrunk;
  b.ramps.bare = { folA: ['t0', 'kelp', 'cb2', 'cb3'], folB: ['t0', 'tar', 'bk2', 'pg1'], bark: ['t0', 'tar', 'stormG', 'pg1'], twig: ['t0', 'tar', 'tar', 'bk2'] };
  b.grow.dead.moss = .34; b.grow.dead.v = [{ broken: .42, lean: .03, bare: .4 }, { broken: .30, lean: -.05, bare: .6 }, { broken: .20, lean: .08, bare: 1 }, { broken: .52, lean: .02, bare: .55 }, { broken: .13, lean: -.02, bare: 1 }]; return BT; }

/* THE OLD SPRUCE at the end of the wood road: the red spruce's row grown older in a sandbox of its own: a bole twice as thick, the crown lifted off the ground, wide, uneven, dead limbs below it; variant 2 is the one that stands there, its top forked long ago */
let OS = null; function oldSpruce() { if (OS) return OS; OS = load(['weatherSky.js', 'treeIsoRig7.js']).TreeRig7; const g = OS.byKey.RedSpruce.grow.mature; Object.assign(g, { d: 1.95, w: 1.42, gap: 6.6, uneven: .5, hole: .12, droop: .5, maxPad: 17, pad: .38, low: .74, taper: .62, roots: { n: 8, reach: 1.25, rise: 1.25, big: true } }); g.v = [{ h: 1.13, skirt: .38, dead: 20, w: 1.1 }, { h: 1.13, skirt: .33, dead: 18, w: 1.2 }, { h: 1.12, skirt: .37, dead: 24, w: 1.28, fork: .7 }]; return OS; }

/* OLD MAN'S BEARD: hanks under dead twigs only, 2 px and wider, laid over the frame's day picture. `snowy` greys it for winter */
function beard(fr, day, n, o = {}) { const { w, h } = fr, C = o.snowy ? [[104, 118, 104], [134, 148, 130], [170, 182, 164]] : [[113, 129, 104], [139, 154, 126], [168, 180, 148]], R = rng((o.seed || 1) * 977), on = (x, y) => x >= 0 && y >= 0 && x < w && y < h && fr.part[y * w + x] >= 0, leaf = (x, y) => on(x, y) && fr.parts[fr.part[y * w + x]].kind === 'clump', out = new Uint8ClampedArray(day);
  for (let y = 2; y < h - 6; y++) for (let x = 2; x < w - 3; x += 2) { if (!on(x, y) || !on(x + 1, y) || leaf(x, y) || leaf(x + 1, y) || on(x, y + 1) || on(x + 1, y + 1) || Math.abs(x - fr.pivot[0]) < 6) continue; if (R() > (o.share || .42)) continue; const len = 4 + Math.floor(R() * 8), W = R() < .4 ? 3 : 2;
    for (let q = 1; q <= len; q++) for (let u = 0; u < (q > len * .7 ? 2 : W); u++) { const X = x + u, Y = y + q; if (X >= w || Y >= fr.pivot[1] - 6 || leaf(X, Y)) continue; const i = (Y * w + X) * 4, c = C[q === 1 ? 0 : u === W - 1 && W > 2 ? 0 : q < len * .6 ? 2 : 1]; out[i] = c[0]; out[i + 1] = c[1]; out[i + 2] = c[2]; out[i + 3] = 255; } } return out; }

function tree(key, o = {}) { const kit = o.kit || T, season = o.season || 'summer', sp = kit.byKey[key], habit = o.habit || sp.habits[0], u = o.u == null ? .5 : o.u, id = [kit === T ? 't' : kit === BT ? 'tb' : 'to', key, habit, o.variant || 0, season, o.state || '', o.size || 1, u, o.snow == null ? '' : o.snow, o.beard || '', o.share || ''].join(':'); if (!o.keep && KEEP.has(id)) return KEEP.get(id);
  const dead = habit === 'dead', s = dead ? { state: 'bare', turn: 1 } : o.state ? { state: o.state, shape: T.STATES[o.state].shape, turn: 1 } : stateOf(key, season, u), win = season === 'winter', snow = o.snow == null ? (win ? .75 : 0) : o.snow;
  const fr = kit.frame(key, { habit, variant: o.variant || 0, state: s.state, shape: s.shape, size: o.size }), W = fr.w, H = fr.h;
  let lit = hard(kit.light(fr, win ? SNOWSKY : DAYSKY, { state: s.state, from: s.from, to: s.to, turn: s.turn, u, snow })); if (o.beard) lit = beard(fr, lit, 0, { seed: o.beard, share: o.share, snowy: win });
  let x0 = W, y0 = H, x1 = -1, y1 = -1; for (let i = 0; i < W * H; i++) if (lit[i * 4 + 3]) { const x = i % W, y = (i / W) | 0; x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
  const box = [x0, y0, x1, y1], c = { name: ['t', key, habit, o.variant || 0, season].join(':'), w: x1 - x0 + 1, h: y1 - y0 + 1, px: fr.pivot[0] - x0, py: fr.pivot[1] - y0, day: cut(lit, W, box), lamps: [], state: s.state };
  c.metres = [+(c.w / 32).toFixed(1), +(c.w / 32 * .85).toFixed(1), +(c.py / 24.51).toFixed(1)];
  if (o.map !== false) { const n = kit.channel(fr, 'normal'), hm = new Uint8ClampedArray(W * H * 4); let last = 0;
    for (let i = 0; i < W * H; i++) { if (fr.part[i] < 0) { if (!lit[i * 4 + 3]) { n[i * 4] = n[i * 4 + 1] = 128; n[i * 4 + 2] = 255; n[i * 4 + 3] = 0; continue; } /* a hank of beard that hangs clear: flat to the camera, as high as the row says */ n[i * 4] = 128; n[i * 4 + 1] = 150; n[i * 4 + 2] = 252; n[i * 4 + 3] = 255; last = Math.max(0, fr.pivot[1] - ((i / W) | 0)) / (32 * CE); } else { const sy = ((i / W) | 0) - fr.pivot[1]; last = Math.max(0, fr.depth[i] * SE - sy * CE) / 32; }
      const mm = Math.round((last + 10) * 1000); hm[i * 4] = mm >> 8; hm[i * 4 + 1] = mm & 255; hm[i * 4 + 3] = 255; } c.normal = cut(n, W, box); c.height = cut(hm, W, box); }
  const q = kit.castShadow(fr, DAYSKY), m = new Uint8Array(q.w * q.h); for (let i = 0; i < m.length; i++) m[i] = q.a[i] ? 1 : 0; c.shadow = { w: q.w, h: q.h, px: -q.x0, py: -q.y0, mask: m }; if (o.keep) c.fr = fr; else KEEP.set(id, c); return c; }

function plant(key, o = {}) { const season = o.season || 'summer', win = season === 'winter', id = ['p', key, o.variant || 0, season, o.stage || '', o.snow == null ? '' : o.snow].join(':'); if (KEEP.has(id)) return KEEP.get(id);
  const fr = L.frame(key, { variant: o.variant || 0, stage: o.stage || 'mature', season }), v = fr.v, snow = o.snow == null ? (win ? .6 : 0) : o.snow, sky = Object.assign({}, win ? SNOWSKY : DAYSKY, { snow }), day = hard(L.relight(fr, sky)), n = hard(L.view(fr, 'normal')), hm = new Uint8ClampedArray(v.w * v.h * 4), P = fr.mdl.pivot;
  for (let i = 0; i < v.w * v.h; i++) { if (!v.a[i]) { n[i * 4] = n[i * 4 + 1] = 128; n[i * 4 + 2] = 255; n[i * 4 + 3] = 0; continue; } const mm = Math.round((v.hg[i] / 32 + 10) * 1000); hm[i * 4] = mm >> 8; hm[i * 4 + 1] = mm & 255; hm[i * 4 + 3] = 255; }
  const c = { name: ['p', key, o.variant || 0, season].join(':'), w: v.w, h: v.h, px: P.x, py: P.y, day, normal: n, height: hm, lamps: [], metres: [+(v.w / 32).toFixed(1), +(v.h / 20.57).toFixed(1), +((fr.mdl.hmax || 0) / 32).toFixed(2)], empty: fr.mdl.empty }; KEEP.set(id, c); return c; }

/* four season cells of one thing -> one cell: day is summer, spring / autumn / winter beside it, all on one canvas about one pivot, 2 px of air round. o adds fields. The winter's own maps are kept only where its shape is another shape (o.maps) */
function same(name, by, o = {}) { const all = SEASONS.filter(s => by[s]).map(s => by[s]), l = Math.max(...all.map(c => c.px)) + 2, t = Math.max(...all.map(c => c.py)) + 2, r = Math.max(...all.map(c => c.w - c.px)) + 2, b = Math.max(...all.map(c => c.h - c.py)) + 2, w = l + r, h = t + b, D = by.summer;
  const lay = (c, k) => { const o = Buffer.alloc(w * h * 4), s = c[k]; if (k === 'normal') for (let i = 0; i < w * h; i++) { o[i * 4] = o[i * 4 + 1] = 128; o[i * 4 + 2] = 255; } for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) { const a = (y * c.w + x) * 4; if (s[a + 3]) { const z = ((y + t - c.py) * w + x + l - c.px) * 4; o[z] = s[a]; o[z + 1] = s[a + 1]; o[z + 2] = s[a + 2]; o[z + 3] = 255; } } return o; };
  const out = { name, w, h, px: l, py: t, day: lay(D, 'day'), normal: lay(D, 'normal'), height: lay(D, 'height'), lamps: [], metres: o.metres || D.metres }; for (const s of SEASONS) if (s !== 'summer' && by[s]) out[s] = lay(by[s], 'day'); if (o.maps && by.winter) { out.winterNormal = lay(by.winter, 'normal'); out.winterHeight = lay(by.winter, 'height'); } if (D.shadow) out.shadow = D.shadow; return Object.assign(out, o.add || {}); }

module.exports = { tree, plant, burnt, oldSpruce, beard, same, stateOf, T, L, WS, DAYSKY, SNOWSKY, DAYOF, SEASONS };
