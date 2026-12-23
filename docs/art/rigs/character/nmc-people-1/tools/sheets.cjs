#!/usr/bin/env node
/* Nine Mile Creek people 1: the review sheets in renders/, each at 1x and 4x.
     node tools/sheets.cjs            all of them, four at a time
     node tools/sheets.cjs gate ...   only those named */
'use strict';
const CAST = require('./cast.cjs'), path = require('path'), cp = require('child_process'), F = require('./figures.cjs'), { L, D, shoot, box, NIGHT } = F, FONT = require('../../../villager-outfits-kit/lib/font.cjs');
const OUT = process.env.NMC_OUT || path.join(L.HERE, 'renders');
const A1 = ['colette_vidal', 'alphonse_doiron', 'maureen_keating', 'samir_haddad', 'vera_whalen', 'delphine_thibodeau', 'pauline_cormier', 'effie_campbell', 'claudette_boudreau'];
const B1 = ['georgina_denny', 'toby_denny', 'clarence_penney', 'hughie_campbell', 'ana_magsino', 'innis_beaton', 'duncan_macphee', 'gerard_muise', 'celeste_bernard', 'dan_peters', 'alma_boudreau'];
const CW = 36, CH = 66, OX = 22, OY = 32, TAB = 66, ALL = [0, 1, 2, 3, 4, 5, 6, 7];
const word = (im, x, y, s, c) => FONT.text(s, x, y, (X, Y) => D.rect(im, X, Y, 1, 1, c));
const first = (k) => L.PEOPLE.find((p) => p.key === k).name.split(' ')[0].toUpperCase();
const inkOn = (bg) => bg[0] * 0.3 + bg[1] * 0.59 + bg[2] * 0.11 > 140 ? [40, 44, 48] : [236, 232, 220];
/* rows: [{ key, set, asks }]; one band of ground, a name to the left of each row */
function band(rows, bg, o) { o = o || {}; const n = Math.max(...rows.map((r) => r.asks.length)), cw = o.cw || CW, im = D.mk(TAB + n * cw, rows.length * CH, bg);
  rows.forEach((r, j) => { shoot(r.key, r.set, r.asks).forEach((p, i) => D.blit(im, p, TAB + i * cw + ((cw - CW) >> 1), j * CH, { ox: OX, oy: OY, cw: CW, ch: CH })); });
  if (o.night) for (let i = 0; i < im.rgba.length; i += 4) for (let c = 0; c < 3; c++) im.rgba[i + c] = Math.round(im.rgba[i + c] * NIGHT[c]);
  rows.forEach((r, j) => { if (r.tab !== '') word(im, 3, j * CH + 30, r.tab || first(r.key), o.night ? [150, 156, 176] : inkOn(bg)); }); return im; }
