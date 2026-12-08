#!/usr/bin/env node
/* Applies _shared/edgeStep.js to a sheet that is ALREADY baked: every opaque pixel of the flat keyline
   colour that touches the piece (4-adjacent to a non-key opaque pixel) is the ring, and it takes the fill
   beside it one step darker, cell by cell (each sprite rect is its own palette, as in the rig, where a cell
   is one render). Nothing else in the sheet changes, so the crop, the rects and the pivots stay valid.

   For rigs whose KEY is only ever the flood colour this is exactly what re-rendering with the gated rig
   gives (the rig marks the same pixels and calls the same helper on the same palette); the bake scripts
   prove that per rig by rendering sample cells both ways. It is also the pass for generators with no
   in-rig hook (the Python sheets) and hand-made PNGs.

     node edgeStepSheet.cjs <in.png> <out.png> [--key=#1a1c22[,#rrggbb...]] [--ring=touch|all]
          [--cells=meta|grid:COLSxROWS|whole] [--meta=<in.png.meta>]
   --ring=all steps every pixel of the key colour(s): for a drawn outline colour rather than a flood ring.
   Prints one JSON line: { ring, cells, changed }.  No dependencies beyond node's zlib. */
'use strict';
const fs = require('fs');
const zlib = require('zlib');
const path = require('path');
const EdgeStep = require('./edgeStep.js');

// ---- PNG (8-bit grey, grey+alpha, RGB, RGBA, palette; no interlace) -------------------------------
function crcTable() { const t = new Uint32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } return t; }
const CRC = crcTable();
function crc32(buf) { let c = 0xffffffff; for (let i = 0; i < buf.length; i++) c = CRC[(c ^ buf[i]) & 0xff] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; }

function decodePng(buf) {
  if (buf.readUInt32BE(0) !== 0x89504e47) throw new Error('not a PNG');
  let off = 8, w = 0, h = 0, depth = 0, type = 0, inter = 0, plte = null, trns = null; const idat = [];
  while (off < buf.length) {
    const len = buf.readUInt32BE(off), tag = buf.toString('latin1', off + 4, off + 8), data = buf.subarray(off + 8, off + 8 + len);
    if (tag === 'IHDR') { w = data.readUInt32BE(0); h = data.readUInt32BE(4); depth = data[8]; type = data[9]; inter = data[12]; }
    else if (tag === 'PLTE') plte = data; else if (tag === 'tRNS') trns = data; else if (tag === 'IDAT') idat.push(data);
    else if (tag === 'IEND') break;
    off += 12 + len;
  }
  if (depth !== 8 || inter !== 0) throw new Error(`unsupported PNG: depth ${depth}, interlace ${inter}`);
  const ch = { 0: 1, 2: 3, 3: 1, 4: 2, 6: 4 }[type]; if (!ch) throw new Error('unsupported PNG colour type ' + type);
  const raw = zlib.inflateSync(Buffer.concat(idat)), stride = w * ch, px = Buffer.alloc(stride * h);
  for (let y = 0; y < h; y++) {
    const f = raw[y * (stride + 1)], src = raw.subarray(y * (stride + 1) + 1, (y + 1) * (stride + 1)), row = px.subarray(y * stride, (y + 1) * stride);
    const up = y ? px.subarray((y - 1) * stride, y * stride) : null;
    for (let x = 0; x < stride; x++) {
      const a = x >= ch ? row[x - ch] : 0, b = up ? up[x] : 0, c = up && x >= ch ? up[x - ch] : 0; let v = src[x];
      if (f === 1) v += a; else if (f === 2) v += b; else if (f === 3) v += (a + b) >> 1;
      else if (f === 4) { const p = a + b - c, pa = Math.abs(p - a), pb = Math.abs(p - b), pc = Math.abs(p - c); v += pa <= pb && pa <= pc ? a : pb <= pc ? b : c; }
      row[x] = v & 0xff;
    }
  }
  const rgba = new Uint8Array(w * h * 4);
  for (let i = 0; i < w * h; i++) {
    if (type === 6) { rgba.set(px.subarray(i * 4, i * 4 + 4), i * 4); }
    else if (type === 2) { rgba[i * 4] = px[i * 3]; rgba[i * 4 + 1] = px[i * 3 + 1]; rgba[i * 4 + 2] = px[i * 3 + 2]; rgba[i * 4 + 3] = 255; }
    else if (type === 0) { rgba[i * 4] = rgba[i * 4 + 1] = rgba[i * 4 + 2] = px[i]; rgba[i * 4 + 3] = 255; }
    else if (type === 4) { rgba[i * 4] = rgba[i * 4 + 1] = rgba[i * 4 + 2] = px[i * 2]; rgba[i * 4 + 3] = px[i * 2 + 1]; }
    else { const k = px[i]; rgba[i * 4] = plte[k * 3]; rgba[i * 4 + 1] = plte[k * 3 + 1]; rgba[i * 4 + 2] = plte[k * 3 + 2]; rgba[i * 4 + 3] = trns && k < trns.length ? trns[k] : 255; }
  }
  return { w, h, rgba };
}

