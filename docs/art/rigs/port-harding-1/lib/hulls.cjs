'use strict';
/* hulls.cjs - the fishing fleet of East Point as cells, at any heading, afloat or hauled out.

     const H = require('./hulls.cjs');
     H.makeHull(kind, heading, { scheme, state, tide, bed, dry, bottom, lift, winter, wear, rig, variant, under, name })  -> a cell
     H.cached(kind, heading, opts, dir)      the same, kept as PNG + JSON in `dir` (default ./cells), drawn once
     H.kinds()   H.schemes(kind)   H.facts(kind)   H.at(cell, [x, y, z])
     node hulls.cjs list | facts | draw <kind> <heading> [scheme] [state]      sheets, checks and times: hullsSheet.cjs

   A cell is new-scotland-1's: { name, w, h, px, py, day, dusk, glow|null, winter, shadow, lamps, metres, ... }, RGBA pictures, every pixel
   solid or empty. (px, py) is amidships on the centreline: ON THE WATERLINE afloat, on the ground under the keel when dry.
   The fleet's rigs are read from docs/art/rigs and never changed. They are drawn by new-scotland-1/lib/harbourHull.cjs, whose text is
   patched in memory in four places (see `load`), so that it also takes the fleet-finish-1 boats and leaves the lamps alone that a rig
   draws itself. */
const fs = require('fs'), path = require('path'), Module = require('module');
const RIGS = [process.env.HH_RIGS, path.resolve(__dirname, '../..'), path.resolve(__dirname, '..')].find(d => d && fs.existsSync(path.join(d, 'new-scotland-1/lib/harbourHull.cjs')));
const NSC = path.join(RIGS, 'new-scotland-1/lib');
const swap = (s, a, b) => { if (!s.includes(a)) throw Error('hulls.cjs: this text has moved: ' + a); return s.replace(a, () => b); };
function load() { const file = path.join(NSC, 'harbourHull.cjs'); let s = fs.readFileSync(file, 'utf8');
  // 1. the fleet-finish-1 painter writes its depth test another way: say it the way the patcher looks for
  s = swap(s, 'function patch(src, name) {', "function patch(src, name) { src = src.replace('if(d-bias<zbuf[i]){ zbuf[i]=d-bias;', 'const deff=d-bias; if(deff<zbuf[i]){ zbuf[i]=deff;');");
  // 2. sidelights (mount 3) and floods (work kind 3) that her own rig draws get no second body: the same rule as HullLampFittings.cs
  s = swap(s, "if (k === 'cabin' || k === 'anchor') return;", "if (k === 'cabin' || k === 'anchor' || data.mounts.some(m => m.row === row && m.mount === 3)) return;");
  s = swap(s, 'for (const w of data.work) put(', 'for (const w of data.work) if (w.kind < 3) put(');
  // 3. the rigs draw a masthead lamp of their own just where the game's lamp body stands: hers is drawn in front of it
  s = swap(s, 'db: (f.db || 0) + 0.02, __M', "db: (f.db || 0) + (name === 'masthead' ? 0.2 : 0.02), __M");
  // 4. dusk: one drop for all planes of a paint that look the same way, so that a sheered deck or a planked side does not break into patches
  s = swap(s, "key = n.map(q => Math.round(q * 12)).join() + '|' + Math.round(d * 6) + '|' + f.mat;", "key = (Math.abs(n[2]) > .9 ? 'up' : n.map(q => Math.round(q * 4)).join()) + '|' + f.lv + '|' + f.mat;");
  const m = new Module(file, module); m.filename = file; m.paths = Module._nodeModulePaths(NSC); m._compile(s, file); return m.exports; }
let _h = null; const HH = () => _h || (_h = load());
const png = require(path.join(NSC, 'png.cjs')), { write } = require(path.join(NSC, 'cells.cjs'));
const S = 32, SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180), h2r = (h) => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16)), clamp = (v, a, b) => v < a ? a : v > b ? b : v;

// ---- headings. Every rig turns counter-clockwise by 45 degrees: 0 = bow north (away from us), 2 = west, 4 = south, 6 = east
const DIR = { N: 0, NW: 1, W: 2, SW: 3, S: 4, SE: 5, E: 6, NE: 7 }, BOW = Object.keys(DIR);
const dirOf = (h) => { if (h in DIR) return DIR[h]; if (h !== '' && !isNaN(h)) return (((360 - h) / 45) % 8 + 8) % 8; throw Error('no heading ' + h); };   // a number is a compass bearing

// ---- the fleet. asset: her row in the game's hull data (draught, lamp points); own: her rig draws every lamp fitting itself
const FF = 'fleet-finish-1/src/', G = 'gameplay/', FG = 'fleet-finish-1/gameplay/';
const lob = (size, loa, beam) => ({ boat: (v) => 'Lobster' + cap(size) + cap(v.style) + cap(v.region), label: `lobster boat, ${size}`, file: FF + 'lobsterBoatVariantsIsoRig.js', g: 'LobsterBoatVariantsIso', asset: (v) => 'Lobster' + cap(size) + cap(v.style) + cap(v.region) + 'Iso', own: 1, m: [loa, beam], o: { size, style: 'hardtop', region: 'fundy' }, paintKey: 'paint',
  walk: (v) => `${FG}lobsterBoatVariantsIsoRig.lobster_${size}_${v.style}_${v.region}.walk.json`,
  notes: 'pot hauler on the starboard rail with its davit and block, pot table abaft it, bait tubs and stowed pots room aft on a long open deck; hinged wheelhouse door. variant: { style: hardtop|open, region: fundy|northumberland|newfoundland }' });
