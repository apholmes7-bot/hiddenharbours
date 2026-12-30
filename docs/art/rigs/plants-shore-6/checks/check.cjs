#!/usr/bin/env node
/* Shore plant kit 6: the checks. Node 18+, built-in modules only; each in its own process, about half a minute.
     node checks/check.cjs              all of them; ends with code 1 if any fails
     node checks/check.cjs tide beds    only those named
     node checks/check.cjs --break      damages the rig in memory, one fault a check, and expects every check to fail
   A pass is not proof that a drawing looks right: look at proof/ at 1x. */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), L = require('./lib.cjs');
const load = (f) => vm.runInThisContext(fs.readFileSync(f, 'utf8'), { filename: path.basename(f) });
load(path.join(L.KIT, 'shorePlantRig6.js')); load(path.join(L.KIT, 'bakeShore.js'));
const R = globalThis.ShorePlantRig6, B = globalThis.ShoreBake6, args = process.argv.slice(2), BREAK = args.includes('--break'), only = args.filter(a => !a.startsWith('--'));
const BAKED = ['KnottedWrack', 'SugarKelp', 'IrishMoss', 'BeachPea'], SEA = R.SPECIES.filter(s => s.sea).map(s => s.key), ALL = R.SPECIES.map(s => s.key), V = [0, 1, 2, 3], PIECES = Object.keys(R.PIECES), pc = (x) => (x * 100).toFixed(1) + ' %';
const o = (variant, water, season, stage) => ({ variant, water, season: season || 'summer', stage: stage || 'mature' });
if (args[0] === '--bake' || args[0] === '--bake-twisted') {   // one bake from nothing, as a hash: for the same_seed check
  const box = vm.createContext({ console }); for (const f of ['shorePlantRig6.js', 'bakeShore.js']) { let t = fs.readFileSync(path.join(L.KIT, f), 'utf8'); if (args[0] !== '--bake' && f[0] === 's') t = t.replace('let a = (this.rs =', 'let a = (this.rs = Math.random() * 9 +'); vm.runInContext(t, box, { filename: f }); }
  const h = require('crypto').createHash('sha256'), Bk = box.ShoreBake6, C = Bk.catalog(BAKED); h.update(JSON.stringify(C)); for (const e of C.species.concat(C.pieces.filter(p => p.metres < 5))) for (const ch of Bk.channels) h.update(Bk.page(e, ch)); for (const k of ['Bladderwrack', 'TornMat']) h.update(Bk.floatSheet(k).rgba); console.log(h.digest('hex')); return;
}
let fault = null; const hurt = (name) => fault === name;
/* outline as a set of pixels measured from the root */
const mask = (f) => { const s = new Set(), { w, h, a } = f.v, p = f.mdl.pivot; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (a[y * w + x]) s.add((y - p.y) * 4096 + (x - p.x)); return s; };
const share = (A, C) => { let n = 0; for (const k of A) if (C.has(k)) n++; return n / (A.size + C.size - n); };
/* share of pixels with no neighbour of their own colour, over the eight round each */
function speckle(rgba, w, h, near) {
  let n = 0, lone = 0; const at = (x, y) => { const i = (y * w + x) * 4; return rgba[i + 3] ? (rgba[i] << 16) | (rgba[i + 1] << 8) | rgba[i + 2] : -1; }, N = near === 4 ? [[1, 0], [-1, 0], [0, 1], [0, -1]] : [[1, 0], [-1, 0], [0, 1], [0, -1], [1, 1], [-1, 1], [1, -1], [-1, -1]];
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const c = at(x, y); if (c < 0) continue; n++; if (!N.some(([dx, dy]) => { const X = x + dx, Y = y + dy; return X >= 0 && Y >= 0 && X < w && Y < h && at(X, Y) === c; })) lone++; }
  return [lone, n];
}
const CHECK = {
  tide() {
    /* dry against covered, root on root, the middle of the four variants' shares; the most of any one is told too */
    const lines = [], bad = []; for (const k of SEA) { const s = V.map(v => share(mask(R.frame(k, o(v, -0.85))), mask(R.frame(k, o(v, hurt('tide') ? -0.85 : 1))))), m = Math.max(...s); lines.push(k + ' ' + pc(m)); if (m > 0.35) bad.push(k + ' shares ' + pc(m) + ' of its outline'); }
    return [bad, 'most shared, dry and covered: ' + lines.join(', ')];
  },
  whole() {
    /* covered weed is one picture at every depth that covers it, no pixel of it is painted as water, and every part of it that was drawn is there: nothing is cut off below some height */
    const bad = []; for (const k of SEA.concat(PIECES.filter(p => R.byKey[R.PIECES[p].species].sea && R.PIECES[p].rake !== 'cut'))) for (const v of V) {   // the stubs of a raked bed have one picture for every depth
      const deep = R.TIDE.filter(w => R.poseOf(k, w) === 'covered'), names = new Set(deep.map(w => R.pictureOf(k, o(v, w)))); if (deep.length < 2 || !deep.includes(2)) bad.push(k + ' is not covered at 2 m'); if (names.size !== 1) bad.push(k + ' changes with depth once covered');
      const f = R.frame(k, o(v, 2)), a = f.v.a.slice(); if (hurt('whole')) for (let y = f.mdl.pivot.y - 6; y < f.v.h; y++) a.fill(0, y * f.v.w, (y + 1) * f.v.w); if (f.v.sub.some(x => x)) bad.push(k + ' has water painted on it');
      const { x, y } = f.mdl.pivot; let foot = false; const reach = R.PIECES[k] ? 999 : 7; for (let j = 0; j < f.v.h && !foot; j++) for (let i = 0; i < f.v.w; i++) if (a[j * f.v.w + i] && Math.abs(i - x) <= reach && Math.abs(j - y) <= (R.PIECES[k] ? 999 : 5)) { foot = true; break; } if (!foot) bad.push(k + ' v' + v + ' has lost its foot');
    }
    return [[...new Set(bad)], SEA.length + ' sea plants and their pieces, one covered picture each, whole to the root'];
  },
  told() {
    /* the height each state tells the game, at both ends of the depths it serves: a picture with its wet part painted is never drawn under the water, and from 0.25 m down a whole one is always drawn under it */
    const bad = []; let n = 0; const from = [-9, -0.425, 0.25, 0.75, 1.5], to = [-0.425, 0.25, 0.75, 1.5, 9]; for (const k of ALL.concat(PIECES)) for (const st of k.includes('.') ? ['mature'] : R.STAGE_KEYS) for (const s of ['spring', 'summer', 'winter']) for (const v of [0, 3]) for (let t = 2; t < 5; t++) {
      const q = o(v, R.TIDE[t], s, st), wet = R.frame(k, q).v.sub.some(x => x), m = R.cellOf(k, q).metres + (hurt('told') ? 0.4 : 0); n++; if (wet && t < 4 && to[t] - 1e-6 >= m) bad.push(k + ' ' + st + ' at ' + R.TIDE[t] + ' m is told ' + m + ': its painted water would be drawn under water'); if (!wet && from[t] < m) bad.push(k + ' ' + st + ' at ' + R.TIDE[t] + ' m is told ' + m + ': it would stand dry on top of the water');
    }
    return [bad, n + ' states: painted ones always on top, whole ones always under'];
  },
  beds() {
    /* pieces of one key against each other, middle on middle, best of a small shift; and the longest straight run of rim */
    const bad = []; let most = 0, who = '', run = 0, rwho = '';
    for (const k of PIECES) for (const w of [...new Map(R.TIDE.map(t => [R.poseOf(k, t), t])).values()]) {
      const m = V.map(v => mask(R.frame(k, o(hurt('beds') ? 0 : v, w)))); for (let a = 0; a < 4; a++) for (let b = a + 1; b < 4; b++) { const s = share(m[a], m[b]); if (s > most) { most = s; who = k; } if (s > 0.6) bad.push(k + ' v' + a + ' and v' + b + ' share ' + pc(s)); }
      for (const v of V) { const f = R.frame(k, o(v, w)), r = edgeRun(f); if (r[0] > run) { run = r[0]; rwho = k + ' v' + v + ' ' + f.mdl.pose; } if (r[0] > 6) bad.push(k + ' v' + v + ' ' + f.mdl.pose + ' has a straight edge of ' + r[0] + ' px, ' + r[1]); }
    }
    return [bad, 'most shared ' + pc(most) + ' (' + who + '); longest straight edge ' + run + ' px (' + rwho + ')'];
    /* the rim, not the inside: rows or columns where ink meets clear on the piece's outer outline */
    function edgeRun(f) {
      const { w, h, a } = f.v, top = [], bot = [], lef = [], rig = []; for (let x = 0; x < w; x++) { let t = -1, b = -1; for (let y = 0; y < h; y++) if (a[y * w + x]) { if (t < 0) t = y; b = y; } top.push(t); bot.push(b); } for (let y = 0; y < h; y++) { let t = -1, b = -1; for (let x = 0; x < w; x++) if (a[y * w + x]) { if (t < 0) t = x; b = x; } lef.push(t); rig.push(b); }
      let best = [0, '']; for (const [n, e] of [['top', top], ['bottom', bot], ['left', lef], ['right', rig]]) { let r = 1; for (let i = 1; i < e.length; i++) { r = e[i] >= 0 && e[i] === e[i - 1] ? r + 1 : 1; if (r > best[0]) best = [r, n + ' at ' + i]; } } return best;
    }
  },
  repeat() {
    /* 30 x 30 m of flats: beds of three sizes and singles, laid by a seeded scatter that never puts a picture down within 4 m of itself. Told: how many pieces, how close the closest twins lie */
    const r = L.mulberry(1964), put = [], kinds = [['bed5', 60, 26], ['bed3', 40, 60], ['bed2', 22, 90], ['', 10, 420]], sp = ['KnottedWrack', 'Bladderwrack', 'Eelgrass', 'IrishMoss'], S = 30 * 32; let miss = 0;
    for (const [b, rad, n] of kinds) for (let i = 0; i < n; i++) for (let t = 0; t < 60; t++) {
      const x = r() * S, y = r() * S; if (put.some(p => Math.hypot(p.x - x, (p.y - y) * 1.5) < (p.rad + rad) * 0.62)) continue;
      const key = sp[Math.floor(x / S * 2) + 2 * Math.floor(y / S * 2)], k = b ? key + '.' + b : key, stages = b ? ['mature'] : R.STAGE_KEYS, opts = []; for (const st of stages) for (const v of V) { const name = k + '|' + st + '|' + v; if (hurt('repeat') || put.every(p => p.name !== name || Math.hypot(p.x - x, p.y - y) >= 128)) opts.push(name); }
      if (!opts.length) { miss++; continue; } put.push({ x, y, rad, name: opts[Math.floor(r() * (hurt('repeat') ? 1 : opts.length))] }); break;
    }
    let near = 1e9; const bad = []; for (let i = 0; i < put.length; i++) for (let j = 0; j < i; j++) if (put[i].name === put[j].name) near = Math.min(near, Math.hypot(put[i].x - put[j].x, put[i].y - put[j].y) / 32); if (near < 4) bad.push('one picture twice within ' + near.toFixed(1) + ' m'); if (put.length < 300) bad.push('only ' + put.length + ' plants found room');
    return [bad, put.length + ' pieces on 30 x 30 m, the closest twins ' + near.toFixed(1) + ' m apart; ' + miss + ' places left bare for want of a fresh picture'];
  },
  speckle() {
    const bad = [], told = []; for (const k of ALL.concat(PIECES)) { let a = 0, n = 0, a4 = 0; for (const t of new Set(R.TIDE.map(w => R.poseOf(k, w)))) for (const s of ['spring', 'summer', 'autumn', 'winter']) for (const v of V) { const f = R.frame(k, Object.assign(o(v, null, s), { pose: t })), u = R.view(f, 'unlit'); if (hurt('speckle')) for (let i = 0; i < u.length; i += 20) u[i] ^= 5 + i % 7; const q = speckle(u, f.v.w, f.v.h), q4 = speckle(u, f.v.w, f.v.h, 4); a += q[0]; n += q[1]; a4 += q4[0]; } if (a / n > 0.07) bad.push(k + ' ' + pc(a / n)); told.push([a / n, a4 / n, k]); }
    told.sort((x, y) => y[0] - x[0]); return [bad, 'worst: ' + told.slice(0, 4).map(t => t[2] + ' ' + pc(t[0])).join(', ') + ' (counting only the four sides: up to ' + pc(Math.max(...told.map(t => t[1]))) + ')'];
  },
  flat() {
    /* no outline: the rim is no darker than one tone below the inside on the whole, and few rim pixels take the darkest tone. No dither: no checkerboard of two tones (the old floating weed, which is dithered, has one at 0.9 to 3.8 % of its pixels; thin blades that cross make a few by themselves). One pixel size: alpha is 0 or 255, and the tones are the ramps' own */
    const bad = []; let worst = 0, who = '', chk = 0;
    for (const k of ALL.concat(PIECES)) { let rim = 0, rn = 0, ins = 0, n = 0, dith = 0, full = 0; for (const t of new Set(R.TIDE.map(w => R.poseOf(k, w)))) for (const v of V) {
      const f = R.frame(k, Object.assign(o(v, null), { pose: t })), { w, h, a, band, rid } = f.v, u = R.view(f, 'unlit'), at = (x, y) => x >= 0 && y >= 0 && x < w && y < h && a[y * w + x], set = new Set(f.mdl.ramps.flat().map(c => c.join())); for (let i = 3; i < u.length; i += 4) if (u[i] !== 0 && u[i] !== 255) full++;
      for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = y * w + x; if (!a[i]) continue; if (!f.v.sub[i] && !set.has([u[i * 4], u[i * 4 + 1], u[i * 4 + 2]].join())) full++; const b = hurt('flat') && !(at(x - 1, y) && at(x + 1, y) && at(x, y - 1) && at(x, y + 1)) ? 0 : band[i], out = !(at(x - 1, y) && at(x + 1, y) && at(x, y - 1) && at(x, y + 1)); if (out) { rim += b; rn++; } else { ins += b; n++; }
        if (x > 0 && y > 0 && at(x - 1, y) && at(x, y - 1) && at(x - 1, y - 1)) { const p = i - 1, q = i - w, d = i - w - 1, c = (j) => rid[j] * 8 + band[j]; if (c(i) === c(d) && c(p) === c(q) && c(i) !== c(p) && x > 1 && at(x - 2, y) && at(x - 2, y - 1) && c(i - 2) === c(i) && c(i - w - 2) === c(q)) dith++; } } }
      const gap = n ? ins / n - rim / rn : 0; if (gap > worst) { worst = gap; who = k; } if (gap > 1) bad.push(k + ' has a dark rim, ' + gap.toFixed(2) + ' tones below its inside'); if (dith / (rn + n) > 0.008) bad.push(k + ' has a checkerboard, ' + dith + ' places'); chk = Math.max(chk, dith / (rn + n)); if (full) bad.push(k + ' has ' + full + ' pixels that are not one of its tones or not whole'); }
    return [bad, 'the darkest rim is ' + worst.toFixed(2) + ' tones under its inside (' + who + '); most checkerboard ' + pc(chk)];
  },
  colour() {
    /* a wrack's tones: attached, afloat, washed up, in a bed, in the line. Every one of the six tones must be the same hex */
    const bad = [], tones = (f, key) => { const u = R.view(f, 'unlit'), s = new Set(), ok = new Set(R.WEED[key].map(h => L.h2r(h).join())); let n = 0, inR = 0; for (let i = 0; i < u.length; i += 4) if (u[i + 3] && !f.v.sub[i / 4]) { n++; const c = [u[i], u[i + 1], u[i + 2]].join(); if (ok.has(c)) { inR++; s.add(c); } } return [inR / n, s.size]; }, told = [];
    for (const [name, key, f] of [['knotted wrack dry', 'KnottedWrack', R.frame('KnottedWrack', o(0, -0.85))], ['its bed', 'KnottedWrack', R.frame('KnottedWrack.bed3', o(0, -0.85))], ['its drape', 'KnottedWrack', R.frame('KnottedWrack.drape3', o(0, -0.85))], ['covered', 'KnottedWrack', R.frame('KnottedWrack', o(0, 2))], ['washed up', 'KnottedWrack', R.loose('washed', 'wisp', { variant: 0 })], ['a scrap', 'KnottedWrack', R.loose('scrap', 0)], ['bladderwrack dry', 'Bladderwrack', R.frame('Bladderwrack', o(0, -0.85))], ['afloat', 'Bladderwrack', R.loose('float', 'Bladderwrack', { variant: 1 })], ['kelp dry', 'SugarKelp', R.frame('SugarKelp', o(0, -0.85))], ['kelp afloat', 'SugarKelp', R.loose('float', 'SugarKelp', { variant: 0 })], ['eelgrass', 'Eelgrass', R.frame('Eelgrass', o(0, -0.85))], ['eelgrass afloat', 'Eelgrass', R.loose('float', 'Eelgrass', { variant: 0 })]]) { const [q, n] = tones(f, hurt('colour') ? 'SeaLettuce' : key); if (q < 1) bad.push(name + ': ' + pc(1 - q) + ' of it is in another colour'); told.push(n); }
    const cliff = ['#252920', '#343220', '#463d20', '#5e5122', '#7d6a3a', '#968049']; if (R.WEED.KnottedWrack.join() !== cliff.join()) bad.push('knotted wrack has left the cliff-foot rockweed tones');
    const line = R.loose('line', 0), u = R.view(line, 'unlit'), own = new Set(R.WEED.KnottedWrack.concat(R.WEED.Bladderwrack).map(h => L.h2r(h).join())); let n = 0, w = 0; for (let i = 0; i < u.length; i += 4) if (u[i + 3]) { n++; if (own.has([u[i], u[i + 1], u[i + 2]].join())) w++; }
    return [bad, 'twelve drawings use only their own plant\'s six tones; ' + pc(w / n) + ' of a wrack-line piece is the two wracks\' own tones (the rest is kelp, eelgrass and bleached straw)'];
  },
  size() {
    /* no single plant wider or taller than 5.1's table. Width on the screen; height as rise over the root for what stands, as length on the ground for what lies */
    const bad = [], told = []; for (const s of R.SPECIES) { let W = 0, H = 0, D = 0; for (const p of new Set(R.TIDE.map(w => R.poseOf(s.key, w)))) for (const v of V) for (const se of R.SEASONS) { const f = R.frame(s.key, Object.assign(o(v, null, se), { pose: p })), c = f.v; W = Math.max(W, c.w - 2); H = Math.max(H, f.mdl.hmax); D = Math.max(D, (c.h - 1 - f.mdl.pivot.y) / R.SE); } if (hurt('size')) W *= 1.5; const len = Math.max(s.h, s.w); if (W > s.w) bad.push(s.key + ' is ' + W + ' px wide, true size ' + s.w); if (H > s.h + 0.5 && !(s.sea && s.h < R.COVER_TOP)) bad.push(s.key + ' stands ' + H.toFixed(0) + ' px, true size ' + s.h); if (D > len) bad.push(s.key + ' lies ' + D.toFixed(0) + ' px down the shore, true length ' + len); told.push(s.key + ' ' + W + '/' + s.w); }
    return [bad, 'width drawn / true: ' + told.join(', ')];
  },
  anchors() {
    const bad = []; let n = 0, least = 360; for (const k of Object.keys(R.LOOSE.float)) R.LOOSE.float[k].size.forEach((_, v) => { for (const row of R.FLOAT_ROWS) {
      const f = R.loose('float', k, { variant: v, row }), A = f.anchors, [cw, ch] = R.LOOSE.float[k].cell, on = (p) => p[0] >= 0 && p[1] >= 0 && p[0] < f.v.w && p[1] < f.v.h && f.v.a[p[1] * f.v.w + p[0]]; n++; if (f.v.w !== cw || f.v.h !== ch) bad.push(k + ' ' + v + ' is not its cell size'); if (f.mdl.over) bad.push(k + ' ' + v + ' is cut by its cell: ' + f.mdl.over); if (hurt('anchors')) A.snags.forEach(s => { s.px = [0, 0]; });
      if (!on(A.buoy.px)) bad.push(k + ' ' + v + ': the float point is off the shape'); if (A.snags.length < 2 || A.snags.length > 3) bad.push(k + ' ' + v + ': ' + A.snags.length + ' snag tips'); for (const s of A.snags.concat(A.dragTail)) if (!on(s.px)) bad.push(k + ' ' + v + ': a tip is off the shape');
      for (let i = 0; i < A.snags.length; i++) for (let j = 0; j < i; j++) { let d = Math.abs(Math.atan2(A.snags[i].m[1], A.snags[i].m[0]) - Math.atan2(A.snags[j].m[1], A.snags[j].m[0])) * 180 / Math.PI; if (d > 180) d = 360 - d; least = Math.min(least, d); if (d < 60) bad.push(k + ' ' + v + ': two snag tips ' + d.toFixed(0) + ' degrees apart'); } } });
    return [[...new Set(bad)], n / 3 + ' drawings in three colour rows; the closest two snag tips are ' + least.toFixed(0) + ' degrees apart'];
  },
  memory() {
    const C = cat(), by = {}; let sum = 0; for (const e of C.species.concat(C.pieces)) { const m = B.bytes(e), k = e.species || e.key; by[k] = by[k] || [0, 0]; by[k][e.kind ? 1 : 0] += m; sum += m; for (const p of e.pages) if (p.w > 2048 || p.h > 2048) bad.push(e.key + ' has a page over 2048'); } var bad = bad || []; const lo = B.bytes(C.loose) + Object.keys(R.LOOSE.float).reduce((a, k) => { const q = R.LOOSE.float[k]; return a + q.cell[0] * q.size.length * q.cell[1] * 3 * 4; }, 0); sum += lo; if (hurt('memory')) sum *= 2; if (sum > 85e6) bad.push('the kit takes ' + (sum / 1e6).toFixed(1) + ' MB, over 85');
    const M = (x) => (x / 1e6).toFixed(2); return [bad, 'total ' + M(sum) + ' MB of 85. ' + Object.keys(by).map(k => k + ' ' + M(by[k][0]) + (by[k][1] ? ' + pieces ' + M(by[k][1]) : '')).join(', ') + ', loose weed ' + M(lo)];
  },
  nothing_lost() {
    const bad = [], C = { species: ALL.map(k => B.species(k)) }, OLD = ['SugarKelp', 'IrishMoss', 'Eelgrass', 'KnottedWrack', 'Bladderwrack', 'SeaLettuce', 'Cordgrass', 'Glasswort', 'SaltmeadowHay', 'BlackRush', 'Cattail', 'Threesquare', 'MarramGrass', 'BeachPea'], table = JSON.parse(fs.readFileSync(path.join(L.RIGS, 'plants/catalog.json'), 'utf8')).species; let n = 0, uniq = 0;
    for (const k of OLD) { const e = C.species.find(s => s.key === k), was = table.find(s => s.key === k); if (!e) { bad.push(k + ' is missing'); continue; } const have = new Set(e.cells.map(c => [c.stage, c.season, c.variant, c.tide].join())); if (hurt('nothing_lost')) have.delete(have.values().next().value); for (const c of was.cells) { n++; if (!have.has([c.stage, c.season, c.variant, c.tide].join())) bad.push(k + ' has no answer for ' + [c.stage, c.season, c.variant, c.tide]); } uniq += e.pictures; if (e.habitat !== was.habitat || e.standingHeightM !== was.standingHeightM || e.family !== was.family) bad.push(k + ' has changed its habitat, height or family'); for (const c of e.cells) if (c.x < 0 || c.y < 0 || c.x + c.w > e.pages[0].w || c.y + c.h > e.pages[0].h) bad.push(k + ' has a cell off its page'); }
    for (const e of C.species) if (new Set(e.cells.map(c => [c.stage, c.season, c.variant, c.tide].join())).size !== 240) bad.push(e.key + ' does not answer 240 states'); return [bad, n + ' states of the 14 plants all answered, by ' + uniq + ' pictures; ' + (C.species.length - 14) + ' new plants beside them'];
  },
  async same_seed() {
    /* two bakes from nothing, in two fresh processes side by side: the catalog and every map of every page */
    const run = (twist) => new Promise(done => { let t = ''; const c = require('child_process').spawn(process.execPath, [__filename, twist ? '--bake-twisted' : '--bake']); c.stdout.on('data', d => { t += d; }); c.on('close', () => done(t.trim())); });
    const [a, b] = await Promise.all([run(false), run(hurt('same_seed'))]), text = fs.readFileSync(path.join(L.KIT, 'shorePlantRig6.js'), 'utf8') + fs.readFileSync(path.join(L.KIT, 'bakeShore.js'), 'utf8'), bad = a === b && a.length === 64 ? [] : ['two bakes differ'];
    if (/Math\.random|Date\b|performance|require\(|import\s/.test(text.replace(/\/\*[\s\S]*?\*\//g, ''))) bad.push('the rig reads a clock, a random number or a package'); return [bad, 'two bakes byte for byte equal, ' + a.slice(0, 12)];
  },
  kept() {
    /* the lists that stand in this folder are the ones this rig gives; and the floating kit is what its reader takes: 4 kinds, 14 drawings, the old cells, three rows, a drawn size close to the ink's */
    const K = require('../bake.cjs'), bad = [], D = K.driftWeed(), J = JSON.parse(D.text), old = JSON.parse(fs.readFileSync(path.join(L.REPO, 'Assets/_Project/Art/Sprites/Shore/Drift/DriftWeed.json'), 'utf8')), read = (f) => fs.readFileSync(path.join(L.KIT, f), 'utf8') + (hurt('kept') ? ' ' : ''); let told = '';
    if (read('catalog.json') !== K.catalogText(cat())) bad.push('catalog.json is not what the rig gives: run node bake.cjs'); if (read('loose/DriftWeed.json') !== D.text) bad.push('loose/DriftWeed.json is not what the rig gives: run node bake.cjs');
    for (const k of Object.keys(D.sheets)) { const p = L.readPng(path.join(L.KIT, 'loose', k + '.png')), S = B.floatSheet(k); if (!p) told = ' (the sheets here are LFS pointers, not looked at)'; else if (Buffer.compare(Buffer.from(p.rgba), Buffer.from(S.rgba))) bad.push('loose/' + k + '.png is not what the rig draws'); }
    for (const k of Object.keys(old.species)) { const a = old.species[k], b = J.species[k]; if (!b) { bad.push(k + ' is missing'); continue; } for (const q of ['sheet', 'cellW', 'cellH', 'cols', 'rows']) if (a[q] !== b[q]) bad.push(k + ' has another ' + q); if (a.variants.length !== b.variants.length) bad.push(k + ' has another count of drawings'); if (a.variants.some((v, i) => !b.variants[i] || v.params.sizeM !== b.variants[i].params.sizeM)) bad.push(k + ' has other sizes, and the game pins them');
      b.variants.forEach((v, i) => { const f = R.loose('float', k, { variant: i }); let x0 = 99, x1 = 0, y0 = 99, y1 = 0; for (let y = 0; y < f.v.h; y++) for (let x = 0; x < f.v.w; x++) if (f.v.a[y * f.v.w + x]) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); } const m = Math.max(x1 - x0 + 1, (y1 - y0 + 1) / R.SE) / 32; if (Math.abs(m / v.params.sizeM - 1) > 0.25) bad.push(k + ' ' + i + ' says ' + v.params.sizeM + ' m and is drawn ' + m.toFixed(2)); }); }
    /* the owner's rulings go along word for word, and every point is where the game will take it: in the cell, no further out than the drawn size, the same in pixels and in metres */
    if (JSON.stringify(J._ruled) !== JSON.stringify(old._ruled)) bad.push('the rulings on the floating weed are not the old file\'s'); if (/"_confirm"/.test(D.text)) bad.push('an open question stands in DriftWeed.json');
    for (const k of Object.keys(J.species)) for (const v of J.species[k].variants) { if (v.snags.length < 1 || v.snags.length > 3) bad.push(k + ' ' + v.cell + ' has ' + v.snags.length + ' snag tips'); for (const a of v.snags.concat([v.dragTail])) { const x = (a.px[0] - v.buoy.px[0]) / 32, y = (a.px[1] - v.buoy.px[1]) / 32; if (a.px[0] < 0 || a.px[1] < 0 || a.px[0] >= J.species[k].cellW || a.px[1] >= J.species[k].cellH || Math.hypot(x, y) > v.params.sizeM || Math.abs(a.m[0] - x) > 1e-3 || Math.abs(a.m[1] * J.y_foreshorten - y) > 1e-3) bad.push(k + ' ' + v.cell + ' has a point off its drawing'); } }
    return [bad, 'catalog.json and loose/ are what this rig gives; the floating kit has the old kinds, cells, rows and rulings' + told];
  },
  line() {
    /* the wrack line: any piece can follow any other, so a run of forty never needs the same piece within four, and every join is closed */
    const bad = []; const f = R.LOOSE.line.map((_, i) => R.loose('line', i)); f.forEach((q, i) => { for (const e of [q.from, q.to]) { let d = 1e9; for (let y = 0; y < q.v.h; y++) for (let x = 0; x < q.v.w; x++) if (q.v.a[y * q.v.w + x]) d = Math.min(d, Math.hypot(x - e[0], y - e[1])); if (d > (hurt('line') ? -1 : 7)) bad.push('piece ' + i + ' ends ' + d.toFixed(1) + ' px short of its join'); } if (q.to[0] <= q.from[0]) bad.push('piece ' + i + ' runs backward'); }); const m = f.map(mask); let s = 0; for (let i = 0; i < 8; i++) for (let j = 0; j < i; j++) s = Math.max(s, share(m[i], m[j])); if (s > 0.6) bad.push('two pieces share ' + pc(s)); if (f.length < 8) bad.push('fewer than eight pieces'); return [bad, f.length + ' pieces, ' + Math.min(...R.LOOSE.line.map(q => q.len)) + ' to ' + Math.max(...R.LOOSE.line.map(q => q.len)) + ' m; the two most alike share ' + pc(s)];
  },
};
/* every check at once, one process each, when none is named */
if (!only.length) {
  const { spawn } = require('child_process'), order = Object.keys(CHECK), slow = ['same_seed', 'speckle', 'kept', 'beds', 'flat'], queue = slow.concat(order.filter(k => !slow.includes(k) && k !== 'memory')), text = { memory: '' };   /* memory and kept both need the whole catalog: one process makes it once */ let live = 0, wrong = 0; const most = Math.max(1, Math.min(6, require('os').cpus().length));
  const next = () => { while (live < most && queue.length) { const k = queue.shift(), c = spawn(process.execPath, [__filename].concat(k === 'kept' ? ['memory', 'kept'] : [k], args)); live++; text[k] = ''; c.stdout.on('data', d => { text[k] += d; }); c.stderr.on('data', d => { text[k] += d; }); c.on('close', code => { live--; const f = (text[k].match(/^(FAIL|BLIND)/gm) || []).length; wrong += f || (code ? 1 : 0); text[k] = text[k].split('\n').filter(q => q && !/^(all \d+ |\d+ of \d+ )/.test(q)).join('\n'); next(); }); } if (!live && !queue.length) { order.forEach(k => text[k] && console.log(text[k])); console.log(wrong ? wrong + ' of ' + order.length + ' failed' : 'all ' + order.length + (BREAK ? ' checks fail when broken, as they should' : ' passed')); process.exit(wrong ? 1 : 0); } };
  next(); return;
}
let _c = null; const cat = () => _c || (_c = B.catalog());
const names = Object.keys(CHECK).filter(k => !only.length || only.includes(k)); let failed = 0;
(async () => {
  for (const k of names) {
    if (BREAK) { fault = k; R.clearCache(); const [bad] = await CHECK[k](); fault = null; R.clearCache(); console.log((bad.length ? 'ok    ' : 'BLIND ') + k + (bad.length ? ': fails when broken (' + bad[0] + ')' : ': still passes when broken')); if (!bad.length) failed++; continue; }
    const t0 = process.hrtime.bigint(), [bad, told] = await CHECK[k](); if (args.includes('--time')) console.log('        ' + k + ' took ' + (Number(process.hrtime.bigint() - t0) / 1e9).toFixed(1) + ' s'); console.log((bad.length ? 'FAIL  ' : 'pass  ') + k + ': ' + told); bad.slice(0, 12).forEach(b => console.log('        ' + b)); if (bad.length > 12) console.log('        and ' + (bad.length - 12) + ' more'); if (bad.length) failed++;
  }
  console.log(failed ? failed + ' of ' + names.length + ' failed' : 'all ' + names.length + (BREAK ? ' checks fail when broken, as they should' : ' passed')); process.exit(failed ? 1 : 0);
})();
