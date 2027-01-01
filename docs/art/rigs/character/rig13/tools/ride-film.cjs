/* The film of tools/ride.cjs: `node tools/ride.cjs film <folder>`. Bike left, quad right, one ride of 14 s, 25 pictures a second: get on, rest, off, bend left, bend
   right, brake, slide, ramp, air, landing, stop, off. Every rider picture is a frame of a clip as it would be baked, picked by the machine's own value; the
   machine turns, steers and leans smoothly under it. The bike's lean is the one thing here the game does not do yet. */
'use strict';
const path = require('path'), fs = require('fs'), { execFileSync } = require('child_process');
const T = require('./ride.cjs'), { D, C, R, cell } = T, FPS = 25, DT = 1 / FPS, W = 150, H = 132, SE = Math.sin(40 * Math.PI / 180);
const sm = (a, b, t) => { const v = Math.max(0, Math.min(1, (t - a) / (b - a))); return v * v * (3 - 2 * v); }, hump = (a, b, c, d, t) => sm(a, b, t) * (1 - sm(c, d, t));
/* the ride. All in seconds from the start; the heading is wound on by the bend and the slide */
const ON = 1.32, END = 14.0, OFF = END - ON;
function state(t) { const bend = -0.9 * hump(3.1, 3.6, 4.4, 4.9, t) + 0.9 * hump(4.9, 5.4, 6.1, 6.6, t), slide = hump(7.6, 8.1, 8.7, 9.2, t);
  const speed = 6 * sm(2.0, 3.0, t) - 2.6 * sm(6.8, 7.5, t) + 2.6 * sm(9.0, 9.7, t) - 6 * sm(11.3, 12.2, t);
  const pace = hump(1.95, 2.15, 2.75, 3.05, t) - hump(6.75, 6.95, 7.35, 7.6, t) + 0.6 * hump(9.1, 9.25, 9.45, 9.6, t) - hump(11.2, 11.4, 12.0, 12.25, t);
  const u = (t - 9.95) / 0.75, z = u > 0 && u < 1 ? 0.85 * 4 * u * (1 - u) : 0, nose = 13 * hump(9.65, 9.9, 9.95, 10.55, t) - 4 * hump(10.35, 10.6, 10.68, 10.9, t);
  return { t, bend, slide, speed, pace, z, nose, turn: 62 * bend + 88 * slide }; }
/* the clip and frame the machine's values call for */
const near = (list, v) => list.reduce((b, x, i) => Math.abs(x - v) < Math.abs(list[b] - v) ? i : b, 0);
function pick(m, s) { const n = (a) => 'ride_' + m + '_' + a, N = C.ANIMS[n('on')].frames, q = R.AXES, f = (a, k) => ({ clip: n(a), frame: k });
  if (s.t < ON) return f('on', Math.min(N - 1, Math.floor(s.t / 0.04))); if (s.t >= OFF) return f('on', Math.max(0, N - 1 - Math.floor((s.t - OFF) / 0.04)));
  const a = [[9.68, 0], [9.72, 1], [9.76, 2], [9.80, 3], [9.84, 4], [10.12, 5], [10.36, 6], [10.60, 7], [10.68, 8], [10.72, 9], [10.76, 10], [10.88, 11], [10.96, 12], [11.04, 13], [11.12, -1]]; for (let i = a.length - 2; i >= 0; i--) if (s.t >= a[i][0] && s.t < a[i + 1][0]) return f('air', a[i][1]);
  if (s.slide > 0.1) return f('slide', 5 + near([0.2, 0.4, 0.6, 0.8, 1], s.slide)); if (Math.abs(s.bend) > 0.125) return f('bend', 4 + Math.round(s.bend * 4));
  if (Math.abs(s.pace) > 0.25) return f('pace', near([-1, -0.5, 0.5, 1], s.pace)); return f('sit', Math.floor(s.t / 0.19) % 6); }
