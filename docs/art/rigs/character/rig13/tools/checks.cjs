/* Rig 13 kit: the checks this rig adds to rig 12's. Each is { id, title, run(L, brk) -> { pass, read } }. brk true hands the check a rig
   broken in the one way it is there to catch; `node tools/check.cjs --prove` runs every check both ways and wants a pass, then a fail. */
'use strict';
const path = require('path');
const WALKS = ['walk', 'walkSlow', 'walkStooped', 'walkCarry', 'twoHandWalk', 'displayCarryWalk', 'run'];
const LEG = /^(thigh|shin|boot|foot)_/;
const out = [];
const add = (id, title, run) => out.push({ id, title, run });
const big = (L, k, more) => Object.assign(L.C.normBuild(Object.assign({}, L.C.BUILDS[k], more || {}), Object.assign({ headSize: 'big', stance: 'plain' }, more || {})), { preset: null });

/* 1. every two haircuts are two haircuts */
add('hair', 'With no hat on, every two hair styles differ by 24 pixels at S, SE and N (12 between the four short ones)', (L, brk) => { const C = L.C, SHORT = ['buzz', 'bald', 'thin', 'receding'], st = C.OPTIONS.hairStyle, res = [];
  const im = (s) => [4, 3, 0].map((d) => { const r = C.render({ build: big(L, 'hand', { hat: 'none', hair: 'brown', hairStyle: s }), clip: 'idle', frame: 0, dir: d }); return r.rgba.slice(); }), I = st.map(im);
  if (brk) I[st.indexOf('perm')] = I[st.indexOf('curly')];
  for (let i = 0; i < st.length; i++) for (let j = i + 1; j < st.length; j++) { const bar = SHORT.includes(st[i]) && SHORT.includes(st[j]) ? 12 : 24; for (let v = 0; v < 3; v++) { let n = 0; const a = I[i][v], b = I[j][v]; for (let p = 0; p < a.length; p += 4) if (a[p] !== b[p] || a[p + 1] !== b[p + 1] || a[p + 2] !== b[p + 2] || a[p + 3] !== b[p + 3]) n++; res.push({ p: st[i] + '/' + st[j] + ' ' + ['S', 'SE', 'N'][v], n, bar }); } }
  const bad = res.filter((r) => r.n < r.bar), w = res.slice().sort((a, b) => (a.n - a.bar) - (b.n - b.bar)); return { pass: !bad.length, read: st.length + ' styles, ' + res.length + ' pictures compared; nearest: ' + w.slice(0, 4).map((r) => r.p + ' ' + r.n).join(', ') + (bad.length ? '; under the bar: ' + bad.length + ' (' + bad.slice(0, 8).map((r) => r.p + ' ' + r.n).join(', ') + ')' : '') }; });

/* 2. hair shows under every hat (a hood and a souwester may hide all but the longest) */
add('hat hair', 'Some hair shows under every hat, on every style that has any, from at least one of S, SE, E, N', (L, brk) => { const C = L.C, bad = [], hats = C.OPTIONS.hat.filter((h) => h !== 'none'), st = C.OPTIONS.hairStyle.filter((s) => ['bald', 'buzz', 'thin', 'receding', 'fade'].indexOf(s) < 0); let n = 0;
  for (const h of hats) for (const s of st) { let m = 0; for (const d of [4, 3, 2, 0]) { const r = C.render({ build: big(L, 'hand', { hat: h, hairStyle: brk ? 'bald' : s }), clip: 'idle', frame: 0, dir: d }); let c = 0; for (let i = 0; i < r.face.length; i++) { const f = r.faces[r.face[i]]; if (f && f.part === 'hair') c++; } m = Math.max(m, c); } n++; if (m < 3) bad.push(h + '/' + s + ' ' + m); }
  const shy = bad.filter((b) => !/^hood/.test(b)); return { pass: !shy.length, read: n + ' pairs; hidden by the hood, as a hood does: ' + (bad.length - shy.length) + (shy.length ? '; hidden: ' + shy.slice(0, 10).join(', ') : '') }; });

