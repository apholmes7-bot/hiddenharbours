'use strict';
/* dialects.cjs: every key the three kinds of plan file hold, and where it goes in the common form. The converter refuses a plan file with a key that
   is not here, so nothing is dropped in silence. A destination in (brackets) is the reason a key is left out; FORM.md lists those. */
const rect = (p, to) => Object.fromEntries(['x0', 'x1', 'y0', 'y1'].map((k) => [p + '.' + k, to]));
/* the furniture rows of the two "house metres" dialects */
const row = (p, to) => ({
  [p + '[]{}']: to, [p + '(empty)']: to, [p + '[].kit']: to + '.kit', [p + '[].key']: to + '.key', [p + '[].colourway']: to + '.way', [p + '[].x']: to + '.at', [p + '[].y']: to + '.at', [p + '[].z']: to + '.z', [p + '[].faces']: to + '.faces', [p + '[].frame']: to + '.frame',
  [p + '[].blocks{}']: to + '.rect', ...rect(p + '[].blocks', to + '.rect'), [p + '[].name']: to + '.name', [p + '[].picture']: to + '.picture', [p + '[].sortsAt']: to + '.layer, near, on', [p + '[].flue']: to + '.flue', [p + '[].options{}']: to + '.options',
});
const LISTS = ['lamps', 'seats', 'beds', 'wash', 'cook', 'toilets', 'serve', 'stand', 'browse'];
const spots = (p) => Object.assign({ [p + '{}']: 'places' }, ...LISTS.map((k) => ({ [`${p}.${k}(empty)`]: 'places', [`${p}.${k}[]{}`]: 'places', ...Object.fromEntries(['on', 'at[]', 'faces', 'pillow', 'stand[]', 'of'].map((q) => [`${p}.${k}[].${q}`, k === 'lamps' ? 'lamps' : 'places'])) })));
const common = { '{}': 'the file', '.id': 'building', '.name': 'name', '.axes': '(prose: the form has one frame for all)', '.floorAboveGround': 'floor', '.storeys{}': 'storeys' };
const list = (p, to, keys) => Object.assign({ [p + '[]{}']: to, [p + '(empty)']: to }, Object.fromEntries(keys.map((k) => [`${p}[].${k}`, to])));
const storey = (s) => ({
  [s + '{}']: 'storeys', [s + '.picture']: 'pictures', [s + '.picture[]']: 'pictures', ...list(s + '.rooms', 'rooms', ['name', 'floor', 'wall']), [s + '.rooms[].areas[]{}']: 'rooms.areas', ...rect(s + '.rooms[].areas[]', 'rooms.areas'),
  ...list(s + '.partitions', 'partitions.rect', ['x0', 'x1', 'y0', 'y1']), ...list(s + '.doorways', 'doorways', ['at[]', 'clear', 'kind']), ...row(s + '.furniture', 'rows'), ...row(s + '.festive', 'festive.rows'), ...spots(s + '.places'), [s + '.sets{}']: 'sets',
});
const UP = ['.storeys.ground', '.storeys.upper'];
const house = Object.assign({}, common, { '.livesOrWorksHere': 'people', '.onlyHere[]': 'special', '.onlyHere(empty)': 'special', '.footprint{}': 'size', '.footprint.width': 'size', '.footprint.length': 'size', '.door[]': 'doors', '.storeyRise': 'rise', '.assumed': 'assumed', '.note': 'notes' },
  ...UP.map((s) => Object.assign(storey(s), {
    [s + '.stair']: 'stairs', [s + '.stair{}']: 'stairs', [s + '.stair.treads{}']: 'stairs.rect', ...rect(s + '.stair.treads', 'stairs.rect'), [s + '.stair.foot[]']: 'stairs.foot',
    [s + '.stairwell']: 'holes', [s + '.stairwell{}']: 'holes', [s + '.stairwell.hole{}']: 'holes.rect', ...rect(s + '.stairwell.hole', 'holes.rect'), [s + '.stairwell.arrive[]']: 'holes.arrive', [s + '.litAtEight[]']: 'lit.evening', [s + '.litAtEight(empty)']: 'lit.evening',
  }, ...['empty', 'supper'].map((k) => Object.assign({ [`${s}.sets.${k}{}`]: 'sets' }, row(`${s}.sets.${k}.furniture`, 'sets.rows'), spots(`${s}.sets.${k}.places`))))));
