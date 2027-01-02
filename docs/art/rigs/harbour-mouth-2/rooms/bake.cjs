'use strict';
/* room pictures, partition strips and plan files, in the form of ../../cumberland-rooms-1. node rooms/bake.cjs [--out dir]
   Furniture is the kits' own; a fitting whose picture ../../resort-and-harbour-fittings-1/pictures does not hold yet (our options) is written to rooms/pieces. */
const fs = require('fs'), path = require('path'), crypto = require('crypto'), R = require('./plans.cjs'), H = R.H, P = require('../../cumberland-rooms-1/lib/plan.cjs'), F = require('../../cumberland-rooms-1/lib/planfile.cjs');
const sha = b => crypto.createHash('sha256').update(b).digest('hex'), THEIRS = path.resolve(__dirname, '../../resort-and-harbour-fittings-1/pictures');
const bake = out => { const files = {}, man = { rooms: {}, pieces: {} }, put = (f, b) => { files[f] = b; return { file: 'rooms/' + f, sha256: sha(b) }; };
  for (const b of R.all) { const sheets = {};
    for (const n of Object.keys(b.levels)) {
      for (const i of P.items(b, n)) if (i.kk.startsWith('rf:')) for (const lit of i.lamp ? [0, 1] : [0]) { const key = i.kk.slice(3), nm = F.picName(key, H.strip(i.o), i.f) + (lit ? '_lit' : ''); if (man.pieces[nm] || fs.existsSync(path.join(THEIRS, nm + '.png'))) continue; const s = H.sprite('rf:' + key, null, Object.assign({}, H.strip(i.o), lit ? { lit: 1 } : {}), i.f); man.pieces[nm] = { ...put('pieces/' + nm + '.png', H.png(s.w, s.h, s.rgba)), size: [s.w, s.h], pivot: [s.px, s.py] }; }
      const r = H.rooms().render(P.level(b, n), 4), nm = 'HbmRoom_' + b.id + (n === 'ground' ? '' : '_' + n), row = { building: b.record, storey: n, ...put('sheets/' + nm + '.png', H.png(r.w, r.h, r.rgba)), size: [r.w, r.h], pivot: [r.px, r.py], strips: null };
      if (r.strips.length) { let X = 0, Y = 0, hh = 0, W = 0; const at = []; for (const q of r.strips.slice().sort((p, q) => q.h - p.h || p.x - q.x)) { if (X + q.w > 1024 && X) { X = 0; Y += hh + 1; hh = 0; } at.push([q, X, Y]); X += q.w + 1; W = Math.max(W, X - 1); hh = Math.max(hh, q.h); } const h = Y + hh, px = new Uint8Array(W * h * 4), list = []; for (const [q, x, y] of at) { for (let v = 0; v < q.h; v++) px.set(q.rgba.subarray(v * q.w * 4, (v + 1) * q.w * 4), ((v + y) * W + x) * 4); list.push({ id: q.id, rect: [x, y, q.w, q.h], pivot: [r.px - q.x, r.py - q.y], sortsAt: P.r3(q.n) }); } row.strips = { ...put('sheets/' + nm + '_parts.png', H.png(W, h, px)), size: [W, h], pieces: list }; }
      man.rooms[nm] = row; sheets[n] = [row.file.slice(6)].concat(row.strips ? [row.strips.file.slice(6)] : []); }
    const p = F.plan(b, sheets); man.rooms['HbmRoom_' + b.id].plan = put('plan/' + b.id + '.plan.json', Buffer.from(F.tight(p))).file; }
  files['manifest.json'] = Buffer.from(JSON.stringify({ about: 'Pictures 32 px to the metre; pivot in pixels from the upper left is the building’s own ground point lifted by its floor. A strip is a partition that stands before whoever is behind it: it sorts at sortsAt metres up the screen. Plan files: house metres, as cumberland-rooms-1.', ...man }, null, 1) + '\n');
  if (out) for (const [f, b] of Object.entries(files)) { fs.mkdirSync(path.dirname(path.join(out, f)), { recursive: true }); fs.writeFileSync(path.join(out, f), b); } return files; };
if (require.main === module) { const i = process.argv.indexOf('--out'), f = bake(i > 0 ? process.argv[i + 1] : __dirname); console.log(Object.keys(f).length + ' files'); }
module.exports = { bake };
