'use strict';
/* NOTEBOOK 2: the pages a player opens for pleasure. Field guide, tide, album, how-to, and ten tabs.
   It extends docs/art/rigs/notebook-kit and edits nothing there: the paper, the face, the colours and the
   page formula are that kit's. Every place is counted in letters and lines from the first letter of the
   title on the first ruled line; the head strip is line -1. layouts.json is what plan() answers. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const PX = require('./lib/raster.cjs');
const RIGS = path.join(__dirname, '..');

/* ---- the kit, loaded as it stands ---- */
const kit = vm.createContext({ console, Math });
for (const f of ['dialogueBubbleRig.js', 'isoSolid.js', 'notebookRig3.js'])
  vm.runInContext(fs.readFileSync(path.join(RIGS, 'notebook-kit', 'Art', f), 'utf8'), kit, { filename: f });
const N = kit.NotebookKit, P = N.DAY, CW = N.CELL.adv, LH = N.GEO.pitch;

const json = (f) => JSON.parse(fs.readFileSync(path.join(__dirname, 'data', f), 'utf8'));
const BOOK = json('animals.json'), HOWTO = json('howto.json');
const HOWART = require('./howto.js')(PX, N);
const animal = (id) => BOOK.animals.find((a) => a.id === id);

/* ---- pictures, always by file name ---- */
const cache = {};
function picture(rel) { return cache[rel] || (cache[rel] = (() => { const img = PX.read(path.join(RIGS, rel)); return { rel, img, r: PX.bounds(img) }; })()); }
const ownPlates = (a) => require('./lib/animals.cjs').files(a.plate).map((f) => 'notebook-2/pieces/' + f);   /* drawn here, from the animal's rig */
function platesOf(a) {                                  /* largest first; the icon is the last resort */
  if (a.own) return ownPlates(a);
  if (a.chapter === 'fish') return ['sea-life-finfish-1/plates/FishPlate_' + a.plate + '_large.png', 'sea-life-finfish-1/plates/FishPlate_' + a.plate + '_small.png', iconOf(a)];
  if (a.chapter === 'seen') return ['sea-mammals-1/plates/' + a.plate + '_plate.png'].concat(a.middle ? ['notebook-2/pieces/' + a.middle] : [], 'sea-mammals-1/plates/' + a.plate + '_plate_small.png');
  return ['large', 'small'].map((s) => 'sea-life-shell-1/sheets/ShellPlate_' + a.plate + '_' + s + '.png').concat(iconOf(a));
}
function iconOf(a) {
  if (a.own) return ownPlates(a).pop();
  if (a.chapter === 'fish') return 'sea-life-finfish-1/icon-cells/FishIconCell_' + a.plate + '.png';
  if (a.chapter === 'seen') return 'sea-mammals-1/plates/' + a.plate + '_plate_small.png';
  return 'sea-life-shell-1/sheets/ShellIcon_' + a.plate + '.png';
}
/* the largest of its pictures that stands in the room at its own size. Nothing is ever shrunk. */
function pick(a, w, h) { for (const rel of platesOf(a)) { const p = picture(rel); if (p.r[2] <= w && p.r[3] <= h) return p; } return null; }

/* ---- words and numbers ---- */
function wrap(str, w) {                                 /* at spaces only; a word that does not fit is an error, never a cut */
  const out = []; let line = '';
  for (const word of String(str).split(' ').filter(Boolean)) {
    if (word.length > w) throw new Error('"' + word + '" is wider than ' + w + ' letters');
    if (line && line.length + 1 + word.length <= w) line += ' ' + word; else { if (line) out.push(line); line = word; }
  }
  if (line) out.push(line); return out;
}
const lengthCm = (a, kg) => a.cmPerKg * Math.cbrt(kg);
const lengthText = (cm) => cm >= 200 ? (cm / 100).toFixed(1) + ' m' : cm >= 9.95 ? Math.round(cm) + ' cm' : cm.toFixed(1) + ' cm';
const weightText = (kg) => { const g = Math.max(1, Math.round(kg * 1000)); return g < 1000 ? g + ' g' : (g / 1000).toFixed(1) + ' kg'; };
const clock = (h) => { let m = Math.round(h * 60); m = ((m % 1440) + 1440) % 1440; return String(Math.floor(m / 60)).padStart(2, '0') + ':' + String(m % 60).padStart(2, '0'); };

