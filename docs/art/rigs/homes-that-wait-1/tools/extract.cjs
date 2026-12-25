'use strict';
/* extract.cjs: what stands in a village TODAY, read from the game's scene, never typed in.
     node docs/art/rigs/homes-that-wait-1/tools/extract.cjs StPeters | NineMileCreek | Cumberland | RicePoint
   Reads Assets/_Project/Scenes/StPeters.unity and the prefabs it places, and writes data/today.json: every sprite standing in
   the village's box with its picture, its cell and its position in world units. Rooms, colliders and lights' pools are left out. */
const fs = require('fs'), path = require('path'), H = require('../../st-peters-village-1/lib/host.cjs');
const SC = process.argv[2] || 'StPeters', { V } = require('../lib/village.cjs'), IN = V[SC].box; const BOX = [-1e5,-1e5,1e5,1e5], A = path.join(H.ROOT, 'Assets/_Project');
const SKIP = /Interior|Furniture|Walls|Upper|Room|Night|Shadow|Glow|Pool|Lit$|ClamHole|Tools\/|Terrain|Water|Reflection|Snow/i;
const guid = new Map(); (function walk(d) { for (const f of fs.readdirSync(d, { withFileTypes: true })) { const p = path.join(d, f.name); if (f.isDirectory()) walk(p); else if (/\.(png|prefab|asset)\.meta$/.test(f.name)) { const m = /guid: (\w+)/.exec(fs.readFileSync(p, 'utf8')); if (m) guid.set(m[1], path.relative(H.ROOT, p.slice(0, -5)).split(path.sep).join('/')); } } })(A);
const cells = new Map(); // png -> fileID -> name
function cell(rel, id) { if (!cells.has(rel)) { const t = fs.readFileSync(path.join(H.ROOT, rel + '.meta'), 'utf8'), m = new Map(), re = /name: (\S+)\n\s+rect:[\s\S]*?internalID: (-?\d+)/g; let q; while ((q = re.exec(t))) m.set(q[2], q[1]); cells.set(rel, m); } return cells.get(rel).get(String(id)) || null; }
/* a trimmed sprite asset: a rectangle of a sheet with its own pivot */
function trimmed(rel) { const t = fs.readFileSync(path.join(H.ROOT, rel), 'utf8'), r = /m_Rect:\s+serializedVersion: 2\s+x: ([\d.]+)\s+y: ([\d.]+)\s+width: ([\d.]+)\s+height: ([\d.]+)/.exec(t), p = /m_Pivot: \{x: ([-\d.e]+), y: ([-\d.e]+)\}/.exec(t), x = /texture: \{fileID: \d+, guid: (\w+)/.exec(t); return r && p && x ? { tex: x[1], cell: { rect: r.slice(1, 5).map(Number), pivot: [+p[1], +p[2]] } } : null; }
function parse(file) { const t = fs.readFileSync(file, 'utf8').replace(/\r/g, ''), parts = t.split(/\n--- !u!(\d+) &(-?\d+)(?: stripped)?\n/), D = { go: new Map(), tr: new Map(), sr: [], pi: [] }; const n = (b, re) => { const m = re.exec(b); return m ? m[1] : null; };
  for (let i = 1; i < parts.length - 2; i += 3) { const [k, id, b] = [parts[i], parts[i + 1], parts[i + 2]];
    if (k === '1') D.go.set(id, { name: n(b, /m_Name: (.*)/) || '', on: n(b, /m_IsActive: (\d)/) !== '0' });
    else if (k === '4') { const p = /m_LocalPosition: \{x: ([^,]+), y: ([^,]+)/.exec(b), s = /m_LocalScale: \{x: ([^,]+), y: ([^,]+)/.exec(b); D.tr.set(id, { go: n(b, /m_GameObject: \{fileID: (-?\d+)/), p: p ? [+p[1], +p[2]] : [0, 0], s: s ? [+s[1], +s[2]] : [1, 1], f: n(b, /m_Father: \{fileID: (-?\d+)/) }); }
    else if (k === '212') { const s = /m_Sprite: \{fileID: (-?\d+), guid: (\w+)/.exec(b); if (s) D.sr.push({ go: n(b, /m_GameObject: \{fileID: (-?\d+)/), id: s[1], guid: s[2], flip: n(b, /m_FlipX: (\d)/) === '1', on: n(b, /m_Enabled: (\d)/) !== '0' }); }
    else if (k === '1001') { const v = (pp) => { const m = new RegExp('propertyPath: ' + pp.replace(/\./g, '\\.') + '\\n\\s+value: (.*)').exec(b); return m ? m[1] : null; };
      D.pi.push({ src: n(b, /m_SourcePrefab: \{fileID: \d+, guid: (\w+)/), name: v('m_Name') || '', p: [+(v('m_LocalPosition.x') || 0), +(v('m_LocalPosition.y') || 0)], par: n(b, /m_TransformParent: \{fileID: (-?\d+)/) }); } }
  D.byGo = new Map(); for (const [id, t2] of D.tr) if (t2.go) D.byGo.set(t2.go, id); return D; }
function world(D, tid) { let x = 0, y = 0, on = true; const names = []; let sx = 1, sy = 1; const chain = []; while (D.tr.has(tid)) { const t = D.tr.get(tid), g = D.go.get(t.go) || { name: '?', on: true }; chain.unshift(t); names.unshift(g.name); on = on && g.on; tid = t.f; }
  for (const t of chain) { x += t.p[0] * sx; y += t.p[1] * sy; sx *= t.s[0]; sy *= t.s[1]; } return { x, y, sx, sy, on, path: names.join('/') }; }
const out = [], S = parse(path.join(A, 'Scenes/'+SC+'.unity')); const r = (v) => +v.toFixed(3);
function add(D, dx, dy, pre) { for (const s of D.sr) { if (!s.on || !D.byGo.has(s.go)) continue; const w = world(D, D.byGo.get(s.go)), p = pre + w.path; if (!w.on || SKIP.test(p)) continue; const x = w.x + dx, y = w.y + dy; if (x < BOX[0] || x > BOX[2] || y < BOX[1] || y > BOX[3]) continue;
    let png = guid.get(s.guid), cut = null; if (png && /\.asset$/.test(png)) { cut = trimmed(png); png = cut && guid.get(cut.tex); } if (!png || !/\.png$/.test(png)) continue; out.push({ id: p, png, cell: cut ? cut.cell : cell(png, s.id), x: r(x), y: r(y), flip: s.flip || undefined, scale: Math.abs(w.sx - 1) > 1e-3 || Math.abs(w.sy - 1) > 1e-3 ? [r(w.sx), r(w.sy)] : undefined }); } }
add(S, 0, 0, ''); const pre = new Map();
for (const i of S.pi) { const w = i.par && i.par !== '0' ? world(S, i.par) : { x: 0, y: 0, path: '', on: true }, f = guid.get(i.src); if (!f || !w.on) continue; const x = w.x + i.p[0], y = w.y + i.p[1]; if (x < BOX[0] - 5 || x > BOX[2] + 5 || y < BOX[1] - 5 || y > BOX[3] + 5) continue;
  if (!pre.has(f)) { const D = parse(path.join(H.ROOT, f)); for (const t of D.tr.values()) if (t.f === '0' || !D.tr.has(t.f)) t.p = [0, 0]; pre.set(f, D); } const id = (w.path ? w.path + '/' : '') + i.name + '>'; add(pre.get(f), x, y, id);
  for (const j of pre.get(f).pi) { const f2 = guid.get(j.src); if (!f2) continue; const w2 = j.par && j.par !== '0' ? world(pre.get(f), j.par) : { x: 0, y: 0, on: true }; if (!w2.on) continue; if (!pre.has(f2)) { const D = parse(path.join(H.ROOT, f2)); for (const t of D.tr.values()) if (t.f === '0' || !D.tr.has(t.f)) t.p = [0, 0]; pre.set(f2, D); } add(pre.get(f2), x + w2.x + j.p[0], y + w2.y + j.p[1], id); } }   // a prefab standing in a prefab
out.sort((a, b) => a.id < b.id ? -1 : a.id > b.id ? 1 : a.x - b.x || a.y - b.y);
const keep = out.filter(q => q.x > IN[0] && q.x < IN[2] && q.y > IN[1] && q.y < IN[3]); out.length = 0; out.push(...keep); fs.mkdirSync(path.join(__dirname, '../data/today'), { recursive: true });
fs.writeFileSync(path.join(__dirname, '../data/today', SC + '.json'), JSON.stringify({ schema: 'hidden-harbours/village-today@1', note: 'Written by tools/extract.cjs from the scene; do not edit by hand.', units: 'world units: x east, y screen-north (32 px each); 1 unit north is 1.556 m of ground', box: IN,
  sceneSha256: H.sha(H.SH.lf(path.join(A, 'Scenes/'+SC+'.unity'))), pieces: out }, null, 0).replace(/\},\{"id"/g, '},\n{"id"') + '\n');
console.log(out.length + ' pieces');
