// The sums behind these pages: wind, sky, tide and where everybody is, for the first seven days.
// Nothing here is typed in by hand that the game already holds: the routines, the places, the paths
// between them, the clock and the meant wind are read from the project's own files when it runs.
// Plain Node, no packages. Used by weather.cjs, people.cjs and check.cjs.
'use strict';
const fs = require('fs'), path = require('path');
const ROOT = path.resolve(__dirname, '..', '..', '..');
const DATA = path.join(ROOT, 'Assets', '_Project', 'Data');
const read = p => fs.readFileSync(p, 'utf8').replace(/\r\n/g, '\n');
const f = Math.fround;

// ---- the scene, the clock ------------------------------------------------------------------------
const scene = read(path.join(ROOT, 'Assets', '_Project', 'Scenes', 'StPeters.unity'));
const num = (text, re) => { const m = re.exec(text); if (!m) throw new Error('not found: ' + re); return +m[1]; };
const envAt = scene.indexOf('HiddenHarbours.Environment.EnvironmentService\n');
if (envAt < 0) throw new Error('no environment service in the scene');
const env = scene.slice(envAt, envAt + 4000).split('\n--- ')[0];
const SEED = num(env, /_worldSeed: (-?\d+)/);
const config = read(path.join(DATA, 'Config', 'GameConfig.asset'));
const SECONDS_PER_DAY = num(config, /\n\s+SecondsPerDay: ([\d.]+)/);
const PER_HOUR = SECONDS_PER_DAY / 24;
const DAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'];

// ---- wind (Environment/WeatherModel.cs) ----------------------------------------------------------
const profileOf = text => {
  const g = (k, d) => { const m = new RegExp('\\s' + k + ': (-?[\\d.]+)').exec(text); return m ? +m[1] : d; };
  return { dir: g('PrevailingDirectionDeg'), wander: g('DirectionWanderDeg'), mean: g('MeanStrength'), vary: g('StrengthVariability'),
    gust: g('GustStrength'), veer: g('GustVeerDeg'), change: g('ChangeHours'), gustChange: g('GustChangeHours'),
    max: g('CalmMaxStrength'), system: g('SystemStrength', 0) };
};
const TODAY = profileOf(env);
const MEANT = profileOf(read(path.join(DATA, 'Wind', 'Wind_StPeters.asset')));

function hash(n, seed) {
  n = Math.imul(n, 73856093) ^ Math.imul(seed, 19349663) ^ 0x5f3759df;
  n = (n << 13) ^ n;
  const m = (Math.imul(n, (Math.imul(Math.imul(n, n), 15731) + 789221) | 0) + 1376312589) & 0x7fffffff;
  return f(1 - f(f(m) / f(1073741824)));
}
function noise(x, seed) {
  const xi = Math.floor(x), t = f(x - xi), u = f(t * t * (3 - 2 * t));
  const a = hash(xi, seed), b = hash(xi + 1, seed);
  return f(a + (b - a) * u);
}
const clamp = (v, a, b) => Math.min(b, Math.max(a, v));
/** hour = hours since day 1, 00:00. x is east, y is north, the way the wind blows. */
function wind(p, hour) {
  const slow = hour / p.change, gustT = hour / p.gustChange;
  const dirN = noise(slow + 17, SEED), strN = noise(slow + 137, SEED), gustN = noise(gustT + 523, SEED);
  const sys = Math.pow(Math.max(0, noise(hour / 16 + 313, SEED)), 2.4);
  const rad = (p.dir + dirN * p.wander + gustN * p.veer) * Math.PI / 180;
  const s = clamp(p.mean + strN * p.vary + gustN * p.gust + sys * Math.max(0, p.system), 0, p.max);
  return { x: Math.cos(rad) * s, y: Math.sin(rad) * s };
}
/** Read as Basil reads it: a two hour look, five samples, added as arrows. */
function windRead(p, hour) {
  let x = 0, y = 0;
  for (let i = 0; i < 5; i++) { const w = wind(p, Math.max(0, hour - 1 + i * 0.5)); x += w.x / 5; y += w.y / 5; }
  const from = (Math.atan2(-x, -y) * 180 / Math.PI + 360) % 360;
  return { speed: Math.hypot(x, y), from: POINTS[Math.floor((from + 22.5) / 45) % 8] };
}
const POINTS = ['north', "nor'east", 'east', "sou'east", 'south', "sou'west", 'west', "nor'west"];
const BANDS = [[0, 'light'], [2, 'moderate'], [6, 'fresh'], [8, 'too much'], [11, 'gale']];
const bandOf = s => BANDS.filter(b => s >= b[0]).pop()[1];
const DORY_LIMIT = 8;
/** The strongest puff in the hour that starts here, every two minutes. */
function peak(p, hour) {
  let m = 0;
  for (let i = 0; i < 30; i++) { const w = wind(p, hour + i / 30); m = Math.max(m, Math.hypot(w.x, w.y)); }
  return m;
}