/* ============================== plan(): where everything stands ============================== */
const bx = (name, leaf, at, size, more) => Object.assign({ name, leaf, at, size }, more);
const single = (C, L) => C >= 31 && L >= 20;            /* one animal a leaf; otherwise picture left, words right */
const PLAN = {
  animal(C, L) {
    const T = C + 2, wide = [-3, C + 5];
    if (single(C, L)) return { form: 'one leaf', places: [0, 1].flatMap((i) => [
      bx('name', i, [0, -1], [T, 1]), bx('picture', i, [wide[0], 0], [wide[1], 11], { stick: 2 }),
      bx('facts', i, [0, 12], [T, 4]), bx('notes', i, [0, 17], [T, 2], { words: 'long' })]) };
    const small = L < 12;
    return { form: 'two leaves', places: [
      bx('name', 0, [0, -1], [T, 1]), bx('picture', 0, [wide[0], 0], [wide[1], L], { stick: 2 }),
      bx('facts', 1, [0, 0], [T, small ? 4 : 6], { rows: small ? 'close' : 'open' }),
      small ? bx('notes', 1, [0, 4], [T, 2], { words: 'short' }) : bx('notes', 1, [0, 7], [T, Math.min(L - 7, 5)], { words: 'long' })] };
  },
  index(C, L) {
    const T = C + 2;
    if (L < 9 || C < 17) return { form: 'names only', places: [0, 1].flatMap((i) => [bx('head', i, [0, -1], [T, 1])].concat(
      Array.from({ length: L }, (_, r) => bx('entry', i, [0, r], [T, 1])))) };
    const across = Math.max(1, Math.floor(T / 20)), w = Math.floor(T / across), down = Math.floor(L / 3);
    return { form: 'pictures', places: [0, 1].flatMap((i) => [bx('head', i, [0, -1], [T, 1])].concat(
      Array.from({ length: across * down }, (_, k) => bx('entry', i, [(k % across) * w, Math.floor(k / across) * 3], [w, 3], { picture: [-1, 10], words: [9, w - 9] })))) };
  },
  seenIndex(C, L) {
    const T = C + 2;
    if (L < 9 || C < 17) return PLAN.index(C, L);
    const side = C >= 26, h = side ? 3 : 4, down = Math.floor(L / h);
    return { form: side ? 'pictures' : 'pictures over names', places: [0, 1].flatMap((i) => [bx('head', i, [0, -1], [T, 1])].concat(
      Array.from({ length: down }, (_, k) => bx('entry', i, [0, k * h], [T, h], side ? { picture: [0, 17], words: [18, T - 18] } : { picture: [0, T], words: [0, T], under: true })))) };
  },
  unmet(C, L) { return PLAN.animal(C, L); },
  tide(C, L) {
    const T = C + 2, mini = L >= 16 ? 3 : 2, small = L < 9, H = small ? 3 : Math.min(10, L - 5 - mini);
    const left = [bx('head', 0, [0, -1], [T, 1]), bx('highTimes', 0, [0, 0], [T, 1]), bx('curve', 0, [0, 1], [T, H], { pxAnHour: Math.floor((T * CW - 1) / 24) }),
      bx('lowTimes', 0, [0, H + 1], [T, 1]), bx('bareBand', 0, [0, H + 2], [T, 1])];
    const days = (l) => [0, 1, 2].map((i) => bx('nextDay', 0, [Math.floor(i * T / 3), l], [Math.floor(T / 3), mini + 1], { day: i + 1, pxAnHour: Math.max(1, Math.floor((Math.floor(T / 3) * CW - 4) / 24)) }));
    const words = [bx('now', 1, [0, -1], [T, 1]), bx('turns', 1, [0, 0], [T, small ? 4 : 5])];
    if (small) return { form: 'two spreads', places: left.concat(words), second: [bx('head', 0, [0, -1], [T, 1])].concat(days(1), [bx('bareHead', 1, [0, -1], [T, 1]), bx('bareTimes', 1, [0, 0], [T, 3])]) };
    return { form: 'one spread', places: left.concat(days(H + 4), words, [bx('bareHead', 1, [0, 6], [T, 1]), bx('bareTimes', 1, [0, 7], [T, 3])]) };
  },
  albumLarge(C, L) {
    const T = C + 2, cap = L < 9 ? 2 : 3, k = Math.max(1, Math.min(3, Math.floor((N.pageW(C) - 10 - 2) / 48), Math.floor((L * LH - 3 * LH - 5) / 34)));
    const w = 48 * k + 2, h = 34 * k + 2, wc = Math.ceil(w / CW), hl = Math.ceil((h + 3) / LH), c = Math.max(-3, Math.floor((T - wc) / 2));
    const top = Math.max(0, Math.floor((L - hl - cap) / 2));
    return { form: 'one a leaf', scale: k, places: [0, 1].flatMap((i) => [bx('print', i, [c, top], [wc, hl], { px: [w, h] }), bx('caption', i, [0, top + hl], [T, cap])]) };
  },
  albumSmall(C, L) {
    let k = 1; const fits = (k) => { const wc = Math.ceil((48 * k + 2) / CW), hl = Math.ceil((34 * k + 3) / LH) + 2; return 2 * wc <= C + 4 && (L < 12 ? hl <= L : 2 * hl <= L); };
    while (fits(k + 1)) k++;
    const w = 48 * k + 2, h = 34 * k + 2, wc = Math.ceil(w / CW), hl = Math.ceil((h + 1) / LH), down = L < 12 ? 1 : 2, free = C + 4 - 2 * wc;
    const c0 = free < 1 ? -3 : -2 + Math.floor(free / 3), c1 = C + 2 - wc - (free < 1 ? 0 : Math.floor(free / 3)), pitch = Math.floor(L / down);
    return { form: down === 2 ? 'four a leaf' : 'two a leaf', scale: k, places: [0, 1].flatMap((i) => Array.from({ length: down * 2 }, (_, n) =>
      [bx('print', i, [n % 2 ? c1 : c0, Math.floor(n / 2) * pitch], [wc, hl], { px: [w, h] }), bx('caption', i, [n % 2 ? c1 : Math.max(-2, c0), Math.floor(n / 2) * pitch + hl], [n % 2 || c0 > -3 ? wc : wc - 1, 2])]).flat()) };
  },
  howto(C, L) {
    const T = C + 2;
    if (L < 12 || C < 17) return { form: 'one step a leaf', scale: 1, places: [0, 1].flatMap((i) => [bx('head', i, [0, -1], [T, 1]),
      bx('drawing', i, [0, 0], [9, 4]), bx('words', i, [0, 4], [T, 2])]) };
    const pitch = Math.floor(L / 3), k = pitch >= 7 && T >= 28 ? 2 : 1, wc = Math.ceil(44 * k / CW) + 1;
    return { form: 'three steps a leaf', scale: k, places: [0, 1].flatMap((i) => [bx('head', i, [0, -1], [T, 1])].concat([0, 1, 2].flatMap((s) =>
      [bx('drawing', i, [0, s * pitch], [wc - 1, Math.ceil(34 * k / LH)], { step: s + 1 }), bx('words', i, [wc, s * pitch], [T - wc, pitch], { step: s + 1 })]))) };
  },
  map(C, L) { return { form: 'left empty for the island map', places: [0, 1].map((i) => bx('empty', i, [-3, 0], [C + 5, L])) }; },
};
const plan = (page, C, L) => Object.assign({ page, cols: C, lines: L, pagePx: [N.pageW(C), N.pageH(L)], spreadPx: [N.totalW(C), N.totalH(L)] }, PLAN[page](C, L));

