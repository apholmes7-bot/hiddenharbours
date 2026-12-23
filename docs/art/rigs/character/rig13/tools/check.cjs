#!/usr/bin/env node
/* Rig 13 kit: every check, in one command. Node 18 or later, built-ins only.
     node tools/check.cjs            every check (about three minutes on four cores)
     node tools/check.cjs --quick    leave out the golden suite and rig 12's own add-on gates (about forty seconds)
     node tools/check.cjs --prove    run this rig's own checks on a rig broken in the way each is there to catch: every one must FAIL
     node tools/check.cjs --write    write the data files, the sidecars, CLIPS.md and SHA256SUMS.txt first, then check
     node tools/check.cjs --builds D write the ten builds/<preset>.v13.json skin exports into folder D (about 24 MB; not kept in the repository)
   What runs:
     this rig's own    tools/checks.cjs, one line each.
     golden            rig 12's golden suite (Art/characterIsoRig13.checks.js, the same twenty rows) on all thirty presets, each with its person row.
     stow, tavern      rig 12's own gates for its two add-ons, run on this rig's copies. The files in rig12/ and rig12-tavern-clips/ are only read: the
                       gates run in a temporary folder on a copy of this rig that answers to rig 12's name. Their file gates (sidecar, sheet, sums)
                       compare with rig 12's committed files and so are not asked here.
     files             the data files and sidecars are what the rig makes now; every file is in SHA256SUMS.txt.
   Work is split over up to four processes. The last line starts with RESULT:. Exit code 0 when everything passes. */
'use strict';
const fs = require('fs'), os = require('os'), path = require('path'), vm = require('vm'), crypto = require('crypto'), { spawn } = require('child_process');
const KIT = path.resolve(__dirname, '..'), CHAR = path.resolve(KIT, '..'), abs = (p) => path.join(KIT, p), argv = process.argv.slice(2), has = (f) => argv.includes(f), after = (f) => argv[argv.indexOf(f) + 1];
const sha = (b) => crypto.createHash('sha256').update(b).digest('hex'), N = 'characterIsoRig13', say = (s) => process.stdout.write(s + '\n');

/* the rig alone: the rig, its poses and the golden suite, as the sidecars and the exports are made */
function bare() { const run = (f) => vm.runInThisContext(fs.readFileSync(f, 'utf8'), { filename: f }); for (const x of ['', '.poses', '.checks']) run(abs('Art/' + N + x + '.js')); return globalThis.CharacterIso13; }
const PEOPLE = () => JSON.parse(fs.readFileSync(path.join(CHAR, 'rig12', 'data', 'people.proposal.json'), 'utf8')).people;
const row = (P, k) => ({ headSize: P[k].headSize, stance: P[k].stance });

function made() { const C = bare(), K = require('./kit.js'), P = PEOPLE(), st = {}; for (const [k, x] of [['rig', ''], ['poses', '.poses'], ['checks', '.checks']]) st[k] = sha(fs.readFileSync(abs('Art/' + N + x + '.js')));
  const three = Object.fromEntries(Object.keys(P).map((k) => [k, Object.assign({}, P[k])])), of = (k) => Object.assign(C.normBuild(k, row(P, k)), { preset: null });
  const planted = (k) => { const sp = (clip) => C.render({ build: C.normBuild(k, { headSize: P[k].headSize, stance: 'stooped' }), clip, frame: 0, dir: 2 }).S.I.meta.speed; return { clip: 'walkStooped', stance: 'stooped', planted_speed_mps: sp('walkStooped'), walk_speed_mps: sp('walk'), stride_share: C.STANCE_WALK.stride, note: 'move a stooped person on this body at planted_speed_mps while walkStooped plays, or the feet slide; a person who is not stooped plays walk at walk_speed_mps' }; };
  const out = { 'data/options.v13.json': K.optionsFile(C, st), 'data/shading.v13.json': K.shadingFile(C, st), 'builds/presets.json': K.presetsFile(C, st, three) };
  for (const k of C.CAST10) out['gameplay/' + N + '.' + k + '.gameplay.json'] = JSON.stringify(Object.assign({ derivedFromRigSha256: st.rig, posesDerivedFromRigSha256: st.poses, person: row(P, k), walkStooped: planted(k) }, C.gameplay(of(k))), K.R7 || ((kk, v) => typeof v === 'number' ? +v.toFixed(7) : v));
  return { out, C, K, st, P }; }
const listed = () => { const o = [], walk = (d) => { for (const e of fs.readdirSync(d, { withFileTypes: true }).sort((a, b) => a.name < b.name ? -1 : 1)) { const p = path.join(d, e.name); if (e.isDirectory()) walk(p); else if (!/SHA256SUMS\.txt$/.test(p)) o.push(path.relative(KIT, p).split(path.sep).join('/')); } }; walk(KIT); return o; };
/* a picture that is a Git LFS pointer (a checkout without the pictures) is named by the hash the pointer holds */
const fileSha = (p) => { const b = fs.readFileSync(abs(p)); if (b.length < 400 && /^version https:\/\/git-lfs/.test(b.toString('latin1', 0, 40))) { const m = /oid sha256:([0-9a-f]{64})/.exec(b.toString('latin1')); if (m) return m[1]; } return sha(b); };
const sums = () => listed().map((p) => fileSha(p) + '  ' + p).join('\n') + '\n';

