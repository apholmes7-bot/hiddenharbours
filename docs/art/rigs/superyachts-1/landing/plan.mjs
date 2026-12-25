// Where everything goes on a landing place. Metres on the map from the middle of the circle, x east, y north.
// dir: 0 to 7, N NE E SE S SW W NW as the picture is seen on the screen, north up.
// The pictures, the data file, the checks and the review scenes all read this one plan.
export const SIZE = 16, CLEAR = 6.6, TAIL = 7.1;         // the square; the clear circle's radius; the reach of the longest tail, with 0.1 m to spare
export const LIMITS = [                                   // how high a thing may be, by how near the middle it comes
  { fromM: 0, toM: CLEAR, heightM: 0.5, why: 'the clear circle: the largest rotor, 5.6 m, and 1.0 m round it' },
  { fromM: CLEAR, toM: TAIL, heightM: 0.5, why: 'the largest helicopter\'s tail ends 7.0 m from the middle and swings low' },
  { fromM: TAIL, toM: 8, heightM: 1.8, why: 'fence, gate, board, bench, buckets or reel' },
  { fromM: 8, toM: 12.2, heightM: 4.6, why: 'the wind sock, beside the circle and within the player\'s window, its cloth counted at full stretch' },
];
const DIRS = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
const ring = (n, r, from) => Array.from({ length: n }, (_, k) => { const a = (from + k * 360 / n) * Math.PI / 180; return [r * Math.cos(a), r * Math.sin(a)]; });
const lights = () => ring(8, 6.9, 22.5).map((at, k) => ({ id: 'light_' + (k + 1), piece: 'edgeLight', at }));
// rings let in flush, where her four lines meet the ground in the picture whichever of the eight ways she sits, pressed north to south as she is:
// eight at 2.2 m for the light and the middle helicopter, eight at 2.97 m for the large one. Lay the set of the helicopter that comes here
export const TIES = [{ r: 2.198, id: 'tie_', takes: ['heli_light', 'heli_shroud'] }, { r: 2.97, id: 'tie_far_', takes: ['heli_twin'] }];
const rings = () => TIES.flatMap((q) => ring(8, q.r, 0).map(([x, y], k) => ({ id: q.id + (k + 1), piece: 'tieRing', at: [x, y * Math.sin(40 * Math.PI / 180)], takes: q.takes })));
// a run of fence with its gate in the middle: `from` metres to one side, `to` to the other, both in lengths of 2 m
const fence = (dress, ns, line, a, b, side) => { const D = dress[0].toUpperCase() + dress.slice(1), E = ns ? 'NS' : 'EW', p = (t) => ns ? [line, t] : [t, line], o = []; for (let k = a; k > 0; k--) o.push({ id: 'fence_a' + (a - k + 1), piece: 'fence' + D + E, at: p(-0.65 - 2 * k) }); o.push({ id: 'gate', piece: 'gate' + D + E, at: p(-0.65), opens: side }); for (let k = 0; k < b; k++) o.push({ id: 'fence_b' + (k + 1), piece: 'fence' + D + E, at: p(0.65 + 2 * k) }); o.push({ id: 'fence_end', piece: 'post' + D, at: p(0.65 + 2 * b) }); return o; };
const thing = (id, piece, x, y, dir) => ({ id, piece, at: [x, y], ...(dir == null ? {} : { dir, faces: DIRS[dir] }) });

export const PLACES = {
  field: {
    id: 'landing.field', name: 'a mown field', on: 'grass', gateSide: 'S', seasons: true,
    what: 'A circle cut in longer grass, the ring and the H laid in flush limed stones, a worn way in from the south.',
    things: [...rings(), ...lights(), thing('sock', 'sock', 9.9, 1.4), ...fence('picket', false, -7.7, 3, 2, 'S'), thing('board', 'board', 2.25, -7.95, 4), thing('bench', 'bench', -5.9, 6.1, 3), thing('fire', 'buckets', 2.6, 7.5, 4)],
  },
  gravel: {
    id: 'landing.gravel', name: 'raked gravel', on: 'grass', gateSide: 'N', seasons: true,
    what: 'Raked gravel inside flush timber boards, the ring and the H in crushed white shell, a trodden way in from the north.',
    things: [...rings(), ...lights(), thing('sock', 'sock', -9.9, 1.4), ...fence('rail', false, 7.75, 2, 2, 'N'), thing('board', 'board', -5.9, -6.1, 4), thing('bench', 'bench', 6.1, 6.3, 5), thing('fire', 'buckets', -6.1, 6.3, 3)],
  },
  quay: {
    id: 'landing.quay', name: 'the corner of a quay', on: 'paving', gateSide: 'N', seasons: false, corners: ['se', 'sw', 'inland'],
    what: 'Stone flags with a timber cap along the water, the ring and the H in old paint, the gate on the land side to the north.',
    things: [...rings(), ...lights(), thing('sock', 'sock', -9.9, 1.4), ...fence('quay', false, 7.7, 3, 3, 'N'), thing('board', 'board', -7.45, 4.3, 5), thing('bench', 'bench', -4.7, 6.72, 4), thing('fire', 'reel', -7.2, -4.7, 3)],
  },
};
// the quay the other way round, water to the south and the west: every place mirrored; the fence is the same both ways
export const mirrored = (things) => things.map((t) => /^(fence|gate|post)/.test(t.piece) ? t : { ...t, at: [-t.at[0], t.at[1]], ...(t.dir == null ? {} : { dir: (8 - t.dir) % 8, faces: DIRS[(8 - t.dir) % 8] }) });
// she may sit any way round; into the wind is best. Her own frame: x to starboard, y to the nose
export const HELICOPTER = {
  middle: [0, 0], headings: 'any of the eight; the nose into the wind, so the way the sock streams FROM',
  skidsWithinM: 3.0,
  // where one stands on getting out, in her own frame, as her own walk file has it (`walk.spawn` in ../gameplay)
  pilotOut: { heli_light: [1.45, 0.95], heli_shroud: [1.60, 1.55], heli_twin: [2.0, 1.0] },
  walk: 'from the door go out past the nose, never past the tail, then round the outside of the painted ring to the gate',
  keepAway: { why: 'the tail rotor', when: 'while the blades turn; once they stand still one may pass behind her', eachSideOfHerTailDeg: 45, withinM: 7.6 },
};
// that point on the map: turned with her, then pressed north to south as her picture is, so that one steps out beside the drawn door
export const pilotSpot = (dir, p) => { const a = dir * Math.PI / 4, c = Math.cos(a), s = Math.sin(a); return [p[0] * c + p[1] * s, (-p[0] * s + p[1] * c) * Math.sin(40 * Math.PI / 180)]; };
export const DIR_NAMES = DIRS;