/* ============================== the tabs ============================== */
const TABS = [                                            /* four families, ten tabs */
  { key: 'do', label: 'TO DO', tabs: ['TASKS', 'DONE'] },
  { key: 'sea', label: 'WATER', tabs: ['TIDE', 'MAP'] },
  { key: 'found', label: 'FOUND', tabs: ['CATCH', 'SEEN', 'PHOTO'] },
  { key: 'mine', label: 'MINE', tabs: ['HOW', 'KIT', 'NOTES'] },
];
const FLAT = TABS.flatMap((g) => g.tabs);
/* chips in px from the cover's corner; side is the edge they stand on */
function tabPlan(style, active, C, L, touch) {
  const H = N.totalH(L), W = N.totalW(C) - N.GEO.tabCol, out = [], fam = TABS.find((g) => g.tabs.includes(active));
  const column = (list, side) => { const p = Math.min(touch ? 22 : 15, Math.floor((H - (touch ? 1 : 7)) / list.length)), h = touch ? p - 2 : Math.min(12, p);
    list.forEach((t, i) => out.push(Object.assign({ side, x: side === 'left' ? -28 : W, y: (touch ? 1 : 7) + i * p, w: 28, h, hit: [28 + 9, p] }, t))); };
  if (style === 'fold') {
    column(TABS.flatMap((g) => g === fam ? g.tabs.map((t) => ({ label: t, look: 'tape', on: t === active })) : [{ label: g.label, look: 'stack', opens: g.tabs[0] }]), 'right');
  } else if (style === 'top') {
    column(TABS.map((g) => ({ label: g.label, look: 'card', on: g === fam, opens: g.tabs[0] })), 'right');
    const h = touch ? 22 : 12, w = 34;
    fam.tabs.forEach((t, i) => out.push({ label: t, look: 'tape', on: t === active, side: 'top', x: W - 6 - (fam.tabs.length - i) * (w + 3), y: -h, w, h, hit: [w + 3, h] }));
  } else {
    column(FLAT.slice(0, 5).map((t) => ({ label: t, look: 'card', on: t === active })), 'left');
    column(FLAT.slice(5).map((t) => ({ label: t, look: 'card', on: t === active })), 'right');
  }
  return out;
}

