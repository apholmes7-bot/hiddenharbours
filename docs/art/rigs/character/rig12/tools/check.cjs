#!/usr/bin/env node
/* Hidden Harbours — character kit 12.0: tools/check.cjs. Node 18 or later, built-ins only.
     node tools/check.cjs            check the kit as it is (about ten minutes: the golden suite runs twice on the thirty)
     node tools/check.cjs --quick    skip the golden suite (data files, proposal rows, sums)
     node tools/check.cjs --write    regenerate the data files, the sidecars and the golden report, then SHA256SUMS.txt, then check
   It loads Art/characterIsoRig12.js, .poses.js and .checks.js as a page's <script> tags do. The golden suite runs every check on
   the thirty presets as they are (headSize regular, stance plain: rig 10.3's people) and again with data/people.proposal.json's
   head size and stance laid over each. Proof sheets are tools/sheets.cjs (they need rig 10.3 beside this folder for the BEFORE half).
   The last line it prints starts with RESULT:. Exit code 0 on PASS. */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const ROOT = path.resolve(__dirname, '..'), abs = (p) => path.join(ROOT, p), argv = process.argv.slice(2), WRITE = argv.includes('--write'), QUICK = argv.includes('--quick');
const sha = (b) => crypto.createHash('sha256').update(b).digest('hex'), shaFile = (p) => sha(fs.readFileSync(abs(p))), say = (s) => process.stdout.write(s + '\n'), problems = [];
const RIG = ['Art/characterIsoRig12.js', 'Art/characterIsoRig12.poses.js', 'Art/characterIsoRig12.checks.js'];
for (const f of RIG) vm.runInThisContext(fs.readFileSync(abs(f), 'utf8'), { filename: f });
const C = globalThis.CharacterIso12, K = require('./kit.js'), st = { rig: shaFile(RIG[0]), poses: shaFile(RIG[1]), checks: shaFile(RIG[2]) };
say('character kit check — ' + C.rig + ' ' + C.revision + ', node ' + process.version + '\nrig ' + st.rig + '\nposes ' + st.poses + '\nchecks ' + st.checks);
const t0 = Date.now(), secs = () => ((Date.now() - t0) / 1000).toFixed(0) + ' s';
const PROP = JSON.parse(fs.readFileSync(abs('data/people.proposal.json'), 'utf8')), THREE = ['fisher', 'boy', 'nan'];
const person = (k) => ({ headSize: PROP.people[k].headSize, stance: PROP.people[k].stance });
const proposed = (k) => Object.assign(C.normBuild(k, person(k)), { preset: null });

/* 1. the proposal's rows name real things */
const CAPS = ['watchcap', 'ballcap', 'flatcap', 'captain', 'souwester', 'bucket', 'beret'];
for (const k of C.CAST) { const p = PROP.people[k], b = C.normBuild(k); if (!p) { problems.push('proposal: no row for ' + k); continue; }
  if (C.PERSON_OPTIONS.headSize.indexOf(p.headSize) < 0) problems.push('proposal: ' + k + ' headSize ' + p.headSize); if (C.PERSON_OPTIONS.stance.indexOf(p.stance) < 0) problems.push('proposal: ' + k + ' stance ' + p.stance);
  if (!Array.isArray(p.fidgets) || p.fidgets.length !== 2) problems.push('proposal: ' + k + ' needs two fidgets');
  for (const f of p.fidgets || []) { if (!C.ANIMS[f] || !PROP.fidgets[f]) problems.push('proposal: ' + k + ' fidget ' + f + ' is not a clip in the fidget table');
    if (f === 'idleCap' && CAPS.indexOf(b.hat) < 0) problems.push('proposal: ' + k + ' has idleCap and no cap (' + b.hat + ')');
    if (f === 'idleBounce' && b.age !== 'child') problems.push('proposal: ' + k + ' bounces and is not a child');
    if (f === 'idleStretch' && b.age === 'child') problems.push('proposal: ' + k + ' is a child and stretches');
    if ((f === 'idleHips' || f === 'idlePockets') && (p.stance === 'folded' || p.stance === 'hips')) problems.push('proposal: ' + k + ' ' + f + ' with busy hands (' + p.stance + ')'); } }
