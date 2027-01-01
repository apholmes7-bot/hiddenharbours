'use strict';
/* lists.cjs: the list of the camper's pieces.   node lists.cjs   writes data/camper-pieces.json and the same in words, data/camper-pieces.md
   Every name, word and price is a PROPOSAL for the director. Change them HERE, then run it again. */
const fs = require('fs'), path = require('path'), D = require('./lib/dress.cjs'), L = require('./lib/loose.cjs');
/* who: store = ordered from the catalogue at the store, there the next morning; carpenter = Paul makes it; neighbour = second-hand, now and then */
const P = [
  ['bed', 'patch', 'patchwork_quilt', 'Patchwork quilt', 'Six winters of other people\'s shirts.', 12, 'neighbour'],
  ['bed', 'wool', 'grey_wool_blanket', 'Grey wool blanket', 'Itchy, and warm as a stove.', 6, 'store'],
  ['bed', 'star', 'star_quilt', 'Star quilt', 'The star you steer by, at the foot of the bed.', 12, 'store'],
  ['bed', 'rose', 'daisy_quilt', 'Daisy quilt', 'Four daisies that never need water.', 10, 'store'],
  ['curtains', 'ochre', 'ochre_curtains', 'Ochre curtains', 'They turn a grey morning gold.', 5, 'store'],
  ['curtains', 'gingham', 'red_check_curtains', 'Red check curtains', 'Kitchen curtains, and proud of it.', 6, 'store'],
  ['curtains', 'sea', 'sea_blue_curtains', 'Sea blue curtains', 'For when the real sea is fogged in.', 6, 'store'],
  ['rug', 'rag', 'rag_rug', 'Rag rug', 'Nothing in it was ever new.', 6, 'neighbour'],
  ['rug', 'boat', 'boat_rug', 'Hooked rug with a boat', 'She sails whichever way you walk.', 11, 'store'],
  ['rug', 'braided', 'braided_rug', 'Braided rug', 'Round and round, and kind to cold feet.', 8, 'store'],
  ['cloth', 'stripe', 'striped_tablecloth', 'Striped tablecloth', 'Hides what the last owner did to the table.', 4, 'store'],
  ['cloth', 'oil', 'checked_oilcloth', 'Checked oilcloth', 'Wipes clean. Even after mackerel.', 3, 'store'],
  ['cloth', 'sail', 'sailcloth_table_cover', 'Sailcloth table cover', 'Cut from a sail that had seen enough.', 5, 'neighbour'],
  ['lamp', 'green', 'green_shade_lamp', 'Lamp with a green shade', 'Makes any letter look important.', 12, 'store'],
  ['lamp', 'ship', 'ships_lantern', 'Ship\'s lantern', 'It has been out in worse than this.', 9, 'neighbour'],
  ['lamp', 'rose', 'rose_glass_lamp', 'Rose glass lamp', 'Everybody looks well by it.', 8, 'store'],
  ['bench', 'red', 'red_bench_cushions', 'Red bench cushions', 'You stay longer than you meant to.', 8, 'store'],
  ['bench', 'ticking', 'ticking_bench_cushions', 'Striped ticking cushions', 'Plain, strong and hard to stain.', 8, 'store'],
  ['bench', 'patch', 'patched_bench_cushions', 'Patched cushions', 'No two the same, so none is missing.', 6, 'neighbour'],
  ['shelf', 'books', 'shelf_of_books', 'A few good books', 'One of them has the ending torn out.', 5, 'neighbour'],
  ['shelf', 'floats', 'glass_floats', 'Glass floats and a shell', 'They came ashore by themselves.', 4, 'neighbour'],
  ['shelf', 'tins', 'tea_tins_and_jars', 'Tea tins and jars', 'Two hold tea. The rest hold string.', 3, 'store'],
  ['shelf', 'boat', 'model_schooner', 'Model schooner', 'Paul rigged her himself, every line.', 26, 'carpenter'],
  ['picture', 'dory', 'picture_yellow_dory', 'Picture of a yellow dory', 'Flat calm. It must have been painted quickly.', 5, 'store'],
  ['picture', 'chart', 'framed_chart', 'Framed chart', 'The red mark is not explained.', 7, 'store'],
  ['picture', 'cod', 'picture_cod', 'Picture of a cod', 'Life size, says the painter.', 4, 'neighbour'],
  ['counter', 'sea', 'paint_sea_green', 'Sea green paint', 'One tin, one counter.', 3, 'store'],
  ['counter', 'red', 'paint_barn_red', 'Barn red paint', 'One tin, and a barn went without.', 3, 'store'],
  ['counter', 'navy', 'paint_navy_blue', 'Navy blue paint', 'One tin. It hides everything.', 3, 'store'],
  ['counter', 'butter', 'paint_butter_yellow', 'Butter yellow paint', 'One tin of fine weather.', 3, 'store'],
  ['door', 'plant', 'pot_plant_by_door', 'Potted geranium', 'Forgives being forgotten.', 4, 'store'],
  ['door', 'oilskin', 'oilskin_on_hook', 'Oilskin, hook and boots', 'Ready before the weather is.', 9, 'store'],
  ['door', 'crock', 'crock_of_sticks', 'Crock with stick and brolly', 'The brolly is for show. The wind sees to that.', 5, 'neighbour'],
];
const FOUND = [['bed', 'straw_pillow', 'Straw pillow'], ['bench', 'straw_bench_cushions', 'Straw cushions'], ['lamp', 'old_brass_lamp', 'Old brass lamp']];
/* its twin for a room with a floor of squares, where the home furniture kit has one; null: only the camper knows it */
const TWIN = { rug: { rag: 'rugWoven', boat: 'rugHooked', braided: 'rugBraided' }, lamp: { green: 'tableLamp', rose: 'oilLamp' }, shelf: { books: 'wallShelf', tins: 'wallShelf', boat: 'wallShelf' }, picture: { dory: 'pic_dory', cod: 'pic_codfish' }, curtains: { ochre: 'curtains', gingham: 'curtainsCafe', sea: 'curtains' }, door: { plant: 'potPlant', oilskin: 'coatHooks', crock: 'umbrellaCrock' } };
const sell = (slot, price) => slot === 'counter' ? 0 : Math.max(1, Math.floor(price / 2)), HOW = { hand: 'one hand', close: 'both hands', arms: 'both arms' }, WHERE = { store: 'store catalogue, next morning', carpenter: 'Paul the carpenter', neighbour: 'a neighbour, second-hand' };
function camper() { return { note: 'Names, words and prices are proposals. Coins. place: one of the ten fixed places in the camper; picture: the sheet in ../sheets/. Paint is used up, so it does not sell back.', places: Object.fromEntries(D.SLOTS.map(s => [s, D.PLACES[s].name])), pieces: P.map(([slot, look, id, name, words, price, who]) => { const [how] = L.LOOSE[slot + '.' + look]; return { id: 'furnishing.' + id, name, words, price, sells: sell(slot, price), from: who, place: slot, picture: 'Dress' + slot[0].toUpperCase() + slot.slice(1) + '_' + look + '.png', carried: how, trips: 1, inHand: 'Loose_' + slot + '_' + look + '.png', blocks: slot === 'door', does: slot === 'lamp' ? 'light' : 'looks', twin: (TWIN[slot] || {})[look] || null }; }).concat(FOUND.map(([slot, id, name]) => ({ id: 'furnishing.' + id, name, words: '', price: 0, sells: 0, from: 'found', place: slot, picture: 'Dress' + slot[0].toUpperCase() + slot.slice(1) + '_found.png', carried: null, trips: 0, inHand: null, blocks: false, does: slot === 'lamp' ? 'light' : 'looks', twin: null }))) }; }
function words(d) { const o = ['# The camper\'s pieces, in words', '', 'Names, words and prices are **proposals**. Written by `lists.cjs` from the same table as `camper-pieces.json`.', '', 'An ordinary player ended the first week with about 75 coins when it was last measured. Dressing all ten places costs 38 coins at the cheapest. One thing is worth saving for: the model schooner.', 'A piece sells back for half, rounded down, at least 1. Paint is used up and does not.', '']; for (const s of D.SLOTS) { o.push('## ' + d.places[s], '', '| Name | Words | Price | Sells for | From | Carried | Id |', '|---|---|---|---|---|---|---|'); for (const p of d.pieces.filter(q => q.place === s)) o.push('| ' + [p.name, p.words || 'was there already', p.price || '-', p.sells || '-', p.from === 'found' ? 'found in the camper' : WHERE[p.from], p.carried ? HOW[p.carried] : '-', '`' + p.id + '`'].join(' | ') + ' |'); o.push(''); } const min = D.SLOTS.reduce((a, s) => a + Math.min(...d.pieces.filter(q => q.place === s && q.price).map(q => q.price)), 0); return o.join('\n').replace(/costs \d+ coins at the cheapest/, 'costs ' + min + ' coins at the cheapest'); }
const json = (d) => JSON.stringify(d, null, 1) + '\n', DIR = path.join(__dirname, 'data');
if (require.main === module) { fs.mkdirSync(DIR, { recursive: true }); const d = camper(); fs.writeFileSync(path.join(DIR, 'camper-pieces.json'), json(d)); fs.writeFileSync(path.join(DIR, 'camper-pieces.md'), words(d)); console.log(d.pieces.length + ' pieces'); }
module.exports = { camper, words, json, DIR, HOW, WHERE };
