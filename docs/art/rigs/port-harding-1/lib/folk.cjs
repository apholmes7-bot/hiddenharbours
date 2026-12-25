'use strict';
/* folk.cjs: the people of Port Harding, out of the character kit's own wardrobe (rig 13, through life2.cjs). Nothing here is a new garment: what the wardrobe has not is listed in docs/art/port-harding-1-intake.md.
     const F = require('./folk.cjs'); F.make('fo:digger_a:fork:SE')   F.make('fo:digger_a:walk:W:winter')
   One worker, one set of clothes, any number of poses: the same person is on the flats when the water is gone and on the wharf when it is there. The heads of forks, rakes and scrapers on a kit's shaft are ours. */
const L2 = require('./life2.cjs'), L = L2.L, H = L.H, X = L2.X, DIR = { N: 0, NE: 1, E: 2, SE: 3, S: 4, SW: 5, W: 6, NW: 7 }, box = () => L.WD().__parts.box, tube = () => L.WD().__parts.tube, rng = (k) => require('./painter.cjs').rng(k);
const m = (o, f) => ({ b: Object.assign({ sex: 'm' }, o), p: { footwear: f || 'rubber' } }), w = (o, f) => ({ b: Object.assign({ sex: 'f' }, o), p: { footwear: f || 'rubber' } });
const WHO = {
  /* flats at low water, wharf at high */
  digger_a: m({ garment: 'waders', outfit: 'moss', shirt: 'ochre', hat: 'flatcap', hatCol: 'char', beard: 'full', hair: 'chestnut', frame: 'broad' }),
  digger_b: w({ garment: 'overalls', outfit: 'denim', shirt: 'cream', hat: 'kerchief', hatCol: 'oat', hair: 'brown' }),
  digger_c: m({ garment: 'waders', outfit: 'slate', shirt: 'moss', hat: 'watchcap', hatCol: 'oat', hair: 'black', skin: 'umber' }),
  digger_d: w({ garment: 'sweater', outfit: 'moss', shirt: 'moss', bottom: 'trousers', hat: 'watchcap', hatCol: 'rust', hair: 'ginger', age: 'youth' }),
  bait_a: m({ garment: 'waders', outfit: 'drab', shirt: 'navy', hat: 'bucket', hatCol: 'moss', beard: 'full', hair: 'ginger' }),
  bait_b: w({ garment: 'oilskins', outfit: 'oil', shirt: 'moss', hat: 'kerchief', hatCol: 'navy', hair: 'black', skin: 'umber' }),
  bait_c: m({ garment: 'sweater', outfit: 'slate', shirt: 'slate', bottom: 'trousers', hat: 'flatcap', hatCol: 'moss', hair: 'white', age: 'elder', beard: 'moustache' }),
  weir_a: m({ garment: 'waders', outfit: 'black', shirt: 'slate', hat: 'souwester', hatCol: 'oil', beard: 'stubble' }),
  weir_b: m({ garment: 'oilskins', outfit: 'oil', shirt: 'navy', hat: 'watchcap', hatCol: 'navy', hair: 'sand', age: 'youth' }),
  weir_c: w({ garment: 'waders', outfit: 'moss', shirt: 'cream', hat: 'bucket', hatCol: 'oat', hair: 'auburn' }),
  weir_d: m({ garment: 'overalls', outfit: 'slate', shirt: 'ochre', hat: 'ballcap', hatCol: 'navy', hair: 'grey', age: 'elder', frame: 'stocky' }),
  dulse_a: w({ garment: 'workshirt', outfit: 'sky', shirt: 'white', bottom: 'trousers', hat: 'sunhat', hatCol: 'straw', hair: 'white', age: 'elder' }),
  dulse_b: w({ garment: 'overalls', outfit: 'plum', shirt: 'cream', hat: 'kerchief', hatCol: 'oat', hair: 'black', skin: 'olive' }),
  dulse_c: m({ garment: 'hoodie', outfit: 'slate', shirt: 'slate', bottom: 'trousers', hat: 'ballcap', hatCol: 'oat', age: 'youth', hair: 'brown' }),
  yard_a: m({ garment: 'coveralls', outfit: 'slate', shirt: 'white', hat: 'watchcap', hatCol: 'rust', beard: 'stubble', frame: 'broad' }),
  yard_b: m({ garment: 'workshirt', outfit: 'khaki', shirt: 'moss', bottom: 'trousers', hat: 'flatcap', hatCol: 'navy', beard: 'moustache', hair: 'grey', age: 'elder' }),
  yard_c: w({ garment: 'coveralls', outfit: 'navy', shirt: 'ochre', hat: 'ballcap', hatCol: 'oat', hair: 'sand' }),
  bed_a: m({ garment: 'overalls', outfit: 'drab', shirt: 'slate', hat: 'flatcap', hatCol: 'oat', beard: 'full', hair: 'white', age: 'elder', frame: 'stocky' }),
  bed_b: m({ garment: 'vest', outfit: 'moss', shirt: 'white', bottom: 'trousers', hat: 'watchcap', hatCol: 'char', hair: 'black', skin: 'bronze' }),
  boat_a: m({ garment: 'oilskins', outfit: 'oil', shirt: 'slate', hat: 'ballcap', hatCol: 'char', beard: 'full', hair: 'black' }),
  boat_b: w({ garment: 'oilskins', outfit: 'moss', shirt: 'cream', hat: 'watchcap', hatCol: 'oil', hair: 'chestnut' }),
  boat_c: m({ garment: 'sweater', outfit: 'cream', shirt: 'cream', bottom: 'trousers', hat: 'flatcap', hatCol: 'char', beard: 'full', hair: 'grey', age: 'elder' }),
  sluice: m({ garment: 'waders', outfit: 'slate', shirt: 'white', hat: 'sunhat', hatCol: 'straw', beard: 'moustache', hair: 'white', age: 'elder' }),
  /* the wharf's own */
  wharfinger: w({ garment: 'peacoat', outfit: 'navy', bottom: 'trousers', hat: 'captain', hair: 'grey', age: 'elder' }),
  hoist: m({ garment: 'vest', outfit: 'slate', shirt: 'cream', bottom: 'trousers', hat: 'watchcap', hatCol: 'moss', frame: 'heavy', hair: 'brown' }),
  porter_a: m({ garment: 'workshirt', outfit: 'denim', shirt: 'white', bottom: 'trousers', hat: 'ballcap', hatCol: 'oil', hair: 'brown', skin: 'umber' }),
  porter_b: w({ garment: 'overalls', outfit: 'moss', shirt: 'white', hat: 'kerchief', hatCol: 'navy', hair: 'sand' }),
  cargo_a: m({ garment: 'coveralls', outfit: 'khaki', shirt: 'white', hat: 'watchcap', hatCol: 'navy', beard: 'stubble' }, 'work'),
  cargo_b: m({ garment: 'sweater', outfit: 'navy', shirt: 'navy', bottom: 'trousers', hat: 'captain', beard: 'full', hair: 'grey' }, 'work'),
  salter: w({ garment: 'apron', outfit: 'slate', shirt: 'cream', apronCol: 'rubber', hat: 'kerchief', hatCol: 'oat', hair: 'brown' }),
  mender: m({ garment: 'sweater', outfit: 'moss', shirt: 'moss', bottom: 'trousers', hat: 'watchcap', hatCol: 'char', beard: 'full', hair: 'white', age: 'elder' }),
  /* the street, the farm, the hill */
  storekeeper: w({ garment: 'apron', outfit: 'plum', shirt: 'white', apronCol: 'ochre', hair: 'grey', hat: 'none' }, 'work'),
  smith: m({ garment: 'apron', outfit: 'char', shirt: 'slate', apronCol: 'canvas', hat: 'none', hair: 'black', beard: 'full', frame: 'heavy' }, 'work'),
  cook: m({ garment: 'apron', outfit: 'cream', shirt: 'white', apronCol: 'white', hat: 'none', hair: 'ginger', frame: 'pear' }, 'shoes'),
  postwoman: w({ garment: 'cardigan', outfit: 'navy', shirt: 'white', bottom: 'skirt', hat: 'beret', hatCol: 'navy', hair: 'auburn' }, 'shoes'),
  teacher: w({ garment: 'cardigan', outfit: 'moss', shirt: 'cream', bottom: 'longskirt', hair: 'black', hat: 'none', skin: 'olive' }, 'shoes'),
  child_a: w({ garment: 'pinafore', outfit: 'slate', shirt: 'white', age: 'child', hair: 'ginger', hat: 'none' }),
  child_b: m({ garment: 'sweater', outfit: 'ochre', shirt: 'ochre', bottom: 'shorts', age: 'child', hair: 'brown', hat: 'none' }),
  child_c: w({ garment: 'overalls', outfit: 'denim', shirt: 'ochre', age: 'child', hair: 'black', hat: 'none', skin: 'umber' }),
  child_d: m({ garment: 'hoodie', outfit: 'moss', shirt: 'moss', bottom: 'trousers', age: 'child', hair: 'sand', hat: 'watchcap', hatCol: 'oil' }),
  farmer_a: m({ garment: 'overalls', outfit: 'denim', shirt: 'ochre', hat: 'flatcap', hatCol: 'char', beard: 'full', hair: 'chestnut', frame: 'stocky' }),
  farmer_b: w({ garment: 'overalls', outfit: 'moss', shirt: 'cream', hat: 'sunhat', hatCol: 'straw', hair: 'ginger' }),
  farmer_c: m({ garment: 'overalls', outfit: 'slate', shirt: 'white', hat: 'sunhat', hatCol: 'straw', beard: 'moustache', hair: 'white', age: 'elder' }),
  farmer_d: w({ garment: 'workshirt', outfit: 'cream', shirt: 'white', bottom: 'longskirt', hat: 'sunhat', hatCol: 'straw', hair: 'sand' }),
  picker_a: w({ garment: 'cardigan', outfit: 'plum', shirt: 'cream', bottom: 'trousers', hat: 'kerchief', hatCol: 'oat', hair: 'black' }),
  picker_b: m({ garment: 'vest', outfit: 'drab', shirt: 'white', bottom: 'trousers', hat: 'flatcap', hatCol: 'oat', hair: 'brown' }),
  picker_c: w({ garment: 'overalls', outfit: 'slate', shirt: 'ochre', hat: 'sunhat', hatCol: 'straw', hair: 'grey', age: 'elder' }),
  picker_d: m({ garment: 'workshirt', outfit: 'sky', shirt: 'white', bottom: 'shorts', age: 'child', hair: 'chestnut', hat: 'ballcap', hatCol: 'navy' }),
  brook_a: m({ garment: 'waders', outfit: 'moss', shirt: 'cream', hat: 'bucket', hatCol: 'oat', hair: 'grey', age: 'elder', beard: 'stubble' }),
  brook_b: w({ garment: 'waders', outfit: 'slate', shirt: 'ochre', hat: 'kerchief', hatCol: 'navy', hair: 'brown' }),
  cooper_a: m({ garment: 'apron', outfit: 'moss', shirt: 'cream', apronCol: 'canvas', hat: 'flatcap', hatCol: 'char', beard: 'full', hair: 'grey', frame: 'stocky' }, 'work'),
  cooper_b: m({ garment: 'vest', outfit: 'slate', shirt: 'ochre', bottom: 'trousers', hat: 'none', hair: 'sand', age: 'youth' }, 'work'),
  elder_a: m({ garment: 'cardigan', outfit: 'slate', shirt: 'white', bottom: 'trousers', hat: 'flatcap', hatCol: 'oat', hair: 'white', age: 'elder', beard: 'full' }, 'work'),
  elder_b: w({ garment: 'cardigan', outfit: 'plum', shirt: 'cream', bottom: 'longskirt', hat: 'none', hair: 'white', age: 'elder' }, 'shoes'),
  visitor: w({ garment: 'slicker', outfit: 'oil', shirt: 'white', hat: 'none', hair: 'chestnut' }),
  watchman: m({ garment: 'greatcoat', outfit: 'char', hat: 'watchcap', hatCol: 'oat', beard: 'full', hair: 'grey', age: 'elder' }),
};
/* heads for a shaft: e the lower end */
/* a tool held by the line of the two hands (tip lifts its far end, side takes the slant out of it): e the far end, u the way it points, s across it, n up from it */
const HAY = { w_hay: { ramp: ['#5f4f24', '#7d6a33', '#9a8543', '#b49e55', '#cbb76d', '#ddcd8b'], gain: 2.6, bias: 2.3 } }, unit = (v) => { const l = Math.hypot(...v) || 1; return v.map(k => k / l); }, go = (p, ...m) => p.map((v, i) => m.reduce((q, [w, k]) => q + w[i] * k, v));
const tool = (q, fit) => (P, S0, B) => ({ mats: HAY, faces: X.make((o) => { let u = unit(P.handR.map((v, i) => v - P.handL[i])); u = unit([u[0] * (q.side == null ? 1 : q.side), u[1], u[2] + (q.tip || 0)]); const l = q.reach || ((q.z || .05) - P.handR[2]) / u[2], e = go(P.handR, [u, l]), s = unit([u[1], -u[0], 0]), n = [s[1] * u[2], -s[0] * u[2], s[0] * u[1] - s[1] * u[0]]; tube()(o, go(P.handR, [u, -(q.back || .5)]), e, q.r || .034, 6, q.mat || 'straw', q.b == null ? .2 : q.b); fit(o, e, u, s, n); })(P, S0, B) });
/* loose hay, k its size: a dark heart, and over it stalks bent across it, their ends hanging out all round; wider than it is tall */
const loose = (o, c, u, s, key, k = 1, n = 64) => { const R = rng('forkful' + key), T = tube(), w = unit([u[0], u[1], 0]), up = [0, 0, 1], f = []; L2.D3.dome(f, [0, 0, 0], .36 * k, .24 * k, .24 * k, 'hay', -1.4, 9, 3); for (const q of f) o.push(Object.assign(q, { v: q.v.map(p => go(c, [w, p[0]], [s, p[1]], [up, p[2] - .06 * k])) }));
  for (let i = 0; i < n; i++) { const a = R() * 6.283, q = Math.sqrt(R()), x = Math.cos(a) * q * .36 * k, y = Math.sin(a) * q * .22 * k, z = (.27 * (1 - q * q) * R.r(.7, 1.05) - .03) * k, h = R.r(-.6, .6) + (R.ok(.2) ? 1.3 : 0), d = go([0, 0, 0], [w, Math.cos(h)], [s, Math.sin(h)]), l = R.r(.14, .27) * k, m = go(c, [w, x], [s, y], [up, z]), b = Math.round(z / k * 9 + R.r(-.7, .7) - .9); for (const g of [-1, 1]) T(o, m, go(m, [d, g * l], [up, -(R.r(.03, .11) + q * .06) * k]), R.r(.019, .026), 4, 'hay', b); } };
