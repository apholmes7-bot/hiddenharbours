#!/usr/bin/env node
/* People from parts: whole people. node tools/people.cjs [starters|random|clips|data]
   starters: the twelve to begin from. random: the 48 of fixed seeds 1 to 48, twelve to a row, each from ahead and turned. clips: six starters in ten things people do. data: writes data/people48.json and data/starters.json. */
'use strict';
const X = require('./sheet.cjs'), fs = require('fs'), path = require('path'), { L, C, P, D } = X, OUT = path.join(L.KIT, 'renders', 'people'), what = process.argv[2], bg = D.hex(D.GROUND.wharf[0]);
const both = (im, name, k) => { D.png(im, path.join(OUT, name + '.1x.png')); D.png(D.scale(im, k), path.join(OUT, name + '.' + k + 'x.png')); };
if (!what || what === 'data') { const lines = (a) => a.map((x) => JSON.stringify(x)).join(',\n');
  fs.writeFileSync(path.join(L.KIT, 'data', 'people48.json'), '{ "about": "the 48 people of seeds 1 to 48, written by tools/people.cjs",\n "people": [\n' + lines(Array.from({ length: 48 }, (_, i) => { const r = P.randomLook(i + 1); return { seed: i + 1, day: r.day, look: r.look }; })) + '\n] }\n');
  fs.writeFileSync(path.join(L.KIT, 'data', 'starters.json'), '{ "about": "the twelve people to begin from, written by tools/people.cjs. An id is for good; new ones go at the end",\n "starters": [\n' + lines(Object.entries(P.STARTERS).map(([id, s]) => ({ id, label: s.label, look: P.fresh(s.look) }))) + '\n] }\n'); }
if (!what || what === 'starters') { const all = Object.values(P.STARTERS), crop = { cw: 34, ch: 72, ox: 23, oy: 26 }, rows = [0, 1].map((r) => [].concat(...all.slice(r * 6, r * 6 + 6).map((s) => { const m = P.make(s.look); return [4, 2, 0].map((d) => X.pic(m, d)); }))); both(X.grid(rows, crop, bg), 'starters', 4); }
if (!what || what === 'random') { const rows = [0, 1, 2, 3].map((r) => [].concat(...Array.from({ length: 12 }, (_, c) => { const m = P.make(P.random(r * 12 + c + 1)); return [X.pic(m, 4), X.pic(m, c % 2 ? 1 : 3)]; }))); both(X.grid(rows, X.BODY, bg), 'random48', 3); }
if (!what || what === 'clips') { const S = P.STARTERS, who = ['look.deck_oilskins', 'look.long_skirt', 'look.parka', 'look.best_suit', 'look.sun_dress', 'look.short_dungarees'], acts = [['walk', 2, 3], ['run', 2, 2], ['cast', 3, 3], ['reel', 4, 4], ['haul', 3, 5], ['dig', 3, 3], ['drive', 1, 5], ['walkCarry', 3, 3], ['sitIdle', 1, 3], ['showCatch', 4, 4]].filter((a) => C.ANIMS[a[0]]);
  both(X.grid(who.map((id) => acts.map(([k, f, d]) => X.pic(S[id].look, d, k, f))), { cw: 56, ch: 78, ox: 12, oy: 20 }, bg), 'doing', 3); }