const houseplus = Object.assign({}, common, {
  '.record': 'record', '.use': 'use', '.who': 'people', '.theOneBigThing': 'special', '.outside': 'outside', '.facing': 'screen.facing', '.centreInOutsideMetres{}': 'ground', '.centreInOutsideMetres.e0': 'ground', '.centreInOutsideMetres.n0': 'ground',
  '.onScreen': 'screen', '.groundPoint': '(prose: ground and pictures.pivot say it)', '.notes[]': 'notes', '.notes(empty)': 'notes',
}, ...UP.map((s) => Object.assign(storey(s), { [s + '.floorAboveGroundFloor']: 'rise' }, list(s + '.outsideDoors', 'doors', ['wall', 'at[]', 'drawnWidth', 'clear', 'shut']), { [s + '.outsideDoors[].onScreen']: '(follows from wall and screen)' },
  list(s + '.windows', 'windows', ['wall', 'at', 'width', 'sill', 'head', 'drawn', 'chosen']), { [s + '.windows[].onScreen']: '(follows from wall and screen)' }, list(s + '.stairs', 'stairs', ['foot[]', 'rises', 'leadsTo', 'treads{}']), rect(s + '.stairs[].treads', 'stairs.rect'), list(s + '.stairwells', 'holes', ['hole{}', 'arrive[]']), rect(s + '.stairwells[].hole', 'holes.rect'),
  list(s + '.fixed', 'fixed', ['what', 'height', 'blocks{}', 'area{}']), rect(s + '.fixed[].blocks', 'fixed.rect'), rect(s + '.fixed[].area', 'fixed.rect'), { [s + '.lampsLit{}']: 'lit' }, Object.fromEntries(['evening[]', 'evening(empty)', 'night[]', 'night(empty)'].map((k) => [`${s}.lampsLit.${k}`, 'lit'])),
  ...['closed', 'shut', 'sheets', 'stripped'].map((k) => Object.assign({ [`${s}.sets.${k}{}`]: 'sets', [`${s}.sets.${k}.note`]: 'sets.note', [`${s}.sets.${k}.takeAway`]: 'sets.takeAway', [`${s}.sets.${k}.takeAway[]`]: 'sets.takeAway', [`${s}.sets.${k}.takeAway(empty)`]: 'sets.takeAway' }, row(`${s}.sets.${k}.add`, 'sets.rows'), spots(`${s}.sets.${k}.places`))))));
const ground = Object.assign({
  '{}': 'the file', '.schema': '(the old form’s own name)', '.building': 'record', '.picture': 'pictures', '.units': '(prose: the form has one frame for all)', '.sizeM[]': 'size', '.floorM': 'floor', '.outline[][]': 'outline', '.rooms[].areas[][]': 'rooms.areas', '.places{}': 'places', '.customers{}': 'places',
  '.closed{}': 'sets.closed', '.closed.hide[]': 'sets.takeAway', '.closed.hide(empty)': 'sets.takeAway', '.ceilingLamps{}': 'lamps', '.ceilingLamps.note': '(prose: lamps with drawn false say it)', '.ceilingLamps.kind': '(incandescent in all 28; the colour says it)', '.ceilingLamps.colour': 'lamps.colour', '.ceilingLamps.heightM': 'lamps.z', '.ceilingLamps.reachM': 'lamps.reach', '.notes[]': 'notes',
}, list('.rooms', 'rooms', ['id', 'name', 'kind']), list('.frontDoors', 'doors', ['from[]', 'to[]', 'room']), { '.frontDoors[].id': '(its place in the list)' }, list('.frontWindows', 'windows', ['from[]', 'to[]']), list('.walls', 'partitions, doorways', ['n', 'e', 'e0', 'e1', 'n0', 'n1', 'heightM', 'doors[][]', 'doors(empty)']),
list('.stairs', 'stairs', ['e', 'n0', 'n1', 'w', 'rail']), list('.backDoors', 'doors', ['e0', 'e1', 'mat']), list('.rows', 'rows', ['id', 'piece', 'picture', 'from', 'at[]', 'z', 'face', 'goods', 'mount', 'blocks', 'walkedOn', 'big']), { '.rows[].footprint[]': 'rows.rect', '.rows[].topM': 'rows.high (the height of the piece, without its z)', '.rows[].sortN': 'rows.near' },
list('.keepers', 'places', ['room', 'at[]', 'face']), ...['stand', 'serve', 'browse', 'sit', 'cook', 'wash'].map((k) => list('.places.' + k, 'places', ['row', 'at[]', 'face', 'use'])), list('.lamps', 'lamps', ['row', 'at[]', 'colour', 'reachM', 'night', 'flicker']), list('.ceilingLamps.points', 'lamps', ['room', 'at[]', 'night']),
list('.closed.add', 'sets.rows', ['piece', 'picture', 'from', 'at[]', 'z', 'face']), list('.festive', 'festive.rows', ['piece', 'picture', 'from', 'at[]', 'z', 'face']), list('.game', 'fixed', ['name', 'box[]']));
const TABLE = { house, houseplus, ground };
/* the keys of a plan file as path patterns; options are kept whole, so they are not looked into */
function keys(o) {
  const S = new Set(), walk = (v, p) => {
    if (Array.isArray(v)) { if (!v.length) S.add(p + '(empty)'); else if (v.every((x) => typeof x !== 'object' || x === null)) S.add(p + '[]'); else v.forEach((x) => walk(x, p + '[]')); return; }
    if (v && typeof v === 'object') { S.add(p + '{}'); if (!/\.options$/.test(p)) for (const k in v) walk(v[k], p + '.' + k); return; }
    S.add(p);
  };
  walk(o, ''); return S;
}
const unknown = (dialect, o) => [...keys(o)].filter((k) => !(k in TABLE[dialect]) && !(dialect === 'ground' && /^\.customers\.[a-z_]+\[\]\[\]$/.test(k)));
module.exports = { TABLE, keys, unknown };
