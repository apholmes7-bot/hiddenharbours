'use strict';
/* Bakes every sheet of this folder into sheets/, the meshes for the hand into held/ and the list of it all, sheets.json.  Plain Node:
     node docs/art/rigs/sea-life-2/bake.cjs [--check] [--only=text,text]
   --check writes nothing and fails if a file on disk is not what the rigs draw now.  Same input, same bytes. */
const fs = require('fs'), path = require('path'), { load, U, KIT, RIGS } = require('./lib/load.cjs'), { sheet } = require('../sea-life-shell-1/bake.cjs'), FB = require('../sea-life-finfish-1/tools/bake.cjs');
const SHELL = 'sea-life-shell-1', FISH = 'sea-life-finfish-1', DEFAULT = { lobster: 105, crab: 130, greencrab: 80 }, DECK = { lobster: ['LobsterDeck', 6], crab: ['RockCrabDeck', 4], greencrab: ['GreenCrabDeck', 4] };
const SEEN = { lobster: ['walk', 'rear', 'defend', 'rest', 'feed', 'flip'], crab: ['walk', 'rear', 'defend', 'rest', 'feed', 'sidle', 'burrow'] };
/* every animal and size: tag is the part of the file name that says which.  The bare name is the size that takes the old sheet's place */
function kinds(g) { const o = []; for (const s of g.Lobster2.SIZES) for (const hen of [false, true]) o.push({ kind: 'lobster', size: s, hen, tag: 'lobster' + (s === 105 && !hen ? '' : s + (hen ? 'hen' : '')) }); for (const k of ['crab', 'greencrab']) for (const s of g.Crab2.SIZES[k]) o.push({ kind: k, size: s, hen: false, tag: k + (s === DEFAULT[k] ? '' : s) }); return o; }
function plan(g) {
  const C = g.CrustDraw2, OLD = g.Crustacean2, out = [], add = (file, w, h, rows, cols, pivot, old, cell, more) => out.push(Object.assign({ file, w, h, rows, cols, pivot, old: old || null, make: () => sheet(rows, cols, w, h, cell) }, more));
  for (const a of kinds(g)) { const q = { kind: a.kind, size: a.size, hen: a.hen }, bare = a.tag === a.kind, was = (n) => (bare ? `${SHELL}/sheets/${n}` : null), info = { kind: a.kind, size: a.size, hen: a.hen }, poses = (a.kind === 'lobster' ? g.Lobster2 : g.Crab2).POSES;
    for (const p of SEEN[a.kind] || SEEN.crab) for (const [pre, water] of [['Crust2', false], ['Live', true]]) { const n = `${pre}_${a.tag}_${p}.png`; add(n, 64, 64, 8, poses[p], [32, 40], was(n), (d, f) => C.cell(Object.assign({ pose: p, dir: d, frame: f, water }, q)).rgba, info); }
    const hp = OLD.hpivot[a.kind] || OLD.hpivot; let n = `Crust2Held_${a.tag}.png`; add(n, 64, 64, 8, 2, [hp.x, hp.y], was(n), (d, f) => C.cell(Object.assign({ pose: 'held', dir: d, frame: f, cx: hp.x, cy: hp.y }, q)).rgba, info);
    n = `CatchItem2_${a.tag}.png`; add(n, 64, 64, 1, 4, [32, 40], was(n), (d, f) => C.cell(Object.assign({ pose: 'lay', dir: 0, frame: f }, q)).rgba, info);
    const [name, dir] = DECK[a.kind], deck = (zoom) => (r, f) => C.cell(Object.assign({ pose: f < 6 ? 'crawl' : f === 6 ? 'rear' : 'defend', frame: f < 6 ? f : 0, dir, w: 48, h: 48, cx: 24, cy: 25, zoom }, q)).rgba, end = a.size + (a.hen ? 'hen' : '');
    n = `${name}${bare ? '' : '_' + end}.png`; add(n, 48, 48, 1, 8, [24, 25], was(n), deck(1), info); add(`${name}2x_${end}.png`, 48, 48, 1, 8, [24, 25], null, deck(2), Object.assign({ doubled: true }, info)); }
  for (const k of g.DenStones2.KINDS) for (const s of ['back', 'front']) { const n = k === 'A' ? `DenStone_${s}.png` : `DenStone_${k}_${s}.png`; add(n, 64, 64, 1, 1, [32, 40], k === 'A' ? `${SHELL}/sheets/${n}` : null, () => g.DenStones2.draw(k, s)); }
  for (const b of g.Beds2.pieces()) add(b.file, 64, 40, 1, 1, null, `${SHELL}/sheets/${b.file}`, () => g.Beds2.render(b.k, b.s, b.v).rgba);
  add('ClamSquirt.png', 32, 32, 1, 4, [16, 31], `${SHELL}/sheets/ClamSquirt.png`, (r, f) => g.Beds2.squirt(f));
  for (const n of g.Plates2.NAMES) ['small', 'large'].forEach((z, i) => { const f = n === 'flounder' ? `FishPlate_${n}_${z}.png` : `ShellPlate_${n}_${z}.png`; add(f, 160, 96, 1, 1, null, n === 'lobster_hen' ? null : n === 'flounder' ? `${FISH}/plates/${f}` : `${SHELL}/sheets/${f}`, () => g.Plates2.render(n, !!i)); });
  // the fish: only the states a changed colour can reach; shadow has no colours of its own
  const X = g.Finfish1, A = FB.today(), WET = ['swim', 'dart', 'thrash', 'roll', 'jump', 'turn', 'feed'], DRY = ['thrash', 'roll', 'jump', 'deck', 'gill', 'tail', 'cradle'];
  for (const sp of g.Fish2.LIST) { const sc = FB.scales(g.FishIso2, A, sp), part = g.Fish2.PART[sp]; for (const st of X.STATE_ORDER) { if (!((part.includes('wet') && WET.includes(st)) || (part.includes('dry') && DRY.includes(st)))) continue;
    FB.SUF.forEach((suf, i) => { const n = `Fish_${sp}${suf}_${st}.png`; add(n, 64, 80, 8, X.STATES[st].n, [g.FishIso2.pivot.x, g.FishIso2.pivot.y], `${FISH}/sheets/${n}`, (d, f) => g.Fish2.detail(d, { species: sp, [X.REST[st] ? 'rest' : 'anim']: st, frame: f, scale: sc[i] }).rgba, { fish: sp }); }); } }
  return out;
}
/* the mesh in the hand, in the old files' own form: the grip at 0,0,0, metres, +y ahead, +x its right, z up; tone = round(light x gain + bias + off) */
const r5 = (v) => +v.toFixed(5) + 0, block = (h, last) => `{\n${Object.entries(h).filter(([n]) => n !== last).map(([n, v]) => ` ${JSON.stringify(n)}: ${JSON.stringify(v)}`).join(',\n')},\n ${JSON.stringify(last)}: [\n${h[last].map((f) => '  ' + JSON.stringify(f)).join(',\n')}\n ]\n}\n`;
function mesh(g, a) { const D = g.PixelDraw, R = g.SeaLifeColours.CARD[a.kind].ramps, M = g.SeaLifeColours.CARD[a.kind].marks, b = g.CrustDraw2.solid({ kind: a.kind, size: a.size, hen: a.hen, pose: 'held', frame: 0 }), mv = (p) => p.map((v, i) => r5(v - b.grip[i]));
  const mat = (p) => (p === 'eggs' ? 'EGGS' : p.startsWith('claw') || p === 'arm' ? 'CLAW' : p === 'patch' ? 'PATCH' : 'SHELL'), mats = { SHELL: R.shell, CLAW: R.claw, LEG: R.leg }; if (a.kind === 'lobster') mats.FEEL = R.feeler; if (a.hen) mats.EGGS = g.CrustDraw2.EGGS; if (b.F.some((f) => f.part === 'patch')) mats.PATCH = Array(5).fill(M.patch);
  return { kind: a.kind, size: a.size, hen: a.hen, grip: [0, 0, 0], units: 'metres', mats, eyes: b.eyes.map(mv), eye: M.eye, gain: D.GAIN, bias: D.BIAS, light: D.LIGHT, legs: b.legs.map((l) => ({ a: mv(l.a), k: mv(l.k), f: mv(l.f) })), feelers: (b.feelers || []).map((q) => q.map(mv)),
    faces: b.F.map((f) => { const v = f.v.map(mv); return { v, n: g.CrustBodies.normal(v).map((x) => +x.toFixed(4) + 0), mat: mat(f.part), off: f.off, edge: 0.03, part: f.part }; }) }; }