const SAY = [[0, 'on'], [ON, 'rest'], [1.95, 'off we go'], [3.1, 'bend left'], [4.9, 'bend right'], [6.7, 'brake'], [7.6, 'slide'], [9.1, 'ramp'], [9.95, 'air'], [10.65, 'landing'], [11.2, 'stop'], [12.25, 'rest'], [OFF, 'off']];
function film(out) { const rnd = (a, b) => { let v = Math.imul(a, 0x2c1b3c6d) ^ Math.imul(b, 0x297a2d39); v = Math.imul(v ^ (v >>> 15), 0x2c1b3c6d); v = Math.imul(v ^ (v >>> 12), 0x297a2d39); return (v ^ (v >>> 15)) >>> 0; };
  const frames = []; let h = 150, x = 0, y = 0, roll = 0; const strip = path.join(out, 'film-frames');
  for (let i = 0; i < Math.round(END * FPS); i++) { const s = state(i * DT), way = (h - 26 * s.slide) * Math.PI / 180; h += s.turn * DT; roll += s.speed * DT * 0.5; x += Math.sin(way) * s.speed * DT; y += Math.cos(way) * s.speed * DT;
    /* the ground goes by: a mark in one square of the world in three, at whole pixels; the ramp is a paler bank of dirt under her as she climbs it */
    const px = Math.round(x * 32), py = Math.round(-y * 32 * SE), g = 9, ground = (img, ox, oy, dark) => { for (let j = Math.floor((py - oy) / g) - 1; j <= Math.ceil((py - oy + H) / g); j++) for (let k = Math.floor((px - ox) / g) - 1; k <= Math.ceil((px - ox + W) / g); k++) { const r = rnd(k + 5000, j + 9000); if (r % 3) continue; D.rect(img, k * g + (r >>> 4) % g - px + ox, j * g + (r >>> 9) % g - py + oy, 1 + (r >>> 14) % 3, 1, dark); } };
    const f = D.mk(W * 2 + 2, H, [34, 38, 40]); ['bike', 'quad'].forEach((m, n) => { const M = R.MACHINES[m], p = pick(m, s), q = /_slide$/.test(p.clip) ? R.slide(M, s.slide) : R.bend(M, s.bend); D.blit(f, cell({ m, h, who: 'new', clip: p.clip, frame: p.frame, steer: q.steer, lean: q.lean, z: s.z, nose: s.nose, roll: roll % 1, ground, oy: H - 42 }, W, H), n * (W + 2), 0); }); frames.push(f); }
  fs.mkdirSync(out, { recursive: true });
  for (const s of [1, 3]) { const w = (W * 2 + 2) * s, hh = H * s, size = 7 + 5 * s, bar = 14 * s, text = SAY.map(([a, b], i) => "drawtext=fontfile='C\\:/Windows/Fonts/segoeui.ttf':text='" + b + "':x=" + 4 * s + ':y=' + (hh + s) + ':fontsize=' + size + ":fontcolor=white:enable='gte(t," + a + ')*lt(t,' + (SAY[i + 1] ? SAY[i + 1][0] : 99) + ")'");
    const buf = Buffer.concat(frames.map((f) => Buffer.from(D.scale(f, s).rgba))), raw = path.join(strip + '.raw'); fs.writeFileSync(raw, buf);
    const input = ['-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgba', '-s', w + 'x' + hh, '-r', String(FPS), '-i', raw], vf = 'pad=' + w + ':' + (hh + bar) + ':0:0:0x222628,' + text.join(',');
    execFileSync('ffmpeg', [...input, '-vf', vf, '-c:v', 'libx264', '-crf', '12', '-preset', 'slow', '-pix_fmt', s === 1 ? 'yuv444p' : 'yuv420p', '-movflags', '+faststart', path.join(out, 'riders.' + s + 'x.mp4')], { stdio: 'inherit' });
    if (s === 1) execFileSync('ffmpeg', [...input, '-vf', vf + ',split[a][b];[a]palettegen=stats_mode=full[p];[b][p]paletteuse=dither=none', path.join(out, 'riders.1x.gif')], { stdio: 'inherit' }); fs.unlinkSync(raw); }
  /* a few pictures of it side by side, to look at */
  const pickAt = [0.5, 0.9, 1.6, 2.5, 4.0, 5.8, 7.2, 7.8, 8.4, 8.95, 9.75, 10.2, 10.72, 11.0, 11.7, 13.2], g = D.mk(4 * (W * 2 + 6), 4 * (H + 4), [90, 90, 90]); pickAt.forEach((t, i) => D.blit(g, frames[Math.round(t * FPS)], (i % 4) * (W * 2 + 6), (i >> 2) * (H + 4))); D.png(D.scale(g, 2), path.join(out, 'film-stills.2x.png')); return out; }
module.exports = { film };
