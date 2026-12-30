'use strict';
/* kits.cjs: the kits as they are on disk, read only. The plan files say where things stand; the kits' own plan code (loaded unmodified) says what a
   plan file is silent about: how a piece is mounted, how high it is, the rect of a piece that blocks nothing, a colourway left to its default. */
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = path.resolve(__dirname, '..'), RIGS = path.resolve(HERE, '..'), ROOT = path.resolve(RIGS, '../../..'), R = 'docs/art/rigs/';
const json = (f) => JSON.parse(fs.readFileSync(path.join(RIGS, f), 'utf8'));
const has = (f) => fs.existsSync(path.join(ROOT, f));
const once = (f) => { let v; return () => v || (v = f()); };
const stp = once(() => ({ P: require(path.join(RIGS, 'st-peters-rooms-1/lib/plan.cjs')), A: require(path.join(RIGS, 'st-peters-rooms-1/lib/all.cjs')) }));
const cmb = once(() => ({ P: require(path.join(RIGS, 'cumberland-rooms-1/lib/plan.cjs')), A: require(path.join(RIGS, 'cumberland-rooms-1/lib/all.cjs')), F: require(path.join(RIGS, 'cumberland-rooms-1/lib/planfile.cjs')) }));
const nmc = once(() => {
  const S = require(path.join(RIGS, 'nmc-rooms-1/lib/scene.cjs')), ctx = S.load();
  return { S, ctx, PLANS: Object.fromEntries(Object.values(ctx.NmcRooms.PLANS).map((s) => [s.id, s])) };
});
const man = once(() => {
  const nm = json('nmc-rooms-1/manifest.json'), by = (L) => Object.fromEntries(L.map((p) => [p.name, p]));
  return {
    home: json('home-furniture-1/manifest.json').pieces, rf: json('resort-and-harbour-fittings-1/manifest.json').pictures, shop: by(nm.pieces), nmcRooms: by(nm.rooms),
    stpRooms: json('st-peters-rooms-1/manifest.json').rooms, rooms: Object.assign({}, json('cumberland-rooms-1/manifest.json').rooms, json('rice-point-rooms-1/manifest.json').rooms),
  };
});
const FRAME = { south: 4, east: 2, west: 6, north: 0 }, LETTER = { south: 'S', east: 'E', west: 'W', north: 'N' };
const TAVERN = ['Assets/_Project/Art/Sprites/Interiors/Props/Tavern', 'Assets/_Project/Art/Sprites/Buildings/Tavern/Interior'];
/* the shop kit's own way of naming a picture: the goods, then five letters of a hash of the options */
function shopName(key, o, L) {
  const q = Object.assign({}, o); delete q.id; delete q.z;
  const h = crypto.createHash('sha256').update(JSON.stringify(Object.keys(q).sort().map((k) => [k, q[k]]))).digest('hex').slice(0, 5);
  return ['sf', key, q.goods || q.trade || null, Object.keys(q).length ? h : null, L].filter(Boolean).join('_');
}
/* the picture of a row: its name, where the file is, and what its manifest says. A picture nobody has baked keeps its name and has file null */
function picture(kit, key, way, options, faces, given) {
  const M = man(), L = LETTER[faces], of = (name, file, q) => Object.assign({ name, file: file && has(file) ? file : null, frames: 1, size: null, pivot: null }, q || {});
  if (kit === 'home-furniture-1') {
    const b = (M.home[key] || { baked: {} }).baked[way], n = 'Home_' + key + '_' + way;
    return b ? of(n, R + 'home-furniture-1/' + b.sheet, { frames: 8, size: b.cell, pivot: b.pivot }) : of(n, null, { frames: 8 });
  }
  if (kit === 'resort-and-harbour-fittings-1') { const q = M.rf[given]; return of(given, R + kit + '/pictures/' + given + '.png', q ? { size: q.size, pivot: q.pivot } : {}); }
  if (kit === 'shop-fittings-1') { const n = given || shopName(key, options, L), q = M.shop[n]; return of(n, R + kit + '/pictures/' + n + '.png', q ? { size: [q.w, q.h], pivot: q.pivotPx } : {}); }
  if (kit === 'appliance-kit') return of('Appliance_' + key, 'Assets/_Project/Art/Resources/Appliances/Appliance_' + key + '.png', { frames: 8, inGame: true });
  if (kit === 'tavern-flat-and-bar-kit') { const n = 'SetPiece_tavern_' + key, d = TAVERN.find((s) => has(s + '/' + n + '.png')); return of(n, d ? d + '/' + n + '.png' : null, { frames: 8, inGame: true }); }
  if (kit === 'cmb-course-kit') { const n = 'CmbCourse_' + key + '_d' + { S: 4, W: 2, E: 6, N: 0 }[L]; return of(n, 'Assets/_Project/Art/Sprites/Cumberland/Course/' + n + '.png', { inGame: true }); }
  throw new Error('no such kit: ' + kit);
}
module.exports = { HERE, RIGS, ROOT, R, json, stp, cmb, nmc, man, picture, shopName, FRAME, LETTER, has };