// ---- sky: the same fog under either wind; rain where the view is short and the sea is up ----------
const visibility = hour => 1 - clamp(0.15 + (noise(hour / 6 + 911, SEED) * 0.5 + 0.5 - 0.5), 0, 1);
const SEA = [0.5, 2, 4, 6, 8, 11, 14];
const seaState = s => SEA.filter(e => s >= e).length;
const gate = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
function rain(p, hour) {
  const sea = seaState(windRead(p, hour).speed) / 7;
  return gate(0.30, 1, sea) * (1 - gate(0.40, 0.65, visibility(hour)));
}
function skyWord(p, hour) {
  const v = visibility(hour);
  if (rain(p, hour) >= 0.15) return 'rain';
  return v < 0.5 ? 'thick fog' : v < 0.65 ? 'fog' : v < 0.85 ? 'haze' : 'clear';
}

// ---- tide (Environment/TideModel.cs) --------------------------------------------------------------
const TIDE = { mean: num(env, /MeanLevel: (-?[\d.]+)/), amp: num(env, /\n\s+Amplitude: ([\d.]+)/), phase: num(env, /PhaseHours: (-?[\d.]+)/),
  period: num(config, /TidalPeriodHours: ([\d.]+)/), month: num(config, /LunarMonthDays: ([\d.]+)/), neap: num(config, /NeapAmplitudeFraction: ([\d.]+)/) };
function tide(hour) {
  const e = 0.5 + 0.5 * Math.cos(2 * Math.PI * hour / (TIDE.month * 12));
  return TIDE.mean + TIDE.amp * (TIDE.neap + (1 - TIDE.neap) * e) * Math.sin(2 * Math.PI * (hour + TIDE.phase) / TIDE.period);
}
const TURNS = [];
for (let h = 0.01; h < 24 * 7; h += 0.01) {
  const a = tide(h - 0.01), b = tide(h), c = tide(h + 0.01);
  if (b > a && b >= c) TURNS.push({ hour: h, high: true, level: b });
  if (b < a && b <= c) TURNS.push({ hour: h, high: false, level: b });
}
function tideWord(hour) {
  const near = TURNS.find(t => Math.abs(t.hour - hour) <= 0.75);
  if (near) return near.high ? 'high water' : 'low water';
  return tide(hour + 0.05) > tide(hour) ? 'making' : 'going';
}

