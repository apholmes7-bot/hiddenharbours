'use strict';
/* every building of the kit, in the order it was asked for */
const L = ['teachers_cape', 'nurses_ell', 'island_hall', 'school', 'white_gable', 'red_saltbox', 'cream_saltbox', 'harbour_gable', 'sage_cottage', 'basil_house', 'white_farmhouse', 'ginny_cottage', 'general_store_flat', 'post_office_loft'].map(f => require('../plans/' + f + '.cjs')).concat(require('../plans/sheds.cjs'));
module.exports = { all: L, homes: L.filter(b => b.home !== false && !b.shed), byId: (id) => { const b = L.find(q => q.id === id); if (!b) throw new Error('no building ' + id); return b; } };
