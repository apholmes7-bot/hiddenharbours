/* Nine Mile Creek people 1: a window on the town with our people in it, true size, by nine-mile-creek-1/lib/scene.cjs. Its own figures are an older
   rig's; draw() here hands it rig 13 pictures that were drawn beforehand, one person at a time (winter clothes for the snow).
     node tools/town.cjs street noon /tmp/out.png     one picture, to look at */
'use strict';
const path = require('path'), NMC = path.resolve(__dirname, '../../../nine-mile-creek-1'), I = require(path.join(NMC, 'lib/img.cjs')), F = require('./figures.cjs');
const N = 0, NE = 1, E = 2, SE = 3, S = 4, SW = 5, W = 6, NW = 7, p = (who, x, y, dir, clip, frame) => [x, y, dir, who, clip || 'idle', frame || 0];
/* metres in the town's own frame; the second column is how far up the street, so up the picture */
const FOLK = {
  street: { view: { side: 'street', x: -195, y: 228 }, people: [
    p('delphine_thibodeau', -204.6, 236.1, S), p('vera_whalen', -202.8, 236.4, N), p('colette_vidal', -196.8, 235.1, SE), p('samir_haddad', -195.9, 234.9, SW), p('effie_campbell', -194.6, 236.8, S),
    p('maureen_keating', -192.8, 233.3, W, 'walk', 2), p('wendell_arsenault', -191.7, 233.6, W, 'walk', 6), p('claudette_boudreau', -188.7, 234.6, N), p('pauline_cormier', -186.6, 236.4, SE), p('lionel_cormier', -185.4, 235.7, NW), p('alphonse_doiron', -194.2, 234.1, E, 'walkStooped', 2)] },
  wharf: { view: { side: 'wharf', x: 133, y: 82.5 }, people: [
    p('georgina_denny', 126.6, 93.4, E, 'walk', 2), p('toby_denny', 129.4, 91.2, N), p('marie_gallant', 130.8, 91.6, SW), p('clarence_penney', 123.4, 91.4, S), p('hughie_campbell', 133.0, 90.8, S),
    p('ana_magsino', 135.0, 92.2, NW), p('innis_beaton', 137.0, 90.7, E), p('yvette_doiron', 138.4, 91.0, W), p('duncan_macphee', 142.0, 92.6, S), p('gerard_muise', 140.4, 94.4, W, 'walk', 6),
    p('celeste_bernard', 131.0, 88.1, S), p('dan_peters', 125.0, 89.4, SE), p('alma_boudreau', 143.8, 90.4, SW), p('leo_arsenault', 134.0, 94.6, N)] },
  square: { view: { side: 'street', x: -208, y: 230.4 }, people: [] },
};
/* two rows on the brick, clear of the lamps, racks and benches */
FOLK.square.people = [p('colette_vidal', -219.6, 236.6, S), p('samir_haddad', -218.0, 236.6, SW), p('georgina_denny', -216.4, 236.6, E), p('toby_denny', -213.5, 236.6, S), p('maureen_keating', -211.6, 236.6, N), p('delphine_thibodeau', -209.7, 236.6, S), p('vera_whalen', -207.8, 236.6, SE), p('effie_campbell', -206.0, 236.6, S), p('hughie_campbell', -204.1, 236.6, SW), p('alphonse_doiron', -202.2, 236.6, SE),
  p('duncan_macphee', -219.6, 232.8, E), p('clarence_penney', -215.8, 232.8, S), p('ana_magsino', -213.5, 232.8, N), p('innis_beaton', -211.6, 232.8, SE), p('pauline_cormier', -209.7, 232.8, N), p('claudette_boudreau', -207.8, 232.8, S), p('gerard_muise', -206.0, 232.8, S), p('celeste_bernard', -204.1, 232.8, N), p('dan_peters', -202.2, 232.8, SW), p('alma_boudreau', -196.4, 232.8, SW)];
let kept = null;
function picture(name, season, when) { const H = require(path.join(NMC, 'lib/host.cjs')), X = require(path.join(NMC, 'lib/scene.cjs')); if (!kept) { const ctx = H.load({ figures: true }); kept = { ctx, plan: require(path.join(NMC, 'parts/part5.plan.cjs')).plan(ctx) }; }
  const { view, people } = FOLK[name], set = season === 'parade' ? 'winter' : 'day', drawn = new Map(); for (const [, , dir, key, clip, frame] of people) { const r = F.shoot(key, set, [[clip, frame, dir]])[0]; drawn.set([key, dir, clip, frame].join(), I.trim({ w: r.W, h: r.H, px: 40, py: 90, rgba: new Uint8ClampedArray(r.rgba) })); }
  const im = X.compose(kept.ctx, kept.plan, view, 'new', season, when, people, { draw: (key, dir, clip, frame) => drawn.get([key, dir, clip, frame].join()) }); return { W: im.w, H: im.h, rgba: im.rgba }; }
module.exports = { picture, FOLK };
if (require.main === module) { const [, , name, when, out] = process.argv; F.D.png(picture(name, when === 'snow' ? 'parade' : 'summer', when === 'snow' ? 'noon' : when), out); }
