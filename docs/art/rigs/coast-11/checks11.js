/* COAST RIG 11: the checks.   node checks11.js            every part at once, in child processes; exit 1 if anything fails
                               node checks11.js --part X   faces | lips | floor | joins | rocks | banks | places | contract | same | today | prove
   Brightness is 0 to 100, 0.2126 R + 0.7152 G + 0.0722 B. A face is measured in the colours its index names (no live
   light); today's kit faces at every second pixel, which is their own texel.
   today   runs the starred checks on the art on main. Every starred check must FAIL there.
   prove   breaks one good picture at a time, on purpose. Every check must notice.
   A pass is not proof that it looks right. Look at the sheets. */
'use strict';
const fs = require('fs'), path = require('path'), cp = require('child_process');
const C = require('./coastRig11.js'), T = require('./today11.js'), L = require('./light11.js'), BK = require('./bakeCoast11.js'), PNG = require('./png11.js');
C.LUT = T.LUT;
const PF = globalThis.PxCliffFace, TL = globalThis.TerrainLight6, lum = (d, i) => (.2126 * d[i] + .7152 * d[i + 1] + .0722 * d[i + 2]) / 2.55;
const LIMIT = { every: 5, thin: 6, run: 64, bright: 40, big: .5, speck: { face: 1, lip: 4, tile: 5, Shingle: 7, rock: 6 }, apart: 30 };

/* ------------------------------------------------------------------------------------------- the measures */
function measure(im, wrapY) {
  const { w, h, d } = im, N = w * h, l = new Float32Array(N), c = new Int32Array(N);
  for (let i = 0; i < N; i++) { l[i] = lum(d, i * 4); c[i] = d[i * 4 + 3] ? d[i * 4] << 16 | d[i * 4 + 1] << 8 | d[i * 4 + 2] : -1 - d[i * 4 + 3]; }
  let on = 0, ch = 0, thin = 0, bright = 0, sp = 0, run = 0, m = 0; const av = [0, 0, 0];
  for (let i = 0; i < N; i++) if (d[i * 4 + 3]) { on++; m += l[i]; if (l[i] > 60) bright++; for (let k = 0; k < 3; k++) av[k] += d[i * 4 + k]; }
  m /= on;
  for (let y = 1; y < h; y++) for (let x = 0; x < w; x++) if (c[y * w + x] !== c[(y - 1) * w + x]) ch++;
  for (let y = 0; y < h; y++) {
    let r = 0; for (let x = 0; x < w * 2; x++) { const X = x % w, i = y * w + X, dk = y >= 3 && y < h - 3 && l[i] <= l[i - 3 * w] - 6 && l[i] <= l[i + 3 * w] - 6; if (x < w && dk) thin++; r = dk ? r + 1 : 0; if (r > run) run = r; }
    for (let x = 0; x < w; x++) { const i = y * w + x; if (!d[i * 4 + 3]) continue; const a = [y * w + (x + 1) % w, y * w + (x + w - 1) % w, y ? i - w : wrapY ? N - w + x : -1, y < h - 1 ? i + w : wrapY ? x : -1]; if (a.every(j => j < 0 || c[j] !== c[i])) sp++; }
  }
  let v = 0; for (let i = 0; i < N; i++) if (d[i * 4 + 3]) v += (l[i] - m) ** 2; v = Math.sqrt(v / on);
  const s = Math.max(8, w / 384 * 32 | 0), bl = []; for (let y = 0; y + s <= h; y += s) for (let x = 0; x + s <= w; x += s) { let q = 0; for (let a = 0; a < s; a++) for (let b = 0; b < s; b++) q += l[(y + a) * w + x + b]; bl.push(q / s / s); }
  const bm = bl.reduce((a, b) => a + b, 0) / bl.length, bv = Math.sqrt(bl.reduce((a, b) => a + (b - bm) ** 2, 0) / bl.length);
  return { every: N / (ch + w), thin: 100 * thin / on, run, bright: 100 * bright / on, big: bv / v, speck: 100 * sp / on, spread: v, mean: m, avg: av.map(q => q / on) };
}
/* the step where a picture meets itself, against the largest step inside it (mean brightness step, column to column or row to row) */
function seam(im, rows) {
  const { w, h, d } = im, n = rows ? h : w, m = rows ? w : h, val = (a, b) => { const i = (rows ? a * w + b : b * w + a) * 4; return d[i + 3] ? lum(d, i) * d[i + 3] / 255 : -20; };
  let edge = 0, most = 0; for (let a = 0; a < n; a++) { let s = 0; for (let b = 0; b < m; b++) s += Math.abs(val(a, b) - val((a + 1) % n, b)); s /= m; if (a === n - 1) edge = s; else most = Math.max(most, s); }
  return { edge, most, ok: edge <= most + 1e-6 };
}
const apart = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);
/* rows where the main beds begin, down one column of a plan */
function bedRows(pl, x) { const rows = [], B = C.STONE.BEDS; for (let k = 1; k < B.length; k++) { if (!B[k].main) continue; let y = 0; while (y < pl.m && !(pl.blocks[pl.id[y * pl.n + x]].k >= k)) y++; rows.push(y); } return rows; }

