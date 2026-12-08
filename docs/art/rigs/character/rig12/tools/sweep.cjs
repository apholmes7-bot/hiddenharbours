#!/usr/bin/env node
/* The head rule sweep (12.3): every head shape at every head size on the ten core bodies, and every hat, hood and kerchief at every head
   size on the fisher, through the two checks a head can break: look (no gap at the neck, collar, hood or hair with the head turned to each
   limit) and light (E is W mirrored, to the pixel).   node tools/sweep.cjs   writes renders/proof/sweep.json   (about half an hour) */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm');
const ROOT = path.resolve(__dirname, '..');
for (const f of ['Art/characterIsoRig12.js', 'Art/characterIsoRig12.poses.js', 'Art/characterIsoRig12.checks.js']) vm.runInThisContext(fs.readFileSync(path.join(ROOT, f), 'utf8'), { filename: f });
const C = globalThis.CharacterIso12, IDS = ['look', 'light'];
const run = (b, id) => { const it = C.CHECKS.find((c) => c.id === id).run(C.buildOf(b)); let x = it.next(); while (!x.done) x = it.next(); return x.value; };
const out = { schema: 'hidden-harbours/character-head-sweep@1', rig: 'characterIsoRig12.js', revision: C.revision, checks: IDS, heads: { runs: 0, fails: [] }, hats: { runs: 0, fails: [] } };
for (const body of C.CAST10) for (const head of C.OPTIONS.head) for (const hs of C.PERSON_OPTIONS.headSize) { const b = C.normBuild(Object.assign({}, C.BUILDS[body], { head }), { headSize: hs });
  for (const id of IDS) { const r = run(b, id); out.heads.runs++; if (!r.pass) out.heads.fails.push({ body, head, headSize: hs, check: id, value: r.value }); } }
console.log('heads: ' + (out.heads.runs - out.heads.fails.length) + ' / ' + out.heads.runs);
for (const hat of C.OPTIONS.hat) if (hat !== 'none') for (const head of C.OPTIONS.head) for (const hs of C.PERSON_OPTIONS.headSize) { const b = C.normBuild(Object.assign({}, C.BUILDS.fisher, { hat, head }), { headSize: hs });
  for (const id of IDS) { const r = run(b, id); out.hats.runs++; if (!r.pass) out.hats.fails.push({ hat, head, headSize: hs, check: id, value: r.value }); } }
console.log('hats: ' + (out.hats.runs - out.hats.fails.length) + ' / ' + out.hats.runs);
out.summary = { heads: 'the ten core bodies x ' + C.OPTIONS.head.length + ' head shapes x ' + C.PERSON_OPTIONS.headSize.length + ' head sizes x 2 checks', hats: 'the fisher x every hat x every head shape x every head size x 2 checks', pass: out.heads.runs + out.hats.runs - out.heads.fails.length - out.hats.fails.length, of: out.heads.runs + out.hats.runs };
fs.mkdirSync(path.join(ROOT, 'renders/proof'), { recursive: true }); fs.writeFileSync(path.join(ROOT, 'renders/proof/sweep.json'), JSON.stringify(out, null, 1));
for (const f of out.heads.fails.concat(out.hats.fails)) console.log('FAIL ' + JSON.stringify(f));
console.log('done sweep');
