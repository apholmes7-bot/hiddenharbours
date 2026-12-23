/* People from parts: the one load order. Rig 13's files are read from ../rig13 as they stand, the rig itself through the hooks (characterParts.widen.js), then its add-ons in rig 13's own order, then the parts. */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const KIT = path.resolve(__dirname, '..'), CHAR = path.resolve(KIT, '..'), R13 = path.join(CHAR, 'rig13'), read = (f) => fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n'), sha = (t) => crypto.createHash('sha256').update(t).digest('hex');
const run = (f, t) => vm.runInThisContext(t || read(f), { filename: f });
const ORDER = JSON.parse(/const ORDER = (\[[^\]]+\])/.exec(read(path.join(R13, 'tools', 'load.cjs')))[1].replace(/'/g, '"'));
const PIECES = ['characterParts.hair.js', 'characterParts.hats.js', 'characterParts.face.js', 'characterParts.clothes.js', 'characterParts.tables.js', 'characterParts.js', 'characterParts.old.js', 'characterParts.people.js'];
run(path.join(KIT, 'Art', 'characterParts.widen.js'));
const rigText = read(path.join(R13, 'Art', ORDER[0]));
for (const n of ORDER) { const f = path.join(R13, 'Art', n); if (fs.existsSync(f)) run(f, n === ORDER[0] ? globalThis.CharacterPartsWiden.widen(rigText) : null); }
for (const n of PIECES) { const f = path.join(KIT, 'Art', n); if (fs.existsSync(f)) run(f); }
module.exports = { C: globalThis.CharacterIso13, P: globalThis.CharacterParts, T: globalThis.CharacterPartsTables, KIT, CHAR, R13, ORDER, PIECES, read, sha, run, rigSha: sha(rigText), D: require(path.join(R13, 'tools', 'draw.cjs')) };