/* ----------------------------------------------------------------------------------------------- report */
const out = []; let bad = 0;
const say = (ok, name, text) => { if (!ok) bad++; out.push((ok ? 'pass  ' : 'FAIL  ') + name + '  ' + text); };
const f1 = (v) => v.toFixed(1), f2 = (v) => v.toFixed(2);
const newFace = (k, a, s) => { const f = C.face(k, a, s); return { f, im: L.drawIndex(f.ch, 384, 288, T.LUT[k], 1) }; };
const oldFace = (k, a, s) => { const f = T.face(k, a, s); return { f, im: L.drawIndex(f.ch, 384, 288, T.LUT[k], f.z) }; };
const tileIm = (key, step) => { const b = C.floor(key, step), d = Uint8ClampedArray.from(TL.view(TL.gbuf(b.tile, { relief: b.relief }), 'unlit', TL.UNLIT)); for (let i = 3; i < d.length; i += 4) d[i] = 255; return { w: 256, h: 256, d, b }; };
const Name = (k) => k[0].toUpperCase() + k.slice(1);
function faceTests(m, skin) {
  const t = { 'thick beds': [m.every >= LIMIT.every, f1(m.every) + ' px between tone changes'], 'thin dark lines': [m.thin <= LIMIT.thin, f1(m.thin) + ' %'], 'big shapes': [m.big >= LIMIT.big, f2(m.big)], speckle: [m.speck <= LIMIT.speck.face, f2(m.speck) + ' %'] };
  if (skin === 'tan') { t['ruled lines'] = [m.run <= LIMIT.run, m.run + ' px']; t['light is rare'] = [m.bright <= LIMIT.bright, f1(m.bright) + ' % over 60']; }
  return t;
}
const PARTS = {
  faces(arg) {
    const beds = [], main = C.STONE.BEDS.filter((b, k) => k && b.main).map(b => b.y), worst = {};
    for (const k of arg ? [arg] : ['red', 'tan', 'soil']) for (const s of Object.keys(BK.SLOPES)) for (const a of BK.DIRS) {
      const { f, im } = newFace(k, a, s), t = faceTests(measure(im, true), k), who = `${k} ${a} ${s}`;
      for (const [n, [ok, v]] of Object.entries(t)) { if (!ok) say(false, 'faces', `${n}: ${who} ${v}`); (worst[n] = worst[n] || []).push(parseFloat(v)); }
      for (const [r, n] of [[false, 'left to right'], [true, 'top to bottom']]) { const q = seam(im, r); if (!q.ok) say(false, 'seams', `${who} ${n}: ${f2(q.edge)} against ${f2(q.most)} inside`); }
      const pl = f.b.tile.coast11.pl;
      if (!pl.soil) for (const x of [0, pl.n - 1]) { const r = bedRows(pl, x); beds.push(r); const e = Math.max(...r.map((y, i) => Math.abs(y - main[i]))); if (e > 1) say(false, 'beds carry through', `${who} column ${x}: ${r} against ${main}`); }
    }
    for (const [n, v] of Object.entries(worst)) say(true, 'faces', `${arg || 'all'}: ${n}: ${v.length} faces, ${Math.min(...v)} to ${Math.max(...v)}`);
    if (beds.length) say(true, 'beds carry through', `${arg || 'all'}: ${beds.length} edges, main beds at rows ${main.join(', ')}, all within 1 px`); say(true, 'seams', `${arg || 'all'} faces wrap both ways`);
  },
  lips() {
    /* the ones for a hidden drop: whole pixels, a brow that never breaks (no column without its edge and its dark), and past the edge only dark, then shade, then thinner shade: nothing pale, and
       never darker again further out, or the whole picture turns round and the dark reads as a face that looks at you. The two shades are the only soft pixels */
    const FAR = C.LIP.FAR, SHADE = { 20: 190, 21: 110 }, turned = (s) => { let n = 0; for (let x = 0; x < s.W; x++) { let at = 0; for (let y = s.line + 9; y < s.H; y++) { const v = s.idx[y * s.W + x], k = v === 6 ? 1 : v === 20 ? 2 : v === 21 ? 3 : v === 0 ? 4 : v < 6 ? at : -1; if (k < 0 || k < at) { n++; break; } at = k; } } return n; };
    for (const n of Object.keys(FAR)) { const s = C.lip(n, 'summer'), F = FAR[n]; let soft = 0, open = 0, was = 0; for (let i = 0; i < s.idx.length; i++) { const v = s.idx[i], a = s.rgba[i * 4 + 3]; if (a !== (v ? SHADE[v] || 255 : 0)) soft++; } for (let x = 0; x < s.W; x++) { let g = 0, d = 0, t = 0; for (let k = -20; k < 26; k++) { const v = s.idx[(s.line + k) * s.W + x]; if (v > 0 && v < 6) t++; if (v > 0 && v < 6 && k < 8 || v > 8 && v < 11 || F.bare && (v === 13 || v === 28 || v === 29)) g++; if (k > 1 && (v === 6 || v === 20 || v === 21)) d++; } const thin = g < (F.bare ? 2 : 3); was = thin ? was + 1 : 0; if (was > 2 || d < 3 && t < 14) open++; }
      const flip = turned(s); say(!soft && !open && flip < s.W * .02 && s.W === F.w && s.H === F.h, 'lips', `${n} ${s.W} x ${s.H}: ${soft} pixels with another alpha than theirs, ${open} columns where the lip breaks, ${flip} with something pale or darker past the dark`); }
    { const s = C.lip('TurfLip_Away', 'summer'), b = Object.assign({}, s, { idx: s.idx.slice() }); for (let x = 0; x < b.W; x++) b.idx[(b.line + 40) * b.W + x] = 10; say(turned(b) > b.W * .9, 'fails when broken', 'a pale rim past the dark is found'); }
    for (const n of [...Object.keys(C.LIP.STRIPS), ...Object.keys(C.LIP.FAR)]) { const s = C.lip(n, 'summer'), im = { w: s.W, h: s.H, d: s.rgba }, m = measure(im), q = seam(im); say(m.speck <= LIMIT.speck.lip, 'lips', `${n} speckle ${f2(m.speck)} %`); say(q.ok, 'seams', `${n} ${f2(q.edge)} against ${f2(q.most)} inside`); } },
  floor() {
    const walls = {}; for (const k of ['red', 'tan']) walls[k] = measure(newFace(k, 'S', 'wall').im).avg;
    for (const key of Object.keys(C.FLOOR.MAKE)) for (let st = 0; st < 3; st++) {
      const im = tileIm(key, st), m = measure(im, true), n = Name(key), a = seam(im), b = seam(im, true), lim = LIMIT.speck[n] || LIMIT.speck.tile; say(m.speck <= lim, 'floor', `${n}${BK.STEP[st]} speckle ${f2(m.speck)} % of ${lim}`); say(a.ok && b.ok, 'seams', `${n}${BK.STEP[st]} ${f2(a.edge)} and ${f2(b.edge)} against ${f2(a.most)} and ${f2(b.most)}`);
      if (key === 'ledge') for (const k of ['red', 'tan']) say(apart(m.avg, walls[k]) >= LIMIT.apart, 'wall and floor apart', `Ledge${BK.STEP[st]} is ${f1(apart(m.avg, walls[k]))} from ${k}`);
    }
  },
  joins() {
    let px = 0; for (const [n, F] of Object.entries(C.JOINS.FORMS)) { const v = []; let e = ''; px += F.cell[0] * F.cell[1] * 24 * 4;
      for (let q = 0; q < 4; q++) for (const mirror of [false, true]) { const b = C.join(n, { variant: q, mirror }), m = measure({ w: b.w, h: b.h, d: b.albedo }); v.push(m.speck);
        if (b.w !== F.cell[0] || b.h !== F.cell[1]) e = 'cell size'; for (const k of ['albedo', 'unlit', 'mask', 'normal']) for (let i = 3; i < b[k].length; i += 4) if (b[k][i] !== 0 && b[k][i] !== 255 || b[k][i] !== b.albedo[i]) { e = k + ' alpha'; break; }
        let low = 0; for (let i = 0; i < b.w * b.h; i++) if (b.albedo[i * 4 + 3]) low = Math.max(low, i / b.w | 0); if (Math.abs(low + 1 - b.pivot[1]) > 4) e = `foot at row ${low + 1}, pivot at ${b.pivot[1]}`;
        for (let i = 0; i < b.w * b.h; i++) { const x = i % b.w, y = i / b.w | 0; if (b.albedo[i * 4 + 3] && (x < 1 || x > b.w - 2 || y < 1 || y > b.h - 2)) { e = 'touches its cell'; break; } }
        const cut = [0, 0]; for (let y = 0; y < b.h; y++) { if (b.albedo[(y * b.w + 2) * 4 + 3]) cut[0]++; if (b.albedo[(y * b.w + b.w - 2) * 4 + 3]) cut[1]++; } if (Math.max(...cut) > b.h * .12) { e = `cut off by its cell on ${Math.max(...cut)} rows`;  } }
      say(!e && Math.max(...v) <= LIMIT.speck.rock, 'joins', `${n}: speckle to ${f2(Math.max(...v))} % ${e}`); }
    out.push(`      joins  ${(px * 4 / 1048576).toFixed(1)} MB as RGBA32, four maps, both colourings`);
  },
  /* bank pieces: cells, alpha, the foot on its row, the drop at the walls' scale, no speckle, and no side that runs straight for long */
  banks() {
    let px = 0; const mb = {}; for (const [n, F] of Object.entries(C.BANKS.FORMS)) for (const skin of F.skins) { let e = '', sp = 0, rule = 0; px = F.cell[0] * F.cell[1] * 24 * 16; mb[skin] = (mb[skin] || 0) + px;
      for (let q = 0; q < 4; q++) for (const mirror of [false, true]) for (const tide of ['dry', 'awash']) { const b = C.bank(n, { variant: q, mirror, skin, tide }), at = (x, y) => b.albedo[(y * b.w + x) * 4 + 3];
        if (b.w !== F.cell[0] || b.h !== F.cell[1]) e = 'cell size'; for (const k of ['albedo', 'unlit', 'mask', 'normal']) for (let i = 3; i < b[k].length; i += 4) if (b[k][i] !== 0 && b[k][i] !== 255 || b[k][i] !== b.albedo[i]) { e = k + ' alpha'; break; }
        for (let i = 0; i < b.w * b.h; i++) { const x = i % b.w, y = i / b.w | 0; if (b.albedo[i * 4 + 3] && (x < 1 || x > b.w - 2 || y < 1 || y > b.h - 2)) { e = 'touches its cell'; break; } }
        if (tide !== 'dry') continue; sp = Math.max(sp, measure({ w: b.w, h: b.h, d: b.albedo }).speck);
        let low = 0, brow = 0; for (let y = 0; y < b.h; y++) for (let x = b.w / 2 - 12; x < b.w / 2 + 12; x++) if (at(x, y)) { low = y; if (!brow) brow = y; } if (Math.abs(low + 1 - b.pivot[1]) > 14 || Math.abs(b.pivot[1] - brow - (F.back ? F.px : F.metres * C.BANKS.PXM)) > 12) e = `foot at row ${low}, brow at ${brow}, foot point at ${b.pivot[1]}`;
        if (!F.steps) for (const sd of [0, 1]) { let run = 0, was = -1; for (let y = C.BANKS.TOP + 6; y < b.pivot[1] - 6; y++) { let x = sd ? b.w - 1 : 0; while (!at(x, y)) x += sd ? -1 : 1; run = x === was ? run + 1 : 1; was = x; rule = Math.max(rule, run); } } }
      say(!e && sp <= LIMIT.speck.rock && rule <= 48, 'banks', `${n} ${skin}: speckle to ${f2(sp)} %, a side runs straight for ${rule} px at most ${e}`); }
    out.push(`      banks  as RGBA32, all sizes, three rows, four maps: ${Object.entries(mb).map(([k, v]) => k + ' ' + (v / 1048576).toFixed(1) + ' MB').join(', ')}`);
  },
  /* the list for St Peters: up to date, every drop within .8 m of its piece, feet on the floor, and no hole in a bank */
  places() {
    const Q = require('./places11.js'), fresh = JSON.stringify(Q.list()); say(fresh === JSON.stringify(JSON.parse(fs.readFileSync(path.join(__dirname, 'StPetersBanks.json'), 'utf8'))), 'places', 'StPetersBanks.json is what places11.js makes from the island on this branch');
    const test = (L, B) => { let off = 0, hole = 0, up = 0; const X0 = Math.round(B.from * 32); for (const r of L.runs) { if (!r.on || r.c) continue; const mine = L.pieces.filter(p => !p.join && !p.ground).map(p => [(p.x * 32 - X0) - C.BANKS.SHAPE[p.variant].w / 2 - 2, (p.x * 32 - X0) + C.BANKS.SHAPE[p.variant].w / 2 + 2, -p.y * 32 - C.BANKS.FORMS[p.form].px, -p.y * 32]);
      off = Math.max(off, Math.abs(r.y - r.b - (r.y - r.top)) / C.BANKS.PXM); for (let x = r.i + 2; x < r.i + r.l - 2; x++) if (!mine.some(m => x >= m[0] && x <= m[1] && m[2] <= r.top + 14 && m[3] >= r.y - 14)) hole++; }
      for (const p of L.pieces) { const hi = typeof B.high === 'function' ? B.high(p.x) : B.high || 6; if (!p.ground && !p.join && Q.height(p.x, p.y - .3) > hi - Math.min(1.6, .55 * C.BANKS.FORMS[p.form].metres)) up++; } return { off, hole, up }; };
    for (const [k, L] of Object.entries(Q.LINES)) { const t = test(L, Q.BANKS[k]); say(t.off <= .8 && t.hole === 0 && t.up === 0, 'places', `${k}: ${L.pieces.length} pieces, brow within ${f2(t.off)} m of the drop, ${t.hole} open columns, ${t.up} feet on high ground`); }
    /* the height a piece carries on top is the ground's own, a stride behind its brow */
    { let most = 0, who = ''; for (const [k, L] of Object.entries(Q.LINES)) for (const p of L.pieces) { if (p.join) continue; const y = p.y + C.BANKS.FORMS[p.form].px / 32, h = [.6, 1.1, 1.6, 2.1].map(d => Q.height(p.x, y + d)), e = Math.min(...h.map(v => Math.abs(v - p.top))); if (e > most) { most = e; who = `${k}, ${p.form} at x ${f1(p.x)}, ${f1(p.top)} m for ${f1(Math.max(...h))}`; } } say(most < 1.2, 'places', `the top of a piece is the ground's height behind it, within ${f2(most)} m: ${who}`); }
    /* the lip of a hidden drop: every step of its line has high ground behind it and low ground past it, the line has no hole, and it never doubles back. Its path goes from the low ground to the high */
    const OUT = { up: [0, 1], right: [1, 0], left: [-1, 0] }, hidden = (e) => { let off = 0, hole = 0, back = 0; const k = e.faces === 'up' ? 0 : 1, n = OUT[e.faces]; e.line.forEach((p, i) => { const hi = Math.max(...[.5, 1.5, 2.5].map(d => Q.height(p[0] - n[0] * d, p[1] - n[1] * d))), lo = Math.min(...[2, 3, 4, 5].map(d => Q.height(p[0] + n[0] * d, p[1] + n[1] * d))); if (hi - lo < .9) off++; if (i) { const q = e.line[i - 1]; if (Math.hypot(p[0] - q[0], p[1] - q[1]) > 1.6) hole++; if (p[k] <= q[k]) back++; } }); return { off: off / e.line.length, hole, back }; };
    for (const [k, R] of Object.entries(Q.LIPS)) { const v = R.map(hidden), len = R.reduce((s, e) => s + e.line.reduce((a, p, i) => i ? a + Math.hypot(p[0] - e.line[i - 1][0], p[1] - e.line[i - 1][1]) : 0, 0), 0); say(R.length > 0 && v.every(q => q.off < .13 && !q.hole && !q.back), 'places', `${k}: ${R.length} lips, ${f1(len)} m, ${f1(100 * Math.max(...v.map(q => q.off)))} % of a line at most without a drop past it`); }
    /* nobody walks between a lip's line and its foot, or through a bank or a new wall, so a path that goes there has a stair, all the way, or goes round. The stretches that moved are painted again, and those new lines are walked too */
    { const lips = Q.list().lips, walks = Object.entries(Q.planPaths()); say(walks.every(([, P]) => P.length > 1), 'places', `${walks.length} paths in the island plan, each with a line to walk`);
      for (const [k, v] of Object.entries(Q.REPAINT)) for (const s of v) if (s[0] === 'Path' || s[0] === 'Dirt') walks.push(['repaint, ' + k, s[2]]);
      for (const r of Q.RISES) for (const o of r.form.startsWith('Slip') ? [0] : [0, -.4, .4]) walks.push(['stair, ' + r.at, [[r.x + o, r.y], [r.x + o, r.y + C.BANKS.FORMS[r.form].px / 32 + (r.form.startsWith('Slip') ? -.01 : .5)]]]);
      const off = Q.moved(), face = (x, y) => Object.entries(Q.LINES).some(([k, r]) => { const n = Math.round((x - Q.BANKS[k].from) * 32), g = r.runs.find(v => v.on && n >= v.i && n < v.i + v.l); return g && !g.c && -y * 32 > g.top + 8 && -y * 32 < g.y - 8; }) || Object.values(Q.WALLS).some(w => Q.inWall(w, x, y));
      const shut = (rises) => { const bad = new Map(); for (const [n, P] of walks) for (let i = 1, s = 0; i < P.length; i++) { const l = Math.hypot(P[i][0] - P[i - 1][0], P[i][1] - P[i - 1][1]); for (let k = 0, m = Math.ceil(l / .1); k <= m; k++) { const x = P[i - 1][0] + (P[i][0] - P[i - 1][0]) * k / m, y = P[i - 1][1] + (P[i][1] - P[i - 1][1]) * k / m, a = s + l * k / m; if (!off.some(q => q.n === n && a > q.a[2] - .4 && a < q.b[2] + .4) && !Q.onStair(x, y, rises) && (lips.some(e => Q.onLip(e, x, y)) || face(x, y))) bad.set(`${n} ${Math.round(x)},${Math.round(y)}`, 1); } s += l; } return [...bad.keys()]; };
      const b = shut(Q.RISES); say(!b.length, 'places', `${walks.length} paths, stairs and new lines walked, shut off by a lip, a bank or a wall: ${b.length} ${b.slice(0, 8).join(' | ')}`);
      say(Q.RISES.filter(r => !r.form.startsWith('Slip')).every((r) => shut(Q.RISES.filter(q => q !== r)).length > 0), 'fails when broken', 'any one stair taken out shuts a path off');
      const lost = off.filter(q => !Q.joined(q)); say(!lost.length, 'places', `${off.length} stretches of path leave their line, ${lost.length} of them with no way round ${lost.map(q => q.n + ' ' + q.a.slice(0, 2).map(v => f1(v))).join(' | ')}`);
      { const k = Object.keys(Q.REPAINT)[0], keep = Q.REPAINT[k]; Q.REPAINT[k] = keep.concat([['Grass', 1, [[162.2, 45.4], [162.8, 43.8], [162.7, 42.2]]]]); const old = Q.REPAINT['the way up to the lighthouse']; Q.REPAINT['the way up to the lighthouse'] = old.slice(1); say(Q.moved(true).some(q => q.n === 'WoodsTrack' && !Q.joined(q)), 'fails when broken', 'grass laid over the only track to the lighthouse is found'); Q.REPAINT[k] = keep; Q.REPAINT['the way up to the lighthouse'] = old; Q.moved(true); }
      for (const n of Object.keys(C.LIP.FAR)) { const s = C.lip(n, 'summer'), F = C.LIP.FAR[n], d = []; for (let x = 0; x < s.W; x++) { let q = 0; for (let y = s.line; y < s.H; y++) if (s.idx[y * s.W + x] > 0) q = y - s.line + 1; d.push(q / 32); } d.sort((p, q) => p - q); say(F.deep > d[s.W >> 2] && F.deep < d[s.W * 3 >> 2], 'lips', `${n}: walking stops for ${F.deep} m, the bank is drawn ${f1(d[s.W >> 2])} to ${f1(d[s.W * 3 >> 2])} m deep in most places`); } }
    /* a stair goes down all the way, nowhere up again, and a slip does the same from left to right */
    for (const p of Q.RISES) { const slip = p.form.startsWith('Slip'), far = slip ? 4 : C.BANKS.FORMS[p.form].px / 32, h = []; for (let u = 0; u <= far; u += .25) h.push(slip ? Q.height(p.x + (p.mirror ? 2 - u : u - 2), p.y + .8) : Q.height(p.x, p.y + u)); let up = 0, lo = h[0]; for (const v of h) { up = Math.max(up, v - lo); lo = Math.min(lo, v); } say(h[0] - lo > (p.form === 'Rise2' ? .5 : .9) && up < .12, 'places', `${p.form} at ${p.at}, x ${p.x}: goes down from ${f1(h[0])} to ${f1(lo)} m, and climbs again by ${f2(up)} m at most`); }
    /* every drop of 1.8 m or more on the island has a wall, a bank or an edge, or is on the list of small spots left as they are. Boxes: x from, to, y from, to */
    { const TODO = { 'under the wharf deck': [183, 214, 2.4, 7], 'the cove, a corner': [193, 199, 4, 8], 'the way up by the woods track': [155, 162, 42, 57], 'the shore path, west end of the marsh': [5, 8, 60, 64], 'the saddle the shore path crosses': [121, 126, 62, 66] };
      const cover = [], bare = {}; for (const r of [...Q.RUNS, ...Object.values(Q.WALLS)]) for (const c of r) for (let u = 0; u <= 1; u += .2) cover.push([c.b[0] + (c.t[0] - c.b[0]) * u, c.b[1] + (c.t[1] - c.d * .766 - c.b[1]) * u]);      /* the whole drawn face */
      for (const L of Object.values(Q.LINES)) for (const p of L.pieces) for (let d = -1.6; d <= 1.6; d += .8) for (let u = 0; u <= 4; u++) cover.push([p.x + d, p.y + u]);
      for (const p of Q.RISES) for (let u = -1; u <= C.BANKS.FORMS[p.form].px / 32 + 1; u++) cover.push([p.x, p.y + u]);
      for (const e of Object.values(Q.LIPS).flat()) for (const p of e.line) for (let u = 0, d = C.LIP.FAR[e.strip].deep; u <= d + 2; u += .5) cover.push([p[0] + OUT[e.faces][0] * u, p[1] + OUT[e.faces][1] * u]);
      let n = 0, lost = []; for (let x = -200; x < 330; x++) for (let y = -120; y < 200; y++) { if (Q.height(x, y) < 3) continue; const gx = Q.height(x + .5, y) - Q.height(x - .5, y), gy = Q.height(x, y + .5) - Q.height(x, y - .5), g = Math.hypot(gx, gy); if (g < .62) continue; const v = []; for (let s = -4; s <= 4; s += .5) v.push(Q.height(x - gx / g * s, y - gy / g * s)); if (Math.max(...v) - Math.min(...v) < 1.8 || cover.some(c => Math.abs(c[0] - x) < 2.2 && Math.abs(c[1] - y) < 2.2)) continue; const k = Object.keys(TODO).find(q => { const b = TODO[q]; return x >= b[0] && x <= b[1] && y >= b[2] && y <= b[3]; }); if (k) bare[k] = (bare[k] || 0) + 1; else { n++; lost.push(`${x},${y}`); } }
      say(n < 3, 'places', `steep ground with nothing on it, outside the short list of ways up and corners: ${n} m2 ${lost.slice(0, process.env.ALL ? 99 : 6).join(' ')}`); out.push('      left as they are, steep m2: ' + Object.entries(bare).map(([k, v]) => `${k} ${v}`).join(', ')); }
    /* the packed pages: every piece on the list is there, whole, none lies over another, and no page is larger than the importer takes */
    { const l = Q.list(), P = BK.packed(l), key = (p, t) => [p.form, p.skin, p.variant, !!p.mirror, t].join(), have = new Map(P.cells.map(c => [key(c, c.tide), c])), want = [...Object.values(l.stretches).flatMap(s => s.pieces), ...l.rises, ...l.stands].filter(p => !have.has(key(p, 'dry'))); let over = 0, wrong = 0; const used = P.pages.map(p => new Uint8Array(1024 * p.h));
      for (const c of P.cells) { const v = 'ABCD'.indexOf(c.variant), o = { skin: c.skin, variant: v, mirror: c.mirror, tide: c.tide }, b = C.BANKS.FORMS[c.form] ? C.bank(c.form, o) : C.join(c.form, o), [X, Y, w, h] = c.box, d = P.pages[c.page].maps.albedo; let n = 0; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (Y + y) * 1024 + X + x; if (used[c.page][i]++) over++; const j = ((b.pivot[1] - c.foot[1] + y) * b.w + b.pivot[0] - c.foot[0] + x) * 4; if (d[i * 4 + 3]) n++; if (d[i * 4 + 3] !== b.albedo[j + 3] || d[i * 4 + 3] && d[i * 4] !== b.albedo[j]) wrong++; } for (let i = 3; i < b.albedo.length; i += 4) if (b.albedo[i]) n--; if (n) wrong++; }
      say(!want.length && !over && !wrong && P.pages.every(p => p.h <= 1024), 'places', `packed: ${P.cells.length} cells on ${P.pages.length} pages of 1024 x ${P.pages.map(p => p.h).join(' and ')}, ${f2(P.pages.reduce((s, p) => s + p.h, 0) * 1024 * 16 / 1048576)} MB with four maps, ${want.length} missing, ${over} overlapping pixels, ${wrong} wrong`); }
    { const near = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]); for (const [k, w] of Object.entries(Q.WALLS)) { let gap = 0, lo = 99, hi = 0; w.forEach((c, i) => { if (i) gap = Math.max(gap, near(c.b, w[i - 1].b)); lo = Math.min(lo, c.d); hi = Math.max(hi, c.d); }); say(w.length > 3 && gap < .27 && lo > 4 && hi < 12.1, 'places', `new wall, ${k}: ${w.length} stations, ${f2(gap)} m apart at most, ${f2(lo)} to ${f2(hi)} m high`); }
      const s = Q.WALLS['the slit'], e = Q.RUNS.map(r => near(r[r.length - 1].b, s[0].b) + near(r[r.length - 1].t, s[0].t)), b = Q.RUNS.map(r => near(r[0].b, s[4].b) + near(r[0].t, s[4].t)); say(Math.min(...e) < .001 && Math.min(...b) < .001, 'places', 'the slit: the new piece starts and ends on the two walls\' own last stations');
      const w = Q.WALLS["the light's head"], end = w[w.length - 1], P = Q.LINES["the light's head, neck"].pieces, last = P.reduce((p, q) => q.x > p.x ? q : p); say(Math.abs(last.x - end.b[0]) < 2.2 && Math.abs(last.y - end.t[1] + end.d * .766) < 1.5, 'places', `the head's wall and its last bank piece meet: feet ${f2(Math.abs(last.y - end.t[1] + end.d * .766))} m apart on the screen`); }
    { const dir = path.join(__dirname, '../../../../Assets/_Project/Data/Terrain/StPetersPlan'), N = fs.readdirSync(dir).filter(f => /^Stream_.*asset$/.test(f)), S = N.map(n => { const t = fs.readFileSync(path.join(dir, n), 'utf8'); return [...t.slice(t.indexOf('  Points:'), t.indexOf('  BedZ:')).matchAll(/x: ([-\d.]+), y: ([-\d.]+)/g)].map(m => [+m[1], +m[2]]); }).concat(Q.BROOKS.map(b => b.line));
      for (const [k, B] of Object.entries(Q.BANKS)) for (const c of (B.cuts || []).filter(v => v.brook)) { const R = Q.LINES[k].runs.find(r => r.c === c); for (const [end, y] of [['top', -R.top / 32], ['foot', -R.y / 32]]) { let d = 99; for (const l of S) for (let i = 1; i < l.length; i++) for (let u = 0; u <= 1; u += .05) { const p = [l[i - 1][0] + (l[i][0] - l[i - 1][0]) * u, l[i - 1][1] + (l[i][1] - l[i - 1][1]) * u]; if (Math.abs(p[1] - y) < .2) d = Math.min(d, Math.abs(p[0] - c.x)); } say(d < c.half / 2, 'places', `${k}: the ${end} of the ledge is ${f2(d)} m from the brook's line, as the list has it, and ${f2(c.half)} m wide to each side`); } } }
    { const k = 'main beach', L = Q.LINES[k], n = L.pieces.filter((p, i) => test(Object.assign({}, L, { pieces: L.pieces.filter((q, j) => j !== i) }), Q.BANKS[k]).hole > 0).length; say(n > L.pieces.length * .4, 'fails when broken', `a bank with one piece taken out has a hole: ${n} of its ${L.pieces.length} pieces, the rest lie over their neighbours`);
const e = Q.LIPS['north shore, west'][0], moved = Object.assign({}, e, { line: e.line.map(p => [p[0], p[1] - 6]) }); say(hidden(moved).off > .5, 'fails when broken', 'a lip laid 6 m inland has no drop past it'); }
  },
  rocks() { if (!C.ROCKS) return; for (const f of C.ROCKS.FORMS) for (const stone of C.ROCKS.STONES) { const v = []; let e = ''; const ims = []; for (let q = 0; q < 4; q++) { const b = C.rock(f, { variant: q, stone, tide: 'dry' }), o = globalThis.PxRockIso2.build(f, { variant: q, stone, tide: 'dry' }); v.push(measure({ w: b.w, h: b.h, d: b.albedo }).speck); ims.push(b); const al = globalThis.PxRockIso2.albedo(o); if (b.w !== o.w || b.h !== o.h) e = 'cell size'; const ext = (d) => { const r = [1e9, 1e9, -1, -1]; for (let i = 3; i < d.length; i += 4) if (d[i]) { const x = (i >> 2) % o.w, y = Math.floor((i >> 2) / o.w); r[0] = Math.min(r[0], x); r[1] = Math.min(r[1], y); r[2] = Math.max(r[2], x); r[3] = Math.max(r[3], y); } return r.join(); }; if (ext(al) !== ext(b.albedo)) e = 'the shape reaches further than the kit\'s'; for (let i = 3; i < al.length; i += 4) if (al[i] && !b.albedo[i]) { e = 'part of the kit\'s shape is gone'; break; } } say(!e && Math.max(...v) <= LIMIT.speck.rock, 'rocks', `${f} ${stone}: speckle to ${f2(Math.max(...v))} % ${e}`); } },
  contract() {
    /* faces: rows, bands, flags and vectors the shader reads */
    for (const k of ['red', 'tan', 'soil']) { const { f } = newFace(k, 'SE', 'wall'), I = f.ch._index, N = f.ch._normal, M = f.ch._mask, set = new Set(); let e = ''; for (let i = 0; i < 384 * 288; i++) { const p = i * 4; set.add(I[p]); if (I[p] > 24 || I[p + 1] > 4 || (I[p + 2] !== 0 && I[p + 2] !== 255) || I[p + 3] !== 255 || M[p + 3] !== 255) e = 'index out of range at ' + i; const L2 = Math.hypot(...[0, 1, 2].map(c => N[p + c] / 127.5 - 1)); if (Math.abs(L2 - 1) > .03) e = 'normal not unit at ' + i; } const r = [...set].sort((a, b) => a - b), want = k === 'soil' ? [6, 11] : [0, 5]; if (r.some(v => (v < want[0] || v > want[1]) && v < 18)) e = 'rows ' + r; say(!e && I.length === 384 * 288 * 4, 'contract', `${k} face: rows ${r.join(' ')} ${e}`); }
    /* other painters pass through the wrapper untouched */
    const D = PF.DEF.sandstone, keep = D.paint, a = PF.channels(PF.face('sandstone', 'S', 1, { slope: 'steep', z: 1 }), { index: true }), b = PF.channels.kit.call(PF, PF.face('sandstone', 'S', 1, { slope: 'steep', z: 1 }), { index: true });
    say(['', '_unlit', '_mask', '_normal', '_index'].every(k => BK.sha(a[k]) === BK.sha(b[k])), 'contract', "the kit's own face comes out of the wrapped channels() byte for byte");
    D.paint = C.painter({ skin: 'tan' }); const g = PF.channels(PF.face('sandstone', 'S', 1, { slope: 'wall', z: 1 }), { index: true }); D.paint = keep; say(BK.sha(g._index) === BK.sha(C.face('tan', 'S', 'wall').ch._index), 'contract', "the game's recipe (swap the painter, face, channels, swap back) gives the same face");
    /* rocks: the mask's rim and relief are the kit's own; pieces: a card the rock importer can read, foot points inside the cell */
    { let e = 0, n = 0; for (const f of C.ROCKS.FORMS) { const q = { variant: 3, stone: 'granite', tide: 'wet' }, R = globalThis.PxRockIso2, k = R.build(f, q), km = R.mask(k), w = C.rock(f, q); for (let i = 0; i < km.length; i += 4) if (k.tile.a[i >> 2]) { n++; if (km[i + 1] !== w.mask[i + 1] || km[i + 2] !== w.mask[i + 2]) e++; } } say(!e, 'contract', `rock masks keep the kit's rim and relief on ${n} pixels`); }
    say(Object.keys(C.JOINS.FORMS).every(f => { const q = BK.joinCard(f), v = q.card.stones.sandstone; return v.length === 4 && v.every(s => { const g = s.anchors.footprint.ground; return Number.isInteger(g.x) && Number.isInteger(g.y) && g.x > 0 && g.x < s.cell[0] && g.y > 0 && g.y < s.cell[1] && s.topM > .5 && s.sizeM > .5; }); }), 'contract', 'every join piece has a contract row and a sidecar card');
    /* the one-file painters, in an engine that has nothing but the kit's two scripts, the way the game's baker loads them */
    for (const k of ['red', 'tan', 'soil']) { const vm = require('vm'), box = vm.createContext({}), K = path.join(__dirname, '../px-cliff-face-kit/bake'); for (const f of ['pixelLanguage.js', 'pxCliffFaceRig.js']) vm.runInContext(fs.readFileSync(path.join(K, f), 'utf8'), box); vm.runInContext(BK.painterFile(k), box);
      const rock = k === 'soil' ? 'till' : 'sandstone', q = vm.runInContext(`(function(){ var d = PxCliffFace.DEF['${rock}'], keep = d.paint; d.paint = PxCliffCoursed.painter({courseMin: 9}); try { var b = PxCliffFace.face('${rock}', 'S', 1, {slope: 'wall', z: 1}); return PxCliffFace.channels(b, {index: true}); } finally { d.paint = keep; } })()`, box), w = C.face(k, 'S', 'wall').ch; say(['_index', '_normal', '_mask'].every(m => BK.sha(q[m]) === BK.sha(w[m])), 'contract', `coast11Painter.${k}.js alone, in a bare engine, bakes the same face`); }
    for (const [n, S] of Object.entries(C.LIP.STRIPS)) { const o = T.lip(n), s = C.lip(n, 'summer'), al = new Set(), old = new Set(); for (let i = 3; i < s.rgba.length; i += 4) al.add(s.rgba[i]); for (let i = 3; i < o.d.length; i += 4) old.add(o.d[i]); let gapless = 0; for (let x = 0; x < s.W; x++) if (!s.rgba[(S.line * s.W + x) * 4 + 3]) gapless++; say(s.W === o.w && s.H === o.h && [...al].every(v => old.has(v) || v === 255 || v === 0) && !gapless, 'contract', `${n} ${s.W}x${s.H}, edge row ${S.line}, alphas ${[...al].sort((a, b) => a - b).join(' ')} (main: ${[...old].sort((a, b) => a - b).join(' ')})`); }
    const se = C.LIP_SEASONS; say(['spring', 'summer', 'autumn', 'winter'].every(k => se[k] && se[k].grass.length === 5 && se[k].grass.every(h => /^#[0-9a-f]{6}$/.test(h))) && se.summer.grass.join() === C.LIP.SUMMER.join(), 'contract', 'LipSeasons.json: four seasons of five, summer is main\'s');
    for (const key of Object.keys(C.FLOOR.MAKE)) for (let q = 0; q < 3; q++) { const m = BK.tileMaps(C.floor(key, q), key), o = T.tile(Name(key) + BK.STEP[q]); if (o.w !== 256 || o.h !== 256 || m.row.palettes.length % 5 || m.row.palettes.length > 80 || Object.keys(m.maps).length !== 4) say(false, 'contract', key + BK.STEP[q]); } say(true, 'contract', `${Object.keys(C.FLOOR.MAKE).length} grounds, three steps, four maps, 256 px, names as main`);
    /* memory, as RGBA32: what is replaced against what replaces it */
    const MB = (n) => (n / 1048576).toFixed(2), F = 384 * 288 * 4 * 3 * 15, lp = Object.values(C.LIP.STRIPS).reduce((v, s) => v + s.w * s.h * 4, 0), fl = Object.keys(C.FLOOR.MAKE).length * 3 * 4 * 65536 * 4;
    out.push(`      memory  faces: a skin ${MB(F)} MB, the same as each skin it replaces (15 faces, 3 maps, 384x288) · strips ${MB(lp)} MB, the same · grounds ${MB(fl)} MB, the same · rocks ${MB(C.ROCKS.FORMS.reduce((v, f) => { const b = globalThis.PxRockIso2.build(f, {}); return v + b.w * 8 * b.h * 3 * 4 * 4; }, 0) * 2 * 3)} MB, the same (ten forms, two stones, three dressings)`);
  },
  same(arg) { const run = (o) => new Promise(r => { let s = ''; const c = cp.spawn(process.execPath, [path.join(__dirname, 'bakeCoast11.js'), '--list', '--only', o]); c.stdout.on('data', d => s += d); c.on('close', () => r(s)); }); return Promise.all([run(arg), run(arg)]).then(([a, b]) => { say(a === b, 'same seed, same coast', `${arg}: two bakes, ${a.split('\n').length - 1} pictures, byte for byte`); }); },
  today() {
    const need = {}; const note = (n, ok, v) => { (need[n] = need[n] || []).push([ok, v]); };
    for (const k of ['red', 'tan']) for (const a of ['S', 'SE']) for (const [n, [ok, v]] of Object.entries(faceTests(measure(oldFace(k, a, 'wall').im, true), k))) note(n, ok, `${k} ${a} ${v}`);
    { const l = measure(T.tile('Ledge'), true).avg; for (const k of ['red', 'tan']) { const d = apart(l, measure(oldFace(k, 'S', 'wall').im).avg); note('wall and floor apart', d >= LIMIT.apart, `Ledge is ${f1(d)} from ${k}`); } }
    for (const n of Object.keys(C.LIP.STRIPS)) { const m = measure(T.lip(n)); note('speckle, strips', m.speck <= LIMIT.speck.lip, `${n} ${f1(m.speck)} %`); }
    for (const n of ['Ledge', 'Talus', 'Shelf', 'Shingle', 'Sand', 'Rockweed', 'Musselbed', 'Oysterreef', 'Eelgrass', 'Irishmoss']) { const m = measure(T.tile(n), true), lim = LIMIT.speck[n] || LIMIT.speck.tile; note('speckle, grounds', m.speck <= lim, `${n} ${f1(m.speck)} %`); }
    for (const f of ['Block', 'Erratic', 'Knuckle', 'Slab']) for (const s of ['sandstone', 'granite']) { const im = T.rock(f + '_' + s), m = measure(im); note('speckle, rocks', m.speck <= LIMIT.speck.rock, `${f} ${s} ${f1(m.speck)} %`); }
    for (const [n, v] of Object.entries(need)) { const fails = v.filter(q => !q[0]); say(fails.length > 0, "today's art fails", `${n}: ${fails.length} of ${v.length} fail  (${v.map(q => q[1] + (q[0] ? '' : ' *')).join(', ')})`); }
  },
  prove() {
    const { f, im } = newFace('tan', 'S', 'wall'), copy = () => ({ w: im.w, h: im.h, d: new Uint8ClampedArray(im.d) }), set = (o, x, y, c) => { const i = (y * o.w + x) * 4; o.d[i] = c[0]; o.d[i + 1] = c[1]; o.d[i + 2] = c[2]; }, base = faceTests(measure(im, true), 'tan'), H = globalThis.PxLang.hash2;
    const broke = { 'thick beds': (o) => { for (let y = 0; y < o.h; y += 3) for (let x = 0; x < o.w; x++) set(o, x, y, [120 + y % 7, 80, 50]); }, 'thin dark lines': (o) => { for (let y = 4; y < o.h; y += 11) for (let x = 0; x < o.w; x++) set(o, x, y, [30, 24, 20]); }, 'ruled lines': (o) => { for (let x = 90; x < 170; x++) { for (let e = -4; e < 5; e++) set(o, x, 124 + e, [185, 120, 78]); set(o, x, 124, [49, 48, 45]); } },
      'light is rare': (o) => { for (let i = 0; i < o.d.length; i++) if (i % 4 < 3) o.d[i] = o.d[i] * 1.45; }, 'big shapes': (o) => { for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) set(o, x, y, H(x >> 2, y >> 2, 3) < .5 ? [70, 50, 40] : [190, 130, 85]); }, speckle: (o) => { for (let y = 0; y < o.h; y += 2) for (let x = (y / 2) % 2; x < o.w; x += 9) set(o, x, y, [y % 251, x % 251, 9]); } };
    for (const [n, fn] of Object.entries(broke)) { const o = copy(); fn(o); const t = faceTests(measure(o, true), 'tan')[n]; say(base[n][0] && !t[0], 'fails when broken', `${n}: ${base[n][1]} becomes ${t[1]}`); }
    { const a = tileIm('ledge', 1), w = measure(im).avg, d = apart(measure(a).avg, w); const av = measure(a).avg, t = { w: 256, h: 256, d: a.d.map((v, i) => i % 4 < 3 ? v * w[i % 4] / av[i % 4] : 255) }; say(d >= 30 && apart(measure(t).avg, w) < 30, 'fails when broken', `wall and floor apart: ${f1(d)} becomes ${f1(apart(measure(t).avg, w))}`); }
    { const pl = f.b.tile.coast11.pl, id = new Int16Array(pl.id), n = pl.n; const p2 = Object.assign({}, pl, { id }); for (let y = 287; y >= 4; y--) id[y * n] = id[(y - 4) * n]; const e = (q) => Math.max(...bedRows(q, 0).map((y, i) => Math.abs(y - C.STONE.BEDS.filter((b, k) => k && b.main)[i].y))); say(e(pl) <= 1 && e(p2) > 1, 'fails when broken', `beds carry through: ${e(pl)} px becomes ${e(p2)} px`); }
    { const o = copy(); for (let y = 0; y < o.h; y++) set(o, 383, y, y % 2 ? [255, 255, 255] : [0, 0, 0]); for (let y = 0; y < o.h; y++) set(o, 382, y, y % 2 ? [250, 250, 250] : [5, 5, 5]); say(seam(im).ok && !seam(o).ok, 'fails when broken', 'seams: a changed last column is seen'); }
    { const a = f.ch._index, b = new Uint8ClampedArray(a); b[4000] ^= 1; say(BK.sha(a) !== BK.sha(b), 'fails when broken', 'same seed: one changed byte is seen'); say(BK.sha(C.face('tan', 'S', 'wall').ch._index) === BK.sha(a) && BK.sha(C.face('tan', 'S', 'wall', { seed: 1 }).ch._index) !== BK.sha(a), 'fails when broken', 'same seed: another seed gives another face'); }
  },
};
module.exports = { measure, seam, apart, bedRows, faceTests, LIMIT };
if (require.main === module) {
  const i = process.argv.indexOf('--part');
  if (i > 0) { const [p, arg] = process.argv[i + 1].split(':'); Promise.resolve(PARTS[p](arg)).then(() => { console.log(out.join('\n')); process.exit(bad ? 1 : 0); }); }
  else { const jobs = ['same:faces', 'same:rocks', 'same:joins', 'same:lips,floor', 'same:banks', 'faces:red', 'faces:tan', 'faces:soil', 'floor', 'joins', 'rocks', 'banks', 'places', 'contract', 'today', 'prove', 'lips'], done = []; let at = 0;
    const one = () => { if (at >= jobs.length) return; const k0 = at++, p = jobs[k0]; return new Promise(r => { const c = cp.spawn(process.execPath, [__filename, '--part', p]); let s = ''; c.stdout.on('data', d => s += d); c.stderr.on('data', d => s += d); c.on('close', k => { done[k0] = [p, k, s]; r(); }); }).then(one); };
    Promise.all(Array.from({ length: Math.max(2, require('os').cpus().length) }, one)).then(() => { const r = done; for (const [p, k, s] of r) console.log(`== ${p}\n${s.trim()}`); const n = r.filter(q => q[1]); console.log(n.length ? 'FAILED: ' + n.map(q => q[0]).join(', ') : 'all checks pass'); process.exit(n.length ? 1 : 0); }); }
}