const cap = (s) => s[0].toUpperCase() + s.slice(1);
const K = {
  side_dragger: { boat: 'SideDragger', label: 'side dragger', file: 'sideDraggerIsoRig.js', g: 'SideDraggerIso', asset: 'SideDraggerIso', m: [25, 7], flood: [[-1.3, -4.75, 6.8, 1], [1.3, -4.75, 6.8, 1]], walk: G + 'sideDraggerIsoRig.side_dragger.walk.json',
    notes: 'works over her STARBOARD side: two gallows (fore and aft) at that rail, a trawl door hung outboard of each; net stowed along the starboard bulwark between them; split trawl winch athwartships before the house; two fish hatches on the centreline with the foremast and its derrick between; fish pounds to port; whaleback bow. Lay her port side to the wall, or the doors foul it. rig: { doors, winch, net, hatch, doorOpen }' },
  stern_trawler: { boat: 'SternTrawler', label: 'stern trawler', file: 'sternTrawlerIsoRig.js', g: 'SternTrawlerIso', asset: 'SternTrawlerIso', m: [38, 9], flood: [[-1.8, 3.4, 9.19, -1], [1.8, 3.4, 9.19, -1]], walk: G + 'sternTrawlerIsoRig.stern_trawler.walk.json',
    notes: 'stern ramp under a portal gantry; a gallows with a stowed trawl door at each quarter; net drum on the centreline with the net wound on and the cod end at the ramp head; split trawl winch behind the house; fish hatch. The fifth scheme, wrecked, is the ship beached and abandoned. rig: { doors, drum, net, hatch, doorOpen }' },
  stern_trawler_mk2: { boat: 'SternTrawlerMk2', label: 'stern trawler, flared sister', file: 'sternTrawlerMk2IsoRig.js', g: 'SternTrawlerMk2Iso', asset: 'SternTrawlerMk2Iso', m: [38, 9], flood: [[-1.8, 3.4, 9.19, -1], [1.8, 3.4, 9.19, -1]], walk: G + 'sternTrawlerMk2IsoRig.stern_trawler_mk2.walk.json',
    notes: 'stern ramp under a plated gantry grown out of the bulwarks, an arm each side carrying a trawl door outboard of the rail; net drum ahead of the ramp; split trawl winch behind the house; two fish hatches; flared wheelhouse. rig: { doors, drum, net, hatch, doorOpen }' },
  scallop_dragger: { boat: 'ScallopDragger', label: 'scallop dragger', file: 'scallopDraggerIsoRig.js', g: 'ScallopDraggerIso', asset: 'ScallopDraggerIso', m: [22, 7], walk: G + 'scallopDraggerIsoRig.scallop_dragger.walk.json',
    notes: 'house forward; tow winch abaft the mast; two steel gallows raked over the taffrail, a chain-bag scallop dredge stowed on deck under each; culling table to starboard, shucking shelter with bench to port, scallop bags stacked. No net. rig: { dredges, dredgePort, dredgeStar, blocks, winch, hatch, doorOpen }' },
  purse_seiner: { boat: 'PurseSeiner', label: 'purse seiner', file: 'purseSeinerIsoRig.js', g: 'PurseSeinerIso', asset: 'PurseSeinerIso', m: [27, 8], walk: G + 'purseSeinerIsoRig.purse_seiner.walk.json',
    notes: 'house forward; purse winch abaft the mast, purse davit and fish pump at the STARBOARD rail; four refrigerated sea water tank hatches; the seine heaped at the stern, cork line to port and purse rings to starboard, power block on its boom above, the seine skiff riding on the pile. rig: { skiff, net, boom, winch, hatch, doorOpen }' },
  longliner: { label: 'longliner (banks schooner)', file: 'bankSchoonerIsoRig.js', g: 'BankSchoonerIso', draft: 4.5, own: 1, m: [40, 8], walk: G + 'bankSchoonerIsoRig.banks_schooner.walk.json', lamps: 'navLamps',
    notes: 'the only longline hull in the fleet: two masts, sails furled only, eight dories nested four and four between the masts, windlass on the raised fo\'c\'sle head, one fish hatch, long bowsprit (11 m past the bow: leave room ahead of her). No winch, drum or gallows. By far the deepest boat: 4.5 m. rig: { dory, doorOpen }' },
  lobster_offshore: lob('offshore', 14.6, 4.93), lobster_standard: lob('standard', 12, 4.32), lobster_inshore: lob('inshore', 8.6, 3.46),
  cape_islander: { boat: 'CapeIslander', label: 'Cape Islander', file: FF + 'capeIslanderIsoRig.js', g: 'CapeIslanderIso', asset: 'CapeIslanderIso', own: 1, m: [12.8, 4.2], walk: FG + 'capeIslanderIsoRig.cape_islander.walk.json',
    notes: 'pot hauler and pot table at the starboard rail, bait tubs, stowed pots room at the stern; high flared bow, house forward' },
  mussel_boat: { boat: 'MusselBoat', label: 'mussel boat', file: 'musselBoatIsoRig.js', g: 'MusselBoatIso', asset: 'MusselBoatIso', m: [10.5, 4.5], walk: G + 'musselBoatIsoRig.mussel_boat.walk.json',
    notes: 'folding deck crane, line hauler and rail rollers on the STARBOARD working rail; declumper (hopper, drum) down the middle; totes and mussel bags aft. rig: { boom, backbone, doorOpen }' },
  lobster_carrier: { boat: 'LobsterCarrier', label: 'lobster carrier (buyer)', file: 'lobsterCarrierIsoRig.js', g: 'LobsterCarrierIso', asset: 'LobsterCarrierIso', m: [14, 5], walk: G + 'lobsterCarrierIsoRig.lobster_carrier.walk.json',
    notes: 'the buyer\'s boat: two live tanks with lids, scale and pan, circulating pump, cargo derrick on the mast, crate stacks aft (rig: { load: 1 } shows them full). rig: { lids, derrick, hook, load, doorOpen }' },
  harbour_tug: { boat: 'HarbourTug', label: 'harbour tug', file: 'harbourTugIsoRig.js', g: 'HarbourTugIso', asset: 'HarbourTugIso', m: [22, 8], back: ['hull'], patch: 90, patchMat: 'deck', flood: [[-1.5, 0.5, 8.06, -1], [1.5, 0.5, 8.06, -1]], walk: G + 'harbourTugIsoRig.harbour_tug.walk.json',
    notes: 'tow winch, swinging tow hook and towing bow aft; tyre fenders both sides, rope pudding round the stem; fire monitor on the bridge roof. rig: { tow, hook, doorOpen }' },
  coastal_packet: { boat: 'CoastalPacket', label: 'coastal packet', file: 'cargo-fleet-1/hull-rigs/coastalPacketIsoRig.js', g: 'CoastalPacketIso', draft: 1.9, own: 1, m: [60, 10.4], walk: 'cargo-fleet-1/gameplay/coastalPacketIsoRig.coastal_packet.walk.json',
    notes: 'one long hold with folding covers, a deck crane along the starboard coaming, a foremast derrick to port, a gangway. rig: { hold_1, crane, derrick, davits, gangway, doorOpen }' },
  dory: { boat: 'Dory', label: 'dory', file: 'doryIsoRig.js', g: 'DoryIso', asset: 'DoryIso', m: [4.5, 1.5], open: 1, walk: G + 'doryIsoRig.dory_iso.walk.json', notes: 'rowed; two pairs of tholes, three thwarts, bow painter. oars: resting (default, in the tholes, blades forward), row, trailing, or false for none',
    over: (o) => o.oars === false ? null : { call: (c, d) => c.DoryIso.renderOars(d, { state: o.oars || 'resting', outline: false }) } },
  punt: { boat: 'Punt', label: 'punt', file: FF + 'puntIsoRig.js', g: 'PuntIso', asset: 'PuntIso', own: 1, m: [5.2, 1.58], open: 1, walk: FG + 'puntIsoRig.punt_iso.walk.json', notes: 'oars laid across the thwarts (oars: false for none, row or trailing); rig: { motor: true } hangs her outboard on the stern board instead',
    over: (o) => o.rig && o.rig.motor ? { call: (c, d) => c.PuntIso.renderMotor(d, { steer: 0, tilt: 0, outline: false }) } : o.oars === false ? null : { call: (c, d) => c.PuntIso.renderOars(d, { state: o.oars || 'shipped', outline: false }) } },
  skiff: { boat: 'ConsoleSkiff', label: 'console skiff', file: FF + 'consoleIsoRig.js', g: 'ConsoleIso', asset: 'ConsoleIso', own: 1, m: [7, 2.3], open: 1, walk: FG + 'consoleIsoRig.console_iso.walk.json', notes: 'the working outboard skiff: console with wheel under a canvas awning, stern bench, outboard on the motor board',
    over: () => ({ file: 'skiffMotorRig.js', call: (c, d) => c.SkiffMotor.renderMotor(d, { variant: 'work', steer: 0, tilt: 0 }) }), more: (c, o) => tagged(c.ConsoleIso.wheelFaces(0), c.ConsoleIso.matsFor(o), 'wheel') },
  work_skiff: { boat: 'OysterSkiff', label: 'work skiff', file: 'oysterSkiffIsoRig.js', g: 'OysterSkiffIso', asset: 'OysterSkiffIso', m: [5.5, 2], open: 1, walk: G + 'oysterSkiffIsoRig.oyster_skiff.walk.json',
    notes: 'flat open skiff with a tiller outboard, culling board, bushel crates, tongs racked along the port side. rig: { tongs, tilt }' },
};
/* faces a rig keeps as a layer of its own, given its own paints so that the hull's z-buffer sorts them with the boat */
function tagged(faces, mats, id) { const M = mats.MATS || mats; return faces.map(f => Object.assign({}, f, { __M: Object.assign({}, M[f.mat] || M.iron, { dith: 0 }), __layer: id })); }
const get = (kind) => { const k = K[kind]; if (!k) throw Error('no hull ' + kind + ' (' + Object.keys(K).join(', ') + ')'); return k; };
const api = (k) => HH().hullCtx(k.file)[k.g];
const schemes = (kind) => { const a = api(get(kind)), q = a.schemeIds || a.SCHEMES; return (Array.isArray(q) ? q : Object.keys(q)).map(s => s.id || s); };
const schemeOf = (kind, s) => { const L = schemes(kind); if (s == null) return L[0]; if (typeof s === 'number') return L[s % L.length]; if (!L.includes(s)) throw Error(`${kind} has no scheme ${s} (${L.join(', ')})`); return s; };
const WALK = new Map(); function walkOf(k, v) { const f = path.join(RIGS, typeof k.walk === 'function' ? k.walk(v) : k.walk); if (!WALK.has(f)) WALK.set(f, JSON.parse(fs.readFileSync(f, 'utf8'))); return WALK.get(f); }

