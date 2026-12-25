'use strict';
/* node ground/slower.cjs [--json]   what would have to change if the water may rise no faster than LIMIT. Nothing in the plan follows this file: it only reckons.
   Read: places.cjs, field.cjs, tide.cjs, plan.json, the lists and the bake. Set by hand: the block below, no more. All levels in metres over mean water, hours in the game's hours, minutes and seconds in real ones. */
const P = require('./places.cjs'), F = require('./field.cjs'), TI = require('./tide.cjs'), plan = require('./plan.json'), lists = require('../lists/placements.json'), people = require('../lists/people.json'), sounds = require('../lists/sounds.json'), bake = require('../bake/port-harding.json');
const LIMIT = 2,        // cm in a real second: the figure asked about
  DAY = 1800, HOME = 2.2, HOME_ONCE = [3.5, 1200], WALK = 3, MOON = 14, LUNAR = 24.8412,   // the game's: real seconds in a day, home's tide either way, what it was before it was slowed in August 2026 (metres either way, seconds in a day: GameConfig.cs), a walker's metres a second, days from springs to springs, hours from moon to moon
  SOFT = .95,           // how flat the softened ramp is: 0 is the sine, 1 the straight ramp with a corner at each end
  KEEL = .45, STEP = .05; // water wanted under a keel (as checks/ground.cjs has it); how finely a tide is given
const T = TI.T, NOW = P.TIDE, PI = Math.PI, r = (v, n = 2) => +v.toFixed(n);

/* ---- one tide: a either way at springs, low that at the weakest, k the curve, per the hours of a turn, day the real seconds of a day ----
   level = a x asin(k sin u) / asin(k). It turns at the same moments as the sine and needs one more number; with k 0 it is the sine. Between springs and neaps it is only made smaller, as the game does it. */
const curve = (k, s) => k ? Math.asin(k * s) / Math.asin(k) : s, steep = (k) => k ? k / Math.asin(k) : 1;
const speed = (t) => 100 * t.a * 2 * PI / t.per * steep(t.k) / (t.day / 24);                       // the fastest it moves, cm a real second; it rises as fast as it falls, and LIMIT is held for both, as home's test does
const most = (k, per = T, day = DAY) => LIMIT / speed({ a: 1, k, per, day });                             // the greatest tide either way inside the limit
const above = (t, z, a) => z >= a ? 0 : z <= -a ? t.per : t.per * (.5 - Math.asin(t.k ? Math.sin(z / a * Math.asin(t.k)) / t.k : z / a) / PI);   // hours of a turn above z
const amp = (t, d) => t.low + (t.a - t.low) * (.5 + .5 * Math.cos(2 * PI * d / MOON)), days = (t, z) => z <= t.low ? MOON : z >= t.a ? 0 : MOON * Math.acos(2 * (z - t.low) / (t.a - t.low) - 1) / PI;   // days in fourteen whose high water passes z
const level = (t, h) => amp(t, h / 24) * curve(t.k, Math.sin(2 * PI * (h + 1) / t.per)), sec = (t, h) => h * t.day / 24;
const down = (v) => Math.floor(v / STEP + 1e-9) * STEP;

/* ---- the levers. bed: the mud at the wharf; deck: its deck. Both stay unless the lever moves them ---- */
const base = { a: NOW, low: P.NEAP, k: 0, per: T, day: DAY, bed: P.BED, deck: P.DECK }, L = (id, what, o) => Object.assign({}, base, { id, what }, o);
const aSine = down(most(0)), aSoft = down(most(SOFT)), over = P.DECK - NOW, FACT = P.NEAP / NOW;
const LEVERS = [L('now', 'the plan as it stands'),
  L('small', 'a smaller tide, everything in proportion', { a: aSine, low: aSine * FACT, bed: aSine * FACT * P.BED / P.NEAP, deck: aSine + over }),
  L('small_neaps', 'a smaller tide, the weakest tides as now', { a: aSine, deck: aSine + over }),
  L('day', 'a longer day for the whole game', { day: DAY * speed(base) / LIMIT }),
  L('turn', 'a slower turn for this coast', { per: T * speed(base) / LIMIT }),
  L('one', 'one tide a day', { per: LUNAR }),
  L('ramp', 'ten metres as a straight ramp', { k: 1 }),
  L('soft', 'ten metres on the softened ramp', { k: SOFT }),
  L('soft_turn', 'ten metres, softened ramp and slower turn', { k: SOFT, per: T * speed(base) * steep(SOFT) / LIMIT }),
  L('tide_only', 'softened ramp, a smaller tide, the weakest as now', { k: SOFT, a: aSoft }),
  L('wharf_down', 'the same, the wharf let down after it', { k: SOFT, a: aSoft, deck: aSoft + over })];