function texts(g) { const t = {}; for (const a of kinds(g)) t[`held/${a.tag}.json`] = block(mesh(g, a), 'faces');
  for (const sp of g.Fish2.LIST) if (g.Fish2.PART[sp].includes('dry')) { const { faces, eyes, ...head } = g.Fish2.held(sp), one = (o) => JSON.stringify(o); t[`held/${sp}.json`] = JSON.stringify(head, null, 1).replace(/\n\}$/, '') + `,\n "eyes": [\n  ${eyes.map(one).join(',\n  ')}\n ],\n "faces": [\n  ${faces.map(one).join(',\n  ')}\n ]\n}\n`; }
  t['sheets.json'] = block({ about: 'Every sheet here: its cell, rows, columns and pivot (pixels from the cell\'s upper left), the old sheet it takes the place of, and for a lobster or crab its size in millimetres. doubled: drawn at 64 pixels to the metre, for the deck only.', keep: { lobster: 83, crab: 102, greencrab: null }, sheets: plan(g).map((p) => Object.fromEntries(['file', 'w', 'h', 'rows', 'cols', 'pivot', 'old', 'kind', 'size', 'hen', 'doubled'].filter((k) => p[k] !== undefined).map((k) => [k, p[k]]))) }, 'sheets'); return t; }
module.exports = { plan, texts, kinds, mesh, DECK, DEFAULT };
if (require.main === module) {
  const check = process.argv.includes('--check'), o = process.argv.find((a) => a.startsWith('--only=')), only = o ? o.slice(7).split(',') : null, g = load();
  const todo = plan(g).map((p) => ['sheets/' + p.file, () => { const im = p.make(); return U.PNG.encode(im.w, im.h, im.rgba); }]).concat(Object.entries(texts(g)).map(([f, t]) => [f, () => Buffer.from(t)]));
  let n = 0, bad = 0, wrote = 0; for (const [f, make] of todo) { if (only && !only.some((s) => f.includes(s))) continue; n++; const now = make(), file = path.join(KIT, f), was = fs.existsSync(file) ? fs.readFileSync(file) : null; if (was && was.equals(now)) continue; if (check) { bad++; console.log((was ? 'differs ' : 'missing ') + f); continue; } fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, now); wrote++; }
  console.log(`${n} files, ${check ? bad + ' differ' : wrote + ' written'}`); process.exit(check && bad ? 1 : 0);
}