/* two draughts: the game grounds a boat on DraughtMeters of her asset; the sea crosses her planking at the smaller drawn draft */
const deep = (k, v) => { if (k.deep) return k.deep; const b = typeof k.boat === 'function' ? k.boat(v) : k.boat, f = b && path.join(RIGS, '../../../Assets/_Project/Data/Boats', b + '.asset'); return f && fs.existsSync(f) ? +fs.readFileSync(f, 'utf8').match(/DraughtMeters: ([\d.]+)/)[1] : k.draft; };

// ---- lamps -----------------------------------------------------------------------------------------------------------------
/* state: which lamps burn. dark: nothing. moored: wheelhouse and cabin glass. working: glass and deck lights (04:30 at the wall).
   underway: glass and running lights. fishing: glass, running lights and deck lights. */
const NAVL = ['port', 'starboard', 'stern', 'masthead'], WORKL = ['deckLight', 'lantern'];
const LIT = { dark: [], moored: [], working: WORKL, underway: NAVL, fishing: NAVL.concat(WORKL, 'searchlight') };
const COL = () => Object.assign({ mast: HH().LAMPCOL.masthead }, HH().LAMPCOL);
/* the lamps a rig draws for itself: the points come from her walk file (or, for hulls of the game's lamp table, from there) */
function ownLamps(k, v, data) { const w = walkOf(k, v), a = w.anchors || {}, P = (q) => [q.x, q.y, q.z], out = [], nm = { port: 'port', star: 'starboard', starboard: 'starboard', stern: 'stern', mast: 'masthead', mast_aft: 'masthead', search: 'searchlight', deck: 'deckLight', side: 0, flood: 'deckLight', anchor: 'anchor' };
  if (k.lamps === 'navLamps') for (const q of a.navLamps) out.push({ kind: nm[q.id], p: P(q) });
  else if (Array.isArray(a.lamps)) for (const q of a.lamps) out.push({ kind: nm[q.kind] || nm[q.id], p: P(q) });
  else if (k.own) { const L = Object.assign({}, a.nav, a.lamps); for (const id of Object.keys(L)) if (nm[id] && L[id].x != null) out.push({ kind: nm[id], p: P(L[id]) }); }
  if (!k.own && data) { data.lamps.forEach((l, row) => { if (l.kind !== 4 && l.kind !== 6 && data.mounts.some(m => m.row === row && m.mount === 3)) out.push({ kind: HH().KINDS[l.kind], p: l.p }); }); for (const q of data.work) if (q.kind === 3) out.push({ kind: 'deckLight', p: q.lens }); }
  if (!k.own) { for (const q of a.workLights || []) out.push({ kind: 'deckLight', p: P(q) }); for (const q of a.searchlights || []) out.push({ kind: 'searchlight', p: P(q) }); }
  return out.filter(l => l.kind !== 'anchor'); }