/* ---- what each does ---- */
const own = lists.boats.find(b => b.id === 'boat.phg_own'), berths = plan.berths.list.filter(b => b.dries);
const top = (b) => Math.max(b.bed, b.highest), fleet = new Map(), put = (n, d, z) => { const q = fleet.get(n); if (!q || d + z > q[0] + q[1]) fleet.set(n, [d, z]); };   // every hull of the lists that dries, with her draught and the highest bed she lies on
for (const b of lists.boats) if (b.id !== 'boat.phg_ship') { const q = berths.find(q => q.id === b.berth); put(b.ship.replace(/, [a-z-]+$/, ''), b.draughtM, q ? top(q) : b.bed); }
for (const b of berths) for (const m of (b.ships || '').matchAll(/the ([a-z ]+) \(\d+ m, ([\d.]+)\)/g)) put(m[1], +m[2], top(b));
const does = (t) => { const rise = t.bed - P.BED, fl = t.bed + own.draughtM, flood = (z0, z1, a) => sec(t, (above(t, z0, a) - above(t, z1, a)) / 2), dry = (z) => ({ spring: r(t.per - above(t, z, t.a), 1), weakest: r(t.per - above(t, z, t.low), 1) });
  let fast = 0, off = 0; for (let h = 0, p = level(t, 0); h < 672; h += .05) { const q = level(t, h + .05), home = level(Object.assign({}, base, { a: HOME, low: HOME * TI.NEAP, day: t.day }), h); fast = Math.max(fast, Math.abs(q - p) * 100 / sec(t, .05)); off = Math.max(off, Math.abs(p - home)); p = q; }   // walked for a month
  if (Math.abs(fast / speed(t) - 1) > .01) throw Error(t.id + ': the walk and the sum differ');
  return { id: t.id, what: t.what, tide: { either_way: r(t.a), weakest: r(t.low), range: r(2 * t.a, 1), weakest_range: r(2 * t.low, 1), weakest_share: r(t.low / t.a), turn_h: r(t.per), day_min: r(t.day / 60, 1), curve: t.k }, cm_s: r(speed(t)), cm_s_walked: r(fast), keeps: speed(t) <= LIMIT + 1e-9,
    high_to_low_min: r(sec(t, t.per / 2) / 60, 1), missed_tide_min: r(sec(t, t.per) / 60, 1), high_waters_a_day: r(24 / t.per), top_half_metre_s: Math.round(sec(t, above(t, t.a - .5, t.a))),
    deck: r(t.deck), bed: r(t.bed), wall: r(t.deck - t.bed, 1), deck_over_high: { spring: r(t.deck - t.a, 1), weakest: r(t.deck - t.low, 1) }, own_boat_goes_down: { spring: r(t.a - fl, 1), weakest: r(Math.max(0, t.low - fl), 1) },
    own_afloat_h: { spring: r(above(t, fl, t.a), 1), weakest: r(above(t, fl, t.low), 1) }, mud_dry_h: dry(t.bed), yard_dry_h: dry(P.yard.top + rise), top_to_dry_mud_h: r(above(t, t.bed, t.a) / 2, 1),
    mud_to_afloat_s: { spring: Math.round(flood(t.bed, fl, t.a)), weakest: Math.round(flood(t.bed, fl, t.low)) }, lowest_to_afloat_min: { spring: r(sec(t, (t.per - above(t, fl, t.a)) / 2) / 60, 1), weakest: r(sec(t, (t.per - above(t, fl, t.low)) / 2) / 60, 1) },
    not_on_every_tide: [...fleet].filter(([, [d, z]]) => t.low - z - rise - d < KEEL).map(([n, [d, z]]) => [n, d, r(days(t, z + rise + d + KEEL), 1)]), berths_too_shoal: berths.filter(b => t.low - top(b) - rise - b.maxDraught < KEEL).map(b => b.name), most_off_home: r(off, 1) }; };
/* if only the rising water were held to the limit: the softened ramp at ten metres, high water at home's hours, the rise drawn out and the fall in what is left */
const riseH = speed({ a: NOW, k: SOFT, per: T, day: DAY }) / LIMIT * T / 2, ONLY_RISE = { rise_h: r(riseH, 1), fall_h: r(T - riseH, 1), fall_cm_s: r(speed({ a: NOW, k: SOFT, per: 2 * (T - riseH), day: DAY })), low_water_sooner_h: r(riseH - T / 2, 1) };
const rows = LEVERS.map(does), t = Object.fromEntries(LEVERS.map(o => [o.id, o]));