/* ============================== drawing ============================== */
const MARGIN = 34;
function book(C, L, o) {
  o = o || {};
  const F = N.sizeFor(C, L, 1), img = PX.image(F.w + 2 * MARGIN, F.h + 2 * MARGIN), ctx = PX.context(img);
  const log = { texts: [], pictures: [], words: [], marks: [] };
  const lay = N.layout(MARGIN, MARGIN, F.w, F.h, { align: 'topleft', fit: Object.assign({ clamped: false }, F) });
  const chips = tabPlan(o.tabStyle || 'fold', o.tab || 'CATCH', C, L, o.touch);
  for (const t of chips) chip(ctx, lay, t);
  N.drawUnit(ctx, MARGIN, MARGIN, F.w, F.h, { align: 'topleft', fit: Object.assign({ clamped: false }, F), active: '-', tabs: [], blocks: [], emptyNote: ' ',
    heads: ['', ''], stocks: o.stocks || ['ruled', 'ruled'], pageNo: 0, ribbonAt: lay.gutter.x + 1, prev: false, next: false, dogEar: false });
  foot(ctx, lay, o.pageNo || 12, o);
  return { img, ctx, lay, C, L, T: C + 2, log, chips, leaves: [leaf(ctx, img, lay, 0, C, L, log), leaf(ctx, img, lay, 1, C, L, log)] };
}
/* the corner marks keep the corner; the number stands clear of them (on the kit's own page the two share one place) */
function foot(ctx, lay, no, o) {
  const y = lay.left.pageNo.y - 1, R = lay.right, arrow = (x, d) => [0, 1, 2, 3, 2, 1, 0].forEach((k, j) => { ctx.fillStyle = P.pencil; ctx.fillRect(x + (d > 0 ? k : 3 - k), y - 1 + j, 1, 1); });
  if (o.prev !== false) arrow(lay.left.x + 3, -1); if (o.next !== false) arrow(R.x + R.w - 7, 1);
  N.text(ctx, String(no), lay.left.x + 10, y, 1, P.pencilLo); const s = String(no + 1); N.text(ctx, s, R.x + R.w - 10 - N.textW(s, 1), y, 1, P.pencilLo);
}
function chip(ctx, lay, t) {
  const cx = lay.cover.x, cy = lay.cover.y, pull = t.on ? 3 : 0, R = (c, x, y, w, h) => { ctx.fillStyle = c; ctx.fillRect(x, y, w, h); };
  let x = cx + t.x, y = cy + t.y, w = t.w, h = t.h;
  const back = t.look === 'tape' ? P.tabLate : P.tab;
  if (t.side === 'top') { y -= pull; h += pull; } else if (t.side === 'left') { x -= pull; w += pull; } else w += pull;
  if (t.look === 'stack') { R(P.cloth, x, y + 2, w + 2, h - 3); R(P.shadow, x, y + h - 2, w + 2, 1); }   /* more tabs behind this one */
  R(back, x, y, w, h); R(P.shadow, x, y + h - 1, w, 1);
  if (t.on) { R(P.pageHi, x, y, w, h); R(P.stamp, t.side === 'left' ? x : t.side === 'top' ? x : x + w - 2, y, t.side === 'top' ? w : 2, t.side === 'top' ? 2 : h); }
  const tx = t.side === 'left' ? cx + t.x + 1 : cx + t.x + (t.side === 'top' ? 5 : 2);
  N.text(ctx, t.label, tx, y + Math.floor((h - 6) / 2) + (t.side === 'top' && t.on ? 1 : 0), 1, t.on ? P.ink : t.look === 'tape' ? P.pencil : P.tabInk);
}
function leaf(ctx, img, lay, i, C, L, log) {
  const lf = lay.leaves[i], X0 = lf.titleX, Y0 = lf.rows[0].top, xOf = (c) => X0 + c * CW, yOf = (l) => l < 0 ? lf.head.y : Y0 + l * LH;
  const A = {
    i, X0, Y0, xOf, yOf, w: lf.w, x: lf.x,
    text(c, l, str, col) { str = String(str); log.texts.push({ leaf: i, c, l, str, x: xOf(c), y: yOf(l) }); N.text(ctx, str, xOf(c), yOf(l), 1, col || P.ink); },
    right(l, str, col, end) { str = String(str); A.text((end == null ? C + 2 : end) - str.length, l, str, col); },
    para(c, l, w, h, str, col) { const rows = wrap(str, w); log.words.push({ str, rows, w, h }); if (rows.length > h) throw new Error('"' + str + '" needs ' + rows.length + ' lines of ' + h); rows.forEach((r, k) => A.text(c, l + k, r, col)); return rows.length; },
    rect(x, y, w, h, col) { ctx.fillStyle = col; ctx.fillRect(x, y, w, h); },
    pen(x0, y0, x1, y1, col, seed, drop) { N.penStroke(ctx, x0, y0, x1, y1, col || P.pencil, col || P.pencilLo, seed || 7, drop == null ? 0 : drop, 1); },
    head(str, col) { A.text(0, -1, str, col); A.rect(X0, lf.head.rule, lf.x + lf.w - 6 - X0, 1, P.ink); },
    pic(p, x, y, k, r) { r = r || p.r; k = k || 1; log.pictures.push({ rel: p.rel, img: p.img, r, leaf: i, x, y, w: r[2] * k, h: r[3] * k, k }); PX.put(img, p.img, x, y, k, r); },
  };
  return A;
}

/* ---- the measuring stick. Laid along the animal: it starts at the nose, and the red mark stands at the tail
   (span), so the divisions are what change with the size of the best one, and the picture never does. */
