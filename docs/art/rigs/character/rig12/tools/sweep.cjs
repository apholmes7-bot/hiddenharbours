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
/* 12.4: the creator's new hair styles and beards. Each on every head shape at every head size (bareheaded), and under every hat at every
   head size, on the fisher, through the same two checks; then every gated check of the rig on the fisher wearing each one. */
out.options = { runs: 0, fails: [] }; out.optionsAllChecks = { runs: 0, fails: [] };
const NEW = [['hairStyle', 'fade'], ['hairStyle', 'shoulder'], ['hairStyle', 'receding'], ['hairStyle', 'thin'], ['beard', 'walrus'], ['beard', 'curtain']];
for (const [f, v] of NEW) { for (const hs of C.PERSON_OPTIONS.headSize) {
    for (const head of C.OPTIONS.head) { const b = C.normBuild(Object.assign({}, C.BUILDS.fisher, { [f]: v, head, hat: 'none' }), { headSize: hs }); for (const id of IDS) { const r = run(b, id); out.options.runs++; if (!r.pass) out.options.fails.push({ option: v, head, hat: 'none', headSize: hs, check: id, value: r.value }); } }
    for (const hat of C.OPTIONS.hat) if (hat !== 'none') { const b = C.normBuild(Object.assign({}, C.BUILDS.fisher, { [f]: v, hat }), { headSize: hs }); for (const id of IDS) { const r = run(b, id); out.options.runs++; if (!r.pass) out.options.fails.push({ option: v, head: 'round', hat, headSize: hs, check: id, value: r.value }); } } }
  const b = C.normBuild(Object.assign({}, C.BUILDS.fisher, { [f]: v }), { headSize: 'big' }); for (const r of C.runChecks(b)) if (r.gate) { out.optionsAllChecks.runs++; if (!r.pass) out.optionsAllChecks.fails.push({ option: v, check: r.id, value: r.value }); }
  console.log(v + ': ' + out.options.fails.length + ' sweep fails, ' + out.optionsAllChecks.fails.length + ' check fails so far'); }
/* 12.4: stubble is one flat tone: on every core body, every skin, regular and huge head, 8 headings, the stubble material shows exactly one colour */
out.stubble = { cells: 0, moreThanOneColour: 0 };
for (const k of C.CAST10) for (const sk of C.OPTIONS.skin) for (const hs of ['regular', 'huge']) for (let d = 0; d < 8; d++) { const r = C.render({ build: Object.assign(C.normBuild(k, { headSize: hs }), { beard: 'stubble', skin: sk, preset: null }), clip: 'idle', frame: 0, dir: d }), S = new Set();
  for (let i = 0; i < r.face.length; i++) { const f = r.face[i]; if (f >= 0 && r.faces[f].mat === 'stub') S.add(r.rgba[i * 4] + ',' + r.rgba[i * 4 + 1] + ',' + r.rgba[i * 4 + 2]); } out.stubble.cells++; if (S.size > 1) out.stubble.moreThanOneColour++; }
console.log('stubble: ' + out.stubble.moreThanOneColour + ' of ' + out.stubble.cells + ' cells with more than one colour');
out.summary = { heads: 'the ten core bodies x ' + C.OPTIONS.head.length + ' head shapes x ' + C.PERSON_OPTIONS.headSize.length + ' head sizes x 2 checks', hats: 'the fisher x every hat x every head shape x every head size x 2 checks', options: 'each new hair style and beard on the fisher x (every head shape bareheaded + every hat) x every head size x 2 checks', optionsAllChecks: 'every gated check of the rig on the fisher wearing each new option, big head', pass: out.heads.runs + out.hats.runs + out.options.runs + out.optionsAllChecks.runs - out.heads.fails.length - out.hats.fails.length - out.options.fails.length - out.optionsAllChecks.fails.length, of: out.heads.runs + out.hats.runs + out.options.runs + out.optionsAllChecks.runs };
fs.mkdirSync(path.join(ROOT, 'renders/proof'), { recursive: true }); fs.writeFileSync(path.join(ROOT, 'renders/proof/sweep.json'), JSON.stringify(out, null, 1));
for (const f of out.heads.fails.concat(out.hats.fails, out.options.fails, out.optionsAllChecks.fails)) console.log('FAIL ' + JSON.stringify(f));
console.log('done sweep');