const grid = (ims, cols) => { const w = Math.max(...ims.map((i) => i.W)), rows = []; for (let i = 0; i < ims.length; i += cols) rows.push(ims.slice(i, i + cols)); const o = D.mk(cols * w + (cols - 1) * 4, rows.reduce((a, r) => a + Math.max(...r.map((i) => i.H)) + 4, -4), [28, 30, 34]); let y = 0; for (const r of rows) { r.forEach((im, i) => D.blit(o, im, i * (w + 4), y)); y += Math.max(...r.map((i) => i.H)) + 4; } return o; };
const both = (im, n) => { D.png(im, path.join(OUT, n + '.1x.png')); D.png(D.scale(im, 4), path.join(OUT, n + '.4x.png')); console.log(n + ' ' + im.W + 'x' + im.H); };
const stand = (dirs) => dirs.map((d) => ['idle', 0, d]), walk = (k, dirs) => dirs.map((d) => [CAST.walkOf(person(k)), 2, d]), idle = (k, c, f, dirs) => dirs.map((d) => [c, f, d]);
const person = (k) => L.PEOPLE.find((p) => p.key === k);
/* the frame of a clip that is furthest from standing still, seen from ahead */
const peak = (k, clip) => { const n = L.C.ANIMS[clip].frames, [a, ...r] = shoot(k, 'day', [['idle', 0, 3]].concat(Array.from({ length: n }, (_, f) => [clip, f, 3]))); let best = [0, -1]; r.forEach((p, f) => { let m = 0; for (let i = 3; i < p.rgba.length; i += 4) if (p.rgba[i] !== a.rgba[i]) m++; if (m > best[1]) best = [f, m]; }); return best[0]; };
const four = (rows) => [band(rows.map((r) => Object.assign({ set: 'day' }, r)), F.rgb('brick')), band(rows.map((r) => Object.assign({ set: 'day' }, r)), F.rgb('planks')), band(rows.map((r) => Object.assign({}, r, { set: 'winter' })), F.rgb('snow')), band(rows.map((r) => Object.assign({ set: 'day' }, r)), F.rgb('brick'), { night: true })];
const both8 = (k) => ({ key: k, asks: stand(ALL).concat(walk(k, ALL)) });
const ORDER = () => ['hector_bernard', 'wendell_arsenault', 'lionel_cormier', 'bernadette_pitre', 'leo_arsenault', 'yvette_doiron', 'marie_gallant', 'ross_macdonald'].concat(A1, B1);
const three = [4, 3, 0];
/* one half of the town: everybody standing in eight headings, by day on their own ground and at night */
const half = (ks, g) => both(grid([band(ks.map((k) => ({ key: k, asks: stand(ALL) })), F.rgb(g)), band(ks.map((k) => ({ key: k, asks: stand(ALL) })), F.rgb(g), { night: true })], 2), g === 'brick' ? 'street' : 'wharf');
const weather = (ks, n) => both(grid([band(ks.map((k) => ({ key: k, set: 'winter', asks: stand([4, 3, 0]).concat([[CAST.walkOf(person(k)), 2, 3]]) })), F.rgb('snow')), band(ks.map((k) => ({ key: k, set: 'rain', asks: stand([4, 3, 0]).concat([[CAST.walkOf(person(k)), 2, 3]]) })), F.rgb('planks'))], 2), n);
/* standing S SE N, four steps of the walk, then each idle move at its fullest, S SE N */
const moves = (ks, g, n) => both(band(ks.map((k) => { const p = person(k); return { key: k, asks: stand(three).concat([0, 2, 4, 6].map((f) => [CAST.walkOf(p), f, 3]), ...p.fidgets.map((c) => { const f = peak(k, c); return three.map((d) => [c, f, d]); })) }; }), F.rgb(g)), n);
const KIN = [['alma_boudreau', 'claudette_boudreau'], ['leo_arsenault', 'wendell_arsenault', 'maureen_keating'], ['alphonse_doiron', 'yvette_doiron'], ['effie_campbell', 'hughie_campbell'], ['georgina_denny', 'toby_denny'], ['pauline_cormier', 'lionel_cormier'], ['colette_vidal', 'samir_haddad']];
/* everybody from behind, twenty-eight of them, in two rows, the name underneath */
function behind(set, g, dir) { const ks = ORDER(), n = 14, cw = 62, ch = 74, im = D.mk(n * cw, 2 * ch, F.rgb(g)); ks.forEach((k, i) => { const x = (i % n) * cw, y = ((i / n) | 0) * ch, s = first(k); D.blit(im, shoot(k, set, [['idle', 0, dir]])[0], x + 13, y, { ox: OX, oy: OY, cw: CW, ch: CH }); word(im, x + ((cw - FONT.width(s)) >> 1), y + 65, s, inkOn(F.rgb(g))); }); return im; }
/* the one clip each with something in the hands: two moments of it from two sides. Stand-in things from tools/stage.cjs; no shelf, no tray, no cloth */
function held(k) { const T = require('./stage.cjs'), C = L.C, clip = CAST.OBJECT[k], b = L.dress(k), n = C.ANIMS[clip].frames, out = [];
  const things = (f) => { const P = C.pinsOf(C.evalClip(clip, C.uOf(clip, f), C.buildOf(b))), q = P.life || {}, props = [], flat = (a) => a ? [0, 1, 2].flatMap((r) => [0, 1, 2].map((c) => a[c][r])) : undefined;
    for (const p of q.props || []) { if (p.piece === 'line') props.push({ name: 'line', opts: { pts: [p.p, p.to].concat(p.on ? [p.on] : []) } }); else if (p.piece === 'broom') props.push({ name: 'broom', opts: { from: p.from, to: p.to, wide: p.wide } }); else if (p.piece === 'box') props.push({ name: 'box', at: p.p, R: p.R }); }
    if (q.cleat) props.push({ name: 'cleat', at: [q.cleat[0], q.cleat[1], 0] });
    if (clip === 'carryParcelWalk') props.push({ name: 'box', at: P.load.c, R: flat(P.load.ax) }); if (clip === 'carryBucketWalk') { props.push({ name: 'bucket', at: P.load.bailPalm }); } if (clip === 'carryCrateWalk') props.push({ name: 'crate', at: [0, 1, 2].map((i) => (P.handL[i] + P.handR[i]) / 2) });
    if (clip === 'tallyBook') props.push({ name: 'book', at: [P.handL[0] + 0.09, P.handL[1] + 0.03, P.handL[2] + 0.03] }, { name: 'pencil', at: P.handR }); return props; };
  const at = { lineCatch: [6, 10], stackShelf: [3, 7], lineMakeFast: [5, 12], sweep: [2, 7], wipeDown: [2, 8], tallyBook: [2, 8] }[clip] || [1, 5]; for (const heading of [180, 135, 315]) for (const f of at) out.push(T.draw({ people: [{ build: b, clip, frame: Math.min(f, n - 1), heading }], props: things(f).map((p) => turned(T, p, heading)), W: 64, H: 82, ox: 32, oy: 64, ground: 'wharf', marks: false })); return out; }
