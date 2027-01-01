/* The rider's own tool: `node tools/ride.cjs check` measures palms, soles and hips against the machines at 32 headings;
   `node tools/ride.cjs sheet <folder>` draws the review sheets. Rider and machine are put together by depth, as one picture. */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..', '..');
const D = require('./draw.cjs');
const run = (f, edit) => { let s = fs.readFileSync(f, 'utf8'); if (edit) s = edit(s); vm.runInThisContext(s, { filename: f }); };
for (const n of ['', '.castPalette', '.keyed', '.stow', '.tavern', '.tavernHold', '.closing', '.life', '.helm', '.dance', '.work', '.ride', '.poses', '.weather']) run(path.join(KIT, 'Art', 'characterIsoRig13' + n + '.js'));
/* the machine rig as it is, read with two windows cut in the copy in memory: her nose-up angle, and the depth of her picture */
const swap = (s, a, b) => { if (s.split(a).length !== 2) throw Error('atvIsoRig.js has changed: ' + a); return s.replace(a, () => b); };
run(path.join(RIGS, 'atv-pack', 'atvIsoRig.js'), (s) => swap(swap(s, 'function projVert(x,y,z,B){ ', 'function projVert(x,y,z,B){ { const q=(globalThis.__noseUp||0)*DEG, y0=y; y=y*Math.cos(q)-z*Math.sin(q); z=y0*Math.sin(q)+z*Math.cos(q); } '), 'return { rbuf, ibuf, nbuf, dep };', 'globalThis.__dep=dep; return { rbuf, ibuf, nbuf, dep };'));
const C = globalThis.CharacterIso13, A = globalThis.AtvIso, R = C.RIDE, DEG = Math.PI / 180, S = 32, SE = Math.sin(40 * DEG), CE = Math.cos(40 * DEG);
for (const n of ['rodIsoRig', 'shovelIsoRig', 'bucketRig']) run(path.join(RIGS, n + '.js'), (s) => swap(s, 'const dep=new Float32Array(W*H);', 'const dep=new Float32Array(W*H); globalThis.__dep=dep;'));
module.exports = { C, A, R, D, KIT };

/* what sits them there today: `drive`, its 0.40 m seat put on the machine's seat, never leaning, over the whole machine */
const TODAY = { seatZ: 0.40 };
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]), sub = (a, b) => a.map((v, i) => v - b[i]);
/* a figure-frame gap as screen pixels at a heading */
const px = (g, h) => { const c = Math.cos(h * DEG), s = Math.sin(h * DEG); return Math.hypot((g[0] * c + g[1] * s) * S, ((-g[0] * s + g[1] * c) * SE + g[2] * CE) * S); };
const worst32 = (g) => { let m = 0; for (let i = 0; i < 32; i++) m = Math.max(m, px(g, i * 11.25)); return m; };
const pins = (clip, u, build, opts) => { const s = C.evalClip(clip, u, build, opts); return { s, P: C.pinsOf(s) }; };
/* the sole's middle under a solved ankle: 4 cm ahead of it (the arch) and the ankle's height below */
const arch = (s, side) => { const w = s.W[s.B.sk.ix['foot_' + side]], y = 0.04, z = -s.B.D.ankle, r = w.R; return [w.p[0] + r[3] * y + r[6] * z, w.p[1] + r[4] * y + r[7] * z, w.p[2] + r[5] * y + r[8] * z]; };