const STEPS = [0.5, 1, 2, 5, 10, 20, 50, 100, 200, 500];
function stick(A, x0, x1, y, cm, label) {
  const px = x1 - x0, step = STEPS.find((s) => s * px / cm >= 5) || STEPS[STEPS.length - 1];
  A.rect(x0 - 2, y + 2, px + 7, 5, P.tape); A.rect(x0 - 2, y + 7, px + 7, 1, P.cloth);
  for (let k = 0; k * step <= cm * (px + 3) / px; k++) A.rect(x0 + Math.round(k * step * px / cm), y + 2, 1, k % 5 === 0 ? 4 : 2, P.ink);
  A.rect(x1 - 1, y - 1, 2, 10, P.ribbon);
  return label;
}
function animalPicture(A, b, a, cm, label) {
  const h = b.size[1] * LH - 2 * LH, laneW = b.size[0] * CW;
  const p = pick(a, laneW - 2, h); if (!p) throw new Error('no picture of ' + a.name + ' stands in ' + laneW + ' x ' + h);
  const need = Math.ceil((p.r[3] + 1) / LH), top = b.at[1] + Math.floor((b.size[1] - need - 2) / 2);
  const inner = (b.size[0] - 3) * CW - 1, room = p.r[2] <= inner ? [A.xOf(0), inner] : [A.xOf(b.at[0]), laneW];
  const x = room[0] + Math.floor((room[1] - p.r[2]) / 2), y = A.yOf(top + need) - 1 - p.r[3];
  A.pic(p, x, y);
  if (!cm) return;
  const s = a.span || [0, 1], x0 = x + Math.round(p.r[2] * s[0]), x1 = x + Math.round(p.r[2] * s[1]);
  stick(A, x0, x1, A.yOf(top + need), cm);
  const c = Math.max(0, Math.min(b.size[0] - 3 - label.length, Math.round((x1 - A.X0) / CW) - Math.ceil(label.length / 2)));
  A.text(c, top + need + 1, label, P.ink);
}
/* rec: { count, kg, day, clock, place } for a caught one, { pictures, day, clock, place } for a seen one */
function animalLeaves(B, id, rec, side) {
  const a = animal(id), pl = plan('animal', B.C, B.L), one = pl.form === 'one leaf', at = (n, i) => pl.places.find((b) => b.name === n && b.leaf === i);
  const left = B.leaves[one ? side || 0 : 0], right = one ? left : B.leaves[1], seen = a.chapter === 'seen', T = B.T;
  const cm = seen ? a.grownCm : rec.kg ? lengthCm(a, rec.kg) : 0;
  left.head(a.name);
  animalPicture(left, at('picture', left.i), a, cm, seen ? 'grown ' + lengthText(cm) : lengthText(cm));
  const f = at('facts', right.i), l = f.at[1], row = (k, lab, val) => { right.text(0, l + k, lab, P.pencil); right.right(l + k, val); };
  if (!one) right.head(seen ? 'Seen, never caught' : 'Caught ' + rec.count);
  const first = seen ? ['Pictures', rec.pictures] : ['Caught', rec.count];
  if (f.rows === 'open') { if (seen) { row(0, first[0], first[1]); row(2, 'First one', 'Day ' + rec.day); right.right(l + 3, rec.clock); right.right(l + 4, rec.place); }
    else { if (rec.kg) { row(0, 'Best', lengthText(cm)); right.right(l + 1, weightText(rec.kg)); } if (rec.day) { row(3, 'Day ' + rec.day, rec.clock); right.right(l + 4, rec.place); } } }
  else if (one) { row(0, first[0], first[1]); if (seen) row(1, 'Never', 'caught'); else if (rec.kg) row(1, 'Best', lengthText(cm) + ', ' + weightText(rec.kg));
    if (rec.day) { row(2, 'Day ' + rec.day, rec.clock); right.right(l + 3, rec.place); } }
  else { if (seen) row(0, first[0], first[1]); else if (rec.kg) row(0, 'Best', weightText(rec.kg)); if (rec.day) { row(1, 'Day ' + rec.day, rec.clock); right.right(l + 2, rec.place); } }
  const n = at('notes', right.i); let y = n.at[1]; const end = y + n.size[1];
  for (const s of a[n.words]) y += right.para(0, y, T, end - y, s, P.pencil);
  return B;
}
function animalPage(ids, recs, C, L, o) {
  ids = [].concat(ids); recs = [].concat(recs);
  const B = book(C, L, Object.assign({ tab: animal(ids[0]).chapter === 'seen' ? 'SEEN' : 'CATCH' }, o));
  if (single(C, L)) ids.forEach((id, i) => animalLeaves(B, id, recs[i], i)); else animalLeaves(B, ids[0], recs[0]);
  return B;
}
/* the second answer for one not yet met: its room is kept, with four taped corners and nothing in it */
function unmetPage(C, L, o) {
  const B = book(C, L, Object.assign({ tab: 'CATCH' }, o)), pl = plan('unmet', C, L), one = pl.form === 'one leaf';
  for (const i of one ? [0, 1] : [0]) {
    const A = B.leaves[i], b = pl.places.find((q) => q.name === 'picture' && q.leaf === i), w = Math.min(100, B.T * CW - 14), h = Math.min(56, b.size[1] * LH - 8);
    const x = A.X0 + Math.floor((B.T * CW - w) / 2), y = A.yOf(b.at[1]) + Math.floor((b.size[1] * LH - h) / 2);
    A.head('Not met yet', P.pencilLo); A.rect(x, y, w, h, P.pageHi); A.rect(x, y + h, w, 1, P.shadow);
    for (const [u, v] of [[0, 0], [1, 0], [0, 1], [1, 1]]) tape(A, x + (u ? w - 8 : -6), y + (v ? h - 4 : -3), 14, 7);
    if (one) A.para(0, 13, B.T, 2, 'Room kept for it.', P.pencilLo);
  }
  if (!one) { const A = B.leaves[1]; A.para(0, 0, B.T, 3, 'Room kept for it.', P.pencilLo); }
  return B;
}
function tape(A, x, y, w, h) { A.rect(x, y, w, h, P.tape); A.rect(x, y + h - 1, w, 1, P.cloth); for (let j = 0; j < h; j += 2) { A.rect(x - 1, y + j, 1, 1, P.tape); A.rect(x + w, y + j, 1, 1, P.tape); } }

