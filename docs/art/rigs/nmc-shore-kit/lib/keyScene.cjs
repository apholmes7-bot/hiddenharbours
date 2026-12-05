'use strict';
/* keyScene.cjs: reads a KeySceneDef asset (Unity YAML, Force Text) into plain rows, with node built-ins only.
   A row is { id, kind, kit, piece, at:[x,y], z, dir, sortY, hasSortY, options:{key: value} }. An option value that parses
   as JSON is given parsed (the importer stores numbers, arrays and objects as JSON text); anything else stays a string. */
const fs = require('fs');

function scalar(raw) {
  raw = raw.trim();
  if (raw.startsWith("'")) return raw.slice(1, raw.lastIndexOf("'")).replace(/''/g, "'");
  if (raw.startsWith('"')) return JSON.parse(raw.slice(0, raw.lastIndexOf('"') + 1).replace(/\\\n\s*/g, ''));
  return raw;
}
/* a block's "key: value" at one indent, with a quoted scalar's folded continuation lines joined by one space */
function fields(lines, indent) {
  const out = [], pad = ' '.repeat(indent);
  for (let i = 0; i < lines.length; i++) {
    const m = new RegExp('^' + pad + '(- |  )?([A-Za-z_][\\w.]*): ?(.*)$').exec(lines[i]);
    if (!m) continue;
    let v = m[3];
    const q = v[0] === "'" || v[0] === '"' ? v[0] : null;
    if (q) { const closed = (s) => { let n = 0; for (let k = 1; k < s.length; k++) { if (q === '"' && s[k] === '\\') { k++; continue; } if (s[k] === q) { if (q === "'" && s[k + 1] === "'") { k++; continue; } n = k; } } return n === s.length - 1 && s.length > 1; };
      while (!closed(v) && i + 1 < lines.length) { const nx = lines[++i]; v += (nx.trim() === '' ? '\n' : (v.endsWith('\n') ? '' : ' ') + nx.trim()); } }
    out.push([m[2], v, !!m[1]]);
  }
  return out;
}
const tryJson = (s) => { if (typeof s !== 'string') return s; const t = s.trim(); if (t === '') return ''; if (/^[\[{"]|^-?\d+(\.\d+)?([eE][-+]?\d+)?$|^(true|false|null)$/.test(t)) { try { return JSON.parse(t); } catch (e) { return s; } } return s; };

function read(file) {
  const text = fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n'), head = text.split('\n  Pieces:\n')[0];
  const top = Object.fromEntries(fields(head.split('\n'), 2).map(([k, v]) => [k, scalar(v)]));
  const body = text.slice(text.indexOf('\n  Pieces:\n') + 11), end = body.search(/\n  [A-Za-z]/), blocks = (end < 0 ? body : body.slice(0, end)).split(/\n(?=  - Id: )/);
  const rows = blocks.filter(b => b.startsWith('  - Id: ')).map(b => {
    const cut = b.indexOf('\n    Options:'), main = (cut < 0 ? b : b.slice(0, cut)).split('\n'), f = {};
    for (const [k, v] of fields(main, 4).concat(fields(main.slice(0, 1), 2))) if (!(k in f)) f[k] = scalar(v);
    const xy = /x: (-?[\d.eE+-]+), y: (-?[\d.eE+-]+)/.exec(f.At || ''), options = {};
    if (cut >= 0) { const opt = fields(b.slice(cut + 1).split('\n').slice(1), 4); for (let i = 0; i + 1 < opt.length; i++) if (opt[i][0] === 'Key' && opt[i + 1][0] === 'Value') { options[scalar(opt[i][1])] = tryJson(scalar(opt[i + 1][1])); i++; } }
    return { id: f.Id, kind: f.Kind, kit: f.Kit, piece: f.Piece, state: f.State || '', at: xy ? [+xy[1], +xy[2]] : null, z: +f.Z, dir: +f.Dir, hasSortY: f.HasSortY === '1', sortY: +f.SortY, standsOn: f.StandsOn || '', options };
  });
  return { id: top.Id, displayName: top.DisplayName, regionId: top.RegionId, placed: top.Placed === '1', rows };
}
module.exports = { read };