function check() { let bad = 0; const say = (ok, t) => { if (!ok) bad++; console.log((ok ? 'ok   ' : 'FAIL ') + t); };
  /* the copied numbers are the machine's */
  let off = 0; for (const m in R.MACHINES) { const M = R.MACHINES[m]; for (let i = -4; i <= 4; i++) { const a = A.anchors(0, { body: M.body, steer: i / 4, stand: 0 }); for (const s of ['L', 'R']) { off = Math.max(off, dist(a['grip' + s].m, R.gripAt(M, s, i / 4)), dist(a['peg' + s].m, M.pegs[s === 'L' ? 0 : 1])); } off = Math.max(off, dist(a.seat.m, M.seat)); } }
  say(off < 0.0012, 'the machine numbers are atvIsoRig.js\'s: worst ' + (off * 1000).toFixed(1) + ' mm');
  const f = (v) => (v * 1000).toFixed(0) + ' mm', p1 = (v) => v.toFixed(1) + ' px', B = C.BUILDS.fisher;
  for (const m in R.MACHINES) { const M = R.MACHINES[m], up = [0, M.seat[1], M.seat[2] - TODAY.seatZ]; let h = [0, 0], q = [0, 0], hs = [0, 0], fs0 = [0, 0];
    for (let i = -4; i <= 4; i++) { const { s, P } = pins('drive', 0, B); for (const k of ['L', 'R']) { const g = sub(R.gripAt(M, k, i / 4), P['hand' + k].map((v, j) => v + up[j])), w = worst32(g), d = Math.hypot(...g); if (d > h[0]) h = [d, w]; if (!i && d > hs[0]) hs = [d, w];
      const e = sub(M.pegs[k === 'L' ? 0 : 1], arch(s, k).map((v, j) => v + up[j])); if (Math.hypot(...e) > fs0[0]) fs0 = [Math.hypot(...e), worst32(e)]; } }
    console.log('today ' + m + ': hands ' + f(hs[0]) + ' (' + p1(hs[1]) + ') bars straight, ' + f(h[0]) + ' (' + p1(h[1]) + ') at full lock; feet ' + f(fs0[0]) + ' (' + p1(fs0[1]) + '); seat 0');
    let hn = 0, hp = 0, fn = 0, fp = 0, seat = 0, at = ''; const slow = [];
    for (const key in C.BUILDS) { const small = C.buildOf(C.BUILDS[key]).b.age === 'child'; let bh = 0, bf = 0;
      for (const n of R.names().filter((x) => x.startsWith('ride_' + m + '_') && !x.endsWith('_on'))) for (let k = 0; k < C.ANIMS[n].frames; k++) { const { s, P } = pins(n, C.uOf(n, k), C.BUILDS[key]), pr = s.I.pins.ride;
        for (const e of ['L', 'R']) { const g = sub(pr['grip' + e], P['hand' + e]), d = Math.hypot(...g); if (d > bh) bh = d; if (!small && d > hn) { hn = d; hp = worst32(g); at = key + ' ' + n + ' f' + k; }
          if (pr.foot_out !== e && !pr.hung[e]) { const y = sub(M.pegs[e === 'L' ? 0 : 1], arch(s, e)), dd = Math.hypot(...y); if (dd > bf) bf = dd; if (!small && dd > fn) { fn = dd; fp = worst32(y); } } } }
      if (small) slow.push(key + ' hands ' + f(bh) + ' feet ' + f(bf)); }
    say(hn < 0.012 && fn < 0.06, 'new ' + m + ': every grown body, every frame: hands ' + f(hn) + ' (' + p1(hp) + ') ' + at + ', feet ' + f(fn) + ' (' + p1(fp) + ')'); if (slow.length) console.log('     children: ' + slow.join('; ')); }
  /* one frame to the next: no jump of the picture inside an axis, nor from an axis to the sit */
  const V = (n, k, b) => { return C.evalClip(n, C.uOf(n, k), b).W.slice(0, 18).map((w) => w.p); }, far = (a, b) => a.reduce((mx, v, i) => Math.max(mx, dist(v, b[i])), 0);
  for (const m in R.MACHINES) { const t = []; for (const a of Object.keys(R.AXES).concat('on')) { const n = 'ride_' + m + '_' + a, N = C.ANIMS[n].frames; let mx = 0; for (let k = 1; k < N; k++) if (!(a === 'slide' && k === 5) && !(a === 'pace' && k === 2)) mx = Math.max(mx, far(V(n, k - 1, B), V(n, k, B))); t.push(a + ' ' + mx.toFixed(2)); }
    let onMax = 0, who = ''; for (const key in C.BUILDS) if (C.buildOf(C.BUILDS[key]).b.age !== 'child') { const n = 'ride_' + m + '_on', N = C.ANIMS[n].frames; for (let k = 1; k < N; k++) { const d = far(V(n, k - 1, C.BUILDS[key]), V(n, k, C.BUILDS[key])); if (d > onMax) { onMax = d; who = key + ' f' + k; } } } say(onMax < 0.155, 'getting on the ' + m + ', every grown body: no joint goes further than ' + onMax.toFixed(3) + ' m in a frame (' + who + ')');
    let up = 0, wu = ''; for (const key in C.BUILDS) { const b = C.BUILDS[key], n = 'ride_' + m + '_air', s0 = V('ride_' + m + '_sit', 0, b), L = [s0]; for (let k = 0; k < C.ANIMS[n].frames; k++) L.push(V(n, k, b)); L.push(s0); for (let k = 1; k < L.length; k++) { const d = far(L[k - 1], L[k]); if (d > up) { up = d; wu = key + ' f' + (k - 1); } } } say(up < 0.15, 'a jump on the ' + m + ', from the seat and back, every body: no joint goes further than ' + up.toFixed(3) + ' m in a frame (' + wu + ')');
    console.log('steps ' + m + ' (m, furthest a joint goes in one frame): ' + t.join(', ') + '; on ends on sit f0: ' + far(V('ride_' + m + '_on', C.ANIMS['ride_' + m + '_on'].frames - 1, B), V('ride_' + m + '_sit', 0, B)).toFixed(4)); }
  const fr = R.names().reduce((n, k) => n + C.ANIMS[k].frames, 0); console.log(fr + ' frames, ' + R.names().length + ' clips; ' + (fr * 28 * 28 / 1048576).toFixed(3) + ' MB a skin (28 bones of 28 bytes)');
  process.exitCode = bad ? 1 : 0; }