const pitch = (key) => (o, e, u, s, n) => { const T = tube(); T(o, go(e, [s, -.17]), go(e, [s, .17]), .028, 5, 'iron', .2); for (const k of [-.17, 0, .17]) { const m = go(e, [s, k], [u, .3], [n, -.05]); T(o, go(e, [s, k]), m, .026, 5, 'iron', .2); T(o, m, go(m, [u, .58], [n, .02]), .026, 5, 'iron', .4); } loose(o, go(e, [u, .37], [n, .06]), u, s, key, .94); };
/* a wooden hay rake: a head nearly a metre wide, pegs in it, two stays to the shaft; with a key it draws hay */
const hayrake = (key) => (o, e, u, s) => { const T = tube(), a = go(e, [s, -.42]), b = go(e, [s, .42]), w = unit([u[0], u[1], 0]); T(o, a, b, .034, 6, 'straw', .5); for (const k of [-.24, .24]) T(o, go(e, [u, -.34]), go(e, [s, k]), .016, 5, 'straw', -.3); for (let i = 0; i < 8; i++) { const p = go(a, [s, .03 + i * .111]); T(o, p, [p[0], p[1], p[2] - .1], .016, 4, 'straw', -.9); } if (key) for (const [k, z] of [[-.24, .62], [.22, .72]]) loose(o, go([e[0], e[1], .03], [s, k], [w, -.2]), s, w, key + k, z, 30); };
const fork = () => (o, e) => { const T = tube(); box()(o, e[0] - .1, e[0] + .1, e[1] - .02, e[1] + .02, e[2] - .03, e[2] + .02, 'iron', .3); for (const x of [-.1, -.033, .033, .1]) T(o, [e[0] + x, e[1], e[2]], [e[0] + x, e[1] + .27, e[2] - .06], .014, 5, 'iron', .4); };
/* a hull scraper: a flat iron across the end of the shaft, laid along the planks when he stands half turned */
const scraper = (o, e, u) => { const w = [.707, .707, 0], T = tube(); T(o, go(e, [u, -.07]), e, .034, 6, 'iron', .3); for (const z of [-.022, .022]) T(o, go(e, [w, -.13], [[0, 0, 1], z]), go(e, [w, .13], [[0, 0, 1], z]), .026, 5, 'galv', 1.8); };
const blade = (o, e) => box()(o, e[0] - .09, e[0] + .09, e[1] - .01, e[1] + .02, e[2] - .03, e[2] + .05, 'galv', .6), hoop = (o, e) => { const T = tube(), n = 10, r = .26; for (let i = 0; i < n; i++) { const a = i / n * 6.283, b = (i + 1) / n * 6.283; T(o, [e[0] + r * Math.cos(a), e[1] + .1, e[2] + r * Math.sin(a)], [e[0] + r * Math.cos(b), e[1] + .1, e[2] + r * Math.sin(b)], .02, 5, 'iron', .4); } };
const tub = (x, y, g) => X.make((o, D) => { D.tube(o, [x, y, 0], [x, y, .3], .19, 10, 'rope', .1); D.tube(o, [x, y, .29], [x, y, .33], .165, 10, g, .7); }), over = X.make((o, D, Q) => { const h = Q.handR; D.tube(o, h, [h[0] + .02, h[1] - .6, h[2] + 1.1], .02, 6, 'wood', .3); });
const held = X.make((o, D, P) => { const a = P.handL, b = P.handR, x = (a[0] + b[0]) / 2, y = (a[1] + b[1]) / 2 + .08, z = (a[2] + b[2]) / 2; for (const k of [0, .12, .24]) D.box(o, x - .27, x + .27, y - .19, y + .19, z - .2 + k, z - .11 + k, 'wood', .4 - k); });
/* apples: one to a hand, a tub heaped with them, a basket of them in the left hand */
const FRUIT = { w_fruit: { ramp: ['#4a1a16', '#6d2620', '#8f352a', '#ac4c36', '#c56e48', '#d8986a'], gain: 2, bias: 1.5 } }, apple = (o, D, p, b = 0, r = .06) => { D.dome(o, p, r, r, r * 1.1, 'fruit', b, 7, 2); D.tube(o, [p[0], p[1], p[2] - r * .8], p, r * .9, 7, 'fruit', b - 1); }, fruit = (fn) => (P, S0, B) => ({ mats: FRUIT, faces: X.make(fn)(P, S0, B) });
const heaped = (o, D, x, y, z, r) => { D.tube(o, [x, y, z - .03], [x, y, z], r, 10, 'fruit', -1.6); [[0, 1], [.9, .6], [2, .6], [3.1, .6], [4.2, .6], [5.3, .6], [.4, .1], [2.5, .1], [4.6, .1]].forEach(([a, q], i) => apple(o, D, [x + Math.cos(a) * r * (i ? q : 0), y + Math.sin(a) * r * (i ? q : 0), z + (i ? .07 * (1 - q) : .06) + .02], [.4, -.4, .9, 0, .6, -.6, .3, 1, -.2][i])); };
const tubful = (x, y) => fruit((o, D) => { D.tube(o, [x, y, 0], [x, y, .27], .2, 10, 'rope', .1); D.tube(o, [x, y, .1], [x, y, .14], .208, 10, 'wood', -1); heaped(o, D, x, y, .27, .17); }), oneIn = (h) => fruit((o, D, P) => apple(o, D, go(P[h], [[0, .03, .02], 1]), .6, .065));
const basketIn = (h) => fruit((o, D, P) => { const p = P[h], x = p[0] + (h === 'handL' ? -.05 : .05); D.tube(o, [x, p[1], p[2] - .36], [x, p[1], p[2] - .13], .17, 10, 'rope', .1); heaped(o, D, x, p[1], p[2] - .14, .14); for (const k of [-.16, .16]) D.tube(o, [x, p[1] + k, p[2] - .14], p, .016, 5, 'wood', .1); });
/* the smith's hammer, short in the shaft */
const sledge = X.make((o, D, P) => { const a = P.handL, b = P.handR, u = unit([b[0] - a[0], b[1] - a[1], b[2] - a[2]]), e = go(b, [u, .34]); D.tube(o, a, e, .02, 6, 'wood', .3); D.box(o, e[0] - .05, e[0] + .05, e[1] - .1, e[1] + .1, e[2] - .05, e[2] + .05, 'iron', .4); });
const POSE = {
  stand: { clip: 'idle' }, look: { clip: 'lookSea', u: .3 }, talk: { clip: 'talkStanding', u: .3 }, listen: { clip: 'listenNod', u: .3 }, laugh: { clip: 'laughStanding', u: .4 }, lean: { clip: 'leanWall', u: .2 }, warm: { clip: 'warmHands', u: .3 }, yawn: { clip: 'yawn', u: .5 }, point: { clip: 'pointWay', u: .5 }, wave: { clip: 'wave', u: .4 },
  walk: { clip: 'walk', u: .1 }, walk2: { clip: 'walk', u: .6 }, slow: { clip: 'walkSlow', u: .4 }, stoop: { clip: 'walkStooped', u: .3 }, home: { clip: 'walkCarry', u: .3, props: () => [H.basket('slate')] },
  fork: { clip: 'dig', u: .4, props: () => [H.shaft(.1, .12, .02, 'wood', fork())] }, spade: { clip: 'dig', u: .3, props: () => [H.shaft(.1, .12, .02, 'wood', blade)] }, pick: { clip: 'pickShell', u: .5, props: () => [tub(.55, .3, 'slate')] }, pick2: { clip: 'pickShell', u: .3 }, kneel: { clip: 'clamToBucket', u: .25 }, dulse: { clip: 'pickShell', u: .6, props: () => [tub(.5, .35, 'plum')] },
  sweep: { clip: 'sweep', u: .4, props: () => [H.shaft(.1, .25, .018, 'wood', H.broomHead)] }, rake: { clip: 'dig', u: .6, props: () => [tool({ z: .1, back: .75 }, hayrake())] }, rakehay: { clip: 'dig', u: .6, props: () => [tool({ z: .1, back: .75 }, hayrake('c'))] }, hay: { clip: 'cast', u: .6, props: () => [tool({ reach: .46, back: .7, tip: .3, side: .2 }, pitch('a'))] }, pitch: { clip: 'hold', u: .3, props: () => [tool({ reach: .62, back: .6, tip: -.25 }, pitch('b'))] }, shoulder: { clip: 'walk', u: .1, props: () => [over] },
  /* facing half away from the hull's length (NE): knees bent, both hands on a short shaft: the iron goes along her bottom, a hand under the white */ scrape: { clip: 'dig', u: .5, props: () => [tool({ reach: .3, back: .3, tip: .84, r: .026, b: -.2 }, scraper)] }, /* under a dragger the boot top is higher: he stands to it */ 'scrape@boat_a': { clip: 'dig', u: 0, props: () => [tool({ reach: .34, back: .34, tip: 1.3, r: .026, b: -.2 }, scraper)] }, tar: { clip: 'stirPot', u: .5, props: () => [X.brush('black'), X.pot('handL', 'black')] }, low: { clip: 'lineMakeFast', f: 7, props: () => [X.brush('black')] }, net: { clip: 'haul', u: .4, props: () => [H.shaft(.35, .3, .02, 'wood', hoop)] },
  basket: { clip: 'carryBucketWalk', u: .3, props: () => [H.basket('slate')] }, herring: { clip: 'carryBucketWalk', u: .6, props: () => [H.basket('slate')] }, apples: { clip: 'carryBucketWalk', u: .3, props: () => [basketIn('handR')] }, pails: { clip: 'walk+buckets', u: .1, props: () => [H.pail('handR'), H.pail('handL')] }, barrow: { clip: 'walk+buckets', u: .1, props: () => [H.barrow({ paint: 'driftwood', variant: 1 })] },
  crate: { clip: 'carryCrateWalk', u: .3, props: () => [H.crate('wood')] }, up: { clip: 'crateUpToWharf', u: .5, props: () => [held] }, take: { clip: 'crateTakeFromBoat', u: .4, props: () => [held] }, shelf: { clip: 'stackShelf', u: .5 }, haul: { clip: 'haul', u: .4 }, coil: { clip: 'walk', u: .1, props: () => [X.coilShoulder('rope', 1)] }, fast: { clip: 'lineMakeFast', u: .5 },
  climb: { clip: 'ladderUp', u: .3 }, /* on the third rung of ph_apple_ladder, one arm out among the leaves: the picture is lifted, its pivot is the ground */ pluck: { clip: 'pointWay', u: .4, lift: 1.07, props: () => [oneIn('handR'), basketIn('handL')] }, gather: { clip: 'pickShell', u: .5, props: () => [tubful(.2, .85), oneIn('handR')] }, munch: { clip: 'drinkStanding', u: .4, props: () => [oneIn('handR')] }, down: { clip: 'ladderDown', u: .6 }, sit: { clip: 'sitIdle', u: 0, props: () => [X.seat(.45)] }, edge: { clip: 'sitIdle', u: 0 }, wait: { clip: 'sitWait', u: .3, props: () => [X.seat(.45)] }, mug: { clip: 'sitIdle', u: 0, props: () => [X.seat(.45), X.cup('handR')] }, chop: { clip: 'chop', u: .3 }, strike: { clip: 'chop', u: .3, props: () => [sledge] }, hold: { clip: 'hold', u: .3 }, write: { clip: 'tallyBook', u: .3 }, school: { clip: 'schoolWalk', u: .2 }, skip: { clip: 'skip', u: .3 }, throw: { clip: 'throwStone', u: .4 }, worn: { clip: 'wornWalk', u: .3 }, note: { clip: 'talkStanding', u: .1, props: () => [X.clip()] }, drive: { clip: 'drive', u: 0 }, lap: { clip: 'sitIdle', u: 0, props: () => [X.seat(.45), X.lapNet('netG')] },
};
const winterOf = (b) => b.age === 'child' ? { garment: 'parka', bottom: 'trousers', hat: 'watchcap', hatCol: b.outfit === 'ochre' ? 'oat' : 'oil' } : /oilskins|waders/.test(b.garment) ? { shirt: /white|cream|oat|ochre/.test(b.shirt) ? 'char' : b.shirt, hat: 'watchcap', hatCol: !b.hatCol || /straw|cream|white/.test(b.hatCol) ? 'char' : b.hatCol } : { garment: b.sex === 'f' ? 'parka' : 'greatcoat', bottom: 'trousers', hat: /none|sunhat|beret|bucket/.test(b.hat) ? 'watchcap' : b.hat, hatCol: b.hatCol && b.hatCol !== 'straw' ? b.hatCol : 'oat' };
const got = (p) => typeof p === 'function' ? p() : p;
function make(name) { const [, who, pose, dir, season] = name.split(':'), k = WHO[who], q = POSE[pose + '@' + who] || POSE[pose]; if (!k || !q || DIR[dir] == null) throw Error('nobody called ' + name); const d = Object.assign({ b: Object.assign({}, k.b), p: k.p, clip: q.clip, dir: (DIR[dir] + (q.turn || 0)) % 8 }, q.f != null ? { f: q.f } : { u: q.u || 0 }, q.props ? { props: q.props() } : {}, q.lift ? { lift: q.lift, noShadow: true } : {}); const c = L2.trim(L2.person(d, season === 'winter' ? Object.assign({ footwear: 'rubber' }, winterOf(k.b)) : null)); c.name = name; return c; }
module.exports = { make, WHO, POSE, DIR };
