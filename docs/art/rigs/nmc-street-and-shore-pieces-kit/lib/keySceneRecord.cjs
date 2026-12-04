'use strict';
/* keySceneRecord.cjs (copied from the main street and plaza bake, nmc-main-street-plaza-kit/lib): reads a KeySceneDef asset (Unity's text YAML) into plain objects, as far as the bake needs it.
   One piece: { id, kind, owner, kit, piece, state, at: [x, y], z, standsOn, dir, sortY, options: { key: value }, raw: { key: text } }.
   An option's value is JSON where it parses as JSON (the importer writes numbers, arrays and objects that way) and the bare
   text otherwise. Node built-ins only. */
const fs = require('fs');
function scalar(text) {
  let t = text.trim();
  if (t.startsWith("'") && t.endsWith("'") && t.length >= 2) t = t.slice(1, -1).replace(/''/g, "'");
  else if (t.startsWith('"') && t.endsWith('"') && t.length >= 2) t = JSON.parse(t.replace(/\\\n\s*/g, ''));
  return t;
}
function value(text) { const t = scalar(text); try { return JSON.parse(t); } catch (e) { return t; } }
function read(file) {
  const lines = fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n').split('\n'), head = {}, pieces = [];
  let cur = null, inOpts = false, key = null, i = 0;
  const cont = (first, indent) => { let s = first; while (i + 1 < lines.length && lines[i + 1].startsWith(' '.repeat(indent)) && !/^\s*- /.test(lines[i + 1]) && !/^\s*[A-Za-z][\w.]*:( |$)/.test(lines[i + 1])) { i++; s += ' ' + lines[i].trim(); } return s; };
  for (; i < lines.length; i++) { const ln = lines[i]; let m;
    if ((m = /^  (Id|DisplayName|RegionId|Placed): (.*)$/.exec(ln))) { head[m[1]] = scalar(cont(m[2], 4)); continue; }
    if ((m = /^  - Id: (.*)$/.exec(ln))) { cur = { id: scalar(m[1]), options: {}, raw: {}, fields: {} }; pieces.push(cur); inOpts = false; continue; }
    if (!cur) continue;
    if (/^    Options:/.test(ln)) { inOpts = true; continue; }
    if (inOpts && (m = /^    - Key: (.*)$/.exec(ln))) { key = scalar(m[1]); continue; }
    if (inOpts && (m = /^      Value: ?(.*)$/.exec(ln))) { const t = cont(m[1], 8); cur.raw[key] = scalar(t); cur.options[key] = value(t); continue; }
    if ((m = /^    ([A-Za-z]\w*): ?(.*)$/.exec(ln))) { if (m[1] !== 'Options') inOpts = false; cur.fields[m[1]] = cont(m[2], 6); continue; }
  }
  for (const p of pieces) { const f = p.fields, xy = /x: (-?[\d.e-]+), y: (-?[\d.e-]+)/.exec(f.At || '');
    p.kind = f.Kind; p.owner = f.Owner; p.kit = scalar(f.Kit || ''); p.piece = f.Piece; p.state = f.State || ''; p.at = xy ? [+xy[1], +xy[2]] : null; p.z = +f.Z; p.standsOn = f.StandsOn;
    p.dir = +f.Dir; p.sortY = f.HasSortY === '1' ? +f.SortY : null; }
  return { id: head.Id, name: head.DisplayName, region: head.RegionId, placed: head.Placed === '1', pieces };
}
module.exports = { read };