/* four working hulls have no deck light in the game's table; two flood heads of the boat-lamp kit stand on the wheelhouse roof, facing the
   working deck (+1 forward, -1 aft), so that they can load ice and gear before dawn */
function floods(k) { if (!k.flood) return []; const BL = HH().kit().BoatLamp, M = BL.mats(), out = []; for (const [x, y, z, way] of k.flood) for (const f of BL.faces('poleFlood')) out.push({ v: f.v.map(p => way > 0 ? [x - p[0], y - p[1], z + p[2]] : [x + p[0], y + p[1], z + p[2]]), mat: f.mat, b: f.b || 0, db: (f.db || 0) + .03, lv: 7, __M: Object.assign({ dith: 0 }, M[f.mat]), __lens: /LENS/.test(f.mat) ? 'deckLight' : null }); return out; }

// ---- where a pixel is on the boat: rig metres (x starboard, y bow, z up from the keel datum) --------------------------------
function where(q) { const N = q.W * q.H, X = new Float32Array(N), Y = new Float32Array(N), { ct, st } = q.C; for (let i = 0; i < N; i++) { if (!q.day[i * 4 + 3] || q.face[i] < 0) continue; const xr = ((i % q.W) + .5 - q.cx) / S, v = (q.cy - ((i / q.W | 0) + .5)) / S, yr = (v - q.Z[i] * CE) / SE; X[i] = xr * ct + yr * st; Y[i] = -xr * st + yr * ct; } return { X, Y }; }
function normals(faces, C) { return faces.map(f => { const v = f.v, n = [0, 0, 0]; for (let i = 0; i < v.length; i++) { const a = v[i], b = v[(i + 1) % v.length]; n[0] += (a[1] - b[1]) * (a[2] + b[2]); n[1] += (a[2] - b[2]) * (a[0] + b[0]); n[2] += (a[0] - b[0]) * (a[1] + b[1]); }
  const L = Math.hypot(...n) || 1, X = (n[0] * C.ct - n[1] * C.st) / L, Yr = (n[0] * C.st + n[1] * C.ct) / L, Z = n[2] / L, s = Z * SE - Yr * CE < 0 ? -1 : 1; return [X * s, Yr * s, Z * s]; }); }

/* no single stray pixel: one that none of its eight neighbours matches takes the tone most of them have (the fleet's own tidy pass, which the
   dory's older rig does not have). Day and dusk move together; a lit lens stays. */
function lonely(q) { const { W, H, day, dusk } = q, N = W * H, u = new Uint32Array(day.buffer, day.byteOffset, N), v = new Uint32Array(dusk.buffer, dusk.byteOffset, N), nb = [-W, -1, 1, W, -W - 1, -W + 1, W - 1, W + 1]; for (let pass = 0; pass < 4; pass++) { const move = []; for (let i = W + 1; i < N - W - 1; i++) { if (!day[i * 4 + 3] || q.glow && q.glow[i * 4 + 3]) continue; let same = false, best = -1, n = 0; for (const a of nb) { const j = i + a; if (!day[j * 4 + 3]) continue; if (u[j] === u[i]) { same = true; break; } let k = 0; for (const b of nb) if (u[i + b] === u[j] && day[(i + b) * 4 + 3]) k++; if (k > n) { n = k; best = j; } } if (!same && best >= 0) move.push(i, best); }
    if (!move.length) break; const a = move.map((m, k) => k % 2 ? u[m] : 0), b = move.map((m, k) => k % 2 ? v[m] : 0); for (let k = 0; k < move.length; k += 2) { u[move[k]] = a[k + 1]; v[move[k]] = b[k + 1]; } } }

// ---- snow ------------------------------------------------------------------------------------------------------------------
/* It lies in whole tones on everything that looks up: house tops, whaleback, hatches, net, rail caps. A working boat's deck is trodden:
   there it only stays in drifts along the bulwarks and round the gear (snow: 'laid' covers it all, for a boat laid up). */