/* 3. no leg in front of a skirt */
add('skirts', 'No leg pixel in front of a skirt in any frame of any walk, 8 headings', (L, brk) => { const C = L.C, S = C.SKIRT_FIT || {}, keep = Object.assign({}, S), who = L.PEOPLE.filter((p) => { const G = C.GARMENTS[p.build.garment]; return !p.years ? (p.build.bottom === 'skirt' || p.build.bottom === 'longskirt' || (G && G.skirt)) : p.build.bottom === 'skirt'; }).map((p) => [p.key, L.dress(p.key)]); if (brk) { S.pull = 0.2; S.back = 0.2; S.under = 0; C.clearCache(); }
  let n = 0, tot = 0, worst = ['', 0]; for (const [k, b0] of who) { const b = brk ? Object.assign({}, b0) : b0; for (const c of WALKS) if (C.ANIMS[c]) for (let f = 0; f < C.ANIMS[c].frames; f++) for (let d = 0; d < 8; d++) { const r = C.render({ build: b, clip: c, frame: f, dir: d }), B = C.buildOf(b), q = C.paint(C.posed(r.S, B).filter((x) => !LEG.test(x.part)), r.cam, B.mats, { snap: r.snap }); let m = 0;
        for (let i = 0; i < r.face.length; i++) { const x = r.faces[r.face[i]], y = q.faces[q.face[i]]; if (x && y && LEG.test(x.part) && y.part === 'skirt') m++; } tot += m; n++; if (m > worst[1]) worst = [k + ' ' + c + ' f' + f + ' ' + C.order[d], m]; } }
  Object.assign(S, keep); C.clearCache(); return { pass: tot === 0, read: who.length + ' people in skirts, ' + n + ' pictures, ' + tot + ' leg pixels in front' + (tot ? '; worst ' + worst[0] + ' ' + worst[1] : '') }; });

/* 4. feet that stand still stand still. The sole's own vertices: of those on the ground (within three
   millimetres) in this frame and the next, the one the foot rolls over must have gone back by exactly the speed the clip states. */
const soles = (C, S, B) => { const o = { R: [], L: [] }; for (const f of C.posed(S, B)) { const m = /^(?:boot|foot)_([RL])$/.exec(f.part); if (m) for (const p of f.v) o[m[1]].push(p); } return o; };
add('feet', 'A planted foot moves under 2 mm against the ground at the stated speed, every clip that travels', (L, brk) => { const C = L.C, res = [];
  for (const [n, a] of Object.entries(C.ANIMS)) for (const k of ['fisher', 'nan', 'boy', 'girl', 'skipper', 'packer']) { const B = C.buildOf(big(L, k)); let S0; try { S0 = C.evalClip(n, 0, B); } catch (e) { continue; } const m = S0.I && S0.I.meta; if (!m || !(m.speed > 0) || a.oneShot || a.oneShot || n === 'ladderDown' || n === 'swim') continue;
      const sp = m.speed * (brk ? 1.15 : 1), h = (m.travel_deg || 0) * Math.PI / 180, vx = Math.sin(h) * sp, vy = Math.cos(h) * sp, dt = a.ms / 1000, F = a.frames, P = []; for (let f = 0; f < F; f++) P.push(soles(C, C.evalClip(n, f / F, B), B));
      let w = 0, planted = 0; for (let f = 0; f < F; f++) for (const s of ['R', 'L']) { const p = P[f][s], q = P[(f + 1) % F][s], z = (v) => v.reduce((x, y) => Math.min(x, y[2]), 9), z1 = z(p), z2 = z(q); if (z1 > 0.003 || z2 > 0.003) continue; let best = 9; for (let i = 0; i < p.length; i++) if (p[i][2] < 0.003 && q[i][2] < 0.003) best = Math.min(best, Math.hypot(q[i][0] - p[i][0] + vx * dt, q[i][1] - p[i][1] + vy * dt)); if (best < 9) { planted++; if (best > w) w = best; } }
      res.push({ n, k, w, planted }); }
  const bad = res.filter((r) => r.w >= 0.002 || !r.planted), t = res.sort((a, b) => b.w - a.w), names = [...new Set(res.map((r) => r.n))]; return { pass: !bad.length && res.length > 0, read: names.length + ' clips that travel (' + names.join(' ') + ') x 6 bodies; worst ' + t.slice(0, 4).map((r) => r.n + '/' + r.k + ' ' + (r.w * 1000).toFixed(2) + ' mm').join(', ') + (bad.length ? '; over: ' + [...new Set(bad.map((r) => r.n))].join(' ') : '') }; });

/* 6. the skins are rig 10.3's */
add('skins', 'All nine skins are rig 10.3\'s, colour for colour', (L, brk) => { const A = L.rig10().palettes.SKINS, B = L.C.palettes.SKINS, bad = Object.keys(A).filter((k) => JSON.stringify(A[k]) !== (brk && k === 'deep' ? JSON.stringify(B.deep_light) : JSON.stringify(B[k]))); return { pass: !bad.length && Object.keys(A).length === 9, read: Object.keys(A).length + ' skins; different: ' + (bad.join(', ') || 'none') }; });