for (const k of Object.keys(PROP.people)) if (C.CAST.indexOf(k) < 0) problems.push('proposal: ' + k + ' is not a preset');
for (const f of Object.keys(PROP.fidgets)) if (!C.ANIMS[f]) problems.push('proposal: fidget ' + f + ' is not a clip');
say('proposal: ' + Object.keys(PROP.people).length + ' people, ' + Object.keys(PROP.fidgets).length + ' fidgets (' + secs() + ')');

/* 2. the data files and the three figures' sidecars */
/* the sidecar is the core body as it bakes: its twenty build fields with its person row (head size, stance) laid on. walkStooped: the speed at which
   this body's feet stay planted when a person on it stands stooped (the clip's own speed_mps is this body in its own stance) */
const planted = (k) => { const sp = (clip, stance) => C.render({ build: C.normBuild(k, { headSize: PROP.people[k].headSize, stance }), clip, frame: 0, dir: 2 }).S.I.meta.speed;
  return { clip: 'walkStooped', stance: 'stooped', planted_speed_mps: sp('walkStooped', 'stooped'), walk_speed_mps: sp('walk', 'stooped'), stride_share: C.STANCE_WALK.stride,
    note: 'move a stooped person on this body at planted_speed_mps while walkStooped plays, or the feet slide; a person who is not stooped plays walk at walk_speed_mps' }; };
const gp = (k) => JSON.stringify(Object.assign({ derivedFromRigSha256: st.rig, posesDerivedFromRigSha256: st.poses, proposalSha256: shaFile('data/people.proposal.json'), person: person(k), walkStooped: planted(k) }, C.gameplay(proposed(k))), K.R7 || ((kk, v) => typeof v === 'number' ? +v.toFixed(7) : v));
const DATA = [['data/options.v12.json', () => K.optionsFile(C, st)], ['data/shading.v12.json', () => K.shadingFile(C, st)], ['builds/presets.json', () => K.presetsFile(C, st, PROP.people)]];
for (const k of C.CAST10) { DATA.push(['gameplay/characterIsoRig12.' + k + '.gameplay.json', () => gp(k)]); DATA.push(['builds/' + k + '.v12.json', () => K.buildFile(C, k, st, person(k))]); }
let dataSame = 0;
for (const [p, make] of DATA) { const s = make(); if (WRITE) { fs.mkdirSync(path.dirname(abs(p)), { recursive: true }); fs.writeFileSync(abs(p), s); dataSame++; continue; }
  if (!fs.existsSync(abs(p))) { problems.push(p + ': missing'); continue; } if (fs.readFileSync(abs(p), 'utf8') === s) dataSame++; else problems.push(p + ': DIFFERS from its regeneration'); }
say('data files: ' + dataSame + ' / ' + DATA.length + (WRITE ? ' written' : ' identical to their regeneration') + ' (' + secs() + ')');

/* 12.4: every face state a clip sets has a shape on the face (idleCap set eyes 'down', which had none: no eyes were drawn on those frames) */
{ const B = C.buildOf(C.normBuild('fisher')), G = new Set(B.mesh.faces.map((f) => f.group).filter(Boolean)); G.add('brows.flat'); const bad = {}; let n = 0;
  for (const name of Object.keys(C.ANIMS)) { const cd = C.clipDef(name), A = C.ANIMS[cd.anim]; for (let k = 0; k < A.frames; k++) { const S = C.evalClip(name, C.uOf(cd.anim, k), B), fc = S.I && S.I.face; if (!fc) continue; n++; for (const sl of ['eyes', 'brows', 'mouth']) if (!G.has(sl + '.' + fc[sl])) bad[name + ' ' + sl + '.' + fc[sl]] = 1; } }
  for (const k of Object.keys(bad)) problems.push('face state with no shape: ' + k);
  say('face states: ' + Object.keys(bad).length + ' without a shape in ' + n + ' clip frames'); }