const SNOW = [[176, 192, 206], [201, 213, 223], [222, 230, 236], [236, 241, 243]], NOSNOW = /^gla|lamp|LENS|RED|GREEN|LIT/i;
function snowOn(q, at, how, dwl) { const { W, H, faces, face, Z } = q, N = W * H, nm = normals(faces, q.C), o = Uint8ClampedArray.from(q.day), lay = new Uint8Array(N), G_ = 0.1, gw = 700, gh = 160, cell = new Uint8Array(gw * gh), gi = (x, y) => { const a = Math.round(y / G_) + gw / 2, b = Math.round(x / G_) + gh / 2; return a < 0 || b < 0 || a >= gw || b >= gh ? -1 : b * gw + a; };
  // wire, rope, aerials and other thin rigging hold none; glass and lamps neither
  const holds = faces.map((f) => { if (NOSNOW.test(f.mat || '')) return 0; if (f.lv !== 5) return 1; if (/rope|wire|ratline/.test(f.mat || '')) return 0; let a = 0; for (let i = 0; i < f.v.length; i++) { const p = f.v[i], r = f.v[(i + 1) % f.v.length]; a += p[0] * r[1] - r[0] * p[1]; } return Math.abs(a) / 2 > .05 ? 1 : 0; });
  const floor = (f) => (f.lv === 1 || f.lv === 'main_deck') && (f.ro === 5 || f.ro === 'floor');
  for (let i = 0; i < N; i++) if (q.day[i * 4 + 3] && face[i] >= 0 && !q.below[i] && nm[face[i]][2] > .55 && holds[face[i]]) lay[i] = floor(faces[face[i]]) ? 2 : 1;
  /* what floats under water when she floats has been in the sea an hour ago: no snow on her keel */ for (let i = 0; i < N; i++) if (lay[i] && Z[i] < dwl + .1) lay[i] = 0;
  const deck = lay.map(v => v === 2 ? 1 : 0);
  if (how !== 'laid') { for (let i = 0; i < N; i++) if (lay[i] === 2) { const g = gi(at.X[i], at.Y[i]); if (g >= 0) cell[g] = 1; } // close the pinholes between samples, then measure to the nearest thing standing on the deck
    const close = Uint8Array.from(cell); for (let g = gw + 1; g < cell.length - gw - 1; g++) if (!cell[g] && cell[g - 1] + cell[g + 1] + cell[g - gw] + cell[g + gw] >= 2) close[g] = 1;
    const D = new Float32Array(cell.length).fill(99); for (let g = 0; g < D.length; g++) if (!close[g]) D[g] = 0; for (let y = 1; y < gh - 1; y++) for (let x = 1; x < gw - 1; x++) { const g = y * gw + x; D[g] = Math.min(D[g], D[g - 1] + 1, D[g - gw] + 1, D[g - gw - 1] + 1.41, D[g - gw + 1] + 1.41); } for (let y = gh - 2; y > 0; y--) for (let x = gw - 2; x > 0; x--) { const g = y * gw + x; D[g] = Math.min(D[g], D[g + 1] + 1, D[g + gw] + 1, D[g + gw + 1] + 1.41, D[g + gw - 1] + 1.41); }
    for (let i = 0; i < N; i++) if (lay[i] === 2) { const g = gi(at.X[i], at.Y[i]), y = at.Y[i], edge = 3.0 + 1.6 * Math.sin(y * 1.5 + (at.X[i] > 0 ? 2 : 0)) + 0.6 * Math.sin(y * 3.1 + 1); if (g < 0 || D[g] > edge) lay[i] = 0; } }
  for (let k = 0; k < 3; k++) { const src = Uint8Array.from(lay); for (let i = W + 1; i < N - W - 1; i++) { if (!q.day[i * 4 + 3] || face[i] < 0 || !deck[i]) continue; let n = 0, m = 0; for (const j of [i - 1, i + 1, i - W, i + W, i - W - 1, i - W + 1, i + W - 1, i + W + 1]) if (deck[j]) { m++; if (src[j]) n++; } if (m > 4) lay[i] = n * 2 > m ? 2 : n * 2 < m ? 0 : src[i]; } }   // a drift has a smooth edge
  tidy(lay, W, H, 12, 5); for (let i = 0; i < N; i++) if (lay[i] && (!q.day[i * 4 + 3] || face[i] < 0 || !holds[face[i]])) lay[i] = 0;
  for (let i = 0; i < N; i++) if (lay[i]) { const n = nm[face[i]]; let k = n[2] > .93 ? 3 : n[0] > .2 ? 1 : 2; if (i + W < N && !lay[i + W]) k = Math.max(0, k - 1); if (lay[i] === 2) k = Math.min(k, 2); const c = SNOW[k]; o[i * 4] = c[0]; o[i * 4 + 1] = c[1]; o[i * 4 + 2] = c[2]; }
  return o; }
/* patches under `small` pixels go, holes under `hole` pixels fill: no speckle */
function tidy(m, W, H, small, hole) { for (const [on, lim] of [[1, small], [0, hole]]) { const seen = new Uint8Array(W * H); for (let s = 0; s < W * H; s++) { if (seen[s] || !!m[s] !== !!on) continue; const st = [s], set = []; let near = 0; seen[s] = 1; while (st.length) { const i = st.pop(); if (set.length <= lim) set.push(i); else set.length = lim + 1; const x = i % W; for (const j of [x ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W]) { if (j < 0 || j >= W * H) continue; if (!!m[j] !== !!on) { near = Math.max(near, m[j]); continue; } if (!seen[j]) { seen[j] = 1; st.push(j); } } }
    if (set.length <= lim) for (const i of set) m[i] = on ? 0 : near; } } }

// ---- the bottom of a boat hauled out ---------------------------------------------------------------------------------------
/* Below the waterline the topsides' paint stops and the bottom starts. bottom: 'fresh' (new red), 'half' (new from the bow aft to about
   amidships, the old scrubbed coat beyond, a ragged roller edge between), 'old', or 'own' (the rig's own boot-top paint). */
