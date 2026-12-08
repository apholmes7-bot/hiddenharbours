'use strict';
/* bakeplan.cjs: how each designed outfit reaches the game through the editor's outfit bake (CharacterOutfits).
   The bake holds an outfit to its base preset's PERSON (CharacterOutfitsTests.EveryOutfit_AnswersItsFields_AndKeepsItsBasesBody:
   the fields in PERSON must answer as the base's do). So a designed outfit splits three ways:
     clothes   garment, hat and the clothes' colours (outfit, shirt, hatCol): baked into the outfit's own skin
     recolour  a PERSON field that is a colour axis (hair, skin, eyes, and the trim colour apronCol): left as the base's in
               the bake, carried on the villager's build, and painted over the figure at run time (CastFigureColours)
     blocked   a PERSON field that is structure (bottom, ...) or a ramp the shipped rig does not offer: not baked; the
               villager keeps the body they wear today and the check names why */
const PERSON = ['shape', 'age', 'height', 'weight', 'head', 'skin', 'hair', 'hairStyle', 'beard', 'eyes',
  'eyeShape', 'apronCol', 'bottom', 'sex', 'frame'];
const COLOUR_AXES = ['skin', 'hair', 'eyes', 'outfit', 'shirt', 'hatCol', 'apronCol'];

function plan(C, castRamps, p) {
  if (!p.outfit || p.outfit === 'current' || p.status === 'kept' || p.status === 'proposal') return null;
  const base = C.normBuild(p.base), clothes = [], recolour = [], blocked = [];
  const castOnly = (f, v) => (castRamps || []).some((r) => r.axis === f && r.key === v);
  for (const [f, v] of Object.entries(p.outfit)) {
    if (String(base[f]) === String(v)) continue;
    if (castOnly(f, v) || !(Array.isArray(C.OPTIONS[f]) && C.OPTIONS[f].indexOf(v) >= 0)) { blocked.push('no ramp ' + f + ' ' + v); continue; }
    if (PERSON.indexOf(f) < 0) clothes.push([f, v]);
    else if (COLOUR_AXES.indexOf(f) >= 0) recolour.push([f, v]);
    else blocked.push('changes ' + f);
  }
  return { key: p.key, bake: blocked.length === 0, clothes, recolour, blocked };
}

module.exports = { PERSON, COLOUR_AXES, plan };
