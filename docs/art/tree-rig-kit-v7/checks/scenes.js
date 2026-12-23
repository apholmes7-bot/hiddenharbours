// The three comparison scenes: a dense wood edge, a yard with a house and a lane, a windy shore. Each is ONE list of places,
// drawn twice: every place holds a pass 7 tree, and the pass 6 tree that would stand there today. Pass 6 has no white
// spruce (its red spruce stands in), no sugar maple (its red maple), no mountain ash (its apple) and no dead wood (nothing).
'use strict';
const D = require('./draw.js'), { R, SKIES } = D;
const rng = (a) => () => { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
const h2 = (x, y) => { let h = Math.imul(x, 374761393) + Math.imul(y, 668265263) | 0; h = Math.imul(h ^ h >>> 13, 1274126177); return ((h ^ h >>> 16) >>> 0) / 4294967296; };
// flat patches with uneven edges, in whole 2 px blocks: ground for judging trees on, not ground art
const soft = (x, y, s) => { const X = x / s, Y = y / s, i = Math.floor(X), j = Math.floor(Y), u = X - i, v = Y - j, a = u * u * (3 - 2 * u), b = v * v * (3 - 2 * v); return (h2(i, j) * (1 - a) + h2(i + 1, j) * a) * (1 - b) + (h2(i, j + 1) * (1 - a) + h2(i + 1, j + 1) * a) * b; };
const wob = (x, y) => (soft(x, y, 46) - 0.5) * 34 + (soft(x + 900, y, 13) - 0.5) * 11;
const GRASS = [86, 122, 72], GRASS2 = [78, 112, 67], FLOOR = [72, 82, 52], LANE = [150, 130, 98], RUT = [132, 113, 84], SAND = [178, 164, 134], ROCKY = [120, 116, 108], SEA = [52, 84, 98], SEA2 = [60, 94, 107], SNOW = [207, 221, 225], SNOW2 = [196, 211, 217], SNOWL = [186, 200, 206];
const OLD = { WhiteSpruce: 'RedSpruce', SugarMaple: 'RedMaple', MountainAsh: 'AppleTree' };
const T = (x, y, key, habit, variant) => ({ x, y, key, habit: habit || 'mature', variant: variant || 0 });
const dead = (x, y, key, variant) => T(x, y, key, 'dead', variant);

// a wood is thick: places thrown inside a line, no two nearer than `gap`, deterministic
function thick(seed, n, w, inside, gap, kinds) {
  const r = rng(seed), out = [], left = {}; for (let q = 0; q < 4000 && out.length < n; q++) { const x = Math.round(r() * w), y = Math.round(150 + r() * 560); if (!inside(x, y) || out.some(p => Math.hypot(p.x - x, (p.y - y) * 1.5) < gap)) continue; let u = r(), k = 0; while (k < kinds.length - 1 && (u -= kinds[k][1]) > 0) k++; const key = kinds[k][0], nv = R.variantsOf(key, 'mature'); left[key] = ((left[key] == null ? Math.floor(r() * nv) : left[key]) + 1) % nv; out.push(T(x, y, key, 'mature', left[key])); }
  return out;
}
const edge = (x) => 470 + Math.sin(x / 210) * 34 - x * 0.10;                             // the wood stands above this line
const SCENES = {
  wood: { w: 1280, h: 700, title: 'A DENSE WOOD EDGE',
    ground: (x, y) => { const d = edge(x) + 26 + wob(x, y) - y; return d > 0 ? FLOOR : soft(x, y, 90) > 0.56 ? GRASS2 : GRASS; }, bareGround: (x, y) => edge(x) + 26 + wob(x, y) - y > 0 ? SNOW2 : SNOW,
    trees: [...thick(23, 46, 1280, (x, y) => y < edge(x) - 24, 66, [['RedSpruce', 0.24], ['BalsamFir', 0.18], ['RedMaple', 0.20], ['WhiteBirch', 0.13], ['WhiteSpruce', 0.07], ['TremblingAspen', 0.06], ['RedOak', 0.05], ['WhitePine', 0.04], ['Tamarack', 0.03]]),
      T(96, 474, 'WhiteSpruce', 'yard', 0), T(352, 494, 'WhiteBirch', 'mature', 2), T(560, 446, 'BalsamFir', 'mature', 1), T(748, 398, 'RedSpruce', 'yard', 1), T(1010, 366, 'WhiteBirch', 'mature', 0), T(1180, 372, 'WhiteSpruce', 'yard', 1),
      dead(462, 470, 'DeadSpruce', 0), dead(884, 396, 'DeadSpruce', 1), dead(664, 452, 'BrokenTrunk', 0), dead(250, 560, 'FallenTrunk', 0), dead(930, 500, 'FallenTrunk', 1), dead(1090, 470, 'RootPlate', 0), dead(520, 566, 'StumpFresh', 0), dead(440, 610, 'StumpOld', 0), dead(780, 520, 'StumpOld', 0)],
    people: [{ x: 600, y: 600, who: 'fisher', dir: 4 }, { x: 1020, y: 590, who: 'girl', dir: 3 }] },
  yard: { w: 1280, h: 760, title: 'A YARD WITH A HOUSE AND A LANE',
    ground: (x, y) => { const c = 640 + Math.sin(x / 330) * 20 - x * 0.03, d = Math.abs(y - c + wob(x, y) * 0.3); if (d < 31) return Math.abs(d - 14) < 6 ? RUT : LANE; if (Math.abs(x - 648 + wob(y, x) * 0.2 - (y - 470) * 0.16) < 13 && y > 470 && y < c) return LANE; return soft(x, y, 90) > 0.58 ? GRASS2 : GRASS; },
    bareGround: (x, y) => { const c = 640 + Math.sin(x / 330) * 20 - x * 0.03, d = Math.abs(y - c + wob(x, y) * 0.3); if (d < 31) return SNOWL; return soft(x, y, 90) > 0.58 ? SNOW2 : SNOW; },
    trees: [T(236, 470, 'RedOak', 'yard', 0), T(880, 480, 'SugarMaple', 'yard', 0), T(1140, 460, 'WhiteSpruce', 'yard', 0), T(1040, 560, 'MountainAsh', 'yard', 0), T(410, 556, 'AppleTree', 'yard', 1), T(170, 590, 'MountainAsh', 'yard', 1), T(60, 380, 'WhiteCedar', 'yard', 0), T(112, 372, 'WhiteCedar', 'yard', 1), T(760, 300, 'WhiteBirch', 'yard', 0), T(96, 736, 'SugarMaple', 'yard', 1), T(1200, 740, 'RedMaple', 'yard', 1),
      ...[[330, 236, 'RedSpruce', 0], [420, 214, 'RedMaple', 1], [520, 240, 'BalsamFir', 2], [600, 216, 'WhiteBirch', 1], [900, 226, 'RedMaple', 3], [980, 250, 'RedSpruce', 2], [1056, 222, 'WhitePine', 1], [1236, 250, 'BalsamFir', 0]].map(([x, y, k, v]) => T(x, y, k, 'mature', v)), dead(330, 640 - 60, 'StumpFresh', 0)],
    house: { x: 620, y: 470, dir: 3, preset: 'whiteFarmhouse' }, people: [{ x: 700, y: 540, who: 'nan', dir: 4 }, { x: 900, y: 540, who: 'fisher', dir: 4 }, { x: 420, y: 648, who: 'girl', dir: 3 }] },
  shore: { w: 1280, h: 700, title: 'A WINDY SHORE',
    // the wind comes in over the water at the lower left and blows to the upper right
    ground: (x, y) => { const s = y - (430 + x * 0.17) + wob(x, y); return s > 150 ? (soft(x * 0.4, y * 1.6, 22) > 0.62 ? SEA2 : SEA) : s > 128 ? ROCKY : s > 92 ? SAND : soft(x, y, 90) > 0.55 ? GRASS2 : GRASS; }, bareGround: (x, y) => { const s = y - (430 + x * 0.17) + wob(x, y); return s > 150 ? SEA : s > 128 ? ROCKY : s > 104 ? SAND : SNOW; },
    trees: [...[[70, 470, 'WhiteSpruce', 0], [150, 440, 'WhiteSpruce', 1], [232, 490, 'BlackSpruce', 0], [300, 424, 'BalsamFir', 0], [372, 500, 'WhiteSpruce', 0], [452, 452, 'WhiteBirch', 0], [560, 520, 'Tamarack', 0], [640, 470, 'WhiteSpruce', 1], [724, 540, 'BlackSpruce', 1], [800, 486, 'BalsamFir', 1], [902, 560, 'WhiteSpruce', 0], [980, 500, 'WhiteBirch', 1], [1090, 580, 'Tamarack', 1], [1180, 540, 'WhiteSpruce', 1], [120, 372, 'BalsamFir', 1], [220, 352, 'WhiteSpruce', 0], [520, 392, 'BalsamFir', 0], [860, 410, 'WhiteSpruce', 1], [1060, 440, 'BlackSpruce', 0], [1230, 470, 'BalsamFir', 0]].map(([x, y, k, v]) => T(x, y, k, 'coast', v)),
      ...[[40, 262, 'RedSpruce', 1], [130, 240, 'BalsamFir', 3], [330, 270, 'WhiteSpruce', 2], [420, 232, 'RedSpruce', 0], [500, 262, 'BlackSpruce', 1], [640, 286, 'WhiteSpruce', 0], [740, 244, 'RedSpruce', 3], [840, 276, 'BalsamFir', 0], [980, 262, 'WhiteSpruce', 1], [1080, 300, 'RedSpruce', 2], [1180, 280, 'BalsamFir', 2]].map(([x, y, k, v]) => T(x, y, k, 'mature', v)),
      dead(410, 400, 'DeadSpruce', 1), dead(700, 420, 'FallenTrunk', 0), dead(960, 610, 'StumpOld', 0)],
    people: [{ x: 500, y: 560, who: 'fisher', dir: 4 }, { x: 1000, y: 616, who: 'nan', dir: 3 }] },
};
// one scene, one rig, one season: 'summer' | 'autumn' | 'snow'
const DAY = { summer: 40, autumn: 69, snow: 100 };
function draw(name, pass, season, sky) {
  const S = SCENES[name], snow = season === 'snow' ? 1 : 0, items = [], day = DAY[season];
  for (const t of S.trees) { const u = h2(t.x, t.y), k = pass === 7 ? t.key : OLD[t.key] || t.key, sp = pass === 7 ? R.byKey[k] : D.rig6().byKey[k]; if (!sp) continue; const st = sp.dead ? 'bare' : (pass === 7 ? R : D.rig6()).seasonAt(k, day, u).state, step = pass === 7 && !sp.dead && !sp.evergreen ? R.leavesAt(k, day, u).step : null;
    const drawings = pass === 7 ? 1 : D.rig6().VARIANTS;
    items.push({ x: t.x, y: t.y, tree: Object.assign(pass === 7 ? { key: k, habit: t.habit, variant: t.variant, step, litter: season === 'autumn' } : { rig: D.rig6(), key: k, variant: (t.variant + (t.habit === 'mature' ? 0 : 2)) % drawings }, { state: st, snow, u }) }); }
  if (S.house) items.push({ x: S.house.x, y: S.house.y, sprite: D.house(S.house.dir, { preset: S.house.preset }) });
  for (const p of S.people) items.push({ x: p.x, y: p.y, sprite: D.person(p.who, p.dir) });
  return D.scene({ w: S.w, h: S.h, ground: snow ? S.bareGround : S.ground, items }, SKIES[sky || 'noon']);
}
module.exports = { SCENES, draw };