const RED = ['#4a1712', '#6b2119', '#8a2d21', '#a63c2b', '#bd5240', '#cf6d58'].map(h2r), OLD = ['#33302f', '#4a4440', '#625852', '#7a6d64', '#92837a', '#a79a90'].map(h2r), DUSKBY = [.52, .55, .72];
function bottomPaint(q, at, dwl, how, split) { if (!how || how === 'own') return; const re = /^(boot|bottom|botm|hull|paint|cove|stripe|hullE|band|line|gold|trim)$/i, N = q.W * q.H, nm = normals(q.faces, q.C), top = dwl + 0.06;
  for (let i = 0; i < N; i++) { if (!q.day[i * 4 + 3] || q.face[i] < 0) continue; const f = q.faces[q.face[i]]; if (!re.test(f.mat || '') || q.Z[i] > top) continue; const n = nm[q.face[i]], side = Math.floor(at.Y[i] * 2.2 + 0.5), rag = [0, .5, .18, .72, .3, .9][((Math.round(q.Z[i] * 5) % 6) + 6) % 6], fresh = how === 'fresh' || how === 'half' && at.Y[i] > split + rag; void side;
    const t = -0.42 * n[0] + 0.72 * (n[2] * CE + n[1] * SE) + 0.52 * (n[2] * SE - n[1] * CE), ramp = fresh ? RED : OLD, j = clamp(Math.round(2.2 + t * 3), 0, 5), c = ramp[j], d = c.map((x, b) => Math.round(x * DUSKBY[b])); q.day.set(c, i * 4); q.dusk.set(d, i * 4); } }

/* the kit's shadow leaves a comb where a plate stands edge on to the sun: gaps of up to three rows close, crumbs go */
function comb(m, W, H) { for (let x = 0; x < W; x++) for (let y = 1; y < H; y++) { if (m[y * W + x] || !m[(y - 1) * W + x]) continue; let e = y; while (e < H && e - y < 4 && !m[e * W + x]) e++; if (e < H && e - y < 4 && m[e * W + x]) for (let j = y; j < e; j++) m[j * W + x] = Math.max(m[(y - 1) * W + x], m[e * W + x]); y = e; } tidy(m, W, H, 24, 10); }

// ---- small tools -----------------------------------------------------------------------------------------------------------
function box(W, H, on) { let x0 = W, y0 = H, x1 = -1, y1 = -1; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (on(y * W + x)) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; y1 = y; } return { x0, y0, w: x1 - x0 + 1, h: y1 - y0 + 1 }; }
const cut = (s, W, c, n) => { if (!s) return null; const o = new (n === 4 ? Uint8ClampedArray : Uint8Array)(c.w * c.h * n); for (let y = 0; y < c.h; y++) o.set(s.subarray(((y + c.y0) * W + c.x0) * n, ((y + c.y0) * W + c.x0 + c.w) * n), y * c.w * n); return o; };
const optsKey = (o) => { const t = []; for (const k of ['state', 'dry', 'bottom', 'split', 'lift', 'snow', 'bed', 'tide', 'under', 'glass', 'wear', 'rig', 'variant', 'oars']) if (o[k] != null && o[k] !== false && !(k === 'state' && o[k] === 'moored') || k === 'oars' && o[k] === false) t.push(k === 'dry' ? 'dry' : k === 'state' ? o[k] : k + (typeof o[k] === 'object' ? Object.entries(o[k]).map(([a, b]) => a + (typeof b === 'object' ? '' : b)).join('-') : String(o[k]))); return t.join('_').replace(/[^A-Za-z0-9_.-]/g, ''); };
const nameOf = (kind, heading, o) => { o = o || {}; const t = optsKey(o); return `hull_${kind}_${heading}_${schemeOf(kind, o.scheme)}${t ? '_' + t : ''}`; };