function encodePng(w, h, rgba) {
  const stride = w * 4, raw = Buffer.alloc((stride + 1) * h), cand = Buffer.alloc(stride);
  for (let y = 0; y < h; y++) {
    const row = rgba.subarray(y * stride, (y + 1) * stride), up = y ? rgba.subarray((y - 1) * stride, y * stride) : null;
    let bestF = 0, bestS = Infinity, best = null;
    for (let f = 0; f < 5; f++) {
      let s = 0;
      for (let x = 0; x < stride; x++) {
        const a = x >= 4 ? row[x - 4] : 0, b = up ? up[x] : 0, c = up && x >= 4 ? up[x - 4] : 0; let p = 0;
        if (f === 1) p = a; else if (f === 2) p = b; else if (f === 3) p = (a + b) >> 1;
        else if (f === 4) { const q = a + b - c, pa = Math.abs(q - a), pb = Math.abs(q - b), pc = Math.abs(q - c); p = pa <= pb && pa <= pc ? a : pb <= pc ? b : c; }
        const v = (row[x] - p) & 0xff; cand[x] = v; s += v < 128 ? v : 256 - v;
      }
      if (s < bestS) { bestS = s; bestF = f; best = Buffer.from(cand); }
    }
    raw[y * (stride + 1)] = bestF; best.copy(raw, y * (stride + 1) + 1);
  }
  const chunk = (tag, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(tag, 'latin1'), data]); const c = Buffer.alloc(4); c.writeUInt32BE(crc32(td)); return Buffer.concat([len, td, c]); };
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = 6; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
  return Buffer.concat([Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}

// ---- cells ---------------------------------------------------------------------------------------
// Unity sprite rects (origin bottom-left) -> top-left rects
function metaRects(metaText, h) {
  const out = [], re = /\n\s+rect:\s*\n\s+serializedVersion: 2\s*\n\s+x: ([\d.]+)\s*\n\s+y: ([\d.]+)\s*\n\s+width: ([\d.]+)\s*\n\s+height: ([\d.]+)/g; let m;
  while ((m = re.exec(metaText))) { const x = +m[1], y = +m[2], cw = +m[3], ch = +m[4]; out.push({ x, y: h - y - ch, w: cw, h: ch }); }
  return out;
}

function cellsFor(opt, w, h, file) {
  if (opt === 'whole') return [{ x: 0, y: 0, w, h }];
  const g = /^grid:(\d+)x(\d+)$/.exec(opt || '');
  if (g) { const c = +g[1], r = +g[2], cw = w / c, ch = h / r; if (cw % 1 || ch % 1) throw new Error(`grid ${c}x${r} does not divide ${w}x${h}`); const o = []; for (let y = 0; y < r; y++) for (let x = 0; x < c; x++) o.push({ x: x * cw, y: y * ch, w: cw, h: ch }); return o; }
  const meta = opt && opt.startsWith('meta=') ? opt.slice(5) : file + '.meta';
  if (!fs.existsSync(meta)) throw new Error('no ' + meta + ' (use --cells=grid:CxR or --cells=whole)');
  const rects = metaRects(fs.readFileSync(meta, 'utf8'), h);
  if (!rects.length) return [{ x: 0, y: 0, w, h }];   // a single-sprite import: the whole texture is the cell
  return rects;
}

/** The pass on a decoded image, in place. Returns counts.
 *  keyHex: one '#rrggbb' or several joined by ','. ringMode 'touch' (default): a key pixel is the ring when
 *  it touches a non-key opaque pixel (the flood ring of a baked rig). 'all': every opaque key pixel is the
 *  ring (a hand-drawn outline colour, inner separators included). */
function stepSheet(img, cells, keyHex, ringMode) {
  const keys = String(keyHex).split(',').map((h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)]);
  const all = ringMode === 'all';
  if (ringMode && ringMode !== 'all' && ringMode !== 'touch') throw new Error('ring mode ' + ringMode + ' (touch|all)');
  const { w, rgba } = img; let ring = 0, changed = 0;
  const isKey = (i) => rgba[i * 4 + 3] === 255 && keys.some((k) => rgba[i * 4] === k[0] && rgba[i * 4 + 1] === k[1] && rgba[i * 4 + 2] === k[2]);
  for (const c of cells) {
    const cw = c.w | 0, ch = c.h | 0, buf = new Uint8Array(cw * ch * 4), mask = new Uint8Array(cw * ch);
    for (let y = 0; y < ch; y++) for (let x = 0; x < cw; x++) { const s = ((c.y + y) * w + (c.x + x)) * 4; buf.set(rgba.subarray(s, s + 4), (y * cw + x) * 4); }
    for (let y = 0; y < ch; y++) for (let x = 0; x < cw; x++) {
      const i = y * cw + x, gi = (c.y + y) * w + (c.x + x); if (!isKey(gi)) continue;
      if (all) { mask[i] = 1; continue; }
      for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
        const nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue;
        const gj = (c.y + ny) * w + (c.x + nx); if (rgba[gj * 4 + 3] && !isKey(gj)) { mask[i] = 1; break; }
      }
    }
    for (let i = 0; i < mask.length; i++) ring += mask[i];
    EdgeStep.stepRGBA(buf, cw, ch, mask);
    for (let y = 0; y < ch; y++) for (let x = 0; x < cw; x++) {
      const s = (y * cw + x) * 4, d = ((c.y + y) * w + (c.x + x)) * 4;
      if (rgba[d] !== buf[s] || rgba[d + 1] !== buf[s + 1] || rgba[d + 2] !== buf[s + 2] || rgba[d + 3] !== buf[s + 3]) changed++;
      rgba.set(buf.subarray(s, s + 4), d);
    }
  }
  return { ring, cells: cells.length, changed };
}

module.exports = { decodePng, encodePng, metaRects, cellsFor, stepSheet };

if (require.main === module) {
  const args = process.argv.slice(2), pos = args.filter((a) => !a.startsWith('--')), opt = (n) => { const a = args.find((x) => x.startsWith('--' + n + '=')); return a ? a.slice(n.length + 3) : null; };
  if (pos.length < 2) { console.error('usage: node edgeStepSheet.cjs <in.png> <out.png> [--key=#1a1c22[,#rrggbb...]] [--ring=touch|all] [--cells=meta|grid:CxR|whole] [--meta=path]'); process.exit(2); }
  const img = decodePng(fs.readFileSync(pos[0]));
  const cellsOpt = opt('meta') ? 'meta=' + opt('meta') : (opt('cells') || 'meta');
  const r = stepSheet(img, cellsFor(cellsOpt === 'meta' ? null : cellsOpt, img.w, img.h, pos[0]), opt('key') || '#1a1c22', opt('ring') || 'touch');
  fs.writeFileSync(pos[1], encodePng(img.w, img.h, img.rgba));
  console.log(JSON.stringify(Object.assign({ file: path.basename(pos[0]) }, r)));
}