/* 3. the golden suite: the thirty as they are, and the thirty as proposed */
let gated = 0, gPass = 0;
if (!QUICK) { const out = { schema: 'hidden-harbours/character-golden@4', rig: 'characterIsoRig12.js', revision: C.revision, derivedFromRigSha256: st.rig, posesDerivedFromRigSha256: st.poses, checksSha256: st.checks,
    proposalSha256: shaFile('data/people.proposal.json'), authoring: 'CharacterIso12.CHECKS run to the end on every CAST build as it is (asShipped) and with data/people.proposal.json laid over it (asProposed). tools/check.cjs.', summary: null, asShipped: {}, asProposed: {} }, failures = [];
  for (const [set, of] of [['asShipped', (k) => k], ['asProposed', proposed]]) for (const k of C.CAST) { const rows = K.runBuild(C, of(k)), g = rows.filter((r) => r.gate); gated += g.length; gPass += g.filter((r) => r.pass).length;
    for (const r of g) if (!r.pass) { failures.push(set + ' · ' + k + ' · ' + r.id + ' · ' + r.value); problems.push('golden: ' + set + ' · ' + k + ' · ' + r.id + ' fails (' + r.value + ')'); }
    out[set][k] = { gated: g.filter((r) => r.pass).length + ' / ' + g.length, person: set === 'asProposed' ? person(k) : undefined, checks: rows }; }
  out.summary = { builds: C.CAST.length, sets: 2, checks: C.CHECKS.length, gated, gatedPass: gPass, failures };
  const s = JSON.stringify(out, null, 1);
  if (WRITE) fs.writeFileSync(abs('golden-report.json'), s); else if (!fs.existsSync(abs('golden-report.json')) || fs.readFileSync(abs('golden-report.json'), 'utf8') !== s) problems.push('golden-report.json: DIFFERS from its regeneration');
  say('golden suite: ' + gPass + ' / ' + gated + ' gated checks pass on ' + C.CAST.length + ' builds, as shipped and as proposed (' + secs() + ')'); }

/* 4. SHA256SUMS.txt over every other file */
const files = []; (function walk(d) { for (const e of fs.readdirSync(abs(d || '.'), { withFileTypes: true })) { const p = d ? d + '/' + e.name : e.name; if (e.isDirectory()) walk(p); else if (p !== 'SHA256SUMS.txt') files.push(p); } })('');
files.sort((a, b) => (a < b ? -1 : a > b ? 1 : 0));
if (WRITE) fs.writeFileSync(abs('SHA256SUMS.txt'), files.map((p) => shaFile(p) + '  ' + p).join('\n') + '\n');
let sumsOk = 0; const lines = fs.existsSync(abs('SHA256SUMS.txt')) ? fs.readFileSync(abs('SHA256SUMS.txt'), 'utf8').split('\n').filter(Boolean) : [], inSums = new Set();
for (const l of lines) { const m = /^([0-9a-f]{64}) {2}(.+)$/.exec(l); if (!m) { problems.push('SHA256SUMS.txt: a line is not "<sha256>  <path>"'); continue; } inSums.add(m[2]);
  if (!fs.existsSync(abs(m[2]))) problems.push(m[2] + ': in SHA256SUMS.txt, missing'); else if (shaFile(m[2]) !== m[1]) problems.push(m[2] + ': SHA-256 differs from SHA256SUMS.txt'); else sumsOk++; }
for (const p of files) if (!inSums.has(p)) problems.push(p + ': not in SHA256SUMS.txt');
say('sums: ' + sumsOk + ' / ' + files.length + ' files match SHA256SUMS.txt (' + secs() + ')');
for (const p of problems.slice(0, 60)) say('PROBLEM: ' + p);
const head = (QUICK ? '' : gPass + '/' + gated + ' gates, ') + dataSame + '/' + DATA.length + ' data files, ' + sumsOk + '/' + files.length + ' sums';
say(problems.length ? 'RESULT: FAIL — ' + problems.length + ' problem' + (problems.length === 1 ? '' : 's') + ' (' + head + ')' : 'RESULT: PASS — ' + head + (WRITE ? ' (written by this run)' : ''));
process.exitCode = problems.length ? 1 : 0;
