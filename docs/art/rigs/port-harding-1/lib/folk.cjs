'use strict';
/* folk.cjs: the people of Port Harding, out of the character kit's own wardrobe (rig 13, through life2.cjs). Nothing here is a new garment: what the wardrobe has not is listed in docs/art/port-harding-1-intake.md.
     const F = require('./folk.cjs'); F.make('fo:digger_a:fork:SE')   F.make('fo:digger_a:walk:W:winter')
   One worker, one set of clothes, any number of poses: the same person is on the flats when the water is gone and on the wharf when it is there. The heads of forks, rakes and scrapers on a kit's shaft are ours. */
const L2 = require('./life2.cjs'), L = L2.L, H = L.H, X = L2.X, DIR = { N: 0, NE: 1, E: 2, SE: 3, S: 4, SW: 5, W: 6, NW: 7 }, box = () => L.WD().__parts.box, tube = () => L.WD().__parts.tube;
const m = (o, f) => ({ b: Object.assign({ sex: 'm' }, o), p: { footwear: f || 'rubber' } }), w = (o, f) => ({ b: Object.assign({ sex: 'f' }, o), p: { footwear: f || 'rubber' } });
const WHO = {
  /* flats at low water, wharf at high */
  digger_a: m({ garment: 'waders', outfit: 'moss', shirt: 'ochre', hat: 'flatcap', hatCol: 'char', beard: 'full', hair: 'chestnut', frame: 'broad' }),
  digger_b: w({ garment: 'overalls', outfit: 'denim', shirt: 'cream', hat: 'kerchief', hatCol: 'oat', hair: 'brown' }),
  digger_c: m({ garment: 'waders', outfit: 'slate', shirt: 'moss', hat: 'watchcap', hatCol: 'oat', hair: 'black', skin: 'umber' }),
  digger_d: w({ garment: 'sweater', outfit: 'moss', shirt: 'moss', bottom: 'trousers', hat: 'watchcap', hatCol: 'rust', hair: 'ginger', age: 'youth' }),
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
  picker_a: w({ garment: 'cardigan', outfit: 'cream', shirt: 'cream', bottom: 'trousers', hat: 'kerchief', hatCol: 'oat', hair: 'black' }),
  picker_b: m({ garment: 'vest', outfit: 'drab', shirt: 'white', bottom: 'trousers', hat: 'flatcap', hatCol: 'oat', hair: 'brown' }),
  cooper_a: m({ garment: 'apron', outfit: 'moss', shirt: 'cream', apronCol: 'canvas', hat: 'flatcap', hatCol: 'char', beard: 'full', hair: 'grey', frame: 'stocky' }, 'work'),
  cooper_b: m({ garment: 'vest', outfit: 'slate', shirt: 'ochre', bottom: 'trousers', hat: 'none', hair: 'sand', age: 'youth' }, 'work'),
  elder_a: m({ garment: 'cardigan', outfit: 'slate', shirt: 'white', bottom: 'trousers', hat: 'flatcap', hatCol: 'oat', hair: 'white', age: 'elder', beard: 'full' }, 'work'),
  elder_b: w({ garment: 'cardigan', outfit: 'plum', shirt: 'cream', bottom: 'longskirt', hat: 'none', hair: 'white', age: 'elder' }, 'shoes'),
  visitor: w({ garment: 'slicker', outfit: 'oil', shirt: 'white', hat: 'none', hair: 'chestnut' }),
  watchman: m({ garment: 'greatcoat', outfit: 'char', hat: 'watchcap', hatCol: 'oat', beard: 'full', hair: 'grey', age: 'elder' }),
};
/* heads for a shaft: e the lower end */
/* a forkful of hay: a rough lump, wider than the fork, with ends hanging out of it */
const wisp = (o, e, m) => { const T = tube(); for (const [x, y, z, a, b, c, r] of [[-.26, .1, .05, .24, .2, .12, .13], [-.2, .3, .1, .26, .28, .08, .12], [-.1, .16, .2, .16, .3, .22, .11], [.1, .06, .02, .34, .16, -.06, .08], [-.18, .22, 0, -.36, .3, -.12, .06], [.02, .3, .04, .08, .46, -.08, .07]]) T(o, [e[0] + x, e[1] + y, e[2] + z], [e[0] + a, e[1] + b, e[2] + c], r, 6, m, .2 + z); };
const fork = (load) => (o, e) => { const T = tube(); box()(o, e[0] - .1, e[0] + .1, e[1] - .02, e[1] + .02, e[2] - .03, e[2] + .02, 'iron', .3); for (const x of [-.1, -.033, .033, .1]) T(o, [e[0] + x, e[1], e[2]], [e[0] + x, e[1] + .27, e[2] - .06], .014, 5, 'iron', .4); if (load) wisp(o, e, load); };
const rake = (o, e) => { box()(o, e[0] - .34, e[0] + .34, e[1] - .025, e[1] + .025, .07, .12, 'wood', .6); for (let i = 0; i < 9; i++) { const x = e[0] - .32 + i * .08; box()(o, x - .012, x + .012, e[1] - .02, e[1] + .02, 0, .07, 'wood', -.4); } };
const blade = (o, e) => box()(o, e[0] - .09, e[0] + .09, e[1] - .01, e[1] + .02, e[2] - .03, e[2] + .05, 'galv', .6), hoop = (o, e) => { const T = tube(), n = 10, r = .26; for (let i = 0; i < n; i++) { const a = i / n * 6.283, b = (i + 1) / n * 6.283; T(o, [e[0] + r * Math.cos(a), e[1] + .1, e[2] + r * Math.sin(a)], [e[0] + r * Math.cos(b), e[1] + .1, e[2] + r * Math.sin(b)], .02, 5, 'iron', .4); } };
const tub = (x, y, g) => X.make((o, D) => { D.tube(o, [x, y, 0], [x, y, .3], .19, 10, 'rope', .1); D.tube(o, [x, y, .29], [x, y, .33], .165, 10, g, .7); }), over = X.make((o, D, Q) => { const h = Q.handR; D.tube(o, h, [h[0] + .02, h[1] - .6, h[2] + 1.1], .02, 6, 'wood', .3); });
const held = X.make((o, D, P) => { const a = P.handL, b = P.handR, x = (a[0] + b[0]) / 2, y = (a[1] + b[1]) / 2 + .08, z = (a[2] + b[2]) / 2; for (const k of [0, .12, .24]) D.box(o, x - .27, x + .27, y - .19, y + .19, z - .2 + k, z - .11 + k, 'wood', .4 - k); });
const POSE = {
  stand: { clip: 'idle' }, look: { clip: 'lookSea', u: .3 }, talk: { clip: 'talkStanding', u: .3 }, listen: { clip: 'listenNod', u: .3 }, laugh: { clip: 'laughStanding', u: .4 }, lean: { clip: 'leanWall', u: .2 }, warm: { clip: 'warmHands', u: .3 }, yawn: { clip: 'yawn', u: .5 }, point: { clip: 'pointWay', u: .5 }, wave: { clip: 'wave', u: .4 },
  walk: { clip: 'walk', u: .1 }, walk2: { clip: 'walk', u: .6 }, slow: { clip: 'walkSlow', u: .4 }, stoop: { clip: 'walkStooped', u: .3 }, home: { clip: 'walkCarry', u: .3, props: () => [H.basket('slate')] },
  fork: { clip: 'dig', u: .4, props: () => [H.shaft(.1, .12, .02, 'wood', fork())] }, spade: { clip: 'dig', u: .3, props: () => [H.shaft(.1, .12, .02, 'wood', blade)] }, pick: { clip: 'pickShell', u: .5, props: () => [tub(.55, .3, 'slate')] }, pick2: { clip: 'pickShell', u: .3 }, kneel: { clip: 'clamToBucket', u: .25 }, dulse: { clip: 'pickShell', u: .6, props: () => [tub(.5, .35, 'plum')] },
  sweep: { clip: 'sweep', u: .4, props: () => [H.shaft(.1, .25, .018, 'wood', H.broomHead)] }, rake: { clip: 'sweep', u: .4, props: () => [H.shaft(.1, .25, .018, 'wood', rake)] }, hay: { clip: 'sweep', u: .4, props: () => [H.shaft(.3, .3, .02, 'wood', fork('gold'))] }, shoulder: { clip: 'walk', u: .1, props: () => [over] },
  scrape: { clip: 'stirPot', u: .5, props: () => [H.shaft(1.55, .1, .016, 'wood', blade, 'handL')] }, tar: { clip: 'stirPot', u: .5, props: () => [X.brush('black'), X.pot('handL', 'black')] }, low: { clip: 'lineMakeFast', f: 7, props: () => [X.brush('black')] }, net: { clip: 'haul', u: .4, props: () => [H.shaft(.35, .3, .02, 'wood', hoop)] },
  basket: { clip: 'carryBucketWalk', u: .3, props: () => [H.basket('slate')] }, herring: { clip: 'carryBucketWalk', u: .6, props: () => [H.basket('slate')] }, apples: { clip: 'carryBucketWalk', u: .3, props: () => [H.basket('red')] }, pails: { clip: 'walk+buckets', u: .1, props: () => [H.pail('handR'), H.pail('handL')] }, barrow: { clip: 'walk+buckets', u: .1, props: () => [H.barrow({ paint: 'driftwood', variant: 1 })] },
  crate: { clip: 'carryCrateWalk', u: .3, props: () => [H.crate('wood')] }, up: { clip: 'crateUpToWharf', u: .5, props: () => [held] }, take: { clip: 'crateTakeFromBoat', u: .4, props: () => [held] }, shelf: { clip: 'stackShelf', u: .5 }, haul: { clip: 'haul', u: .4 }, coil: { clip: 'walk', u: .1, props: () => [X.coilShoulder('rope', 1)] }, fast: { clip: 'lineMakeFast', u: .5 },
  climb: { clip: 'ladderUp', u: .3 }, down: { clip: 'ladderDown', u: .6 }, sit: { clip: 'sitIdle', u: 0, props: () => [X.seat(.45)] }, edge: { clip: 'sitIdle', u: 0 }, wait: { clip: 'sitWait', u: .3, props: () => [X.seat(.45)] }, mug: { clip: 'sitIdle', u: 0, props: () => [X.seat(.45), X.cup('handR')] }, chop: { clip: 'chop', u: .3 }, hold: { clip: 'hold', u: .3 }, write: { clip: 'tallyBook', u: .3 }, school: { clip: 'schoolWalk', u: .2 }, skip: { clip: 'skip', u: .3 }, throw: { clip: 'throwStone', u: .4 }, worn: { clip: 'wornWalk', u: .3 }, note: { clip: 'talkStanding', u: .1, props: () => [X.clip()] }, drive: { clip: 'drive', u: 0 }, lap: { clip: 'sitIdle', u: 0, props: () => [X.seat(.45), X.lapNet('netG')] },
};
const winterOf = (b) => b.age === 'child' ? { garment: 'parka', bottom: 'trousers', hat: 'watchcap', hatCol: b.outfit === 'ochre' ? 'oat' : 'oil' } : /oilskins|waders/.test(b.garment) ? { hat: 'watchcap', hatCol: b.hatCol || 'char' } : { garment: b.sex === 'f' ? 'parka' : 'greatcoat', bottom: 'trousers', hat: /none|sunhat|beret|bucket/.test(b.hat) ? 'watchcap' : b.hat, hatCol: b.hatCol && b.hatCol !== 'straw' ? b.hatCol : 'oat' };
const got = (p) => typeof p === 'function' ? p() : p;
function make(name) { const [, who, pose, dir, season] = name.split(':'), k = WHO[who], q = POSE[pose]; if (!k || !q || DIR[dir] == null) throw Error('nobody called ' + name); const d = Object.assign({ b: Object.assign({}, k.b), p: k.p, clip: q.clip, dir: DIR[dir] }, q.f != null ? { f: q.f } : { u: q.u || 0 }, q.props ? { props: q.props() } : {}); const c = L2.trim(L2.person(d, season === 'winter' ? Object.assign({ footwear: 'rubber' }, winterOf(k.b)) : null)); c.name = name; return c; }
module.exports = { make, WHO, POSE, DIR };