/* a thing in the person's own frame, turned with them */
function turned(T, p, heading) { const a = { heading }, o = Object.assign({}, p.opts), at = (q) => T.toScene(a, q), flat = [1, 0, 0, 0, 1, 0, 0, 0, 1]; if (p.name === 'line') o.pts = o.pts.map(at); else if (p.name === 'broom') { o.from = at(o.from); o.to = at(o.to); o.wide = at(o.wide); } else return { name: p.name, opts: o, at: at(p.at || [0, 0, 0]), R: T.rotTo(a, p.R || flat) }; return { name: p.name, opts: o }; }
const HANDS = Object.keys(CAST.OBJECT);
const SHEETS = {
  gate: () => { const ks = ['colette_vidal', 'yvette_doiron', 'alphonse_doiron', 'lionel_cormier', 'claudette_boudreau', 'bernadette_pitre']; for (const k of ks) { const b = shoot(k, 'day', stand([4, 0])).map(box); console.log('  ' + k + ' ' + b[0].h + ' px from ahead, ' + b[1].h + ' from behind'); } both(grid(four(ks.map(both8)), 2), 'gate'); },
  street: () => half(A1, 'brick'), wharf: () => half(B1, 'planks'),
  'street-weather': () => weather(A1, 'street-weather'), 'wharf-weather': () => weather(B1, 'wharf-weather'),
  'street-moves': () => moves(A1, 'brick', 'street-moves'), 'wharf-moves': () => moves(B1, 'planks', 'wharf-moves'),
  families: () => { const row = (ks) => { const ims = ks.map((k) => [['day', 'brick'], ['winter', 'snow']].map(([set, g]) => band([{ key: k, set, asks: stand(three) }], F.rgb(g)))); return grid(ims.flat(), 2); }; both(grid(KIN.map(row), 2), 'families'); },
  'town-behind': () => both(grid([['day', 'brick', 0], ['day', 'planks', 1], ['winter', 'snow', 0], ['rain', 'planks', 0]].map((a) => behind(...a)), 1), 'town-behind'),
  'in-hand': () => { const rows = HANDS.map((k) => { const c = held(k), im = D.mk(TAB + c.length * 64, 82, D.hex(D.GROUND.wharf[0])); c.forEach((q, i) => D.blit(im, q, TAB + i * 64, 0)); word(im, 3, 40, first(k), [236, 232, 220]); return im; }); both(grid(rows, 2), 'in-hand'); },
  'picture-street': () => town('street'), 'picture-wharf': () => town('wharf'), 'picture-square': () => one('square', 'summer', 'noon', 'picture-square.noon'),
};
/* true size only: these are what the game's camera would frame */
const one = (n, season, when, file) => { D.png(require('./town.cjs').picture(n, season, when), path.join(OUT, file + '.png')); console.log(file); };
const town = (n) => { one(n, 'summer', 'noon', 'picture-' + n + '.noon'); one(n, 'summer', 'night', 'picture-' + n + '.night'); one(n, 'parade', 'noon', 'picture-' + n + '.snow'); };
module.exports = { SHEETS, A1, B1, ORDER, band, grid, both };
if (process.argv[2] === '--one') SHEETS[process.argv[3]]();
else if (require.main === module) { const Q = process.argv.slice(2).length ? process.argv.slice(2) : Object.keys(SHEETS); const lane = async () => { while (Q.length) { const n = Q.shift(); await new Promise((ok, no) => cp.spawn(process.execPath, [__filename, '--one', n], { stdio: 'inherit' }).on('exit', (c) => c ? no(Error(n)) : ok())); } }; Promise.all([lane(), lane(), lane(), lane()]).catch((e) => { console.error(e); process.exit(1); }); }