// ---- places and paths ------------------------------------------------------------------------------
function slab(name) {
  const at = scene.indexOf('m_EditorClassIdentifier: HiddenHarbours.World::HiddenHarbours.World.' + name + '\n');
  if (at < 0) throw new Error('no ' + name + ' in the scene');
  const end = scene.indexOf('\n--- ', at);
  return scene.slice(at, end);
}
const pts = t => [...t.matchAll(/\{x: (-?[\d.e+-]+), y: (-?[\d.e+-]+)\}/g)].map(m => [+m[1], +m[2]]);
const ints = hex => (hex.match(/.{8}/g) || []).map(h => Buffer.from(h, 'hex').readInt32LE(0));
const net = slab('RoutineLanes');
const NODES = pts(net.slice(net.indexOf('_nodePositions:'), net.indexOf('_nodeParents:')));
const PARENT = ints(/_nodeParents: ([0-9a-f]+)/.exec(net)[1]);
const NAMES = [...net.slice(net.indexOf('_nodeNames:'), net.indexOf('_viaStart:')).matchAll(/\n\s+- (\S+)/g)].map(m => m[1]);
const VSTART = ints(/_viaStart: ([0-9a-f]+)/.exec(net)[1]), VCOUNT = ints(/_viaCount: ([0-9a-f]+)/.exec(net)[1]);
const VIA = pts(net.slice(net.indexOf('_via:')));
const PLACES = {};
for (const chunk of slab('RoutineStations').split(/\n\s+- Id: /).slice(1)) {
  const id = /^(\S+)/.exec(chunk)[1], way = chunk.indexOf('InsideWay:');
  PLACES[id] = { id, at: pts(chunk)[0], room: (/Interior: \{fileID: (-?\d+)/.exec(chunk) || [])[1] || '0', node: NAMES.indexOf((/LaneNodeName: (\S+)/.exec(chunk) || [])[1]),
    inside: way < 0 ? [] : pts(chunk.slice(way).split('StairHead')[0]) };
}
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]);
const len = r => r.slice(1).reduce((s, p, i) => s + dist(r[i], p), 0);
function between(a, b) {
  const up = n => { const r = [n]; while (PARENT[n] >= 0) r.push(n = PARENT[n]); return r; };
  const ua = up(a), ub = up(b), meet = ua.find(n => ub.includes(n));
  const climb = chain => { const r = [NODES[chain[0]]];
    for (let i = 0; i + 1 < chain.length; i++) { r.push(...VIA.slice(VSTART[chain[i]], VSTART[chain[i]] + VCOUNT[chain[i]]), NODES[chain[i + 1]]); } return r; };
  return [...climb(ua.slice(0, ua.indexOf(meet) + 1)), ...climb(ub.slice(0, ub.indexOf(meet) + 1)).reverse()];
}
function route(a, b) {
  if (a.room !== '0' && a.room === b.room) {
    let k = 0; while (k < a.inside.length && k < b.inside.length && dist(a.inside[k], b.inside[k]) < 1e-3) k++;
    return [a.at, ...a.inside.slice(k).reverse(), ...b.inside.slice(k), b.at];
  }
  return [a.at, ...a.inside.slice().reverse(), ...between(a.node, b.node), ...b.inside, b.at];
}