// ============================ THE CELL ======================================================================================
function makeHull(kind, heading, o) { o = o || {}; const k = get(kind), H = HH(), dir = dirOf(heading), scheme = schemeOf(kind, o.scheme), v = Object.assign({}, k.o, o.variant), state = o.state || (k.open ? 'dark' : 'moored');
  if (!LIT[state]) throw Error('no state ' + state + ' (' + Object.keys(LIT).join(', ') + ')');
  const asset = typeof k.asset === 'function' ? k.asset(v) : k.asset, data = asset ? H.hullData(asset) : null, rest = k.draft != null ? k.draft : data.draft, w = walkOf(k, v);
  /* tide: the water's height, and bed: the ground's height where she lies, both in the region's heights. With less water than her hull needs she
     sits on the bottom and more of her shows; with neither she floats at her marks. The tide alone moves nothing in the picture: place her by it */
  const water = o.bed != null ? (o.tide || 0) - o.bed : null, aground = !o.dry && water != null && water < deep(k, v), draft = o.dry ? -9 : water != null && water < rest ? Math.max(0, water) : rest, lift = o.dry ? (o.lift != null ? o.lift : k.open ? 0.1 : 0.6) : 0;
  const opts = Object.assign({ scheme, wear: o.wear }, v, o.rig); if (k.paintKey) opts[k.paintKey] = scheme; if (opts.wear == null) delete opts.wear;
  const burn = LIT[state], glass = o.glass != null ? o.glass : state !== 'dark' && !k.open, own = ownLamps(k, v, data);
  const ctx = H.hullCtx(k.file), more = k.more ? k.more(ctx, Object.assign({}, o, { scheme })) : null, ov = k.over ? k.over(o) : null;
  const q = H.render({ name: kind, file: k.file, api: (c) => c[k.g], asset: k.own ? null : asset, draft, dir, opts, back: k.back, patch: k.patch, patchMat: k.patchMat, fittings: k.own ? false : undefined, cargo: () => (more || []).concat(floods(k), o.extra ? o.extra() : []),
    overlay: ov ? { file: ov.file, call: (c) => ov.call(c, dir) } : null, lit: { glass, lamps: burn } });
  const N = q.W * q.H, at = where(q); if (o.dry) bottomPaint(q, at, rest, o.bottom || 'fresh', o.split != null ? o.split : -0.5);
  lonely(q);
  // lamps the rig draws herself: every pixel within a hand of the lamp's point is its lens
  const lamps = q.lamps.filter(l => l.px).map(l => ({ kind: l.kind, x: l.x, y: l.y, lit: l.lit, colour: l.colour }));
  for (const l of own) { const { ct, st } = q.C, x = Math.round(q.cx + (l.p[0] * ct - l.p[1] * st) * S), y = Math.round(q.cy - ((l.p[0] * st + l.p[1] * ct) * SE + l.p[2] * CE) * S), on = burn.includes(l.kind), col = COL()[l.kind], c = h2r(col); let n = 0;
    for (let j = y - 7; j <= y + 7; j++) for (let i = x - 7; i <= x + 7; i++) { if (i < 0 || j < 0 || i >= q.W || j >= q.H) continue; const p = j * q.W + i; if (!q.day[p * 4 + 3] || q.face[p] < 0) continue; const f = q.faces[q.face[p]], d = Math.hypot(at.X[p] - l.p[0], at.Y[p] - l.p[1], q.Z[p] - l.p[2]); if (d > (f.lit ? .13 : /lamp_|glas|safe|brass|cream/.test(f.mat || '') ? .2 : 0)) continue; n++; if (on) { if (!q.glow) q.glow = new Uint8ClampedArray(N * 4); q.glow.set([c[0], c[1], c[2], 255], p * 4); } }
    if (n) lamps.push({ kind: l.kind, x, y, lit: on, colour: col }); }
  for (const [x3, y3, z3] of k.flood || []) { const { ct, st } = q.C, x = Math.round(q.cx + (x3 * ct - y3 * st) * S), y = Math.round(q.cy - ((x3 * st + y3 * ct) * SE + z3 * CE) * S); let n = 0; for (let j = y - 5; j <= y + 5; j++) for (let i = x - 5; i <= x + 5; i++) { const p = j * q.W + i; if (q.day[p * 4 + 3] && q.face[p] >= 0 && q.faces[q.face[p]].__lens === 'deckLight') n++; } own.push({ kind: 'deckLight', p: [x3, y3, z3] }); if (n) lamps.push({ kind: 'deckLight', x, y, lit: burn.includes('deckLight'), colour: COL().deckLight, added: true }); }
  const seen = new Set(lamps.map(l => l.kind + '|' + l.x + '|' + l.y)), hidden = own.concat((q.data ? q.data.lamps : []).filter(l => l.kind !== 4 && l.kind !== 6).map(l => ({ kind: HH().KINDS[l.kind], p: l.p })), (q.data ? q.data.work : []).map(l => ({ kind: 'deckLight', p: l.lens }))).map(l => ({ kind: l.kind, x: Math.round(q.cx + (l.p[0] * q.C.ct - l.p[1] * q.C.st) * S), y: Math.round(q.cy - ((l.p[0] * q.C.st + l.p[1] * q.C.ct) * SE + l.p[2] * CE) * S), lit: burn.includes(l.kind) })).filter(l => l.lit && !seen.has(l.kind + '|' + l.x + '|' + l.y));
  const winter = o.winter === false ? null : snowOn(q, at, o.snow, rest);
  // the ground plane the shadow falls on, and the pivot's row
  const plane = o.dry ? -lift : draft, py0 = q.cy - Math.round(plane * CE * S), e = [1e9, -1e9, 1e9, -1e9, -1e9]; for (const f of q.faces) for (const p of f.v) { e[0] = Math.min(e[0], p[0]); e[1] = Math.max(e[1], p[0]); e[2] = Math.min(e[2], p[1]); e[3] = Math.max(e[3], p[1]); e[4] = Math.max(e[4], p[2]); }
  const mask = o.under === 'mask', hide = !o.dry && !mask; if (hide) for (let i = 0; i < N; i++) if (q.below[i]) for (const b of [q.day, q.dusk, winter, q.glow]) if (b) b[i * 4] = b[i * 4 + 1] = b[i * 4 + 2] = b[i * 4 + 3] = 0;
  const c = box(q.W, q.H, i => q.day[i * 4 + 3]), px = q.cx - c.x0, py = py0 - c.y0; let shadow = null;
  if (o.shadow !== false) { const L = H.kit().CoastalPass.light, tall = e[4] - plane, s = L.castShadow({ mdl: q.mdl, C: q.C, W: q.W + Math.ceil(tall * .66 * S) + 8, H: q.H + Math.ceil(tall * .24 * S) + 8 }, q.sk.day, { z: plane }), sc = box(s.w, s.h, i => s.lv[i]);
    if (sc.w > 0) { const m = cut(s.lv, s.w, sc, 1); for (let i = 0; i < m.length; i++) m[i] = m[i] >= 2 ? 255 : 0; comb(m, sc.w, sc.h); for (let i = 0; i < m.length; i++) m[i] = m[i] ? 255 : 0; shadow = { w: sc.w, h: sc.h, px: q.cx - sc.x0 - (s.x0 || 0), py: py0 - sc.y0 - (s.y0 || 0), mask: m }; } }
  const L = w.loa_m || k.m[0], B = w.beam_m || k.m[1], ca = Math.abs(q.C.ct), sa = Math.abs(q.C.st), r2 = (x) => +x.toFixed(2), fw = L * sa + B * ca, fd = (L * ca + B * sa) * SE;
  const cell = { name: o.name || nameOf(kind, heading, o), w: c.w, h: c.h, px, py, front: py + Math.round(fd * S / 2), day: cut(q.day, q.W, c, 4), dusk: cut(q.dusk, q.W, c, 4), glow: cut(q.glow, q.W, c, 4), winter: cut(winter, q.W, c, 4), below: mask ? cut(q.below, q.W, c, 1) : null, shadow,
    lamps: lamps.map(l => ({ x: l.x - c.x0, y: l.y - c.y0, kind: l.kind, lit: l.lit, colour: l.colour, added: l.added })), lampsBehind: hidden.map(l => ({ x: l.x - c.x0, y: l.y - c.y0, kind: l.kind })), rig: k.file, kind, label: k.label, heading, dir, scheme, state,
    metres: [L, B, r2(e[4] - (o.dry ? 0 : draft))], extentM: { length: r2(e[3] - e[2]), beam: r2(e[1] - e[0]), aboveKeel: r2(e[4]), bowAhead: r2(e[3]), sternAstern: r2(-e[2]) },
    footprint: { mapW: r2(fw), mapD: r2(fd), pxW: Math.round(fw * S), pxD: Math.round(fd * S) }, draught: deep(k, v), drawnDraft: rest, drawnTo: o.dry ? null : draft, aground, dry: !!o.dry, lift: o.dry ? lift : undefined, tide: o.tide, pivotIs: o.dry ? 'the ground under the keel, amidships' : 'the waterline, amidships', deck: w.cockpitZ, anchors: w.anchors, notes: k.notes, plane: r2(plane), stats: q.stats };
  return cell; }
