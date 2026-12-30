'use strict';
/* The whole ferry in one Group: her faces, her lamps' bodies, and what stands on her car deck. o: heading, at, scheme, age, season, bow, stern (ramps), load, tide-free: z of the group is the water she floats on */
const path = require('path'), fs = require('fs'), K = require('../src/kits.cjs'), LO = f => JSON.parse(fs.readFileSync(path.join(__dirname, f)));
const rig = () => K.once('ferry', () => K.room(['new-scotland-1/lib/hbm/ferry/islandFerryIsoRig.js']).IslandFerryIso), mats = s => K.once('fm' + s, () => { const m = rig().matsFor(s); return m.MATS || m; });
const lampFaces = l => K.buoys().BoatLamp.faces(l.kind);
function board(g, o = {}) {
  const F = rig(), h = o.heading || 0, [ax, ay, az] = o.at || [0, 0, 0], z0 = az - F.DWL, a = h * Math.PI / 180, put = (x, y, z) => [ax + x * Math.cos(a) + y * Math.sin(a), ay - x * Math.sin(a) + y * Math.cos(a), z0 + z], st = { rampBow: o.bow || 0, rampStern: o.stern || 0, age: o.age || 'kept', season: o.season || 'none' };
  g.add(F.faceList(st).concat(F.doorFaces(0)), { mats: o.lit ? Object.assign({}, mats(o.scheme || 'coal-black'), { glas: { ramp: ['#b98a45', '#d9a552', '#eec273', '#f6d68c', '#fae4a8'], off: 0 } }) : mats(o.scheme || 'coal-black'), at: [ax, ay, z0], heading: h });
  const LM = K.buoys().BoatLamp.mats(), lamps = LO('lamps.json').lamps; for (const l of lamps) if (!l.inside) g.add(lampFaces(l), { mats: LM, at: put(...l.at), heading: h + l.heading, pitch: l.hung ? 180 : 0 });
  if (o.load && o.load !== 'empty') { const L = LO('loads.json')[o.load].pieces; for (const v of L) { const rev = o.loadReversed, q = K.solid(v.rig, v.variant, v.paint); if (q) { g.add(q.faces, { mats: q.mats, at: put(rev ? -v.x : v.x, rev ? -v.y : v.y, v.z), heading: h + (rev ? 180 : 0) }); continue; } const s = K.vehicle(v.rig, v.variant, v.paint, ((h + v.heading + (rev ? 180 : 0)) % 360 + 360) % 360); g.sprite(s, put(rev ? -v.x : v.x, rev ? -v.y : v.y, v.z), .35); } }
  for (const p of o.people || []) g.sprite(K.person(p.who, p.clip || 'idle', p.cell == null ? 4 : p.cell, p.frame || 0, o.season && o.season !== 'none' ? 'winter' : null), put(...p.at), .3);
  return g; }
module.exports = { rig, mats, board, lampFaces, LO };