/* the leaves before the guide. entries: [{ id, count }] in the order first caught, by chapter */
function indexPages(entries, C, L, o) {
  const books = [], seenOnly = entries.length && animal(entries[0].id).chapter === 'seen', pl = plan(seenOnly ? 'seenIndex' : 'index', C, L);
  let B = null, i = 1, slots = [];
  const turn = (ch) => { i = 1 - i; if (i === 0) books.push(B = book(C, L, Object.assign({ tab: seenOnly ? 'SEEN' : 'CATCH', pageNo: 2 + 2 * books.length }, o)));
    slots = pl.places.filter((b) => b.name === 'entry' && b.leaf === i); if (ch) B.leaves[i].head(ch.head.length <= B.T ? ch.head : 'SEEN'); };
  for (const ch of BOOK.chapters) {
    const list = entries.filter((e) => animal(e.id).chapter === ch.key); if (!list.length) continue;
    turn(ch);
    for (const e of list) { if (!slots.length) turn(ch); const b = slots.shift(), A = B.leaves[i], a = animal(e.id);
      if (!b.picture) { A.text(b.at[0], b.at[1], a.name); continue; }
      const p = picture(iconOf(a)), bw = b.picture[1] * CW, bh = (b.under ? 3 : b.size[1]) * LH;
      A.pic(p, A.xOf(b.at[0] + b.picture[0]) + Math.floor((bw - p.r[2]) / 2), A.yOf(b.at[1]) + Math.floor((bh - 3 - p.r[3]) / 2));
      const c = b.at[0] + b.words[0], n = b.under ? 3 : 0, used = A.para(c, b.at[1] + n, b.words[1], b.under ? 1 : 2, a.name);
      if (!b.under) A.text(c, b.at[1] + used, seenOnly ? e.count + ' photos' : e.count + ' caught', P.pencil); }
  }
  if (!entries.length) { B = book(C, L, Object.assign({ tab: 'CATCH' }, o)); B.leaves[0].head('Field guide'); B.leaves[0].para(0, 0, B.T, L, 'Nothing here yet. The first one you land goes on this page.', P.pencil); books.push(B); }
  return books;
}

/* ---- the tide. height(hour) is any function of the hour; the page keeps no table of its own ---- */
function tideHeight(t) {                                  /* the same sum the game's tide makes */
  return (day, hour) => { const h = (day - 1) * 24 + hour, env = 0.5 + 0.5 * Math.cos(2 * Math.PI * h / (t.lunarDays * 12));
    return t.mean + t.amplitude * (t.neap + (1 - t.neap) * env) * Math.sin(2 * Math.PI * (h + t.phaseHours) / t.periodHours); };
}
function tideDay(t, day) {
  const at = tideHeight(t), turns = [], bare = []; let open = null; const M = 1440, f = (m) => at(day, m / 60);
  for (let m = 0; m < M; m++) { const a = f(m - 1), b = f(m), c = f(m + 1);
    if (b >= a && b > c) turns.push({ hour: m / 60, high: true, m: b }); else if (b <= a && b < c) turns.push({ hour: m / 60, high: false, m: b });
    if (b < t.bareBelow && open === null) open = m; if (b >= t.bareBelow && open !== null) { bare.push([open / 60, m / 60]); open = null; } }
  if (open !== null) bare.push([open / 60, 24]);
  return { at: (h) => at(day, h), turns, bare };
}
/* one day drawn in a rectangle, n px an hour. Water over sand: where the water falls under the level of the flats
   the sand shows light, and that is the hour to dig. */