/* a point on the boat (rig metres: x starboard, y bow, z up from the keel) as a pixel offset from her pivot: put a man, a warp or a hose there */
function at(c, p) { const th = c.dir * Math.PI / 4, ct = Math.cos(th), st = Math.sin(th); return [Math.round((p[0] * ct - p[1] * st) * S), -Math.round((p[0] * st + p[1] * ct) * SE * S + (p[2] - c.plane) * CE * S)]; }

// ---- kept on disk: cells.cjs write(), plus the winter picture, and read back ---------------------------------------------------
const CELLS = path.join(__dirname, 'cache/hulls');
function save(dir, c) { fs.mkdirSync(dir, { recursive: true }); write(dir, c); if (c.winter) fs.writeFileSync(path.join(dir, c.name + '-winter.png'), png.rgba(c.w, c.h, c.winter, { level: 6 })); return c; }
function read(dir, name) { const f = path.join(dir, name); if (!fs.existsSync(f + '.json')) return null; const c = JSON.parse(fs.readFileSync(f + '.json', 'utf8')), P = (n) => fs.existsSync(f + n + '.png') ? png.read(f + n + '.png').px : null; c.day = P(''); c.dusk = P('-dusk'); c.glow = c.glow ? P('-glow') : null; c.winter = P('-winter'); if (c.shadow) { const a = P('-shadow'); c.shadow.mask = new Uint8Array(c.shadow.w * c.shadow.h); for (let i = 0; i < c.shadow.mask.length; i++) c.shadow.mask[i] = a[i * 4 + 3]; }
  if (c.below) { const a = P('-below'); c.below = new Uint8Array(c.w * c.h); for (let i = 0; i < c.below.length; i++) c.below[i] = a[i * 4 + 3] ? 1 : 0; } else c.below = null; return c; }
function cached(kind, heading, o, dir) { dir = dir || CELLS; o = o || {}; if (o.extra && !o.name) throw Error('a boat with extra faces needs a name to be kept'); const n = o.name || nameOf(kind, heading, o), c = process.env.FORCE ? null : read(dir, n); if (c) return c; const t = Date.now(), d = makeHull(kind, heading, Object.assign({}, o, { name: n })); d.ms = Date.now() - t; return save(dir, d); }
/* what the plan needs: length, beam, the draught the game grounds on, the drawn draft, deck above water, and whether she can be drawn worn */
function facts(kind, variant) { const k = get(kind), v = Object.assign({}, k.o, variant), a = typeof k.asset === 'function' ? k.asset(v) : k.asset, w = walkOf(k, v), dr = k.draft != null ? k.draft : HH().hullData(a).draft; return { kind, label: k.label, L: w.loa_m || k.m[0], beam: w.beam_m || k.m[1], draught: deep(k, v), drawnDraft: dr, wear: !!api(k).WEAR, deckAboveWater: +(w.cockpitZ - dr).toFixed(2), schemes: schemes(kind), rig: k.file, notes: k.notes }; }
/* the cargo boat that sits on the bed of the tide berth: 36 m, and 2.9 m deep when the game grounds her */
K.island_coaster = { label: 'island coaster', file: 'cargo-fleet-1/hull-rigs/islandCoasterIsoRig.js', g: 'IslandCoasterIso', draft: 1.1, own: 1, m: [36, 7.6], walk: 'cargo-fleet-1/gameplay/islandCoasterIsoRig.island_coaster.walk.json', notes: '', deep: 2.9 };
module.exports = { makeHull, cached, read, save, nameOf, kinds: () => Object.keys(K), schemes, facts, at, dirOf, DIR, BOW, KINDS: K, LIT, CELLS, HH, RIGS };

if (require.main === module) { const [, , cmd, ...a] = process.argv;
  if (cmd === 'list') for (const n of Object.keys(K)) console.log(n.padEnd(19), schemes(n).join(', '));
  else if (cmd === 'facts') console.log(JSON.stringify(Object.keys(K).map(n => facts(n)), null, 1));
  else if (cmd === 'draw') { const t = Date.now(), c = cached(a[0], a[1], { scheme: a[2], state: a[3] }); console.log(c.name, c.w + 'x' + c.h, Date.now() - t + ' ms'); }
  else console.log('node hulls.cjs list | facts | draw <kind> <heading> [scheme] [state]'); }
