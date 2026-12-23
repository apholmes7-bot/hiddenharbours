'use strict';
/* A small GIF writer: full colour table from the frames (up to 255 colours, the rest to the nearest), each frame only where it changed. */
function lzw(px, bits) { const out = []; let cur = 0, n = 0, size = bits + 1, next = (1 << bits) + 2, dict = new Map(); const CLEAR = 1 << bits, END = CLEAR + 1, put = (c) => { cur |= c << n; n += size; while (n >= 8) { out.push(cur & 255); cur >>>= 8; n -= 8; } };
  put(CLEAR); let w = px[0]; for (let i = 1; i < px.length; i++) { const k = (w << 8) | px[i], d = dict.get(k); if (d != null) { w = d; continue; } put(w); if (next < 4096) { dict.set(k, next++); if (next - 1 === 1 << size && size < 12) size++; } else { put(CLEAR); dict = new Map(); next = END + 1; size = bits + 1; } w = px[i]; }
  put(w); put(END); if (n) out.push(cur & 255); return out; }
function encode(frames, w, h, centis) {
  const count = new Map(); for (const f of frames) for (let i = 0; i < w * h; i++) { const k = (f[i * 4] << 16) | (f[i * 4 + 1] << 8) | f[i * 4 + 2]; count.set(k, (count.get(k) || 0) + 1); }
  const pal = [...count].sort((a, b) => b[1] - a[1] || a[0] - b[0]).slice(0, 255).map((e) => e[0]), idx = new Map(pal.map((c, i) => [c, i])), find = (k) => { let i = idx.get(k); if (i != null) return i; let b = 1e9; pal.forEach((c, j) => { const d = ((c >> 16) - (k >> 16)) ** 2 + (((c >> 8) & 255) - ((k >> 8) & 255)) ** 2 + ((c & 255) - (k & 255)) ** 2; if (d < b) { b = d; i = j; } }); idx.set(k, i); return i; };
  const o = [...Buffer.from('GIF89a'), w & 255, w >> 8, h & 255, h >> 8, 0xf7, 0, 0]; for (let i = 0; i < 256; i++) { const c = pal[i] || 0; o.push(c >> 16, (c >> 8) & 255, c & 255); } o.push(0x21, 0xff, 11, ...Buffer.from('NETSCAPE2.0'), 3, 1, 0, 0, 0); let prev = null;
  for (const f of frames) { const p = new Uint8Array(w * h); for (let i = 0; i < w * h; i++) p[i] = find((f[i * 4] << 16) | (f[i * 4 + 1] << 8) | f[i * 4 + 2]); let x0 = 0, y0 = 0, x1 = w - 1, y1 = h - 1;
    if (prev) { x0 = w; y0 = h; x1 = 0; y1 = 0; for (let i = 0; i < w * h; i++) if (p[i] !== prev[i]) { const x = i % w, y = (i / w) | 0; x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); } if (x1 < x0) { x0 = y0 = x1 = y1 = 0; } }
    const W = x1 - x0 + 1, H = y1 - y0 + 1, q = new Uint8Array(W * H); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = (y0 + y) * w + x0 + x; q[y * W + x] = prev && p[i] === prev[i] ? 255 : p[i]; }
    o.push(0x21, 0xf9, 4, 5, centis & 255, centis >> 8, 255, 0, 0x2c, x0 & 255, x0 >> 8, y0 & 255, y0 >> 8, W & 255, W >> 8, H & 255, H >> 8, 0, 8); const d = lzw(q, 8); for (let i = 0; i < d.length; i += 255) { const s = d.slice(i, i + 255); o.push(s.length, ...s); } o.push(0); prev = p; }
  o.push(0x3b); return Buffer.from(o); }
module.exports = { encode };