/* the t of each frame of getting on: walked in small steps over the grown bodies, a frame put down each time some joint has gone `most` metres */
function even(most) { const J = Object.keys(C.BUILDS).filter((b) => C.buildOf(C.BUILDS[b]).b.age !== 'child'), n = 900;
  for (const m in R.MACHINES) { const keep = R.EVEN[m]; delete R.EVEN[m]; const N = C.ANIMS['ride_' + m + '_on'].frames, at = (t) => J.map((b) => C.evalClip('ride_' + m + '_on', t * (N - 1) / N, C.BUILDS[b]).W.slice(0, 18).map((w) => w.p)), gap = (a, b) => Math.max(...a.map((x, j) => Math.max(...x.map((v, i) => dist(v, b[j][i])))));
    const all = Array.from({ length: n + 1 }, (_, i) => at(i / n)), walk = (d) => { const o = [0]; let last = 0; for (let i = 1; i <= n; i++) if (gap(all[i], all[last]) > d) { last = Math.max(last + 1, i - 1); o.push(last / n); } if (o[o.length - 1] < 1) o.push(1); return o; };
    let best = walk(most); for (let d = most; d > most * 0.8; d -= 0.001) { const w = walk(d); if (w.length > best.length) break; best = w; } R.EVEN[m] = keep; console.log(m + ': [' + best.map((v) => +v.toFixed(3)).join(', ') + '],  // ' + best.length); } }

/* ================= pictures ================= */
const HEAD = [['S', 180], ['SE', 135], ['E', 90], ['NE', 45]];
const DIRT = [['#8f6a47', '#7d5b3b'], ['#8f6a47', '#7d5b3b']];
/* one picture: machine and rider. o: { m, h (heading, compass), steer, lean, nose (up), z (off the ground), who: 'today' | 'new', clip, frame, live } */
function cell(o, W, H) { const M = R.MACHINES[o.m], img = D.mk(W, H, D.hex(DIRT[0][0])), ox = W >> 1, oy = o.oy || H - 34, z = new Float32Array(W * H).fill(Infinity), dark = D.hex(DIRT[0][1]);
  const rnd = (n) => { let v = Math.imul(n ^ (n >>> 15), 0x2c1b3c6d); v = Math.imul(v ^ (v >>> 12), 0x297a2d39); return (v ^ (v >>> 15)) >>> 0; }; if (o.ground) o.ground(img, ox, oy, dark); else for (let i = 1; i < W * H / 70; i++) D.rect(img, rnd(i * 3) % W, rnd(i * 3 + 1) % H, 1 + rnd(i * 3 + 2) % 3, 1, dark);
  const lift = Math.round((o.z || 0) * CE * S), a = o.h * DEG, L = (M.body === 'dirtbike' ? 0.95 : 0.95), Wd = M.body === 'dirtbike' ? 0.24 : 0.55, sh = D.hex('#5b4230'), f = 1 - 0.25 * Math.min(1, o.z || 0);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const X = (x - ox + 0.5) / S, Y = -(y - oy + 0.5) / S / SE, u = X * Math.sin(a) + Y * Math.cos(a), v = X * Math.cos(a) - Y * Math.sin(a); if ((u / L / f) ** 2 + (v / Wd / f) ** 2 < 1) D.rect(img, x, y, 1, 1, sh); }
  const lay = (r, px0, py0, over) => { for (let y = 0; y < r.H; y++) for (let x = 0; x < r.W; x++) { const i = y * r.W + x; if (!r.rgba[i * 4 + 3]) continue; const X = x - px0 + ox, Y = y - py0 + oy - lift; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const k = Y * W + X; if (!over && r.dep[i] >= z[k]) continue; z[k] = over ? -9 : r.dep[i]; for (let c = 0; c < 3; c++) img.rgba[k * 4 + c] = r.rgba[i * 4 + c]; } };
  globalThis.__noseUp = o.nose || 0; const dir = -o.h / 45, lean = o.lean || 0;
  const mr = { rgba: A.render(dir, { body: M.body, paint: o.m === 'bike' ? 'white' : o.m === 'quad' ? 'blue' : 'red', weather: 0.2, steer: o.steer || 0, roll: o.roll || 0, stand: 0, lean: lean / M.leanMax || 0, rackF: true, rackR: true }), W: A.W, H: A.H }; mr.dep = globalThis.__dep; globalThis.__noseUp = 0; lay(mr, A.pivot.x, A.pivot.y);
  if (o.who === 'today') { const r = C.render({ build: o.build || C.BUILDS.fisher, clip: 'drive', frame: 0, yaw: o.h }), gx = M.seat[1] * Math.sin(a) * S, gy = M.seat[1] * Math.cos(a) * SE * S, up = (M.seat[2] - TODAY.seatZ + (o.z ? 0.12 : 0)) * CE * S; lay(r, C.pivot.x - Math.round(gx), C.pivot.y + Math.round(gy + up), true); }
  else if (o.who === 'new') { const S0 = C.evalClip(o.clip, C.uOf(o.clip, o.frame || 0), o.build || C.BUILDS.fisher, o.live ? { ride: o.live } : undefined);
    const big = Object.assign({}, C.camOf({ yaw: o.h, roll: lean, pitch: o.nose || 0 }), { W: 160, H: 160, cx: 80, cy: 128 }); const hq = C.proj(S0.W[S0.B.sk.ix.head].p, big), snap = [Math.round(hq.sx - 0.5) + 0.5 - hq.sx, Math.round(hq.sy - 0.5) + 0.5 - hq.sy]; lay(C.paint(C.posed(S0, S0.B), big, S0.B.mats, { snap }), 80, 128); }
  if (o.carry) carry(o, lay, M, a, dir, lean);
  return img; }