function curve(A, t, day, x, y, n, H, big) {
  const d = tideDay(t, day), hi = t.mean + t.amplitude * 1.05, lo = t.mean - t.amplitude * 1.05, yOf = (m) => y + Math.max(0, Math.min(H - 1, Math.round((hi - m) / (hi - lo) * (H - 1))));
  const bed = yOf(t.bareBelow), W = 24 * n; let prev = null;
  for (let c = 0; c < W; c++) { const h = (c + 0.5) / n, s = yOf(d.at(h)), dry = d.at(h) < t.bareBelow;
    A.rect(x + c, y, 1, H, P.page);
    if (dry) { A.rect(x + c, bed, 1, y + H - bed, P.tape); if (big) A.rect(x + c, bed, 1, 1, P.cloth); }
    else { A.rect(x + c, s, 1, bed - s, P.rule); A.rect(x + c, bed, 1, y + H - bed, P.shadow); }
    const a = prev === null ? s : prev + Math.sign(s - prev), from = Math.min(a, s), to = Math.max(a, s);
    A.rect(x + c, from, 1, to - from + 1, dry ? P.pencil : P.ink); prev = s; }
  return Object.assign(d, { yOf, W, x, y, H });
}
function tidePages(t, C, L, o) {
  const pl = plan('tide', C, L), T = C + 2, room = T * CW - 1, n = pl.places.find((b) => b.name === 'curve').pxAnHour, books = [];
  const B = book(C, L, Object.assign({ tab: 'TIDE', pageNo: 6 }, o)); books.push(B);
  const at = (nm, set) => (set || pl.places).find((b) => b.name === nm), A = B.leaves[0], R = B.leaves[1];
  const cb = at('curve'), W = 24 * n, x = A.X0 + Math.floor((room - W) / 2), y = A.yOf(cb.at[1]) - 1, H = cb.size[1] * LH;
  A.head('TIDE, DAY ' + t.day);
  const d = curve(A, t, t.day, x, y, n, H, true);
  const cell = (h, len) => Math.max(0, Math.min(T - len, Math.round((x + h * n - A.X0) / CW - len / 2)));
  for (const v of d.turns) A.text(cell(v.hour, 5), v.high ? cb.at[1] - 1 : cb.at[1] + cb.size[1], clock(v.hour), P.ink);
  for (const v of d.turns) A.rect(x + Math.floor(v.hour * n), v.high ? y - 1 : y + H - 1, 1, 2, P.ink);
  const band = A.yOf(at('bareBand').at[1]);
  A.rect(x, band + 6, W, 1, P.pencil); for (let h = 0; h <= 24; h += 6) A.rect(x + Math.min(W - 1, h * n), band + 3, 1, 3, P.pencil);
  for (const b of d.bare) { const x0 = x + Math.round(b[0] * n), x1 = x + Math.round(b[1] * n); A.rect(x0, band, x1 - x0, 6, P.tape); A.rect(x0, band, 1, 6, P.ink); A.rect(x1 - 1, band, 1, 6, P.ink); }
  const nx = x + Math.floor(t.hour * n); A.rect(nx, y - 1, 1, H + 1, P.stamp); A.rect(nx, band - 1, 1, 8, P.stamp); A.rect(nx - 2, y - 2, 5, 1, P.stamp); A.rect(nx - 1, y - 1, 3, 1, P.stamp);
  B.log.marks.push({ now: nx - x, n });
  let D = B, set = pl.places;
  if (pl.second) { D = book(C, L, Object.assign({ tab: 'TIDE', pageNo: 8 }, o)); books.push(D); set = pl.second; D.leaves[0].head('NEXT THREE DAYS'); }
  for (const b of set.filter((q) => q.name === 'nextDay')) { const M = D.leaves[0], w = b.size[0], k = b.pxAnHour, h = (b.size[1] - 1) * LH - 2;
    curve(M, t, t.day + b.day, M.xOf(b.at[0]), M.yOf(b.at[1]), k, h, false);
    const day = t.day + b.day, s = ('Day ' + day).length < w ? 'Day ' + day : String(day); M.text(b.at[0], b.at[1] + b.size[1] - 1, s, P.pencil); }
  const rising = d.at(t.hour + 0.05) > d.at(t.hour);
  R.head('Now ' + clock(t.hour) + ', ' + (rising ? 'rising' : 'falling'));
  d.turns.forEach((v, k) => { R.text(0, k, v.high ? 'High' : 'Low', P.pencil); R.text(5, k, clock(v.hour)); R.right(k, (Math.round(v.m * 10) / 10).toFixed(1) + ' m'); });
  const bh = at('bareHead', set), bt = at('bareTimes', set), E = D.leaves[1];
  if (bh.at[1] < 0) E.head('Flats bare'); else E.text(0, bh.at[1], 'Flats bare', P.ink);
  d.bare.forEach((b, k) => E.text(0, bt.at[1] + k, clock(b[0]) + ' to ' + (b[1] === 24 ? 'midnight' : clock(b[1])), P.pencil));
  if (!d.bare.length) E.text(0, bt.at[1], 'Not today', P.pencil);
  return books;
}