/* ---- the plan's own numbers: now, under the plain smaller tide, and under the two steps of what is recommended ---- */
const lots = P.lots.filter(l => l.kind === 'house').map(l => bake.pieces['ph_' + l.id.slice(8)].metres[2]).sort((a, b) => a - b), house = lots[lots.length >> 1];
const grid = []; for (let y = -279; y < 280; y += 2) for (let x = -399; x < 400; x += 2) grid.push(F.height(x, y)); const wet = (z) => r(100 * grid.filter(v => v < z).length / grid.length, 0);
/* how fast the water's edge comes over the open flats: the ground's fall, smoothed over 12 m, under the fastest water */
const flat = (x, y) => { let s = 0; for (const a of [-4, 0, 4]) for (const b of [-4, 0, 4]) s += F.height(x + a, y + b); return s / 9; }, falls = [];
for (let y = -200; y < 200; y += 8) for (let x = -280; x < 380; x += 8) if (F.sdf(x, y, P.basin) < -14) { const z = flat(x, y); if (z > P.BED - .1 && z < 0) falls.push(Math.hypot(flat(x + 8, y) - flat(x - 8, y), flat(x, y + 8) - flat(x, y - 8)) / 16); } falls.sort((a, b) => a - b);
const edge = (t) => ({ half_of_the_flats: r(speed(t) / 100 / falls[falls.length >> 1], 1), quickest_quarter: r(speed(t) / 100 / falls[falls.length >> 2], 1), outruns_a_walker_percent: Math.round(100 * falls.filter(f => speed(t) / 100 / f > WALK).length / falls.length) });
const hole = plan.berths.list.find(b => b.id === 'berth.phg_hole'), door = plan.soundings.find(s => /door, mid channel/.test(s.what)).bed, W = P.WATERS.map(w => w.z), five = (a) => W.map(z => r(z === -NOW ? -a : z > 0 ? z * a / NOW : z, 1)), change = (l) => l.slice(1).map((z, i) => r((z + l[i]) / 2));
const page = (t, marsh) => { const m = marsh / NOW, w = five(t.a), z = (v) => r(v + t.deck - P.DECK, 1); return { tide: [t.a, t.low].map(v => r(v)), deck: r(t.deck, 1), made_ground: z(P.made.z), creek_wharf: z(P.crib.z), bed: r(t.bed), berth_beds: berths.map(b => [b.name, r(b.bed + t.bed - P.BED)]), draught_that_fits: r(t.low - KEEL - t.bed, 1), wall: r(t.deck - t.bed, 1), ladder: r(bake.pieces.ph_ladder_long.metres[2] + t.deck - P.DECK - t.bed + P.BED, 1),
  withy_over_high: r(bake.pieces.ph_withy_red.metres[2] + F.height(60, -8) - t.a, 1), marshes: P.marshes.map(q => [q.name, r(q.z * m), r(days(t, q.z * m), 1)]), meadows_at_least: r(P.MEADOW_Z - NOW + t.a, 1), dyke_at_least: r(P.dyke.crest - NOW + t.a, 1), hole_least_water: r(-t.a - hole.highest, 1), door_least_water: r(-t.a - door, 1), five_waters: w, pictures_change_at: change(w), wet_percent: { full: wet(t.a), empty: wet(-t.a) }, water_edge_m_s: edge(t) }; };
const PLAN = { now: page(t.now, NOW), small: page(t.small, t.small.a), tide_only: page(t.tide_only, NOW), 'wharf and marsh let down': page(t.wharf_down, aSoft) };