const TMP = { stow: [['rig12/stow'], 'rig12/stow/tools/check.cjs', ['sidecar', 'sheet', 'sums']], tavern: [['rig12-tavern-clips'], 'rig12-tavern-clips/tools/check.cjs', ['sidecar', 'sheet', 'sums']] };
function oldGates(which) { const [, tool, skip] = TMP[which], root = fs.mkdtempSync(path.join(os.tmpdir(), 'rig13-' + which + '-')), rigs = path.join(root, 'docs', 'art', 'rigs'), to = path.join(rigs, 'character'), real = path.resolve(CHAR, '..');
  const copy = (from, dest) => { fs.mkdirSync(path.dirname(dest), { recursive: true }); fs.writeFileSync(dest, fs.readFileSync(from)); }, as12 = (x, dest) => { fs.mkdirSync(path.dirname(dest), { recursive: true }); fs.writeFileSync(dest, fs.readFileSync(abs('Art/' + N + x + '.js'), 'utf8').replace(/characterIsoRig13/g, 'characterIsoRig12').replace(/CharacterIso13/g, 'CharacterIso12')); };
  const link = (from, dest) => { fs.mkdirSync(path.dirname(dest), { recursive: true }); fs.symlinkSync(from, dest, fs.statSync(from).isDirectory() ? 'junction' : 'file'); };
  try { fs.mkdirSync(to, { recursive: true }); for (const d of fs.readdirSync(real)) if (d !== 'character') link(path.join(real, d), path.join(rigs, d)); for (const d of fs.readdirSync(CHAR)) if (!/^rig12/.test(d)) link(path.join(CHAR, d), path.join(to, d));
    for (const x of ['', '.poses', '.checks', '.keyed']) as12(x, path.join(to, 'rig12', 'Art', 'characterIsoRig12' + x + '.js')); as12('.stow', path.join(to, 'rig12', 'stow', 'Art', 'characterIsoRig12.stow.js')); as12('.tavern', path.join(to, 'rig12-tavern-clips', 'Art', 'characterIsoRig12.tavern.js')); copy(abs('Art/tavernProps.js'), path.join(to, 'rig12-tavern-clips', 'Art', 'tavernProps.js'));
    for (const d of ['rig12/stow', 'rig12-tavern-clips']) { copy(path.join(CHAR, d, 'tools', 'check.cjs'), path.join(to, d, 'tools', 'check.cjs')); for (const s of ['gameplay', 'SHA256SUMS.txt', d === 'rig12/stow' ? 'previews' : 'previews']) { const f = path.join(CHAR, d, s); if (fs.existsSync(f)) link(f, path.join(to, d, s)); } } for (const s of ['data', 'builds', 'tools', 'gameplay']) link(path.join(CHAR, 'rig12', s), path.join(to, 'rig12', s));
    const r = require('child_process').spawnSync(process.execPath, [path.join(to, tool), '--quick'], { cwd: root, encoding: 'utf8', maxBuffer: 1 << 26 }), lines = String(r.stdout).split('\n').filter((l) => /^(PASS|FAIL) /.test(l)).map((l) => [l.slice(0, 4), l.slice(5).split(/\s+/)[0], l]);
    const asked = lines.filter((l) => skip.indexOf(l[1]) < 0), bad = asked.filter((l) => l[0] === 'FAIL'); return { pass: asked.length > 5 && !bad.length, read: asked.length + ' of rig 12\'s own ' + which + ' gates hold on this rig' + (bad.length ? '; not: ' + bad.map((l) => l[2].slice(5, 200)).join(' | ') : ': ' + asked.map((l) => l[1]).join(', ')) + (asked.length ? '' : ' ' + String(r.stderr).slice(0, 300)) };
  } finally { fs.rmSync(root, { recursive: true, force: true }); } }