// ---- the routines (World/Routines: RoutineSchedule.cs, RoutinePlanner.cs) ---------------------------
const mul = Math.imul;
const foldInt = (h, v) => { for (let i = 0; i < 4; i++) h = mul(h ^ ((v >>> (8 * i)) & 255), 16777619) >>> 0; return h; };
const foldStr = (h, s) => { for (const c of s) { const k = c.charCodeAt(0); h = mul(h ^ (k & 255), 16777619) >>> 0; h = mul(h ^ (k >> 8), 16777619) >>> 0; } return h; };
function signed(seed, stream, i) {
  let h = foldInt(foldInt(seed, stream), i); h ^= h >>> 15; h = mul(h, 2246822519); h ^= h >>> 13;
  return (h & 0xffffff) / 0x1000000 * 2 - 1;
}
function blocksOf(text) {
  return text.split(/\n\s*- StartHour: /).slice(1).map(c => {
    const g = k => (new RegExp('\\n\\s+' + k + ': (\\S+)').exec(c) || [])[1];
    return { hour: parseFloat(c), station: g('StationId'), act: +(g('Activity') || 0), region: g('RegionId') || '', arriveBy: g('ArriveByStartHour') === '1', early: +(g('EarlyMinutes') || 0) };
  });
}
const PEOPLE = {};
function plan(id, region, speed, jitter, blocks) {
  const n = blocks.length, seed = foldStr(foldInt(2166136261, SEED), id);
  const gap = i => { let g = blocks[(i + 1) % n].hour - blocks[i].hour; return g <= 0 ? g + 24 : g; };
  let dep = blocks.map((b, i) => b.hour + signed(seed, 11, i) * Math.min(jitter / 60, Math.max(0, Math.min(gap((i + n - 1) % n), gap(i)) / 2 - 0.01)));
  dep = dep.map(h => (h + 24) % 24);
  for (let i = 1; i < n; i++) if (blocks[i].arriveBy && blocks[i].early > 0 && dep[i] - blocks[i].early / 60 > dep[i - 1]) dep[i] -= blocks[i].early / 60;
  const visitor = region !== 'region.st_peters';
  const stops = blocks.map((b, i) => {
    const here = (b.region || region) === 'region.st_peters', prev = blocks[(i + n - 1) % n];
    const p = here ? PLACES[b.station] : null;
    if (here && !p) throw new Error(id + ': no place ' + b.station);
    let from = (prev.region || region) === 'region.st_peters' ? PLACES[prev.station] : here ? PLACES['station.st_peters.flats_head'] : null;
    return { ...b, here, place: p, from, passage: here && visitor && !((prev.region || region) === 'region.st_peters') };
  });
  const out = [];
  for (let i = 0; i < n; i++) {
    const s = stops[i], path = s.here && s.from ? route(s.from, s.place) : null;
    s.walk = path ? len(path) / speed / PER_HOUR + (s.passage ? 5 / 60 : 0) : 0;
    const wait = i > 0 ? Math.min(dep[i - 1] + stops[i - 1].walk, dep[i]) : 0;
    s.leave = s.arriveBy && i > 0 ? Math.min(dep[i], Math.max(dep[i] - s.walk, wait)) : dep[i];
    dep[i] = s.leave;
    s.arrive = s.leave + s.walk;
    out.push(s);
  }
  return out;
}
for (const file of fs.readdirSync(path.join(DATA, 'Routines')).filter(x => x.endsWith('Routine.asset')).sort()) {
  const text = read(path.join(DATA, 'Routines', file));
  if (!text.includes('station.st_peters.')) continue;
  const id = /\n  Id: (\S+)/.exec(text)[1], region = /\n  RegionId: (\S+)/.exec(text)[1];
  const speed = num(text, /WalkSpeedMetresPerSecond: ([\d.]+)/), jitter = num(text, /ScheduleJitterMinutes: ([\d.]+)/);
  const cut = text.indexOf('\n  WeeklyDays:\n'), main = cut < 0 ? text : text.slice(0, cut);
  const every = plan(id, region, speed, jitter, blocksOf(main));
  const days = {};
  if (cut >= 0) for (const w of text.slice(cut).split(/\n  - Weekday: /).slice(1)) days[parseInt(w)] = plan(id, region, speed, jitter, blocksOf(w));
  const key = id.replace('routine.', '').replace('aunt_', '').split('_')[0];
  PEOPLE[key] = { key, id, speed, every, days };
}
// The two keepers live at posts of their own and are not in the village's list of places.
for (const file of ['AlbanDoucetRoutine.asset', 'OdileMarchandRoutine.asset']) {
  const text = read(path.join(DATA, 'Regions', 'StPetersKeepers', file));
  const stops = blocksOf(text).map(b => ({ ...b, here: true, leave: b.hour, walk: 0.1, arrive: b.hour + 0.1, place: { id: b.station, room: '0', at: null } }));
  const id = /\n  Id: (\S+)/.exec(text)[1];
  PEOPLE[id.replace('routine.', '').split('_')[0]] = { key: id.split('.')[1].split('_')[0], id, speed: 0.9, every: stops, days: {} };
}
/** Where somebody is. day 1..7. null when they are off the island. walking is true until they are there. */
function where(who, day, hour) {
  const p = PEOPLE[who]; if (!p) throw new Error('nobody called ' + who);
  const stops = p.days[(day - 1) % 7] || p.every;
  let k = stops.length - 1;
  for (let i = 0; i < stops.length; i++) if (stops[i].leave <= hour) k = i;
  const s = stops[k], into = hour - s.leave + (hour < s.leave ? 24 : 0);
  if (!s.here) return null;
  return { station: s.station.replace('station.st_peters.', ''), place: s.place, walking: into < s.walk, act: s.act, stop: s };
}
const clock = h => { const m = Math.floor(h * 60 + 0.5); return String(Math.floor(m / 60) % 24).padStart(2, '0') + ':' + String(m % 60).padStart(2, '0'); };

module.exports = { ROOT, DATA, SEED, PER_HOUR, DAYS, TODAY, MEANT, BANDS, DORY_LIMIT, wind, windRead, bandOf, peak, visibility, skyWord, rain, seaState,
  tide, tideWord, TURNS, PLACES, PEOPLE, route, len, where, clock, dist, read };