/* ---- what is drawn and hangs on the heights ---- */
const KINDS = { 'wall faces and corners, one for each of the five waters': /^ph_(pier_[ab]|yard_face(_b)?|crib_face|bank_stone(_b)?|pier_end_[we])(_|$)/, 'the brow': /^ph_brow_/, 'piles, braces and cap under the wharf': /^ph_under_(pile_(a|b|mid|back)|brace|cap)$/, 'ladder, rubbing pile, the hoist\'s low basket, the yard\'s post': /^ph_(ladder_long|fender_pile|hoist_basket_low|yard_post)$/, 'the stone stair and the store on its posts': /^ph_(stone_stair|store)$/, 'the tide board': /^ph_tide_board_post$/ };
const drawn = Object.fromEntries(Object.entries(KINDS).map(([n, q]) => [n, Object.keys(bake.pieces).filter(k => q.test(k)).length])), total = Object.values(drawn).reduce((a, b) => a + b, 0);
const windows = [].concat(lists.things, lists.birds_and_seals, lists.fittings).filter(q => q.when && q.when.water).map(q => [q.piece, q.when.water]).concat(people.people.flatMap(p => p.day.filter(d => d.water).map(d => [p.id, d.water])), sounds.sounds.filter(s => s.water).map(s => [s.id, s.water]));
const never = (a) => windows.filter(([, w]) => w[0] >= a || w[1] <= -a).map(q => q[0]), scenes = plan.keyscenes.list.filter(s => s.tide > aSoft).map(s => s.n);
const out = { limit_cm_s: LIMIT, home_cm_s: r(speed(Object.assign({}, base, { a: HOME }))), home_once_cm_s: r(speed(Object.assign({}, base, { a: HOME_ONCE[0], day: HOME_ONCE[1] }))), only_the_rise_held: ONLY_RISE, home_cm_s_on_the_longer_day: r(speed(Object.assign({}, t.day, { a: HOME }))), most_range: { sine: r(2 * most(0)), softened: r(2 * most(SOFT)), straight: r(2 * most(1)) }, a_house_here_m: house, days_the_plan_passes_the_smaller_top: r(days(t.now, aSoft), 1), levers: rows, plan: PLAN, drawn_again: { kinds: drawn, total, of: Object.keys(bake.pieces).length }, rows_with_a_water: windows.length, rows_never_seen: never(aSoft), scenes_with_higher_water: scenes, walk_m_s: WALK };
module.exports = out;
if (require.main === module) { if (process.argv.includes('--json')) console.log(JSON.stringify(out, null, 1)); else {
  const say = (h, l) => { const w = h.map((_, i) => Math.max(...[h, ...l].map(q => String(q[i]).length))); for (const q of [h, ...l]) console.log(q.map((v, i) => i ? String(v).padStart(w[i]) : String(v).padEnd(w[i])).join('  ')); console.log(''); }, two = (o) => Object.values(o).join('/');
  console.log(`The limit asked about: ${LIMIT} cm in a real second. Home: ${out.home_cm_s}; before it was slowed ${out.home_once_cm_s}. The most a tide of ${T} h can span inside it: sine ${out.most_range.sine} m, softened ramp ${out.most_range.softened} m, straight ramp ${out.most_range.straight} m.\nIf only the rise were held to it, ten metres on the softened ramp: ${ONLY_RISE.rise_h} h up, ${ONLY_RISE.fall_h} h down at ${ONLY_RISE.fall_cm_s} cm a second, low water ${ONLY_RISE.low_water_sooner_h} h sooner.\nPairs are springs/weakest tides.\n`);
  const name = (o) => (o.keeps ? '  ' : 'X ') + o.what;
  say(['The water', 'range m', 'cm/s', 'turn h', 'day min', 'high to low min', 'high to high min', 'in the top half metre s', 'off home m'], rows.map(o => [name(o), o.tide.range + '/' + o.tide.weakest_range, o.cm_s, o.tide.turn_h, o.tide.day_min, o.high_to_low_min, o.missed_tide_min, o.top_half_metre_s, o.most_off_home]));
  say(['The wharf', 'deck', 'mud', 'wall m', 'deck over high', 'your boat sinks m', 'afloat h', 'mud dry h', 'yard dry h', 'mud to afloat s', 'lowest to afloat min'], rows.map(o => [name(o), o.deck, o.bed, o.wall, two(o.deck_over_high), two(o.own_boat_goes_down), two(o.own_afloat_h), two(o.mud_dry_h), two(o.yard_dry_h), two(o.mud_to_afloat_s), two(o.lowest_to_afloat_min)]));
  console.log(`X: over the limit. On the longer day home's tide moves ${out.home_cm_s_on_the_longer_day} cm a second. All ${fleet.size} kinds of boat come on every tide, but for:`);
  for (const o of rows) if (o.not_on_every_tide.length) console.log(`  ${o.what}: ${o.not_on_every_tide.map(q => `${q[0]} (${q[1]} m) on ${q[2]} days in 14`).join(', ')}; ${o.berths_too_shoal.length} of ${berths.length} berths no longer hold the deepest boat they promise`); console.log('');
  const cell = (k, v) => k === 'marshes' ? v.map(q => q[1]).join(' ') : Array.isArray(v) ? v.map(q => Array.isArray(q) ? q[1] : q).join(' ') : typeof v === 'object' ? two(v) : v;
  say(['The plan', ...Object.keys(PLAN)], Object.keys(PLAN.now).flatMap(k => [[k, ...Object.values(PLAN).map(p => cell(k, p[k]))], ...(k === 'marshes' ? [['  days in 14 the tide covers them', ...Object.values(PLAN).map(p => p[k].map(q => q[2]).join(' '))]] : [])]));
  console.log(`An ordinary house here is ${house} m to the ridge. In the plan as it stands the tide passes +${r(aSoft)} on ${out.days_the_plan_passes_the_smaller_top} days in 14.\nDrawn again if the wharf is let down: ${total} of ${out.drawn_again.of} pieces: ${Object.entries(drawn).map(([k, n]) => n + ' ' + k).join('; ')}.\nWith the wharf left where it is: the tide board alone; the stain painted on walls and piles ends at +5.2, ${r(5.2 - aSoft, 1)} over the new high water. Rows of the lists with a water: ${windows.length}; never seen any more: ${out.rows_never_seen.join(', ')}. Scenes with higher water than the new top: ${scenes.join(', ')}.`); } }