/* one task, in a process of its own */
function task(t) { const [kind, arg] = [t.slice(0, t.indexOf(':')), t.slice(t.indexOf(':') + 1)];
  if (kind === 'own' || kind === 'broken') { const L = require('./load.cjs'), c = require('./checks.cjs').find((x) => x.id === arg), r = c.run(L, kind === 'broken'); return { name: arg, pass: kind === 'broken' ? !r.pass : r.pass, read: (kind === 'broken' ? r.pass ? 'did NOT notice the broken rig: ' : 'broken on purpose, and noticed: ' : '') + r.read.slice(0, 700) }; }
  if (kind === 'golden') { const C = bare(), K = require('./kit.js'), P = PEOPLE(); let n = 0; const bad = []; for (const k of arg.split(',')) for (const r of K.runBuild(C, Object.assign(C.normBuild(k, row(P, k)), { preset: null }))) if (r.gate) { n++; if (!r.pass) bad.push(k + ' ' + r.id + ' ' + String(r.value).slice(0, 80)); } return { name: 'golden', group: true, pass: !bad.length, n, bad }; }
  if (kind === 'old') { const r = oldGates(arg); return { name: arg, pass: r.pass, read: r.read }; }
  if (kind === 'files') { const bad = [], m = made().out, clips = require('./clips.cjs').make(); m['data/clips.v13.json'] = clips.json; m['CLIPS.md'] = clips.md; for (const p of Object.keys(m)) if (!fs.existsSync(abs(p))) bad.push(p + ' missing'); else if (fs.readFileSync(abs(p), 'utf8') !== m[p]) bad.push(p + ' is not what the rig makes now');
    const have = fs.existsSync(abs('SHA256SUMS.txt')) ? fs.readFileSync(abs('SHA256SUMS.txt'), 'utf8') : ''; if (have !== sums()) { const h = new Set(have.split('\n')), off = sums().split('\n').filter((l) => !h.has(l)); bad.push('SHA256SUMS.txt: ' + (off.length ? off.length + ' off (' + off.slice(0, 4).map((l) => l.slice(66)).join(', ') + ')' : 'names a file that is gone')); }
    return { name: 'files', pass: !bad.length, read: Object.keys(m).length + ' files made from the rig, ' + listed().length + ' in the sums' + (bad.length ? '; ' + bad.join('; ') : ', all as they should be') }; }
  throw Error('no such task ' + t); }

if (has('--task')) { try { process.stdout.write('\u0001' + JSON.stringify(task(after('--task')))); } catch (e) { process.stdout.write('\u0001' + JSON.stringify({ name: after('--task'), pass: false, read: String(e && e.stack || e).slice(0, 500) })); } }
else (async () => { const t0 = Date.now(), secs = () => ((Date.now() - t0) / 1000).toFixed(0) + ' s';
  if (has('--builds')) { const { C, K, st, P } = made(), D = path.resolve(after('--builds')); fs.mkdirSync(D, { recursive: true }); for (const k of C.CAST10) fs.writeFileSync(path.join(D, k + '.v13.json'), K.buildFile(C, k, st, row(P, k))); say('ten skin exports written to ' + D + ' (' + secs() + ')'); return; }
  if (has('--write')) { const m = made().out, c = require('./clips.cjs').make(); m['data/clips.v13.json'] = c.json; m['CLIPS.md'] = c.md; for (const p of Object.keys(m)) { fs.mkdirSync(path.dirname(abs(p)), { recursive: true }); fs.writeFileSync(abs(p), m[p]); } fs.writeFileSync(abs('SHA256SUMS.txt'), sums()); say(Object.keys(m).length + ' files and SHA256SUMS.txt written (' + secs() + ')'); }
  const own = require('./checks.cjs').map((c) => c.id), all = Object.keys(PEOPLE()), tasks = [], slow = ['cell', 'skirts', 'hat hair'], put = (k) => own.slice().sort((a, b) => slow.indexOf(b) - slow.indexOf(a)).map((i) => k + ':' + i);
  if (has('--prove')) tasks.push(...put('broken')); else { if (!has('--quick')) { tasks.push('old:tavern', 'old:stow'); for (let i = 0; i < all.length; i += 3) tasks.push('golden:' + all.slice(i, i + 3).join()); } tasks.push(...put('own'), 'files:'); }
  const res = [], golden = { n: 0, bad: [], left: tasks.filter((t) => /^golden/.test(t)).length }, one = (t) => new Promise((ok) => { let o = ''; const p = spawn(process.execPath, [__filename, '--task', t], { stdio: ['ignore', 'pipe', 'inherit'] }); p.stdout.on('data', (d) => { o += d; }); p.on('close', () => { const i = o.lastIndexOf('\u0001'); let r; try { r = JSON.parse(o.slice(i + 1)); } catch (e) { r = { name: t, pass: false, read: 'did not finish' }; }
      if (r.group) { golden.n += r.n; golden.bad.push(...r.bad); if (--golden.left) return ok(); r = { name: 'golden', pass: !golden.bad.length, read: all.length + ' presets, ' + golden.n + ' gated rows' + (golden.bad.length ? '; not: ' + golden.bad.slice(0, 8).join(' | ') : ', all hold') }; } res.push(r); say((r.pass ? 'PASS ' : 'FAIL ') + String(r.name).padEnd(13) + r.read); ok(); }); });
  const q = tasks.slice(), lane = async () => { while (q.length) await one(q.shift()); }; await Promise.all(Array.from({ length: Math.max(1, Math.min(4, os.cpus().length)) }, lane));
  const bad = res.filter((r) => !r.pass); say('RESULT: ' + (bad.length ? 'FAIL' : 'PASS') + ' ' + (res.length - bad.length) + ' of ' + res.length + (has('--prove') ? ' broken rigs caught' : ' checks') + (bad.length ? ' (' + bad.map((r) => r.name).join(', ') + ')' : '') + ', ' + secs()); process.exitCode = bad.length ? 1 : 0; })();