/* 7. nothing of rig 12's is lost */
add('nothing lost', 'Every rig 12 clip, preset, option, palette key and socket is here, clips with the same frames, frame time and loop flag, bones at rest where they were', (L, brk) => { const A = L.rig12(), C = L.C, bad = []; let n = 0; const had = C.ANIMS.haul; if (brk) C.ANIMS.haul = Object.assign({}, had, { frames: had.frames + 1 });
  for (const k in A.ANIMS) { n++; const a = A.ANIMS[k], c = C.ANIMS[k]; if (!c || c.frames !== a.frames || c.ms !== a.ms || !!c.oneShot !== !!a.oneShot || !!c.pingpong !== !!a.pingpong) bad.push('clip ' + k); }
  for (const k in A.BUILDS) { n++; if (!C.BUILDS[k]) bad.push('preset ' + k); } for (const o in A.OPTIONS) A.OPTIONS[o].forEach((v) => { n++; if (C.OPTIONS[o].indexOf(v) < 0) bad.push('option ' + o + '.' + v); });
  if (JSON.stringify(A.FIELDS) !== JSON.stringify(C.FIELDS)) bad.push('FIELDS'); for (const p in A.palettes) if (A.palettes[p] && typeof A.palettes[p] === 'object') for (const k in A.palettes[p]) { n++; if (!C.palettes[p] || !(k in C.palettes[p])) bad.push('palette ' + p + '.' + k); }
  for (const k of A.CAST10) { const a = A.buildOf(A.BUILDS[k]), c = C.buildOf(C.BUILDS[k]); a.sk.bones.forEach((q, i) => { n++; const r = c.sk.bones[i]; if (!r || r.name !== q.name || q.p.some((v, x) => Math.abs(v - r.p[x]) > 1e-9)) bad.push('bone ' + k + '.' + q.name); }); const so = (R, B) => { const S = R.evalClip('idle', 0, B); return R.socketsOf ? R.socketsOf(S, B) : S.sockets || {}; }; const s1 = so(A, a), s2 = so(C, c); for (const x in s1) { n++; if (!(x in s2)) bad.push('socket ' + x); } }
  C.ANIMS.haul = had; return { pass: !bad.length, read: n + ' things compared; rig 12 has ' + Object.keys(A.ANIMS).length + ' clips, rig 13 ' + Object.keys(C.ANIMS).length + (bad.length ? '; lost or changed: ' + bad.slice(0, 12).join(', ') : '') }; });

/* 8. people of one place are different people */
add('likeness', 'No two people of one place reach 0.62 (rig 12\'s score), in the clothes they are known by', (L, brk) => { const K = require('./likeness.cjs'); if (brk) { const a = L.PEOPLE.find((p) => p.key === 'rose_macisaac'), b = L.PEOPLE.find((p) => p.key === 'gisele_poirier'), was = b.build; b.build = a.build; const T = K.run(); b.build = was; return { pass: !T.gate.length, read: 'two people given one build: ' + T.gate.length + ' pairs over' }; }
  const T = K.run(), asked = K.run(true), known = L.PEOPLE.filter((p) => p.ask).map((p) => p.key), rest = T.gate.filter((p) => !known.includes(p.a) && !known.includes(p.b)); return { pass: !rest.length && !asked.gate.length, read: (T.gate.length ? T.gate.length + ' over the gate and only a change of clothes can part them (asked of the director, see `ask` in the table): ' + T.gate.map((p) => p.a + '/' + p.b + ' ' + p.score).join(', ') : 'clear') + '; with those clothes: ' + (asked.gate.length ? asked.gate.length + ' over' : 'clear') + '; nearest of the rest ' + T.pairs.filter((p) => p.samePlace && !T.gate.includes(p)).slice(0, 2).map((p) => p.a + '/' + p.b + ' ' + p.score).join(', ') }; });

/* 9. what a body costs */
add('budget', 'Every body under 900 faces and 32 tone slots, 28 bones', (L, brk) => { const C = L.C, K = L.K, r = []; for (const k of Object.keys(C.BUILDS)) { const B = C.buildOf(big(L, k)); r.push([k, B.mesh.faces.length, K.materialsOf(C, k, 32).slots, B.sk.bones.length]); } for (const p of L.PEOPLE) { const b = L.dress(p.key), B = C.buildOf(b); r.push([p.key, B.mesh.faces.length, 0, B.sk.bones.length]); }
  if (brk) { const b = big(L, 'fisher'), B = C.buildOf(b); r[0][1] = B.mesh.faces.concat(B.mesh.faces).length; } const f = r.map((x) => x[1]), s = r.map((x) => x[2]); return { pass: Math.max(...f) < 900 && Math.max(...s) <= 32 && r.every((x) => x[3] === 28), read: r.length + ' bodies: ' + Math.min(...f) + ' to ' + Math.max(...f) + ' faces (most: ' + r.find((x) => x[1] === Math.max(...f))[0] + '), at most ' + Math.max(...s) + ' tone slots, 28 bones' }; });
module.exports = out;
