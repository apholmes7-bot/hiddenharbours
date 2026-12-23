/* Rig 13 kit: the one load order. require('./load.cjs') gives { C (rig 13, every add-on, poses last), rig12() (the accepted rig 12 with its own
   add-ons, for before-and-after sheets and the nothing-lost check), rig10() (rig 10.3, for the skins), people, person(key), K (kit.js) }. */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm');
const KIT = path.resolve(__dirname, '..'), CHAR = path.resolve(KIT, '..');
const ORDER = ['characterIsoRig13.js', 'characterIsoRig13.castPalette.js', 'characterIsoRig13.keyed.js', 'characterIsoRig13.stow.js', 'characterIsoRig13.tavern.js', 'characterIsoRig13.tavernHold.js', 'characterIsoRig13.closing.js',
  'characterIsoRig13.life.js', 'characterIsoRig13.helm.js', 'characterIsoRig13.dance.js', 'characterIsoRig13.work.js', 'characterIsoRig13.poses.js', 'characterIsoRig13.weather.js', 'characterIsoRig13.people.js'];
const run = (f) => vm.runInThisContext(fs.readFileSync(f, 'utf8'), { filename: f });
const files = ORDER.map((n) => path.join(KIT, 'Art', n)).filter((f) => fs.existsSync(f));
for (const f of files) run(f);
const props = path.join(KIT, 'Art', 'tavernProps.js'); if (fs.existsSync(props)) run(props);
const C = globalThis.CharacterIso13;
let R12 = null; const rig12 = () => { if (R12) return R12; const A = path.join(CHAR, 'rig12', 'Art'), n = (x) => path.join(A, 'characterIsoRig12' + x + '.js');
  for (const f of [n(''), n('.keyed'), path.join(CHAR, 'rig12', 'stow', 'Art', 'characterIsoRig12.stow.js'), path.join(CHAR, 'rig12-tavern-clips', 'Art', 'characterIsoRig12.tavern.js'), n('.poses')]) run(f); return R12 = globalThis.CharacterIso12; };
const PEOPLE12 = JSON.parse(fs.readFileSync(path.join(CHAR, 'rig12', 'data', 'people.proposal.json'), 'utf8')).people;
/* a preset with its own person row laid over (head size and stance), on either rig */
const person = (R, k, more) => { const p = PEOPLE12[k] || {}; return Object.assign(R.normBuild(Object.assign({}, R.BUILDS[k], more || {}), Object.assign({ headSize: p.headSize || 'big', stance: p.stance || 'plain' }, more || {})), { preset: null }); };
module.exports = { C, K: require('./kit.js'), rig12, person, PEOPLE12, KIT, CHAR, ORDER, files, run };
