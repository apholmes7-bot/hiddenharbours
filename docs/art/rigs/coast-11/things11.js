/* coast-11: WHAT STANDS ON THE ISLAND. Every sprite in StPeters.unity by its whole box, not by its anchor point: the wharf's anchor is in the water and
   its planks are 31 m long. Used for two things: the pictures of places11.js show the houses, the fences and the wharf, and its list says what a new edge would run into.

     things(SRC)          -> [{name, x, y, x0, x1, y0, y1, order, flat, file, pic()}]     metres, y up. flat: it lies on the ground (a deck, a landing): people walk on it
     t.lie(k)             -> the picture of a beach find lying another way, one of the eight in its sheet
     onGround(t)          -> points it stands on: all of a flat thing, and the foot line of a standing one

   SRC is the scene, split at its document marks. Read only. A picture that is still a Git LFS pointer is left out of the pictures; its box counts all the same. */
'use strict';
const fs = require('fs'), path = require('path'), PNG = require('./png11.js'), RD = Math.round, A = path.join(__dirname, '../../../../Assets/_Project');
const SKIP = /Interior|Glow|glow|Shadow|shadow|Light(?!Station|Tower|Keepers)|Outline|Mask|Upper|Water|Overlay/, FLAT = 100, INDOORS = /\([-\d.]+, ?[-\d.]+\)$/, LIES = /^SlipDory/;      /* rooms, lamps' glows and the like are not things on the ground. INDOORS: furniture in a building's own prefab, named with its place in the room. LIES: switched off in the file and on in the game, Basil's dory on the slip. FLAT: things sorted by where they stand have orders far above this */
/* which picture has which id: only the folders sprites live in, read once */
let IDS = null; function ids() { if (IDS) return IDS; IDS = new Map(); const walk = (d) => { for (const e of fs.readdirSync(d, { withFileTypes: true })) { const f = path.join(d, e.name); if (e.isDirectory()) walk(f); else if (e.name.endsWith('.png.meta')) { const h = fs.openSync(f, 'r'), b = Buffer.alloc(80); fs.readSync(h, b, 0, 80, 0); fs.closeSync(h); const m = /guid: (\w{32})/.exec(b.toString('latin1')); if (m) IDS.set(m[1], f); } } }; walk(path.join(A, 'Art')); return IDS; }
const metas = {}, pics = {};
function sprite(guid, id) {
  const f = ids().get(guid); if (!f) return null; const k = guid + id; if (metas[k] !== undefined) return metas[k]; const m = fs.readFileSync(f, 'utf8'), ppu = +(/spritePixelsToUnits: (\S+)/.exec(m) || [0, 32])[1], piv = (al, p) => al === '9' ? [+p[1], +p[2]] : al === '7' ? [.5, 0] : [.5, .5], one = m.split(/\n    - serializedVersion: 2\n      name: /).slice(1).find(b => new RegExp('internalID: ' + id + '\\b').test(b));
  if (one) { const n = (q) => +new RegExp('\\n        ' + q + ': (\\S+)').exec(one)[1]; return metas[k] = { file: f.slice(0, -5), ppu, rect: [n('x'), n('y'), n('width'), n('height')], pivot: piv(/alignment: (\d)/.exec(one)[1], /pivot: \{x: ([-\d.e]+), y: ([-\d.e]+)/.exec(one)) }; }
  return metas[k] = { file: f.slice(0, -5), ppu, pivot: piv((/\n  alignment: (\d)/.exec(m) || [])[1], /spritePivot: \{x: ([-\d.e]+), y: ([-\d.e]+)/.exec(m)) };
}
/* which prefab has which id */
let FABS = null; function fabs() { if (FABS) return FABS; FABS = new Map(); const walk = (d) => { for (const e of fs.readdirSync(d, { withFileTypes: true })) { const f = path.join(d, e.name); if (e.isDirectory()) walk(f); else if (e.name.endsWith('.prefab.meta')) FABS.set(/guid: (\w{32})/.exec(fs.readFileSync(f, 'utf8'))[1], f.slice(0, -5)); } }; walk(path.join(A, 'Prefabs')); return FABS; }
const docs = {}, docsOf = (f) => docs[f] || (docs[f] = fs.readFileSync(f, 'utf8').split('\n--- '));
function things(SRC, at, out) {
  at = at || { x: 0, y: 0, root: '' }; out = out || [];
  const N = {}, T = {}, R = {}, F = [], num = '([-\\d.e]+)'; for (const d of SRC) { const h = /^!u!(\d+) &(\d+)/.exec(d); if (!h) continue; const go = (/m_GameObject: \{fileID: (\d+)/.exec(d) || [])[1];
    if (h[1] === '1') N[h[2]] = [(/m_Name: (.*)/.exec(d) || [])[1] || '', !/m_IsActive: 0/.test(d)]; else if (h[1] === '212') R[go] = d; else if (h[1] === '1001') F.push(d); else if (h[1] === '4') { const p = new RegExp(`m_LocalPosition: \\{x: ${num}, y: ${num}`).exec(d), s = new RegExp(`m_LocalScale: \\{x: ${num}, y: ${num}`).exec(d), f = /m_Father: \{fileID: (\d+)/.exec(d); if (p) T[h[2]] = { p: [+p[1], +p[2]], s: s ? [+s[1], +s[2]] : [1, 1], g: go, f: f && f[1] }; } }
  /* where a transform stands, under which root, and whether it and all above it are switched on and out of doors */
  const up = (q) => { let x = at.x, y = at.y, root = '', on = true; while (q && T[q]) { x += T[q].p[0]; y += T[q].p[1]; const n = N[T[q].g] || ['', true]; root = n[0]; on = on && (n[1] || LIES.test(at.root)) && !/Interior/.test(n[0]); q = T[q].f; } return { x, y, root: at.root || root, on }; };
  for (const k in T) { const d = R[T[k].g], own = N[T[k].g]; if (!d || !own || SKIP.test(own[0]) || INDOORS.test(own[0]) || /\n  m_Enabled: 0/.test(d)) continue; const { x, y, root, on } = up(k); if (!on || /^(CliffWalls|Terrain|Ground)/.test(root)) continue;
    const sp = /m_Sprite: \{fileID: (-?\d+), guid: (\w+)/.exec(d), z = new RegExp(`m_Size: \\{x: ${num}, y: ${num}`).exec(d), s = sp && sprite(sp[2], sp[1]); if (!s || !z) continue; const w = (s.rect ? s.rect[2] / s.ppu : +z[1]) * Math.abs(T[k].s[0]), h = (s.rect ? s.rect[3] / s.ppu : +z[2]) * Math.abs(T[k].s[1]); if (w > 60 || h > 60) continue;
    const order = +(/m_SortingOrder: (-?\d+)/.exec(d) || [0, 0])[1]; if (order < 0) continue; const x0 = x - s.pivot[0] * w, y0 = y - s.pivot[1] * h;
    out.push({ name: `${root}/${own[0]}`, x, y, x0, x1: x0 + w, y0, y1: y0 + h, order, flat: order < FLAT && !at.root, file: s.file, pic: () => cut(s, RD(w * 32), RD(h * 32), /m_FlipX: 1/.test(d)), lie: (k) => cut(Object.assign({}, s, { rect: turned(s, k) }), RD(w * 32), RD(h * 32), false) }); }
  /* what the scene places as prefabs: the lighthouse, the keeper's house, the tavern, the boat on the slip. Their own file, moved to where the scene puts them */
  for (const d of F) { const g = (/m_SourcePrefab: \{fileID: -?\d+, guid: (\w+)/.exec(d) || [])[1], f = fabs().get(g), v = (n) => (new RegExp('propertyPath: ' + n.replace('.', '\\.') + '\\n\\s+value: (.*)').exec(d) || [])[1], u = up((/m_TransformParent: \{fileID: (\d+)/.exec(d) || [])[1]); if (!f || !u.on || v('m_IsActive') === '0') continue;
    things(docsOf(f), { x: u.x + +(v('m_LocalPosition.x') || 0) , y: u.y + +(v('m_LocalPosition.y') || 0), root: v('m_Name') || path.basename(f, '.prefab') }, out); }
  return out;
}
/* the sprite's own pixels, or null where the file has not been fetched */
function cut(s, w, h, flip) {
  if (pics[s.file] === undefined) { try { pics[s.file] = PNG.read(s.file); } catch (e) { pics[s.file] = null; } } const im = pics[s.file]; if (!im) return null;
  const [rx, ry, rw, rh] = s.rect || [0, 0, im.w, im.h], o = { w, h, d: new Uint8ClampedArray(w * h * 4) }; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const u = rx + Math.min(rw - 1, Math.floor((flip ? w - 1 - x : x) * rw / w)), v = im.h - ry - rh + Math.min(rh - 1, Math.floor(y * rh / h)), i = (v * im.w + u) * 4, j = (y * w + x) * 4; for (let c = 0; c < 4; c++) o.d[j + c] = im.d[i + c]; } return o;
}
/* a sheet of finds: eight ways to lie, then the next variant, row after row */
function turned(s, k) { cut(s, 1, 1); const im = pics[s.file], [x, y, w, h] = s.rect; if (!im) return s.rect; const n = RD(im.w / w), m = RD(im.h / h), i = (m - 1 - RD(y / h)) * n + RD(x / w), j = i - i % 8 + k; return [j % n * w, (m - 1 - Math.floor(j / n)) * h, w, h]; }
/* where it touches the ground: a flat thing with every half metre of it that is planks and not posts (its own point, if there is none: weed is mostly gaps), a standing one with its foot line, less the tenth at each end that is roof or air */
function onGround(t) {
  const P = []; if (!t.flat || t.y1 - t.y0 < 1) { const m = (t.x1 - t.x0) * .1; for (let k = 0, n = Math.max(1, Math.ceil((t.x1 - t.x0 - 2 * m) / .4)); k <= n; k++) P.push([t.x0 + m + (t.x1 - t.x0 - 2 * m) * k / n, t.y]); return P; }
  const im = t.pic(), solid = (x, y) => { if (!im) return true; let n = 0; const u = RD((x - t.x0) * 32), v = RD((t.y1 - y) * 32); for (let a = -8; a <= 8; a += 4) for (let b = -8; b <= 8; b += 4) { const X = u + a, Y = v + b; if (X >= 0 && Y >= 0 && X < im.w && Y < im.h && im.d[(Y * im.w + X) * 4 + 3]) n++; } return n > 20; };
  for (let x = t.x0 + .25; x < t.x1; x += .5) for (let y = t.y0 + .25; y < t.y1; y += .5) if (solid(x, y)) P.push([x, y]); return P.length ? P : [[t.x, t.y]];
}
module.exports = { things, onGround };