/* a thing carried by the rider: { what: 'rod' | 'shovel' | 'bucket', where: 'hand' | 'back' }. The game's own rig of it, pinned to the solved palm
   or to the figure's back mount (its +y is the slung axis, as the game slings the rod), and put in by depth like the rest */
function carry(o, lay, M, a, dir, lean) { const S0 = C.evalClip(o.clip, C.uOf(o.clip, o.frame || 0), o.build || C.BUILDS.fisher), ix = S0.B.sk.ix, l = lean * DEG, n = (o.nose || 0) * DEG;
  const turn = (v) => { const x = v[0] * Math.cos(l) + v[2] * Math.sin(l), z = -v[0] * Math.sin(l) + v[2] * Math.cos(l); return [x, v[1] * Math.cos(n) - z * Math.sin(n), v[1] * Math.sin(n) + z * Math.cos(n)]; };
  const bk = S0.W[ix.back], ch = S0.W[ix.chest], axis = bk.R.slice(3, 6), out = ch.R.slice(3, 6).map((v) => -v), along = { rod: -0.40, shovel: -0.12 }[o.carry.what], P = C.pinsOf(S0);
  /* in the hand: the thing is held against the bar, the rod up and ahead, the spade's blade up and out behind the arm */
  const held = { rod: [0.30, 0.42, 0.86], shovel: [0.42, -0.62, 0.66], bucket: [0, 0, 1] }[o.carry.what], side = o.carry.side || 'R', g = side === 'L' ? -1 : 1;
  const at = turn(o.carry.where === 'back' ? bk.p.map((v, i) => v + axis[i] * along + out[i] * 0.04) : P['hand' + side]), d = turn(o.carry.where === 'back' ? axis : [held[0] * g, held[1], held[2]]), m = Math.hypot(...d), yaw = Math.atan2(d[0], d[1]), pitch = Math.asin(d[2] / m);
  const turnOf = o.carry.what === 'rod' ? -1 : 1; /* the rod's rig counts its headings the other way */
  const rig = { rod: globalThis.RodIso, shovel: globalThis.ShovelIso, bucket: globalThis.BucketIso }[o.carry.what], rgba = rig.render(dir * turnOf, o.carry.what === 'bucket' ? { tier: 1, fill: 'empty' } : { tier: 'cane', pitch, yaw, bend: 0.03 }), pv = rig.pivot || rig.pivotCarry;
  const yr = -at[0] * Math.sin(a) + at[1] * Math.cos(a), xr = at[0] * Math.cos(a) + at[1] * Math.sin(a), near = yr * CE - at[2] * SE, dep = globalThis.__dep; for (let i = 0; i < dep.length; i++) dep[i] += near - 0.02;
  lay({ rgba, dep, W: rig.W, H: rig.H }, pv.x - Math.round(xr * S), pv.y + Math.round((yr * SE + at[2] * CE) * S)); }
module.exports.cell = cell; module.exports.HEAD = HEAD; module.exports.check = check;
if (require.main === module) { const [, , what, out] = process.argv; if (what === 'check') check(); else if (what === 'even') even(+out || 0.14); else if (what === 'sheet') require('./ride-sheet.cjs').sheets(out); else if (what === 'film') require('./ride-film.cjs').film(out); else console.log('check | even [m] | sheet <folder> | film <folder>'); }
