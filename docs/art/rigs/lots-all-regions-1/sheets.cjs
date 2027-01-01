'use strict';
/* node sheets.cjs [part of a name] [part of a lot]: draws the review sheets, or one lot of a lot sheet into the temp folder */
const fs = require('fs'), path = require('path'), { ALL } = require('./lib/found-rest.cjs'), { K } = require('./lib/rough.cjs'), S2 = require('../a-place-of-your-own-1/lib/scene.cjs'), SC = require('../st-peters-village-1/lib/scene.cjs'), H = require('../st-peters-village-1/lib/host.cjs'), BG = '#26302f', save = (p, s) => { fs.writeFileSync(p, H.png(s.w, s.h, s.rgba)); console.log(path.basename(p), s.w + 'x' + s.h); };
/* [lot, caption, the sign's look, where its close-up lies (or none)] */
const ONE = [['cumberland_village_corner', '1  VILLAGE CORNER, CUMBERLAND', 'village', 1084, 440], ['rice_point_wharf_hill', '2  LARGE FIELD, RICE POINT', 'farm', 40, 920], ['nine_mile_creek_landing_stand', '3  SHORE LOT, NINE MILE CREEK', 'wharf', 1270, 380], ['finnigans_landing_back_lane', '4  CITY LOT, FINNIGANS LANDING', 'city', 24, 360]];
const LOTSHEETS = { '01-four-lots-as-you-find-them': ONE,
  '02-lots-nine-mile-creek': [['nine_mile_creek_wharf_road', 'WHARF ROAD CORNER'], ['nine_mile_creek_ox_field', 'OX FIELD'], ['nine_mile_creek_stream_house', 'STREAM HOUSE LOT'], ['nine_mile_creek_landing_stand', 'LANDING STAND']],
  '03-lots-rice-point-and-cumberland': [['rice_point_farm_gate', 'FARM GATE, RICE POINT'], ['rice_point_strand_bank', 'STRAND BANK, RICE POINT'], ['cumberland_back_nine', 'BACK NINE FIELD, CUMBERLAND'], ['cumberland_marina_bank', 'MARINA BANK, CUMBERLAND']],
  '04-lots-the-city': [['finnigans_landing_siding_yard', 'SIDING YARD'], ['finnigans_landing_quay_end', 'QUAY END'], ['finnigans_landing_point_landing', 'POINT LANDING']] };
const SHEETS = {};
for (const [name, L] of Object.entries(LOTSHEETS)) SHEETS[name] = (only) => { const D = L.filter(q => !only || q[0].includes(only)).map(q => [q, ALL.find(s => s.key === q[0]).draw()]); if (only) { if (D[0]) save(path.join(require('os').tmpdir(), 'hh-lot-' + only + '.png'), D[0][1]); return null; }
  const sh = SC.sheet(1600, D.reduce((a, [, v]) => a + v.h + 72, 0), BG); let y = 0; for (const [q, v] of D) { SC.text(sh, q[1], 20, y + 16, '#f2ecd4', 8); SC.blit(sh, v, 0, y + 72); if (q[2]) { const s = S2.up2(K.sprite('sign_' + q[2], {}, 4), 4), a = SC.sheet(s.w + 24, s.h + 24, '#f2ecd4'); SC.blit(a, SC.sheet(s.w + 16, s.h + 16, '#4f6a3a'), 4, 4); SC.blit(a, s, 12, 12); SC.blit(sh, a, q[3], y + 72 + q[4]); } y += v.h + 72; } return sh; };
try { Object.assign(SHEETS, require('./lib/more-sheets.cjs')); } catch (e) { if (e.code !== 'MODULE_NOT_FOUND') throw e; }
for (const k of Object.keys(SHEETS)) if (!process.argv[2] || k.includes(process.argv[2])) { const s = SHEETS[k](process.argv[3]); if (s) save(path.join(__dirname, 'review', k + '.png'), s); }
