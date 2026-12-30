'use strict';
/* node checks/check.cjs           last line RESULT: PASS or RESULT: FAIL
   node checks/check.cjs --prove   breaks each check once; every break must be caught */
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const ROOT = path.join(__dirname, '..'), { K, P, SIZES, PHONE, tabs } = require('../pages.cjs'), build = require('../build.cjs'), { N, PX, MARGIN } = K;
const KIT = new Set(); const take = (v) => { if (typeof v === 'string' && /^#[0-9a-f]{6}$/i.test(v)) KIT.add(parseInt(v.slice(1), 16)); else if (v && typeof v === 'object') Object.values(v).forEach(take); };
take(N.DAY); take(N.GOLD); take(N.SKIN);

const CHECK = {
  colours(B) { const bad = [], { img, log } = B; for (let y = 0; y < img.h; y++) for (let x = 0; x < img.w; x++) { const i = (y * img.w + x) * 4; if (!img.d[i + 3]) continue;
    if (KIT.has(img.d[i] << 16 | img.d[i + 1] << 8 | img.d[i + 2])) continue;
    const own = log.pictures.some((p) => { if (x < p.x || y < p.y || x >= p.x + p.w || y >= p.y + p.h) return false; const s = ((p.r[1] + Math.floor((y - p.y) / p.k)) * p.img.w + p.r[0] + Math.floor((x - p.x) / p.k)) * 4; return p.img.d[s + 3] > 0; });
    if (!own) { bad.push('colour at ' + x + ',' + y); if (bad.length > 2) return bad; } } return bad; },
  letters(B) { const bad = [], taken = {}; for (const t of B.log.texts) { const lf = B.lay.leaves[t.leaf], dx = t.x - lf.titleX, dy = t.y - lf.rows[0].top;
    if (dx % 5 || (t.l >= 0 ? dy % 10 : t.y !== lf.head.y)) bad.push('"' + t.str + '" is off the letters');
    if (t.c < -2 || t.c + t.str.length > B.C + 2 || t.l >= B.L) bad.push('"' + t.str + '" leaves the page');
    for (let i = 0; i < t.str.length; i++) { if (!N.FONT[t.str[i]]) bad.push('no letter for ' + t.str[i]); if (t.str[i] === ' ') continue; const k = [t.leaf, t.c + i, t.l].join(); if (taken[k]) bad.push('"' + t.str + '" lies on "' + taken[k] + '"'); taken[k] = t.str; }
    for (const p of B.log.pictures) if (p.leaf === t.leaf && t.x < p.x + p.w && t.x + t.str.length * 5 - 1 > p.x && t.y < p.y + p.h && t.y + 6 > p.y) bad.push('"' + t.str + '" lies on a picture'); } return bad; },
  words(B) { return B.log.words.filter((w) => w.rows.join(' ') !== w.str || w.rows.length > w.h || w.rows.some((r) => r.length > w.w)).map((w) => 'cut: "' + w.str + '"'); },
  size(B) { const f = B.lay.leaves.every((l) => l.w === 5 * B.C + 29 && l.h === 10 * B.L + 24), g = B.C >= 16 && B.C <= 40 && B.L >= 6 && B.L <= 22; return f && g && B.lay.w === 10 * B.C + 100 && B.lay.h === 10 * B.L + 32 && B.lay.s === 1 ? [] : ['page is not 5c + 29 by 10L + 24']; },
  pictures(B) { const bad = []; for (const p of B.log.pictures) { const f = path.join(ROOT, '..', p.rel); if (!fs.existsSync(f)) { bad.push('missing ' + p.rel); continue; } if (!Number.isInteger(p.k)) bad.push(p.rel + ' at ' + p.k + ' times');
    const l = B.lay.leaves[p.leaf]; if (p.x < l.x || p.y < l.y || p.x + p.w > l.x + l.w || p.y + p.h > l.y + l.h) bad.push(p.rel + ' runs off the page'); } return bad; },
  plates(book) { const bad = []; for (const a of book.animals) { for (const rel of K.platesOf(a).concat(K.iconOf(a))) { const f = path.join(ROOT, '..', rel); try { const i = PX.read(f); if (/finfish.*plates|ShellPlate/.test(rel) && (i.w !== 160 || i.h !== 96)) bad.push(rel + ' is not 160 x 96'); if (i.d[3]) bad.push(rel + ' is not clear behind'); } catch (e) { bad.push(rel + ': ' + e.message.split('\n')[0]); } }
    if (a.short.some((s) => s.length > 18) || a.long.some((s) => s.length > 33) || a.short.length !== 2 || a.long.length !== 2) bad.push(a.name + ': a note is too long'); if (a.name.length > 18) bad.push(a.name + ' is too long'); if (/^(wildlife|bird)\./.test(a.id) !== (a.chapter === 'seen')) bad.push(a.name + ' is in the wrong chapter'); } return bad; },
  same(make) { const h = () => crypto.createHash('sha256').update(PX.encode(make().img)).digest('hex'); return h() === h() ? [] : ['two drawings differ']; },
  files(lay, pc) { const bad = []; if (fs.readFileSync(path.join(ROOT, 'layouts.json'), 'utf8') !== lay) bad.push('layouts.json is stale'); for (const n in pc) { const f = path.join(ROOT, 'pieces', n); if (!fs.existsSync(f) || !fs.readFileSync(f).equals(pc[n])) bad.push('pieces/' + n + ' is stale'); } return bad; },
  touch(l) { const q = l.sizes[PHONE.join('x')], bad = [], hit = (n, w, h) => { if (w * 2 < 44 || h * 2 < 44) bad.push(n + ' is ' + w * 2 + ' x ' + h * 2 + ' under a finger'); };
    for (const s in q.tabs) q.tabs[s].forEach((t) => hit('tab ' + t.label, t.hit[0], t.hit[1])); for (const p of ['index', 'seenIndex']) q.pages[p].places.filter((b) => b.name === 'entry').forEach((b) => hit(p, b.size[0] * 5, b.size[1] * 10)); for (const p of ['albumLarge', 'albumSmall']) q.pages[p].places.filter((b) => b.name === 'print').forEach((b) => hit(p, b.px[0], b.px[1])); hit('page corner', ...q.turnCornerPx); return bad; },
  tabs(C, L, touch) { const bad = []; for (const s of ['fold', 'top', 'both']) { const reach = new Set(); for (const t of K.FLAT) { const list = K.tabPlan(s, t, C, L, touch); if (list.filter((q) => q.on && q.label === t).length !== 1) bad.push(s + ': ' + t + ' is not shown open'); for (const q of list) { reach.add(q.opens || q.label); if (q.label.length > 5) bad.push(q.label + ' is cut'); if (q.side !== 'top' && q.y + q.h > N.totalH(L)) bad.push(s + ' at ' + C + 'x' + L + ': ' + q.label + ' hangs below the book'); } } if (K.FLAT.some((t) => !reach.has(t))) bad.push(s + ': a tab cannot be reached'); } return bad; },
};
const perBook = ['colours', 'letters', 'words', 'size', 'pictures'];

if (process.argv.includes('--prove')) {
  const cod = () => P.gate(17, 12)[0], L = () => JSON.parse(build.layouts()); let n = 0, ok = true;
  const broken = { colours: () => { const B = cod(); B.ctx.fillStyle = '#12ab34'; B.ctx.fillRect(MARGIN + 40, MARGIN + 40, 1, 1); return CHECK.colours(B); }, letters: () => { const B = cod(); B.log.texts[0].x++; return CHECK.letters(B); }, words: () => { const B = cod(); B.log.words[0].rows.pop(); return CHECK.words(B); },
    size: () => { const B = cod(); B.lay.leaves[0].w++; return CHECK.size(B); }, pictures: () => { const B = cod(); B.log.pictures[0].rel = 'none.png'; return CHECK.pictures(B); }, plates: () => { const b = JSON.parse(JSON.stringify(K.BOOK)); b.animals[0].plate = 'codd'; return CHECK.plates(b); },
    same: () => CHECK.same(() => { const B = cod(); B.img.d[0] = n++; return B; }), files: () => CHECK.files(build.layouts() + ' ', {}), touch: () => { const l = L(); l.sizes['26x13'].tabs.fold[0].hit[1] = 15; return CHECK.touch(l); }, tabs: () => { const keep = K.TABS[0].label; K.TABS[0].label = 'TO-DO LIST'; const r = CHECK.tabs(17, 12); K.TABS[0].label = keep; return r; } };
  for (const c of Object.keys(CHECK)) { const r = broken[c](); console.log((r.length ? 'caught  ' : 'MISSED  ') + c + (r.length ? ': ' + r[0] : '')); if (!r.length) ok = false; }
  console.log('RESULT: ' + (ok ? 'PASS' : 'FAIL')); process.exit(ok ? 0 : 1);
}
const fails = [], count = {}; let books = 0;
const run = (name, where, r) => { count[name] = (count[name] || 0) + 1; r.forEach((m) => fails.push(name + ' | ' + where + ' | ' + m)); };
const look = (where, make) => { try { for (const B of make()) { books++; for (const c of perBook) run(c, where, CHECK[c](B)); } } catch (e) { fails.push('drawing | ' + where + ' | ' + e.message); } };
for (const [C, L] of SIZES) { for (const p in P) { look(p + ' ' + C + 'x' + L, () => P[p](C, L)); run('same', p, CHECK.same(() => P[p](C, L)[0])); } look('tabs ' + C + 'x' + L, () => tabs(C, L)); }
/* every legal size, the pages whose places change with it */
for (let C = 16; C <= 40; C++) for (let L = 6; L <= 22; L++) { for (const p of ['animals', 'tideWorst', 'albumLarge', 'albumSmall', 'howto', 'seen']) look(p + ' ' + C + 'x' + L, () => p === 'animals' ? P[p](C, L) : P[p](C, L).slice(0, 2)); run('tabs', C + 'x' + L, CHECK.tabs(C, L, false)); }
run('tabs', 'phone', CHECK.tabs(PHONE[0], PHONE[1], true)); run('plates', 'names', CHECK.plates(K.BOOK)); run('files', 'on disk', CHECK.files(build.layouts(), build.pieces())); run('touch', 'phone', CHECK.touch(JSON.parse(build.layouts())));
for (const c of Object.keys(CHECK)) console.log(c + ': ' + count[c] + ' looked at, ' + fails.filter((f) => f.startsWith(c + ' |')).length + ' wrong');
console.log(books + ' spreads drawn'); [...new Set(fails)].slice(0, 30).forEach((f) => console.log('  ' + f));
console.log('RESULT: ' + (fails.length ? 'FAIL' : 'PASS')); process.exit(fails.length ? 1 : 0);