/* ---- the album. print(cell) gives the stored little picture, 48 x 34 ---- */
const THUMBS = 'sea-mammals-1/previews/5-album-1x-and-3x.png';
const thumb = (c) => ({ rel: THUMBS, img: picture(THUMBS).img, r: [4 + 52 * c[0], 4 + 38 * c[1], 48, 34] });
function print(A, b, f, k, how) {
  const x = A.xOf(b.at[0]), y = A.yOf(b.at[1]) + (how === 'tape' ? 2 : 0), w = b.px[0], h = b.px[1], t = thumb(f.cell);
  A.rect(x + 1, y + h, w, 1, P.shadow); A.rect(x, y, w, h, P.pageHi); A.pic(t, x + 1, y + 1, k, t.r);
  if (how === 'tape') { tape(A, x - 4, y - 2, 15, 6); tape(A, x + w - 11, y - 2, 15, 6); }
  else for (const [u, v] of [[0, 0], [1, 0], [0, 1], [1, 1]]) for (let j = 0; j < 6; j++) A.rect(u ? x + w - 6 + j : x, v ? y + h - 1 - j : y + j, 6 - j, 1, P.tabInk);
  if (f.asked) asked(A, x + w - (how === 'tape' ? 20 : 12), y - 2);
}
/* asked for: a length of red ribbon over the top edge, its tail cut in a notch */
function asked(A, x, y) { A.rect(x, y, 5, 15, P.ribbon); A.rect(x + 1, y, 2, 14, P.stamp); A.rect(x, y + 14, 2, 2, P.ribbon); A.rect(x + 3, y + 14, 2, 2, P.ribbon); A.rect(x + 5, y + 2, 1, 14, P.ribbonLo); }
function shorter(s, w) {                                  /* the game's own rule: whole words go, from the front, the count stays; but a lone whale keeps its kind */
  const q = s.replace(/^(Humpback|Minke|Pilot) whale$/, (m, k) => m.length > w ? k : m).split(' '), keep = /^\d+$/.test(q[0]) && q.length > 1 ? 1 : 0; while (q.join(' ').length > w && q.length - keep > 1) q.splice(keep, 1);
  const out = q.join(' '); return out[0].toUpperCase() + out.slice(1);
}
function albumPages(photos, size, C, L, o) {
  const pl = plan(size === 'large' ? 'albumLarge' : 'albumSmall', C, L), slots = pl.places.filter((b) => b.name === 'print'), caps = pl.places.filter((b) => b.name === 'caption'), books = [];
  if (!photos.length) { const B = book(C, L, Object.assign({ tab: 'PHOTO' }, o)); B.leaves[0].head('Photographs'); B.leaves[0].para(0, 0, B.T, L, 'No pictures yet. The first one you keep goes here.', P.pencil); return [B]; }
  for (let s = 0; s < photos.length; s += slots.length) {
    const B = book(C, L, Object.assign({ tab: 'PHOTO', pageNo: 2 + 2 * books.length, stocks: ['plain', 'plain'] }, o)); books.push(B);
    photos.slice(s, s + slots.length).forEach((f, k) => { const b = slots[k], c = caps[k], A = B.leaves[b.leaf]; print(A, b, f, pl.scale, size === 'large' ? 'tape' : 'corners');
      if (size === 'large') { const mid = (str, l, col) => A.text(Math.floor((B.T - str.length) / 2), l, str, col); mid(f.caption, c.at[1]); mid(f.when + ', ' + f.place, c.at[1] + 1, P.pencil); if (f.asked && c.size[1] > 2) mid('Asked for by ' + f.asked, c.at[1] + 2, P.stamp); }
      else { A.text(c.at[0], c.at[1], shorter(f.caption, c.size[0])); A.text(c.at[0], c.at[1] + 1, f.when, P.pencil); } });
  }
  return books;
}

/* ---- how-to: three steps ---- */
function howtoPages(keys, C, L, o) {
  const pl = plan('howto', C, L), books = [], draws = pl.places.filter((b) => b.name === 'drawing'), words = pl.places.filter((b) => b.name === 'words'); let B = null, slot = 0;
  for (const key of [].concat(keys)) { const h = HOWTO.find((q) => q.key === key);
    if (slot % 3 && pl.form === 'three steps a leaf') slot += 3 - slot % 3;
    h.steps.forEach((s, k) => { const n = slot % draws.length; if (n === 0) books.push(B = book(C, L, Object.assign({ tab: 'HOW', pageNo: 2 + 2 * books.length }, o)));
      const d = draws[n], w = words[n], A = B.leaves[d.leaf], one = pl.form !== 'three steps a leaf'; if (one || k === 0) A.head(h.head);
      const art = HOWART.draw(key, k), x = A.xOf(d.at[0]), y = A.yOf(d.at[1]); PX.put(B.img, art, x, y, pl.scale);
      if (one) A.text(10, 0, 'Step ' + (k + 1), P.pencil);
      A.para(w.at[0], w.at[1], w.size[0], w.size[1], s); slot++; B.log.drawings = (B.log.drawings || 0) + 1; }); }
  return books;
}
function mapPage(C, L, o) { return book(C, L, Object.assign({ tab: 'MAP', stocks: ['plain', 'plain'] }, o)); }

module.exports = { N, P, PX, BOOK, HOWTO, HOWART, TABS, FLAT, MARGIN, PLAN, plan, tabPlan, animal, platesOf, iconOf, picture, pick, wrap, lengthCm, lengthText, weightText,
  animalPage, unmetPage, indexPages, tidePages, tideDay, albumPages, howtoPages, mapPage, single, asked, tape, THUMBS };