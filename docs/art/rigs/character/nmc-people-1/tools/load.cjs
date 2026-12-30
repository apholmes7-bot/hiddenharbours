/* Copied from rig13/tools/load.cjs (see README.md) and changed in four places: the kit is the folder beside this one, the rows of
   data/people.nmc1.v13.json join PEOPLE (NEW names them), and their weather colours go into the weather add-on's text before it runs.
   data/agreed-rain.v13.json replaces the rain colours of two people drawn before.
   Rig 13 kit: the one load order. require('./load.cjs') gives { C (rig 13, every add-on, poses last), rig12() (the accepted rig 12 with its own
   add-ons, for before-and-after sheets and the nothing-lost check), rig10() (rig 10.3's palettes, for the skins), PEOPLE and dress(key, set) (data/people.v13.json: set none, 'winter' or 'rain'),
   person(rig, preset), K (kit.js) }. */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm');
const HERE = path.resolve(__dirname, '..'), CHAR = path.resolve(HERE, '..'), KIT = path.join(CHAR, 'rig13');
const ROWS = JSON.parse(fs.readFileSync(path.join(HERE, 'data', 'people.nmc1.v13.json'), 'utf8')).people, NEW = ROWS.map((r) => r.key), AGREED = JSON.parse(fs.readFileSync(path.join(HERE, 'data', 'agreed-rain.v13.json'), 'utf8')).wool;
const ORDER = ['characterIsoRig13.js', 'characterIsoRig13.castPalette.js', 'characterIsoRig13.keyed.js', 'characterIsoRig13.stow.js', 'characterIsoRig13.tavern.js', 'characterIsoRig13.tavernHold.js', 'characterIsoRig13.closing.js',
  'characterIsoRig13.life.js', 'characterIsoRig13.helm.js', 'characterIsoRig13.dance.js', 'characterIsoRig13.work.js', 'characterIsoRig13.poses.js', 'characterIsoRig13.weather.js'];
/* the add-on keeps its two colour tables to itself: ours are written in after the last name of each, in our order */
const js = (v) => JSON.stringify(v);
function dyed(text) { const put = (t, re, add) => { if (!re.test(t)) throw Error('the weather add-on no longer ends its table with ' + re); return t.replace(re, (m) => m + add); };
  /* two people drawn before, who give up the yellow slicker for a raincoat of their own: their row in `wool` is replaced */
  for (const k of Object.keys(AGREED)) { const re = new RegExp('(\\b' + k + '\\s*:\\s*)\\[[^\\]]*,\\s*true\\s*\\]'); if (re.test(text)) text = text.replace(re, (m, a) => a + js(AGREED[k])); else if (!text.includes(k + ': ' + js(AGREED[k]).replace(/"/g, "'"))) throw Error('no slicker row for ' + k); }
  text = put(text, /pell_wickett\s*:\s*\[[^\]]*\]/, ROWS.map((r) => ',\n    ' + r.key + ': ' + js(r.wool)).join(''));
  return put(text, /yvette_doiron\s*:\s*\[[^\]]*\](?=\s*\})/, ROWS.map((r) => ',\n    ' + r.key + ': ' + js(r.woolWinter)).join('')); }
const run = (f) => vm.runInThisContext(/characterIsoRig13\.weather\.js$/.test(f) ? dyed(fs.readFileSync(f, 'utf8')) : fs.readFileSync(f, 'utf8'), { filename: f });
const files = ORDER.map((n) => path.join(KIT, 'Art', n)).filter((f) => fs.existsSync(f));
for (const f of files) run(f);
const props = path.join(KIT, 'Art', 'tavernProps.js'); if (fs.existsSync(props)) run(props);
const C = globalThis.CharacterIso13;
let R12 = null; const rig12 = () => { if (R12) return R12; const A = path.join(CHAR, 'rig12', 'Art'), n = (x) => path.join(A, 'characterIsoRig12' + x + '.js');
  for (const f of [n(''), n('.keyed'), path.join(CHAR, 'rig12', 'stow', 'Art', 'characterIsoRig12.stow.js'), path.join(CHAR, 'rig12-tavern-clips', 'Art', 'characterIsoRig12.tavern.js'), n('.poses')]) run(f); return R12 = globalThis.CharacterIso12; };
const PEOPLE12 = JSON.parse(fs.readFileSync(path.join(CHAR, 'rig12', 'data', 'people.proposal.json'), 'utf8')).people;
/* a preset with its own person row laid over (head size and stance), on either rig */
const person = (R, k, more) => { const p = PEOPLE12[k] || {}; return Object.assign(R.normBuild(Object.assign({}, R.BUILDS[k], more || {}), Object.assign({ headSize: p.headSize || 'big', stance: p.stance || 'plain' }, more || {})), { preset: null }); };
/* rig 10.3, run in a room of its own: only its palettes are read */
const rig10 = () => { const box = { console, Math, Object, Array, Map, Set, Float32Array, Float64Array, Uint8Array, Uint16Array, Int16Array, Int32Array, Uint8ClampedArray, JSON, Number, String, Error, isFinite, parseInt, parseFloat }; box.globalThis = box; box.window = box; vm.createContext(box); vm.runInContext(fs.readFileSync(path.join(CHAR, 'rig10', 'Art', 'characterIsoRig10.js'), 'utf8'), box); return box.CharacterIso10; };
const TABLE = JSON.parse(fs.readFileSync(path.join(KIT, 'data', 'people.v13.json'), 'utf8')), PEOPLE = TABLE.people.concat(ROWS), TOWN = PEOPLE.filter((r) => r.where === 'Nine Mile Creek').map((r) => r.key);
/* the two ramps the cast wears and the creator does not offer (olive drab): the villager table's own */
const OUT = JSON.parse(fs.readFileSync(path.join(CHAR, '..', 'villager-outfits-kit', 'outfits.json'), 'utf8')), RAMP = { outfit: 'OUTFITS', shirt: 'SHIRTS', hatCol: 'HATCOLS', apronCol: 'APRONS' };
for (const r of OUT.castRamps || []) if (C.OPTIONS[r.axis].indexOf(r.key) < 0) { C.palettes[RAMP[r.axis]][r.key] = r.ramp.slice(); C.OPTIONS[r.axis].push(r.key); }
const dress = (key, set) => { const r = PEOPLE.find((x) => x.key === key); if (!r) throw Error('nobody called ' + key); const w = set && r.weather ? r.weather[set] : {}, b = Object.assign({ label: r.name }, r.build, w), p = Object.assign({}, r.person); if (w.footwear) p.footwear = w.footwear; delete b.footwear;
  if (set && !r.weather) throw Error(r.name + ' is dressed for the weather by the weather add-on'); return Object.assign(C.normBuild(b, p), { preset: null }); };
module.exports = { HERE, NEW, TOWN, PEOPLE, dress, rig10, C, K: require('./kit.js'), rig12, person, PEOPLE12, KIT, CHAR, ORDER, files, run };
