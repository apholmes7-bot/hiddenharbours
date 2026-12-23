/* Rig 13 kit: drawing for the review sheets. Grounds are the game's own ramps; a sheet is a grid of figure cells at whole pixels. */
'use strict';
const fs = require('fs'), path = require('path'), zlib = require('zlib'), K = require('./kit.js');
const hex = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16));
/* mid tones of the kits the game draws the ground with: wharf deck (wharfRig2), grass and sand (shoreIsoKitRig2), road planks (roadPathRig4), plus plain grey */
const GROUND = { wharf: ['#7a7265', '#676054'], grass: ['#4c782c', '#3a5f23'], sand: ['#cb995e', '#b07846'], boards: ['#8c8475', '#7e776b'], snow: ['#dfe5e6', '#c9d2d5'], grey: ['#808080', '#707070'] };
const mk = (W, H, c) => { const o = new Uint8Array(W * H * 4); for (let i = 0; i < W * H; i++) { o[i * 4] = c[0]; o[i * 4 + 1] = c[1]; o[i * 4 + 2] = c[2]; o[i * 4 + 3] = 255; } return { W, H, rgba: o }; };
const rect = (img, x0, y0, w, h, c) => { for (let y = Math.max(0, y0); y < Math.min(img.H, y0 + h); y++) for (let x = Math.max(0, x0); x < Math.min(img.W, x0 + w); x++) { const d = (y * img.W + x) * 4; img.rgba[d] = c[0]; img.rgba[d + 1] = c[1]; img.rgba[d + 2] = c[2]; } };
const blit = (img, r, dx, dy, o) => { o = Object.assign({ ox: 0, oy: 0, cw: r.W, ch: r.H }, o || {}); for (let y = 0; y < o.ch; y++) for (let x = 0; x < o.cw; x++) { const sx = x + o.ox, sy = y + o.oy; if (sx < 0 || sy < 0 || sx >= r.W || sy >= r.H) continue; const a = (sy * r.W + sx) * 4; if (!r.rgba[a + 3]) continue;
  const X = dx + x, Y = dy + y; if (X < 0 || Y < 0 || X >= img.W || Y >= img.H) continue; const d = (Y * img.W + X) * 4; if (o.sil) { img.rgba[d] = img.rgba[d + 1] = img.rgba[d + 2] = 0; } else { img.rgba[d] = r.rgba[a]; img.rgba[d + 1] = r.rgba[a + 1]; img.rgba[d + 2] = r.rgba[a + 2]; } } };
const scale = (img, s) => { if (s === 1) return img; const o = mk(img.W * s, img.H * s, [0, 0, 0]); for (let y = 0; y < o.H; y++) for (let x = 0; x < o.W; x++) { const a = ((y / s | 0) * img.W + (x / s | 0)) * 4, d = (y * o.W + x) * 4; o.rgba[d] = img.rgba[a]; o.rgba[d + 1] = img.rgba[a + 1]; o.rgba[d + 2] = img.rgba[a + 2]; } return o; };
const png = (img, f) => { fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, K.pngBytes(img.W, img.H, zlib.deflateSync(Buffer.from(K.scanlines(img.W, img.H, img.rgba)), { level: 9 }))); return f; };
/* an animated GIF: frames of one size, ms each, up to 256 colours over the whole film (the art has far fewer) */
function gif(frames, ms, f) { const W = frames[0].W, H = frames[0].H, pal = new Map(), idx = frames.map((fr) => { const o = new Uint8Array(W * H); for (let i = 0; i < W * H; i++) { const c = (fr.rgba[i * 4] << 16) | (fr.rgba[i * 4 + 1] << 8) | fr.rgba[i * 4 + 2]; let k = pal.get(c); if (k == null) { k = pal.size < 256 ? pal.size : 0; if (pal.size < 256) pal.set(c, k); } o[i] = k; } return o; });
  const out = [], u16 = (v) => out.push(v & 255, v >> 8); for (const c of 'GIF89a') out.push(c.charCodeAt(0)); u16(W); u16(H); out.push(0xF7, 0, 0); const cs = [...pal.keys()]; for (let i = 0; i < 256; i++) { const c = cs[i] || 0; out.push(c >> 16, (c >> 8) & 255, c & 255); }
  out.push(0x21, 0xFF, 11); for (const c of 'NETSCAPE2.0') out.push(c.charCodeAt(0)); out.push(3, 1, 0, 0, 0);
  idx.forEach((px, n) => { const t = Math.round((Array.isArray(ms) ? ms[n] : ms) / 10); out.push(0x21, 0xF9, 4, 4); u16(t); out.push(0, 0, 0x2C); u16(0); u16(0); u16(W); u16(H); out.push(0, 8);
    const bytes = []; let acc = 0, nb = 0, size = 9, next = 258, dict = new Map(); const put = (c) => { acc |= c << nb; nb += size; while (nb >= 8) { bytes.push(acc & 255); acc >>>= 8; nb -= 8; } }; put(256); let cur = px[0];
    for (let i = 1; i < px.length; i++) { const k = cur * 256 + px[i], g = dict.get(k); if (g != null) { cur = g; continue; } put(cur); if (next < 4096) { dict.set(k, next++); if (next > (1 << size) && size < 12) size++; } else { put(256); dict = new Map(); next = 258; size = 9; } cur = px[i]; }
    put(cur); put(257); if (nb) bytes.push(acc & 255); for (let i = 0; i < bytes.length; i += 255) { const b = bytes.slice(i, i + 255); out.push(b.length, ...b); } out.push(0); });
  out.push(0x3B); fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, Buffer.from(out)); return f; }
/* a band of ground with a scatter-free mark every `every` px, so a sliding foot shows */
const ground = (img, y, h, name, marks) => { const [a, b] = GROUND[name].map(hex); rect(img, 0, y, img.W, h, a); if (marks) for (let x = marks.from % marks.every; x < img.W; x += marks.every) rect(img, Math.round(x), y, 1, h, b); };
module.exports = { GROUND, hex, mk, rect, blit, scale, png, gif, ground };
